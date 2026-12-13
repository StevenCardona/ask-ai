namespace AskAI.Application.Documents.UseCases.GetDocuments;

public sealed record GetDocumentsOutput(
    Guid Id,
    string FileName,
    int PageCount,
    long SizeBytes,
    bool UsedOcr,
    DateTime CreatedAt);
