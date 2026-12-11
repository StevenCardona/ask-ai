namespace AskAI.Infrastructure.Documents;

/// <summary>The PDF has more pages than allowed; it is rejected before anything is indexed (no retry).</summary>
public sealed class PdfTooManyPagesException(int pageCount, int maxPages)
    : Exception($"The PDF has {pageCount} pages; the limit is {maxPages}.")
{
    public int PageCount { get; } = pageCount;
    public int MaxPages { get; } = maxPages;
}
