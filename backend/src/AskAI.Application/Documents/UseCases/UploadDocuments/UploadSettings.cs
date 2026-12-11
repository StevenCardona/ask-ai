namespace AskAI.Application.Documents.UseCases.UploadDocuments;

/// <summary>Configuration section "Upload".</summary>
public sealed class UploadSettings
{
    public int MaxSizeMb { get; set; } = 50;

    /// <summary>Longer PDFs are rejected: they would hold the GPU for minutes (OWASP A04 / LLM10).</summary>
    public int MaxPagesPerDocument { get; set; } = 300;
}
