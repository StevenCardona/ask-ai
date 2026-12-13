namespace AskAI.Application.Chat.UseCases.AskQuestion;

/// <param name="ConversationId">Null starts a new conversation.</param>
/// <param name="ReplaceLastQuestion">True when the user edited the last question: its previous answer is replaced.</param>
public sealed record AskQuestionInput(string Question, Guid? ConversationId, bool ReplaceLastQuestion);
