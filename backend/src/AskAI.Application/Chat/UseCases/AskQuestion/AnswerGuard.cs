namespace AskAI.Application.Chat.UseCases.AskQuestion;

/// <summary>
/// Last check on the final answer (OWASP LLM02 / LLM07). The model never receives file names or rules it could
/// leak, but if an answer still mentions a stored file name or repeats a line of the system prompt, it is not shown.
/// </summary>
internal static class AnswerGuard
{
    private const int MinimumPromptLineLength = 40;
    private const int MinimumFileNameLength = 5;

    public static bool LeaksProtectedInformation(string answer, IEnumerable<string> storedFileNames, string systemPrompt)
    {
        foreach (var fileName in storedFileNames)
        {
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            if (ContainsIgnoringCase(answer, fileName) || ContainsIgnoringCase(answer, fileNameWithoutExtension))
            {
                return true;
            }
        }

        var promptLines = systemPrompt.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var promptLine in promptLines)
        {
            if (promptLine.Length >= MinimumPromptLineLength && ContainsIgnoringCase(answer, promptLine))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsIgnoringCase(string text, string value)
    {
        return value.Length >= MinimumFileNameLength && text.Contains(value, StringComparison.OrdinalIgnoreCase);
    }
}
