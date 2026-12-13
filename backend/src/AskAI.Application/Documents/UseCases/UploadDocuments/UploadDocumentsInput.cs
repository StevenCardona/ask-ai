namespace AskAI.Application.Documents.UseCases.UploadDocuments;

public sealed record UploadDocumentsInput(IReadOnlyList<UploadedFile> Files);

/// <param name="Content">The uploaded file. Must be seekable: it is read for the checks and the hash, then saved.</param>
public sealed record UploadedFile(string FileName, long SizeBytes, Stream Content);
