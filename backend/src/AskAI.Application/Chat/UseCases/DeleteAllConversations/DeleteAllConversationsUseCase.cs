using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Chat.UseCases.DeleteAllConversations;

/// <summary>Deletes every conversation of the caller, with all their messages. Other users' chats are never touched.</summary>
public sealed class DeleteAllConversationsUseCase(AppDbContext dbContext)
{
    public async Task<Result> ExecuteAsync(Guid actorId, CancellationToken cancellationToken)
    {
        var conversations = await dbContext.Conversations
            .Where(conversation => conversation.UserId == actorId)
            .ToListAsync(cancellationToken);

        var conversationIds = conversations.Select(conversation => conversation.Id).ToList();
        var messages = await dbContext.Messages
            .Where(message => conversationIds.Contains(message.ConversationId))
            .ToListAsync(cancellationToken);

        dbContext.Messages.RemoveRange(messages);
        dbContext.Conversations.RemoveRange(conversations);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
