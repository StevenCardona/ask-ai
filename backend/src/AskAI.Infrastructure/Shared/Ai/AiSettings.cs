namespace AskAI.Infrastructure.Shared.Ai;

/// <summary>Configuration section "Ai". Model ids come from the LM-Kit catalog.</summary>
public sealed class AiSettings
{
    public string ChatModel { get; set; } = "qwen3.5:2b";

    public string EmbeddingModel { get; set; } = "embeddinggemma-2";
}
