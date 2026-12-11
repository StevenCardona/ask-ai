namespace AskAI.Infrastructure.Shared.Ai;

/// <summary>Configuration section "Ai". Model ids come from the LM-Kit catalog.</summary>
public sealed class AiSettings
{
    public string ChatModel { get; set; } = "qwen3.5:2b";

    public string EmbeddingModel { get; set; } = "embeddinggemma-2";

    /// <summary>BC-09 spike: whisper-small on the GPU transcribes 3–18 s of Spanish in 0.2–0.65 s.</summary>
    public string SpeechModel { get; set; } = "whisper-small";
}
