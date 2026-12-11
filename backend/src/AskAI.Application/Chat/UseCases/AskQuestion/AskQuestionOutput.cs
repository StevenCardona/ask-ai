namespace AskAI.Application.Chat.UseCases.AskQuestion;

/// <param name="Answer">Final answer. The text streamed before is replaced by this one (it went through the output guard).</param>
/// <param name="Sources">Only when Assistant:ShowSources is true.</param>
public sealed record AskQuestionOutput(Guid ConversationId, string Answer, int DurationMs, IReadOnlyList<AnswerSource>? Sources);

public sealed record AnswerSource(Guid DocumentId, string FileName, int PageNumber, float Score);
