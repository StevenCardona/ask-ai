using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using AskAI.Models.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Documents.UseCases.UploadDocument;

/// <summary>
/// Saves a new PDF on disk and registers it as <see cref="DocumentStatus.Pending"/>.
/// Rules (KB §4): ".pdf" name and "%PDF-" signature, not empty, at most Upload:MaxSizeMb, no duplicate content (SHA-256).
/// </summary>
public sealed class UploadDocumentUseCase(
    AppDbContext dbContext,
    DocumentFileStorage documentFileStorage,
    IOptions<UploadSettings> uploadSettings,
    ILogger<UploadDocumentUseCase> logger)
{
    public async Task<Result<UploadDocumentOutput>> ExecuteAsync(Guid actorId, UploadDocumentInput input, CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileName(input.FileName.Trim());

        var validationError = PdfUploadHelper.ValidateNameAndSize(fileName, input.SizeBytes, uploadSettings.Value.MaxSizeMb);
        if (validationError is not null)
        {
            return validationError;
        }

        var hasPdfSignature = await PdfUploadHelper.HasPdfSignatureAsync(input.Content, cancellationToken);
        if (!hasPdfSignature)
        {
            return Error.Validation("document.invalid_pdf", "El archivo no es un PDF válido.");
        }

        var sha256 = await PdfUploadHelper.ComputeSha256Async(input.Content, cancellationToken);
        var isDuplicate = await dbContext.Documents.AnyAsync(document => document.Sha256 == sha256, cancellationToken);
        if (isDuplicate)
        {
            return Error.Conflict("document.duplicate", "Este documento ya fue subido.");
        }

        var newDocument = new Document
        {
            Id = Guid.NewGuid(),
            FileName = fileName,
            SizeBytes = input.SizeBytes,
            Sha256 = sha256,
            UploadedById = actorId
        };

        await documentFileStorage.SaveAsync(newDocument.Id, input.Content, cancellationToken);

        try
        {
            dbContext.Documents.Add(newDocument);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Never leave a file on disk without its row.
            documentFileStorage.Delete(newDocument.Id);
            throw;
        }

        logger.LogInformation("User {ActorId} uploaded document {DocumentId} ({FileName}).", actorId, newDocument.Id, fileName);

        return new UploadDocumentOutput(newDocument.Id, newDocument.FileName, newDocument.SizeBytes, newDocument.Status, newDocument.CreatedAt);
    }
}
