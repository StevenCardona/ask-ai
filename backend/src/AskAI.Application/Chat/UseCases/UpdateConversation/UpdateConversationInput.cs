namespace AskAI.Application.Chat.UseCases.UpdateConversation;

public sealed record UpdateConversationInput(string Title, IReadOnlyList<string> Tags);
