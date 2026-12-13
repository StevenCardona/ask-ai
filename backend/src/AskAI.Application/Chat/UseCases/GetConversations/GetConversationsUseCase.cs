using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Chat.UseCases.GetConversations;

/// <summary>The caller's conversations, most recent activity first, optionally only those with a given tag.</summary>
public sealed class GetConversationsUseCase(AppDbContext dbContext)
{
    public async Task<Result<IReadOnlyList<GetConversationsOutput>>> ExecuteAsync(Guid actorId, string? tag, CancellationToken cancellationToken)
    {
        var conversations = await dbContext.Conversations
            .AsNoTracking()
            .Where(conversation => conversation.UserId == actorId)
            .OrderByDescending(conversation => conversation.UpdatedAt)
            .ToListAsync(cancellationToken);

        // A user has a handful of chats, so the tag filter runs in memory and stays provider-independent.
        var requestedTag = tag?.Trim();
        var filteredConversations = string.IsNullOrEmpty(requestedTag)
            ? conversations
            : conversations.Where(conversation =>
            {
                return conversation.Tags.Contains(requestedTag, StringComparer.OrdinalIgnoreCase);
            }).ToList();

        return filteredConversations
            .Select(conversation => new GetConversationsOutput(
                conversation.Id,
                conversation.Title,
                conversation.Tags,
                conversation.CreatedAt,
                conversation.UpdatedAt))
            .ToList();
    }
}
