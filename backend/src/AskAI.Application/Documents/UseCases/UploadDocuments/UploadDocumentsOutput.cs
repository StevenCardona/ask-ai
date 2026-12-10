namespace AskAI.Application.Documents.UseCases.UploadDocuments;

/// <summary>Final summary of a batch upload. <see cref="Message"/> is shown to the user (Spanish).</summary>
public sealed record UploadDocumentsOutput(int Uploaded, IReadOnlyList<FailedUpload> Failed, string Message);

public sealed record FailedUpload(string FileName, string Code, string Message);
