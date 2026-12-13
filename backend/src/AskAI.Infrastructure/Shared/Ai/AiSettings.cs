namespace AskAI.Infrastructure.Shared.Ai;

/// <summary>Configuration section "Ai". Model ids come from the LM-Kit catalog.</summary>
public sealed class AiSettings
{
    public string ChatModel { get; set; } = "qwen3.5:4b";

    /// <summary>
    /// Layers of the chat model loaded on the GPU; empty = all. A model bigger than the free VRAM loads but then fails
    /// every answer (no room left to generate), so it needs fewer layers on the GPU and the rest on the CPU.
    /// </summary>
    public int? ChatModelGpuLayers { get; set; }

    public string EmbeddingModel { get; set; } = "embeddinggemma-2";

    /// <summary>Whisper model for voice dictation; whisper-small transcribes 3–18 s of Spanish in 0.2–0.65 s on the GPU.</summary>
    public string SpeechModel { get; set; } = "whisper-small";
}
