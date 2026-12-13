namespace AskAI.Infrastructure.Documents;

/// <summary>
/// Search index of the uploaded PDFs. An interface only because the use cases are unit-tested with a fake:
/// the real implementation (<see cref="DocumentIndex"/>) needs the AI models on the GPU.
/// </summary>
public interface IDocumentIndex
{
    /// <summary>
    /// Indexes every page of the PDF (OCR on pages without text). Waits for the GPU if it is busy.
    /// Throws <see cref="PdfTooManyPagesException"/> before indexing anything when the PDF has more than <paramref name="maxPages"/> pages.
    /// </summary>
    Task<DocumentIndexResult> IndexAsync(Guid documentId, string fileName, string pdfPath, int maxPages, CancellationToken cancellationToken);

    /// <summary>Removes every vector of the document. Nothing happens if it was never indexed.</summary>
    Task DeleteAsync(Guid documentId, CancellationToken cancellationToken);

    /// <summary>
    /// The fragments most similar to the question with a score of at least <paramref name="minScore"/>, best first.
    /// The caller must already be running inside the <see cref="Shared.Ai.GpuLock"/>.
    /// </summary>
    Task<IReadOnlyList<DocumentMatch>> SearchAsync(string question, int topK, float minScore, CancellationToken cancellationToken);
}

public sealed record DocumentIndexResult(int PageCount, bool UsedOcr);

/// <summary>A fragment found for a question. File name and page are for audit and sources only, never for the model.</summary>
public sealed record DocumentMatch(Guid DocumentId, string FileName, int PageNumber, string Text, float Score);
