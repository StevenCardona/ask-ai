using AskAI.Models.Documents;

namespace AskAI.Application.Documents.UseCases.UploadDocument;

public sealed record UploadDocumentOutput(Guid Id, string FileName, long SizeBytes, DocumentStatus Status, DateTime CreatedAt);
