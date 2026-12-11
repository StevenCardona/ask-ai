using System.Diagnostics;
using System.Text.Json;
using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Infrastructure.Chat;
using AskAI.Infrastructure.Documents;
using AskAI.Infrastructure.Shared.Ai;
using AskAI.Models.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Chat.UseCases.AskQuestion;

/// <summary>
/// Answers a question from the documents only (KB §5), following the conversation, and saves the exchange.
/// Progress and the answer text are reported through <c>reportProgress</c> while they happen.
/// If the request is cancelled, nothing of the exchange is saved.
/// </summary>
public sealed class AskQuestionUseCase(
    AppDbContext dbContext,
    IDocumentIndex documentIndex,
    IChatEngine chatEngine,
    GpuLock gpuLock,
    IOptionsMonitor<AssistantSettings> assistantSettings,
    ILogger<AskQuestionUseCase> logger)
{
    private const int MaxTitleLength = 200;

    /// <summary>The answer is stored right after its question; one microsecond is the smallest step PostgreSQL keeps.</summary>
    private const long OneMicrosecondInTicks = 10;

    /// <summary>Checks done before streaming starts, so they can still be answered with a normal HTTP status.</summary>
    public async Task<Error?> ValidateRequestAsync(Guid actorId, AskQuestionInput input, CancellationToken cancellationToken)
    {
        var maxQuestionChars = assistantSettings.CurrentValue.MaxQuestionChars;
        if (string.IsNullOrWhiteSpace(input.Question))
        {
            return Error.Validation("chat.empty_question", "Escribe una pregunta.");
        }

        if (input.Question.Length > maxQuestionChars)
        {
            return Error.Validation("chat.question_too_long", $"La pregunta debe tener máximo {maxQuestionChars} caracteres.");
        }

        if (input.ConversationId is null)
        {
            if (input.ReplaceLastQuestion)
            {
                return Error.Validation("chat.nothing_to_replace", "No hay una pregunta anterior para editar.");
            }

            return null;
        }

        var conversationResult = await dbContext.FindOwnedAsync(actorId, input.ConversationId.Value, cancellationToken);
        if (!conversationResult.IsSuccess)
        {
            return conversationResult.Error;
        }

        if (input.ReplaceLastQuestion)
        {
            var hasMessages = await dbContext.Messages.AnyAsync(message => message.ConversationId == input.ConversationId.Value, cancellationToken);
            if (!hasMessages)
            {
                return Error.Validation("chat.nothing_to_replace", "No hay una pregunta anterior para editar.");
            }
        }

        return null;
    }

    public async Task<Result<AskQuestionOutput>> ExecuteAsync(
        Guid actorId,
        AskQuestionInput input,
        Func<ChatStreamEvent, Task> reportProgress,
        CancellationToken cancellationToken)
    {
        var settings = assistantSettings.CurrentValue;
        var stopwatch = Stopwatch.StartNew();
        var question = input.Question.Trim();

        Conversation? conversation = null;
        var previousMessages = new List<Message>();
        if (input.ConversationId is not null)
        {
            var conversationResult = await dbContext.FindOwnedAsync(actorId, input.ConversationId.Value, cancellationToken);
            if (!conversationResult.IsSuccess)
            {
                return conversationResult.Error!;
            }

            conversation = conversationResult.Value;
            previousMessages = await dbContext.GetOrderedMessagesAsync(conversation.Id, cancellationToken);
        }

        // Editing the last question: its question/answer pair is left out of the history and replaced at the end.
        var messagesToReplace = input.ReplaceLastQuestion ? previousMessages.TakeLast(2).ToList() : [];
        var history = BuildHistory(previousMessages.Except(messagesToReplace).ToList(), settings.HistoryTurns);

        string answer;
        IReadOnlyList<DocumentMatch> matches;
        try
        {
            (answer, matches) = await gpuLock.RunAsync(
                async () =>
                {
                    return await AnswerFromDocumentsAsync(question, history, settings, reportProgress, cancellationToken);
                },
                TimeSpan.FromSeconds(settings.BusyTimeoutSeconds),
                cancellationToken);
        }
        catch (GpuBusyException)
        {
            logger.LogWarning("Question of user {ActorId} rejected: the GPU stayed busy for {Seconds}s.", actorId, settings.BusyTimeoutSeconds);
            return Error.Busy("chat.busy", settings.BusyMessage);
        }

        var storedFileNames = await dbContext.Documents.Select(document => document.FileName).ToListAsync(cancellationToken);
        if (AnswerGuard.LeaksProtectedInformation(answer, storedFileNames, settings.SystemPrompt))
        {
            logger.LogWarning("Answer for user {ActorId} replaced by the no-answer message: it mentioned a file name or the rules.", actorId);
            answer = settings.NoAnswerMessage;
        }

        if (string.IsNullOrWhiteSpace(answer))
        {
            answer = settings.NoAnswerMessage;
        }

        var durationMs = (int)stopwatch.ElapsedMilliseconds;
        conversation = await SaveExchangeAsync(actorId, conversation, messagesToReplace, question, answer, matches, durationMs, cancellationToken);

        var sources = settings.ShowSources
            ? matches.Select(match => new AnswerSource(match.DocumentId, match.FileName, match.PageNumber, match.Score)).ToList()
            : null;

        return new AskQuestionOutput(conversation.Id, answer, durationMs, sources);
    }

    private async Task<(string Answer, IReadOnlyList<DocumentMatch> Matches)> AnswerFromDocumentsAsync(
        string question,
        IReadOnlyList<ChatTurn> history,
        AssistantSettings settings,
        Func<ChatStreamEvent, Task> reportProgress,
        CancellationToken cancellationToken)
    {
        var searchQuestion = question;
        if (history.Count > 0)
        {
            await reportProgress(new ChatStreamEvent(ChatStreamEventType.Rewriting));
            searchQuestion = await chatEngine.RewriteQuestionAsync(question, history, cancellationToken);
        }

        await reportProgress(new ChatStreamEvent(ChatStreamEventType.Searching));
        var matches = await documentIndex.SearchAsync(searchQuestion, settings.Retrieval.TopK, settings.Retrieval.MinScore, cancellationToken);
        if (matches.Count > 0)
        {
            var lowestScoreKept = matches.Max(match => match.Score) - settings.Retrieval.MaxScoreGap;
            matches = matches.Where(match => match.Score >= lowestScoreKept).ToList();
        }

        if (matches.Count == 0)
        {
            logger.LogInformation("No fragment reached MinScore {MinScore}; answering with the no-answer message without calling the model.", settings.Retrieval.MinScore);
            return (settings.NoAnswerMessage, matches);
        }

        await reportProgress(new ChatStreamEvent(ChatStreamEventType.Found) { Passages = matches.Count });
        await reportProgress(new ChatStreamEvent(ChatStreamEventType.Generating));

        var answer = await chatEngine.GenerateAnswerAsync(
            question,
            matches.Select(match => match.Text).ToList(),
            history,
            async textChunk =>
            {
                await reportProgress(new ChatStreamEvent(ChatStreamEventType.Delta) { Text = textChunk });
            },
            cancellationToken);

        return (answer, matches);
    }

    /// <summary>One SaveChanges: the new question and answer (and, when editing, the removal of the old pair) are saved together or not at all.</summary>
    private async Task<Conversation> SaveExchangeAsync(
        Guid actorId,
        Conversation? conversation,
        List<Message> messagesToReplace,
        string question,
        string answer,
        IReadOnlyList<DocumentMatch> matches,
        int durationMs,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        if (conversation is null)
        {
            conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                UserId = actorId,
                Title = question.Length > MaxTitleLength ? question[..MaxTitleLength] : question
            };
            dbContext.Conversations.Add(conversation);
        }

        dbContext.Messages.RemoveRange(messagesToReplace);
        conversation.UpdatedAt = now;

        dbContext.Messages.Add(new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = MessageRole.User,
            Content = question,
            CreatedAt = now
        });

        dbContext.Messages.Add(new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = MessageRole.Assistant,
            Content = answer,
            DurationMs = durationMs,
            TopScore = matches.Count > 0 ? matches.Max(match => match.Score) : null,
            SourcesJson = matches.Count > 0
                ? JsonSerializer.Serialize(matches.Select(match => new { match.DocumentId, match.FileName, match.PageNumber, match.Score }))
                : null,
            CreatedAt = now.AddTicks(OneMicrosecondInTicks)
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return conversation;
    }

    private static List<ChatTurn> BuildHistory(List<Message> orderedMessages, int maxTurns)
    {
        var turns = new List<ChatTurn>();
        for (var messageIndex = 0; messageIndex + 1 < orderedMessages.Count; messageIndex += 2)
        {
            turns.Add(new ChatTurn(orderedMessages[messageIndex].Content, orderedMessages[messageIndex + 1].Content));
        }

        return turns.TakeLast(maxTurns).ToList();
    }
}
