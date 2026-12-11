namespace AskAI.Application.Chat.UseCases.AskQuestion;

public enum ChatStreamEventType
{
    Rewriting,
    Searching,
    Found,
    Generating,
    Delta
}

/// <summary>
/// What the assistant is doing right now, sent to the frontend while the answer is prepared.
/// The steps have fixed labels in the frontend (KB §5); <see cref="Text"/> carries the answer word by word (<see cref="ChatStreamEventType.Delta"/>).
/// </summary>
public sealed record ChatStreamEvent(ChatStreamEventType Type)
{
    public int? Passages { get; init; }
    public string? Text { get; init; }
}
