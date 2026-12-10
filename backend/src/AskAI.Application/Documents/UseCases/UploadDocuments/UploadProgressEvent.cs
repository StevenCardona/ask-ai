namespace AskAI.Application.Documents.UseCases.UploadDocuments;

public enum UploadProgressStep
{
    Started,
    Uploaded,
    Failed
}

/// <summary>
/// One step of a batch upload, sent to the frontend while the batch runs. <see cref="Message"/> is shown to the user (Spanish).
/// Only the fields that apply to the step are set.
/// </summary>
public sealed record UploadProgressEvent(UploadProgressStep Step, string FileName, string Message)
{
    public int? Position { get; init; }
    public int? Total { get; init; }
    public Guid? DocumentId { get; init; }
    public int? PageCount { get; init; }
    public bool? UsedOcr { get; init; }
    public int? Completed { get; init; }
    public int? Remaining { get; init; }
    public string? Code { get; init; }
    public bool? WillRetry { get; init; }
}
