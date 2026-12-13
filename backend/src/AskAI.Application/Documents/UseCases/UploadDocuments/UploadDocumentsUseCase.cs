using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using AskAI.Models.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Documents.UseCases.UploadDocuments;

/// <summary>
/// Uploads a batch of PDFs and indexes them right away, one at a time.
/// Each document is all or nothing (file + vectors + row, or no trace). A failed document does not stop the batch;
/// processing failures are retried once at the end. Every step is reported through <c>reportProgress</c>.
/// </summary>
public sealed class UploadDocumentsUseCase(
    AppDbContext dbContext,
    DocumentFileStorage documentFileStorage,
    IDocumentIndex documentIndex,
    IOptions<UploadSettings> uploadSettings,
    ILogger<UploadDocumentsUseCase> logger)
{
    private const int MaxProcessingAttempts = 2;
    private const string ProcessingFailedCode = "document.processing_failed";

    /// <summary>Checks done before streaming starts: at least one file and the whole batch within Upload:MaxSizeMb.</summary>
    public Error? ValidateRequest(IReadOnlyList<long> fileSizes)
    {
        if (fileSizes.Count == 0)
        {
            return Error.Validation("document.no_files", "Selecciona al menos un archivo PDF.");
        }

        var maxSizeMb = uploadSettings.Value.MaxSizeMb;
        var maxSizeInBytes = maxSizeMb * 1024L * 1024L;
        if (fileSizes.Sum() > maxSizeInBytes)
        {
            return Error.Validation("document.batch_too_large", $"Los archivos juntos superan el máximo de {maxSizeMb} MB.");
        }

        return null;
    }

    public async Task<UploadDocumentsOutput> ExecuteAsync(
        Guid actorId,
        UploadDocumentsInput input,
        Func<UploadProgressEvent, Task> reportProgress,
        CancellationToken cancellationToken)
    {
        var totalFiles = input.Files.Count;
        var failedUploads = new List<FailedUpload>();
        var uploadedCount = 0;

        var filesToProcess = await ValidateFilesAsync(input.Files, failedUploads, reportProgress, cancellationToken);

        for (var attempt = 1; attempt <= MaxProcessingAttempts && filesToProcess.Count > 0; attempt++)
        {
            var filesToRetry = new List<ValidatedFile>();

            foreach (var validatedFile in filesToProcess)
            {
                await reportProgress(new UploadProgressEvent(
                    UploadProgressStep.Started,
                    validatedFile.FileName,
                    $"Procesando {validatedFile.FileName} ({validatedFile.Position} de {totalFiles})…")
                {
                    Position = validatedFile.Position,
                    Total = totalFiles
                });

                var processingResult = await ProcessOneAsync(actorId, validatedFile, cancellationToken);

                if (processingResult.Document is not null)
                {
                    uploadedCount++;
                    var remaining = totalFiles - uploadedCount - failedUploads.Count;
                    var uploadedMessage = remaining > 0
                        ? $"{validatedFile.FileName} cargado. Faltan {remaining}."
                        : $"{validatedFile.FileName} cargado.";

                    await reportProgress(new UploadProgressEvent(UploadProgressStep.Uploaded, validatedFile.FileName, uploadedMessage)
                    {
                        DocumentId = processingResult.Document.Id,
                        PageCount = processingResult.Document.PageCount,
                        UsedOcr = processingResult.Document.UsedOcr,
                        Completed = uploadedCount,
                        Remaining = remaining
                    });
                    continue;
                }

                var failure = processingResult.Failure!;
                var willRetry = failure.CanRetry && attempt < MaxProcessingAttempts;
                if (willRetry)
                {
                    filesToRetry.Add(validatedFile);
                }
                else
                {
                    failedUploads.Add(new FailedUpload(validatedFile.FileName, failure.Code, failure.Message));
                }

                var failedMessage = willRetry
                    ? $"No se pudo procesar {validatedFile.FileName}. Se intentará de nuevo al final."
                    : failure.Message;

                await reportProgress(new UploadProgressEvent(UploadProgressStep.Failed, validatedFile.FileName, failedMessage)
                {
                    Code = failure.Code,
                    WillRetry = willRetry
                });
            }

            filesToProcess = filesToRetry;
        }

        return new UploadDocumentsOutput(
            uploadedCount,
            failedUploads,
            $"Se cargaron {uploadedCount} de {totalFiles} documentos.");
    }

    /// <summary>Name, content, PDF signature and duplicates (in the database or in this same batch). Invalid files are reported and never retried.</summary>
    private async Task<List<ValidatedFile>> ValidateFilesAsync(
        IReadOnlyList<UploadedFile> files,
        List<FailedUpload> failedUploads,
        Func<UploadProgressEvent, Task> reportProgress,
        CancellationToken cancellationToken)
    {
        var validatedFiles = new List<ValidatedFile>();
        var hashesInBatch = new HashSet<string>();

        for (var fileIndex = 0; fileIndex < files.Count; fileIndex++)
        {
            var uploadedFile = files[fileIndex];
            var fileName = Path.GetFileName(uploadedFile.FileName.Trim());

            var validationError = PdfUploadHelper.ValidateNameAndContent(fileName, uploadedFile.SizeBytes);
            if (validationError is null && !await PdfUploadHelper.HasPdfSignatureAsync(uploadedFile.Content, cancellationToken))
            {
                validationError = Error.Validation("document.invalid_pdf", "El archivo no es un PDF válido.");
            }

            if (validationError is null && await PdfUploadHelper.IsPasswordProtectedAsync(uploadedFile.Content, cancellationToken))
            {
                validationError = Error.Validation("document.password_protected", "El PDF está protegido con contraseña. Sube una versión sin contraseña.");
            }

            string? sha256 = null;
            if (validationError is null)
            {
                sha256 = await PdfUploadHelper.ComputeSha256Async(uploadedFile.Content, cancellationToken);
                var isDuplicate = !hashesInBatch.Add(sha256) || await IsAlreadyStoredAsync(sha256, cancellationToken);
                if (isDuplicate)
                {
                    validationError = Error.Conflict("document.duplicate", "Este documento ya fue subido.");
                }
            }

            if (validationError is not null)
            {
                logger.LogWarning("Upload of {FileName} rejected: {Code}.", SensitiveData.ForLog(fileName), validationError.Code);
                var message = $"{fileName}: {validationError.Message}";
                failedUploads.Add(new FailedUpload(fileName, validationError.Code, message));
                await reportProgress(new UploadProgressEvent(UploadProgressStep.Failed, fileName, message)
                {
                    Code = validationError.Code,
                    WillRetry = false
                });
                continue;
            }

            validatedFiles.Add(new ValidatedFile(uploadedFile, fileIndex + 1, fileName, sha256!));
        }

        return validatedFiles;
    }

    /// <summary>File → vectors → row. On any failure everything written for this document is undone.</summary>
    private async Task<ProcessingResult> ProcessOneAsync(Guid actorId, ValidatedFile validatedFile, CancellationToken cancellationToken)
    {
        // Another upload may have stored the same PDF meanwhile.
        if (await IsAlreadyStoredAsync(validatedFile.Sha256, cancellationToken))
        {
            return ProcessingResult.Failed("document.duplicate", $"{validatedFile.FileName}: Este documento ya fue subido.", canRetry: false);
        }

        var documentId = Guid.NewGuid();
        try
        {
            validatedFile.File.Content.Position = 0;
            await documentFileStorage.SaveAsync(documentId, validatedFile.File.Content, cancellationToken);

            var filePath = documentFileStorage.GetFilePath(documentId);
            var indexResult = await documentIndex.IndexAsync(documentId, validatedFile.FileName, filePath, uploadSettings.Value.MaxPagesPerDocument, cancellationToken);

            var newDocument = new Document
            {
                Id = documentId,
                FileName = validatedFile.FileName,
                SizeBytes = validatedFile.File.SizeBytes,
                PageCount = indexResult.PageCount,
                Sha256 = validatedFile.Sha256,
                UsedOcr = indexResult.UsedOcr,
                UploadedById = actorId
            };

            dbContext.Documents.Add(newDocument);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Forget the failed insert so it is not retried by the next SaveChanges.
                dbContext.Entry(newDocument).State = EntityState.Detached;
                throw;
            }

            logger.LogInformation(
                "User {ActorId} uploaded document {DocumentId} ({FileName}, {PageCount} pages, OCR: {UsedOcr}).",
                actorId,
                documentId,
                validatedFile.FileName,
                indexResult.PageCount,
                indexResult.UsedOcr);

            return ProcessingResult.Succeeded(newDocument);
        }
        catch (PdfTooManyPagesException tooManyPages)
        {
            logger.LogWarning("Upload of {FileName} rejected: {PageCount} pages, limit {MaxPages}.", validatedFile.FileName, tooManyPages.PageCount, tooManyPages.MaxPages);
            await UndoAsync(documentId);
            return ProcessingResult.Failed(
                "document.too_many_pages",
                $"{validatedFile.FileName}: El PDF tiene {tooManyPages.PageCount} páginas; el máximo es {tooManyPages.MaxPages}.",
                canRetry: false);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Processing of {FileName} ({DocumentId}) failed; undoing it.", validatedFile.FileName, documentId);
            await UndoAsync(documentId);

            if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            return ProcessingResult.Failed(
                ProcessingFailedCode,
                $"No se pudo procesar {validatedFile.FileName}. Verifica que el PDF no esté dañado.",
                canRetry: true);
        }
    }

    private async Task UndoAsync(Guid documentId)
    {
        try
        {
            await documentIndex.DeleteAsync(documentId, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not remove the vectors of document {DocumentId}; the startup clean-up will retry.", documentId);
            return;
        }

        documentFileStorage.Delete(documentId);
    }

    private async Task<bool> IsAlreadyStoredAsync(string sha256, CancellationToken cancellationToken)
    {
        return await dbContext.Documents.AnyAsync(document => document.Sha256 == sha256, cancellationToken);
    }

    private sealed record ValidatedFile(UploadedFile File, int Position, string FileName, string Sha256);

    private sealed record ProcessingFailure(string Code, string Message, bool CanRetry);

    private sealed record ProcessingResult(Document? Document, ProcessingFailure? Failure)
    {
        public static ProcessingResult Succeeded(Document document)
        {
            return new ProcessingResult(document, null);
        }

        public static ProcessingResult Failed(string code, string message, bool canRetry)
        {
            return new ProcessingResult(null, new ProcessingFailure(code, message, canRetry));
        }
    }
}
