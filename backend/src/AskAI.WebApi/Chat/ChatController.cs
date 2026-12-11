using AskAI.Application.Chat.UseCases.AskQuestion;
using AskAI.Application.Chat.UseCases.DeleteAllConversations;
using AskAI.Application.Chat.UseCases.DeleteConversation;
using AskAI.Application.Chat.UseCases.GetConversationMessages;
using AskAI.Application.Chat.UseCases.GetConversations;
using AskAI.Application.Chat.UseCases.UpdateConversation;
using AskAI.Infrastructure.Chat;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Security;
using AskAI.WebApi.Shared.Sse;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace AskAI.WebApi.Chat;

/// <summary>Chat with the documents and the caller's own conversation history. Any authenticated user.</summary>
[Route("api")]
public sealed class ChatController(
    AskQuestionUseCase askQuestionUseCase,
    GetConversationsUseCase getConversationsUseCase,
    GetConversationMessagesUseCase getConversationMessagesUseCase,
    UpdateConversationUseCase updateConversationUseCase,
    DeleteConversationUseCase deleteConversationUseCase,
    DeleteAllConversationsUseCase deleteAllConversationsUseCase,
    IOptionsMonitor<AssistantSettings> assistantSettings,
    ILogger<ChatController> logger) : ApiController
{
    /// <summary>
    /// Asks a question (new conversation, follow-up, or edit of the last question) answered only from the documents.
    /// Answers with Server-Sent Events: "status" (step), "delta" (answer text as it is written), then "done" or "error".
    /// Closing the request cancels the answer and nothing is saved.
    /// </summary>
    [HttpPost("chat")]
    [EnableRateLimiting(RateLimiting.ChatPolicy)]
    [Produces("text/event-stream")]
    public async Task<IActionResult> AskQuestion(AskQuestionInput input, CancellationToken cancellationToken)
    {
        var requestError = await askQuestionUseCase.ValidateRequestAsync(CurrentUserId, input, cancellationToken);
        if (requestError is not null)
        {
            return ErrorResult(requestError);
        }

        var eventsWriter = await ServerSentEventsWriter.StartAsync(Response, cancellationToken);
        try
        {
            var answerResult = await askQuestionUseCase.ExecuteAsync(
                CurrentUserId,
                input,
                async streamEvent =>
                {
                    await WriteStreamEventAsync(eventsWriter, streamEvent, cancellationToken);
                },
                cancellationToken);

            if (answerResult.IsSuccess)
            {
                await eventsWriter.WriteAsync("done", answerResult.Value, cancellationToken);
            }
            else
            {
                await eventsWriter.WriteAsync("error", new { code = answerResult.Error!.Code, message = answerResult.Error.Message }, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("User {UserId} cancelled a question; nothing was saved.", CurrentUserId);
        }
        catch (Exception exception)
        {
            // Headers are already sent, so the failure goes to the client as an SSE event; details stay in the logs.
            logger.LogError(exception, "Answering a question of user {UserId} failed.", CurrentUserId);
            await eventsWriter.WriteAsync("error", new { code = "chat.failed", message = assistantSettings.CurrentValue.FailureMessage }, CancellationToken.None);
        }

        return new EmptyResult();
    }

    /// <summary>The caller's conversations, most recent first; "tag" filters by one tag.</summary>
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations([FromQuery] string? tag, CancellationToken cancellationToken)
    {
        var conversationsResult = await getConversationsUseCase.ExecuteAsync(CurrentUserId, tag, cancellationToken);
        return FromResult(conversationsResult);
    }

    /// <summary>Messages of one of the caller's conversations, in reading order.</summary>
    [HttpGet("conversations/{id:guid}/messages")]
    public async Task<IActionResult> GetConversationMessages(Guid id, CancellationToken cancellationToken)
    {
        var messagesResult = await getConversationMessagesUseCase.ExecuteAsync(CurrentUserId, id, cancellationToken);
        return FromResult(messagesResult);
    }

    /// <summary>Renames a conversation and sets its tags.</summary>
    [HttpPatch("conversations/{id:guid}")]
    public async Task<IActionResult> UpdateConversation(Guid id, UpdateConversationInput input, CancellationToken cancellationToken)
    {
        var updateResult = await updateConversationUseCase.ExecuteAsync(CurrentUserId, id, input, cancellationToken);
        return FromResult(updateResult);
    }

    /// <summary>Deletes one of the caller's conversations with its messages.</summary>
    [HttpDelete("conversations/{id:guid}")]
    public async Task<IActionResult> DeleteConversation(Guid id, CancellationToken cancellationToken)
    {
        var deleteResult = await deleteConversationUseCase.ExecuteAsync(CurrentUserId, id, cancellationToken);
        return FromResult(deleteResult);
    }

    /// <summary>Deletes all of the caller's conversations.</summary>
    [HttpDelete("conversations")]
    public async Task<IActionResult> DeleteAllConversations(CancellationToken cancellationToken)
    {
        var deleteResult = await deleteAllConversationsUseCase.ExecuteAsync(CurrentUserId, cancellationToken);
        return FromResult(deleteResult);
    }

    private static async Task WriteStreamEventAsync(ServerSentEventsWriter eventsWriter, ChatStreamEvent streamEvent, CancellationToken cancellationToken)
    {
        if (streamEvent.Type == ChatStreamEventType.Delta)
        {
            await eventsWriter.WriteAsync("delta", new { text = streamEvent.Text }, cancellationToken);
            return;
        }

        var step = streamEvent.Type.ToString().ToLowerInvariant();
        await eventsWriter.WriteAsync("status", new { step, passages = streamEvent.Passages }, cancellationToken);
    }
}
