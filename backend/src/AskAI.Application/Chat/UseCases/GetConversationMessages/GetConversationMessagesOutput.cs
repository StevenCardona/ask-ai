using AskAI.Models.Chat;

namespace AskAI.Application.Chat.UseCases.GetConversationMessages;

public sealed record GetConversationMessagesOutput(Guid Id, MessageRole Role, string Content, int? DurationMs, DateTime CreatedAt);
