namespace AskAI.Application.Chat.UseCases.GetConversations;

public sealed record GetConversationsOutput(Guid Id, string Title, IReadOnlyList<string> Tags, DateTime CreatedAt, DateTime UpdatedAt);
