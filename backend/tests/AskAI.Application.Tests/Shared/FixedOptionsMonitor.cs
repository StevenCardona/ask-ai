using Microsoft.Extensions.Options;

namespace AskAI.Application.Tests.Shared;

/// <summary>An <see cref="IOptionsMonitor{TOptions}"/> that always returns the same settings object (tests can change it).</summary>
internal sealed class FixedOptionsMonitor<TOptions>(TOptions currentValue) : IOptionsMonitor<TOptions>
{
    public TOptions CurrentValue { get; } = currentValue;

    public TOptions Get(string? name)
    {
        return CurrentValue;
    }

    public IDisposable? OnChange(Action<TOptions, string?> listener)
    {
        return null;
    }
}
