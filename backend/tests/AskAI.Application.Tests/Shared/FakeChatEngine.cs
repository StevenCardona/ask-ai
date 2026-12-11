using AskAI.Infrastructure.Chat;

namespace AskAI.Application.Tests.Shared;

/// <summary>Stand-in for the chat model: returns a fixed answer word by word and records what it received.</summary>
internal sealed class FakeChatEngine : IChatEngine
{
    public string Answer { get; set; } = "Tienes 15 días hábiles de vacaciones por año.";
    public string RewrittenQuestion { get; set; } = "¿Cuántos días de vacaciones tengo por año?";

    /// <summary>When set, the request is cancelled in the middle of the answer (the user closed the chat).</summary>
    public CancellationTokenSource? CancelDuringGeneration { get; set; }

    public int RewriteCalls { get; private set; }
    public int GenerateCalls { get; private set; }
    public IReadOnlyList<string> ReceivedFragments { get; private set; } = [];
    public IReadOnlyList<ChatTurn> ReceivedHistory { get; private set; } = [];

    public Task<string> RewriteQuestionAsync(string question, IReadOnlyList<ChatTurn> history, CancellationToken cancellationToken)
    {
        RewriteCalls++;
        return Task.FromResult(RewrittenQuestion);
    }

    public async Task<string> GenerateAnswerAsync(
        string question,
        IReadOnlyList<string> contextFragments,
        IReadOnlyList<ChatTurn> history,
        Func<string, Task> onTextChunk,
        CancellationToken cancellationToken)
    {
        GenerateCalls++;
        ReceivedFragments = contextFragments;
        ReceivedHistory = history;

        foreach (var word in Answer.Split(' '))
        {
            if (CancelDuringGeneration is not null)
            {
                await CancelDuringGeneration.CancelAsync();
            }

            cancellationToken.ThrowIfCancellationRequested();
            await onTextChunk(word + " ");
        }

        return Answer;
    }
}
