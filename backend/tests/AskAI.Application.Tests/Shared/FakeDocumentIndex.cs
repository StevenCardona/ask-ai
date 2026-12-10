using AskAI.Infrastructure.Documents;

namespace AskAI.Application.Tests.Shared;

/// <summary>In-memory stand-in for the LM-Kit document index. Can be told to fail a file a number of times.</summary>
internal sealed class FakeDocumentIndex : IDocumentIndex
{
    public HashSet<Guid> IndexedDocumentIds { get; } = [];

    /// <summary>File name → how many more times indexing that file must fail.</summary>
    public Dictionary<string, int> FailuresLeftByFileName { get; } = [];

    public bool UsedOcr { get; set; }

    public Task<DocumentIndexResult> IndexAsync(Guid documentId, string fileName, string pdfPath, CancellationToken cancellationToken)
    {
        // Like the real index, a failure can happen after some vectors were already written.
        IndexedDocumentIds.Add(documentId);

        if (FailuresLeftByFileName.TryGetValue(fileName, out var failuresLeft) && failuresLeft > 0)
        {
            FailuresLeftByFileName[fileName] = failuresLeft - 1;
            throw new InvalidOperationException($"Simulated indexing failure for {fileName}.");
        }

        return Task.FromResult(new DocumentIndexResult(PageCount: 3, UsedOcr));
    }

    public Task DeleteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        IndexedDocumentIds.Remove(documentId);
        return Task.CompletedTask;
    }
}
