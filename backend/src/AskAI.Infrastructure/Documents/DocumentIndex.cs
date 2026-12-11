using AskAI.Infrastructure.Shared.Ai;
using LMKit.Data;
using LMKit.Data.Storage;
using LMKit.Extraction.Ocr;
using LMKit.Retrieval;

namespace AskAI.Infrastructure.Documents;

/// <summary>
/// LM-Kit <see cref="DocumentRag"/> on a file-system vector store (validated in BC-05):
/// page-by-page import, native OCR (Spanish) only on pages without a text layer, one collection for every document.
/// Imports and deletes take the <see cref="GpuLock"/> themselves; searches run inside the chat's lock.
/// </summary>
public sealed class DocumentIndex : IDocumentIndex, IDisposable
{
    public const string DataSourceId = "documents";
    private const string OcrLanguage = "spa";

    private readonly FileSystemVectorStore _vectorStore;
    private readonly DocumentRag _documentRag;
    private readonly GpuLock _gpuLock;

    public DocumentIndex(AiModels aiModels, GpuLock gpuLock, string vectorsDirectory)
    {
        _gpuLock = gpuLock;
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

    public async Task<DocumentIndexResult> IndexAsync(Guid documentId, string fileName, string pdfPath, int maxPages, CancellationToken cancellationToken)
    {
        return await _gpuLock.RunAsync(
            async () =>
            {
                using var pdf = new Attachment(pdfPath);
                if (pdf.PageCount > maxPages)
                {
                    throw new PdfTooManyPagesException(pdf.PageCount, maxPages);
                }

                var usedOcr = await HasPageWithoutTextAsync(pdf, cancellationToken);

                var metadata = new DocumentRag.DocumentMetadata(fileName, documentId.ToString(), null!, null!);
                await _documentRag.ImportDocumentAsync(pdf, metadata, DataSourceId, null!, cancellationToken);

                return new DocumentIndexResult(pdf.PageCount, usedOcr);
            },
            cancellationToken);
    }

    public async Task DeleteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        await _gpuLock.RunAsync(
            async () =>
            {
                return await _documentRag.DeleteDocumentAsync(documentId.ToString(), DataSourceId, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<DocumentMatch>> SearchAsync(string question, int topK, float minScore, CancellationToken cancellationToken)
    {
        if (_documentRag.DataSources.Count == 0)
        {
            return [];
        }

        var partitions = await _documentRag.FindMatchingPartitionsAsync(
            question,
            topK,
            minScore,
            forceUniqueDataSource: false,
            forceUniqueSection: false,
            cancellationToken);

        var matches = new List<DocumentMatch>();
        foreach (var partition in partitions)
        {
            partition.Metadata.TryGetValue(DocumentRag.DocumentMetadata.DocumentIdKey, out var documentIdText);
            partition.Metadata.TryGetValue(DocumentRag.DocumentMetadata.DocumentNameKey, out var fileName);
            partition.Metadata.TryGetValue(DocumentRag.DocumentMetadata.PageNumberKey, out var pageNumberText);

            matches.Add(new DocumentMatch(
                Guid.TryParse(documentIdText, out var documentId) ? documentId : Guid.Empty,
                fileName ?? string.Empty,
                int.TryParse(pageNumberText, out var pageNumber) ? pageNumber : 0,
                partition.Payload,
                partition.Similarity));
        }

        return matches;
    }

    public void Dispose()
    {
        _vectorStore.Dispose();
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
