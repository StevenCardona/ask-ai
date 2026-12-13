namespace AskAI.Models.Documents;

/// <summary>A PDF that is fully stored and indexed. Uploads are all or nothing, so every row is ready to be searched.</summary>
public sealed class Document
{
    public Guid Id { get; set; }
    public required string FileName { get; set; }
    public long SizeBytes { get; set; }
    public int PageCount { get; set; }
    public required string Sha256 { get; set; }
    public bool UsedOcr { get; set; }
    public Guid UploadedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
