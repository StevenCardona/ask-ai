using System.Text;
using AskAI.Application.Documents.UseCases.CleanUpIncompleteUploads;
using AskAI.Application.Documents.UseCases.DeleteDocument;
using AskAI.Application.Documents.UseCases.GetDocumentFile;
using AskAI.Application.Documents.UseCases.GetDocuments;
using AskAI.Application.Documents.UseCases.UploadDocuments;
using AskAI.Application.Shared.Models;
using AskAI.Tests.Shared;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using AskAI.Models.Users;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AskAI.Tests.Documents;

public sealed class DocumentsUseCasesTests : IDisposable
{
    private const int MaxSizeMbForTests = 1;

    private readonly string _uploadsDirectory = Path.Combine(Path.GetTempPath(), "askai-tests", Guid.NewGuid().ToString());
    private readonly DocumentFileStorage _documentFileStorage;
    private readonly FakeDocumentIndex _documentIndex = new();
    private readonly AppDbContext _dbContext = TestDb.Create();
    private readonly Guid _adminId;

    public DocumentsUseCasesTests()
    {
        _documentFileStorage = new DocumentFileStorage(_uploadsDirectory);
        _adminId = _dbContext.AddUser(UserRole.Admin, "admin@test.dev").Id;
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        if (Directory.Exists(_uploadsDirectory))
        {
            Directory.Delete(_uploadsDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task UploadDocuments_indexes_every_file_one_by_one_and_reports_progress()
    {
        var progressEvents = new List<UploadProgressEvent>();

        var summary = await UploadAsync(progressEvents, ("politica.pdf", PdfBytes("politica")), ("reglamento.pdf", PdfBytes("reglamento")));

        Assert.Equal(2, summary.Uploaded);
        Assert.Empty(summary.Failed);
        Assert.Equal(
            [UploadProgressStep.Started, UploadProgressStep.Uploaded, UploadProgressStep.Started, UploadProgressStep.Uploaded],
            progressEvents.Select(progressEvent => progressEvent.Step));
        Assert.Equal([1, 0], progressEvents.Where(IsUploaded).Select(progressEvent => progressEvent.Remaining!.Value));
        Assert.Equal("politica.pdf cargado. Faltan 1.", progressEvents[1].Message);

        var storedDocuments = _dbContext.Documents.ToList();
        Assert.Equal(2, storedDocuments.Count);
        Assert.All(storedDocuments, document =>
        {
            Assert.Equal(_adminId, document.UploadedById);
            Assert.Equal(3, document.PageCount);
            Assert.True(File.Exists(_documentFileStorage.GetFilePath(document.Id)));
            Assert.Contains(document.Id, _documentIndex.IndexedDocumentIds);
        });
    }

    [Fact]
    public async Task UploadDocuments_undoes_a_failed_file_continues_with_the_rest_and_retries_it_once()
    {
        _documentIndex.FailuresLeftByFileName["escaneo.pdf"] = 1;
        var progressEvents = new List<UploadProgressEvent>();

        var summary = await UploadAsync(
            progressEvents,
            ("politica.pdf", PdfBytes("politica")),
            ("escaneo.pdf", PdfBytes("escaneo")),
            ("reglamento.pdf", PdfBytes("reglamento")));

        Assert.Equal(3, summary.Uploaded);
        Assert.Empty(summary.Failed);
        Assert.Equal(
            ["politica.pdf", "escaneo.pdf", "reglamento.pdf", "escaneo.pdf"],
            progressEvents.Where(progressEvent => progressEvent.Step == UploadProgressStep.Started).Select(progressEvent => progressEvent.FileName));

        var failedEvent = Assert.Single(progressEvents, progressEvent => progressEvent.Step == UploadProgressStep.Failed);
        Assert.True(failedEvent.WillRetry);
        Assert.Equal(3, _dbContext.Documents.Count());
        Assert.Equal(3, _documentIndex.IndexedDocumentIds.Count);
        Assert.Equal(3, Directory.GetFiles(_uploadsDirectory).Length);
    }

    [Fact]
    public async Task UploadDocuments_leaves_no_trace_of_a_file_that_fails_twice()
    {
        _documentIndex.FailuresLeftByFileName["danado.pdf"] = 2;

        var summary = await UploadAsync([], ("danado.pdf", PdfBytes("danado")), ("politica.pdf", PdfBytes("politica")));

        Assert.Equal(1, summary.Uploaded);
        var failedUpload = Assert.Single(summary.Failed);
        Assert.Equal("danado.pdf", failedUpload.FileName);
        Assert.Equal("document.processing_failed", failedUpload.Code);
        Assert.Equal("Se cargaron 1 de 2 documentos.", summary.Message);

        var onlyDocument = Assert.Single(_dbContext.Documents);
        Assert.Equal("politica.pdf", onlyDocument.FileName);
        Assert.Equal([onlyDocument.Id], _documentIndex.IndexedDocumentIds);
        Assert.Single(Directory.GetFiles(_uploadsDirectory));
    }

    [Fact]
    public async Task UploadDocuments_reports_invalid_files_without_retrying_them()
    {
        await UploadAsync([], ("ya-subido.pdf", PdfBytes("ya subido")));
        var progressEvents = new List<UploadProgressEvent>();

        var summary = await UploadAsync(
            progressEvents,
            ("notas.txt", PdfBytes("notas")),
            ("falso.pdf", Encoding.UTF8.GetBytes("solo texto")),
            ("vacio.pdf", []),
            ("copia.pdf", PdfBytes("ya subido")),
            ("nuevo.pdf", PdfBytes("nuevo")),
            ("nuevo-otra-vez.pdf", PdfBytes("nuevo")));

        Assert.Equal(1, summary.Uploaded);
        Assert.Equal(
            ["document.not_pdf", "document.invalid_pdf", "document.empty", "document.duplicate", "document.duplicate"],
            summary.Failed.Select(failedUpload => failedUpload.Code));
        Assert.All(progressEvents.Where(progressEvent => progressEvent.Step == UploadProgressStep.Failed), progressEvent =>
        {
            Assert.False(progressEvent.WillRetry);
        });
        Assert.Equal(2, _dbContext.Documents.Count());
    }

    [Fact]
    public void ValidateRequest_rejects_an_empty_batch_and_a_batch_over_the_size_limit()
    {
        var uploadDocumentsUseCase = CreateUploadDocumentsUseCase();
        var maxSizeInBytes = MaxSizeMbForTests * 1024L * 1024L;

        Assert.Equal("document.no_files", uploadDocumentsUseCase.ValidateRequest([])!.Code);
        Assert.Equal("document.batch_too_large", uploadDocumentsUseCase.ValidateRequest([maxSizeInBytes, 1])!.Code);
        Assert.Null(uploadDocumentsUseCase.ValidateRequest([maxSizeInBytes / 2, maxSizeInBytes / 2]));
    }

    [Fact]
    public async Task GetDocuments_lists_newest_first()
    {
        await UploadAsync([], ("antiguo.pdf", PdfBytes("antiguo")));
        _dbContext.Documents.Single().CreatedAt = DateTime.UtcNow.AddMinutes(-5);
        await _dbContext.SaveChangesAsync();
        await UploadAsync([], ("reciente.pdf", PdfBytes("reciente")));

        var documentsResult = await new GetDocumentsUseCase(_dbContext).ExecuteAsync(CancellationToken.None);

        Assert.Equal(["reciente.pdf", "antiguo.pdf"], documentsResult.Value.Select(document => document.FileName));
    }

    [Fact]
    public async Task GetDocumentFile_returns_the_stored_path_and_the_original_name()
    {
        await UploadAsync([], ("política vacaciones.pdf", PdfBytes("politica")));
        var documentId = _dbContext.Documents.Single().Id;

        var fileResult = await new GetDocumentFileUseCase(_dbContext, _documentFileStorage).ExecuteAsync(documentId, CancellationToken.None);

        Assert.True(fileResult.IsSuccess);
        Assert.Equal(_documentFileStorage.GetFilePath(documentId), fileResult.Value.FilePath);
        Assert.Equal("política vacaciones.pdf", fileResult.Value.FileName);
    }

    [Fact]
    public async Task GetDocumentFile_answers_not_found_for_an_unknown_document_or_a_missing_file()
    {
        await UploadAsync([], ("politica.pdf", PdfBytes("politica")));
        var documentId = _dbContext.Documents.Single().Id;
        var getDocumentFileUseCase = new GetDocumentFileUseCase(_dbContext, _documentFileStorage);

        var unknownResult = await getDocumentFileUseCase.ExecuteAsync(Guid.NewGuid(), CancellationToken.None);
        _documentFileStorage.Delete(documentId);
        var missingFileResult = await getDocumentFileUseCase.ExecuteAsync(documentId, CancellationToken.None);

        Assert.Equal("document.not_found", unknownResult.Error!.Code);
        Assert.Equal("document.not_found", missingFileResult.Error!.Code);
    }

    [Fact]
    public async Task DeleteDocument_removes_vectors_file_and_row()
    {
        await UploadAsync([], ("politica.pdf", PdfBytes("politica")));
        var documentId = _dbContext.Documents.Single().Id;
        var deleteDocumentUseCase = new DeleteDocumentUseCase(_dbContext, _documentFileStorage, _documentIndex, NullLogger<DeleteDocumentUseCase>.Instance);

        var deleteResult = await deleteDocumentUseCase.ExecuteAsync(_adminId, documentId, CancellationToken.None);
        var deleteAgainResult = await deleteDocumentUseCase.ExecuteAsync(_adminId, documentId, CancellationToken.None);

        Assert.True(deleteResult.IsSuccess);
        Assert.Equal(ErrorType.NotFound, deleteAgainResult.Error!.Type);
        Assert.Empty(_dbContext.Documents);
        Assert.Empty(_documentIndex.IndexedDocumentIds);
        Assert.Empty(Directory.GetFiles(_uploadsDirectory));
    }

    [Fact]
    public async Task CleanUpIncompleteUploads_removes_files_and_vectors_without_a_row_and_keeps_complete_documents()
    {
        await UploadAsync([], ("completo.pdf", PdfBytes("completo")));
        var completeDocumentId = _dbContext.Documents.Single().Id;

        // An upload interrupted after the file and the vectors were written, before the row.
        var interruptedDocumentId = Guid.NewGuid();
        using (var interruptedContent = new MemoryStream(PdfBytes("interrumpido")))
        {
            await _documentFileStorage.SaveAsync(interruptedDocumentId, interruptedContent, CancellationToken.None);
        }
        _documentIndex.IndexedDocumentIds.Add(interruptedDocumentId);

        var cleanUpUseCase = new CleanUpIncompleteUploadsUseCase(
            _dbContext, _documentFileStorage, _documentIndex, NullLogger<CleanUpIncompleteUploadsUseCase>.Instance);
        var removedCount = await cleanUpUseCase.ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, removedCount);
        Assert.Equal([completeDocumentId], _documentIndex.IndexedDocumentIds);
        Assert.Equal([completeDocumentId], _documentFileStorage.GetStoredDocumentIds());
    }

    private UploadDocumentsUseCase CreateUploadDocumentsUseCase()
    {
        return new UploadDocumentsUseCase(
            _dbContext,
            _documentFileStorage,
            _documentIndex,
            Options.Create(new UploadSettings { MaxSizeMb = MaxSizeMbForTests }),
            NullLogger<UploadDocumentsUseCase>.Instance);
    }

    private async Task<UploadDocumentsOutput> UploadAsync(List<UploadProgressEvent> progressEvents, params (string FileName, byte[] Content)[] files)
    {
        var contentStreams = files.Select(file => new MemoryStream(file.Content)).ToList();
        try
        {
            var uploadedFiles = files
                .Select((file, fileIndex) => new UploadedFile(file.FileName, file.Content.Length, contentStreams[fileIndex]))
                .ToList();

            return await CreateUploadDocumentsUseCase().ExecuteAsync(
                _adminId,
                new UploadDocumentsInput(uploadedFiles),
                progressEvent =>
                {
                    progressEvents.Add(progressEvent);
                    return Task.CompletedTask;
                },
                CancellationToken.None);
        }
        finally
        {
            foreach (var contentStream in contentStreams)
            {
                await contentStream.DisposeAsync();
            }
        }
    }

    private static bool IsUploaded(UploadProgressEvent progressEvent)
    {
        return progressEvent.Step == UploadProgressStep.Uploaded;
    }

    private static byte[] PdfBytes(string body)
    {
        return Encoding.UTF8.GetBytes($"%PDF-1.4\n{body}\n%%EOF");
    }
}
