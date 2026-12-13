using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Chat.UseCases.DeleteConversation;

/// <summary>Deletes one of the caller's conversations with all its messages. Another user's conversation → not found.</summary>
public sealed class DeleteConversationUseCase(AppDbContext dbContext)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid conversationId, CancellationToken cancellationToken)
    {
        var conversationResult = await dbContext.FindOwnedAsync(actorId, conversationId, cancellationToken);
        if (!conversationResult.IsSuccess)
        {
            return conversationResult.Error!;
        }

        // The database also cascades, but removing the messages explicitly keeps the rule visible and provider-independent.
        var messages = await dbContext.Messages.Where(message => message.ConversationId == conversationId).ToListAsync(cancellationToken);
        dbContext.Messages.RemoveRange(messages);
        dbContext.Conversations.Remove(conversationResult.Value);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
