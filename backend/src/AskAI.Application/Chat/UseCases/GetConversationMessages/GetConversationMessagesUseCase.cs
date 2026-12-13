using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;

namespace AskAI.Application.Chat.UseCases.GetConversationMessages;

/// <summary>Messages of one of the caller's conversations, in reading order. Another user's conversation → not found.</summary>
public sealed class GetConversationMessagesUseCase(AppDbContext dbContext)
{
    public async Task<Result<IReadOnlyList<GetConversationMessagesOutput>>> ExecuteAsync(
        Guid actorId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var conversationResult = await dbContext.FindOwnedAsync(actorId, conversationId, cancellationToken);
        if (!conversationResult.IsSuccess)
        {
            return conversationResult.Error!;
        }

        var messages = await dbContext.GetOrderedMessagesAsync(conversationId, cancellationToken);

        return messages
            .Select(message => new GetConversationMessagesOutput(message.Id, message.Role, message.Content, message.DurationMs, message.CreatedAt))
            .ToList();
    }
}
