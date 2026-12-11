namespace AskAI.Application.Shared.Models;

/// <summary>Configuration section "Security". See docs/context/bc/security.md.</summary>
public sealed class SecuritySettings
{
    /// <summary>OWASP ASVS favours length over composition rules.</summary>
    public int MinPasswordLength { get; set; } = 10;

    /// <summary>Wrong passwords in a row that lock the account.</summary>
    public int LockoutFailedAttempts { get; set; } = 5;

    public int LockoutMinutes { get; set; } = 15;
}
