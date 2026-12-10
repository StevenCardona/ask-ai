namespace AskAI.Application.Documents.UseCases.UploadDocument;

/// <param name="Content">The uploaded file. Must be seekable: it is read to check the signature and the hash, then saved.</param>
public sealed record UploadDocumentInput(string FileName, long SizeBytes, Stream Content);
