namespace AskAI.Infrastructure.Chat;

/// <summary>
/// Everything that shapes the assistant: prompts, tone, style, messages and limits. Bound to the "Assistant" section of
/// assistant.json, which reloads on change, so the AI can be tuned without touching code or restarting.
/// Prompt templates use {Placeholders} that are filled at runtime.
/// </summary>
public sealed class AssistantSettings
{
    public string Tone { get; set; } = string.Empty;
    public string Style { get; set; } = string.Empty;

    /// <summary>Time zone (IANA id) used for {Today}.</summary>
    public string TimeZone { get; set; } = "America/Bogota";

    /// <summary>Answer rules. Placeholders: {Tone}, {Style}, {NoAnswerMessage}, {Today}.</summary>
    public string SystemPrompt { get; set; } = string.Empty;

    /// <summary>Message sent with each question. Placeholders: {History}, {Context}, {Question}.</summary>
    public string AnswerInputTemplate { get; set; } = string.Empty;

    /// <summary>How each past turn is written in {History}. Placeholders: {Question}, {Answer}.</summary>
    public string HistoryTurnTemplate { get; set; } = string.Empty;

    /// <summary>How each document fragment is written in {Context}. Placeholder: {Text}.</summary>
    public string ContextFragmentTemplate { get; set; } = string.Empty;

    /// <summary>Instructions to turn a follow-up into a standalone question.</summary>
    public string RewriteSystemPrompt { get; set; } = string.Empty;

    /// <summary>Message sent to rewrite a follow-up. Placeholders: {History}, {Question}.</summary>
    public string RewriteInputTemplate { get; set; } = string.Empty;

    public string NoAnswerMessage { get; set; } = string.Empty;
    public string BusyMessage { get; set; } = string.Empty;
    public string FailureMessage { get; set; } = string.Empty;

    public int MaxQuestionChars { get; set; } = 1000;
    public int HistoryTurns { get; set; } = 4;
    public int BusyTimeoutSeconds { get; set; } = 30;
    public bool ShowSources { get; set; }

    public RetrievalSettings Retrieval { get; set; } = new();
    public GenerationSettings Generation { get; set; } = new();
}

public sealed class RetrievalSettings
{
    public int TopK { get; set; } = 5;
    public float MinScore { get; set; } = 0.65f;

    /// <summary>Fragments scoring more than this below the best one are dropped, so a small model only reads what is really relevant.</summary>
    public float MaxScoreGap { get; set; } = 0.03f;
}

public sealed class GenerationSettings
{
    public int MaxAnswerTokens { get; set; } = 400;
    public int MaxRewriteTokens { get; set; } = 80;
}
