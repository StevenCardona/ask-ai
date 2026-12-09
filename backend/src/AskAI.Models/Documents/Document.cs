namespace AskAI.Models.Documents;

public sealed class Document
{
    public Guid Id { get; set; }
    public required string FileName { get; set; }
    public long SizeBytes { get; set; }
    public int? PageCount { get; set; }
    public required string Sha256 { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public bool UsedOcr { get; set; }
    public string? ErrorMessage { get; set; }
    public Guid UploadedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
