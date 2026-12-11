using AskAI.Infrastructure.Documents;

namespace AskAI.Application.Tests.Shared;

/// <summary>In-memory stand-in for the LM-Kit document index. Can be told to fail a file and what a search returns.</summary>
internal sealed class FakeDocumentIndex : IDocumentIndex
{
    public HashSet<Guid> IndexedDocumentIds { get; } = [];

    /// <summary>File name → how many more times indexing that file must fail.</summary>
    public Dictionary<string, int> FailuresLeftByFileName { get; } = [];

    public bool UsedOcr { get; set; }

    /// <summary>Fragments every search can return; the minimum score and top K are applied like the real index.</summary>
    public List<DocumentMatch> SearchableFragments { get; } = [];

    public List<string> SearchedQuestions { get; } = [];

    /// <summary>Page count every indexed PDF reports.</summary>
    public int PageCount { get; set; } = 3;

    public Task<DocumentIndexResult> IndexAsync(Guid documentId, string fileName, string pdfPath, int maxPages, CancellationToken cancellationToken)
    {
        if (PageCount > maxPages)
        {
            throw new PdfTooManyPagesException(PageCount, maxPages);
        }

        // Like the real index, a failure can happen after some vectors were already written.
        IndexedDocumentIds.Add(documentId);

        if (FailuresLeftByFileName.TryGetValue(fileName, out var failuresLeft) && failuresLeft > 0)
        {
            FailuresLeftByFileName[fileName] = failuresLeft - 1;
            throw new InvalidOperationException($"Simulated indexing failure for {fileName}.");
        }

        return Task.FromResult(new DocumentIndexResult(PageCount, UsedOcr));
    }

    public Task DeleteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        IndexedDocumentIds.Remove(documentId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DocumentMatch>> SearchAsync(string question, int topK, float minScore, CancellationToken cancellationToken)
    {
        SearchedQuestions.Add(question);

        IReadOnlyList<DocumentMatch> matches = SearchableFragments
            .Where(fragment => fragment.Score >= minScore)
            .OrderByDescending(fragment => fragment.Score)
            .Take(topK)
            .ToList();

        return Task.FromResult(matches);
    }
}
