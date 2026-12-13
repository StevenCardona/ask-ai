using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Models.Chat;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Shared.Helpers;

/// <summary>
/// Loads a conversation only if it belongs to the caller. Another user's conversation answers exactly like a missing one,
/// so its existence is never revealed (OWASP A01).
/// </summary>
public static class OwnedConversations
{
    public static async Task<Result<Conversation>> FindOwnedAsync(
        this AppDbContext dbContext,
        Guid actorId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var conversation = await dbContext.Conversations.FirstOrDefaultAsync(
            candidate => candidate.Id == conversationId && candidate.UserId == actorId,
            cancellationToken);

        if (conversation is null)
        {
            return Error.NotFound("conversation.not_found", "No encontramos la conversación.");
        }

        return conversation;
    }

    /// <summary>
    /// Messages of the conversation in reading order. Each answer is saved one microsecond after its question
    /// (the timestamp precision of PostgreSQL), so ordering by time alone keeps every question before its answer.
    /// </summary>
    public static async Task<List<Message>> GetOrderedMessagesAsync(this AppDbContext dbContext, Guid conversationId, CancellationToken cancellationToken)
    {
        return await dbContext.Messages
            .Where(message => message.ConversationId == conversationId)
            .OrderBy(message => message.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
