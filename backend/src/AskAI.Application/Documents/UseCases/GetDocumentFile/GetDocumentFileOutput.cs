namespace AskAI.Application.Documents.UseCases.GetDocumentFile;

/// <summary>Where the stored PDF is and the original name to show the user.</summary>
public sealed record GetDocumentFileOutput(string FilePath, string FileName);
