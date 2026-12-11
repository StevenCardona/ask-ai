namespace AskAI.Infrastructure.Chat;

/// <summary>
/// The language-model part of the chat. An interface only because the chat use case is unit-tested with a fake:
/// the real implementation (<see cref="ChatEngine"/>) needs the chat model on the GPU.
/// Callers must run inside the <see cref="Shared.Ai.GpuLock"/>.
/// </summary>
public interface IChatEngine
{
    /// <summary>Turns a follow-up ("¿y cuántos días son?") into a standalone question using the previous turns.</summary>
    Task<string> RewriteQuestionAsync(string question, IReadOnlyList<ChatTurn> history, CancellationToken cancellationToken);

    /// <summary>Answers from the given fragments only, sending each piece of text to <paramref name="onTextChunk"/> as it is generated.</summary>
    Task<string> GenerateAnswerAsync(
        string question,
        IReadOnlyList<string> contextFragments,
        IReadOnlyList<ChatTurn> history,
        Func<string, Task> onTextChunk,
        CancellationToken cancellationToken);
}

/// <summary>One past exchange of the same conversation.</summary>
public sealed record ChatTurn(string Question, string Answer);
