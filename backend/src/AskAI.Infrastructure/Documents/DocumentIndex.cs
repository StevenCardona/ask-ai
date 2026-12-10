using AskAI.Infrastructure.Shared.Ai;
using LMKit.Data;
using LMKit.Data.Storage;
using LMKit.Extraction.Ocr;
using LMKit.Retrieval;

namespace AskAI.Infrastructure.Documents;

/// <summary>
/// LM-Kit <see cref="DocumentRag"/> on a file-system vector store (validated in BC-05):
/// page-by-page import, native OCR (Spanish) only on pages without a text layer, one collection for every document.
/// The GPU fits one heavy task at a time, so imports and deletes run one after another.
/// </summary>
public sealed class DocumentIndex : IDocumentIndex, IDisposable
{
    public const string DataSourceId = "documents";
    private const string OcrLanguage = "spa";

    private readonly FileSystemVectorStore _vectorStore;
    private readonly DocumentRag _documentRag;
    private readonly SemaphoreSlim _oneOperationAtATime = new(1, 1);

    public DocumentIndex(AiModels aiModels, string vectorsDirectory)
    {
        _vectorStore = new FileSystemVectorStore(vectorsDirectory);
        _documentRag = new DocumentRag(aiModels.EmbeddingModel, _vectorStore)
        {
            ProcessingMode = PageProcessingMode.TextExtraction,
            OcrEngine = new LMKitOcr { DefaultLanguage = OcrLanguage }
        };

        // Documents indexed in previous runs live in the store; load them so they can be searched and deleted.
        // Runs once, when the singleton is created at startup, so waiting synchronously here is fine.
        IVectorStore vectorStore = _vectorStore;
        var collectionExists = vectorStore.CollectionExistsAsync(DataSourceId).GetAwaiter().GetResult();
        if (collectionExists)
        {
            _documentRag.AddDataSource(DataSource.LoadFromStore(_vectorStore, DataSourceId));
        }
    }

    public async Task<DocumentIndexResult> IndexAsync(Guid documentId, string fileName, string pdfPath, CancellationToken cancellationToken)
    {
        await _oneOperationAtATime.WaitAsync(cancellationToken);
        try
        {
            using var pdf = new Attachment(pdfPath);
            var usedOcr = await HasPageWithoutTextAsync(pdf, cancellationToken);

            var metadata = new DocumentRag.DocumentMetadata(fileName, documentId.ToString(), null!, null!);
            await _documentRag.ImportDocumentAsync(pdf, metadata, DataSourceId, null!, cancellationToken);

            return new DocumentIndexResult(pdf.PageCount, usedOcr);
        }
        finally
        {
            _oneOperationAtATime.Release();
        }
    }

    public async Task DeleteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        await _oneOperationAtATime.WaitAsync(cancellationToken);
        try
        {
            await _documentRag.DeleteDocumentAsync(documentId.ToString(), DataSourceId, cancellationToken);
        }
        finally
        {
            _oneOperationAtATime.Release();
        }
    }

    public void Dispose()
    {
        _vectorStore.Dispose();
        _oneOperationAtATime.Dispose();
    }

    /// <summary>A page without a text layer is read with OCR, which is what "used_ocr" reports.</summary>
    private static async Task<bool> HasPageWithoutTextAsync(Attachment pdf, CancellationToken cancellationToken)
    {
        for (var pageIndex = 0; pageIndex < pdf.PageCount; pageIndex++)
        {
            var pageHasText = await pdf.HasTextOnPageAsync(pageIndex, cancellationToken);
            if (!pageHasText)
            {
                return true;
            }
        }

        return false;
    }
}
