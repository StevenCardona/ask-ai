using AskAI.Models.Documents;

namespace AskAI.Application.Documents.UseCases.GetDocuments;

public sealed record GetDocumentsOutput(
    Guid Id,
    string FileName,
    int? PageCount,
    long SizeBytes,
    DocumentStatus Status,
    bool UsedOcr,
    string? ErrorMessage,
    DateTime CreatedAt);
