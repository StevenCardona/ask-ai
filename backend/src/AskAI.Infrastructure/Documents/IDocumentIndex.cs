namespace AskAI.Infrastructure.Documents;

/// <summary>
/// Search index of the uploaded PDFs. An interface only because the use cases are unit-tested with a fake:
/// the real implementation (<see cref="DocumentIndex"/>) needs the AI models on the GPU.
/// </summary>
public interface IDocumentIndex
{
    /// <summary>Indexes every page of the PDF (OCR on pages without text). One indexing runs at a time.</summary>
    Task<DocumentIndexResult> IndexAsync(Guid documentId, string fileName, string pdfPath, CancellationToken cancellationToken);

    /// <summary>Removes every vector of the document. Nothing happens if it was never indexed.</summary>
    Task DeleteAsync(Guid documentId, CancellationToken cancellationToken);
}

public sealed record DocumentIndexResult(int PageCount, bool UsedOcr);
