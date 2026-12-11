namespace AskAI.Application.Shared.Helpers;

/// <summary>Keeps personal data out of the logs while still letting an admin follow a security event (OWASP A09).</summary>
public static class SensitiveData
{
    /// <summary>"ana.maria@askai.dev" → "a***@askai.dev". Anything without "@" becomes "***".</summary>
    public static string MaskEmail(string email)
    {
        var atIndex = email.IndexOf('@');
        if (atIndex <= 0)
        {
            return "***";
        }

        return $"{email[0]}***{email[atIndex..]}";
    }

    /// <summary>
    /// Replaces control characters (new lines, escapes…) in user-supplied text before it is logged,
    /// so nobody can forge fake log lines through a file name (OWASP A09, log injection).
    /// </summary>
    public static string ForLog(string userText)
    {
        return string.Concat(userText.Select(character => char.IsControl(character) ? '?' : character));
    }
}
