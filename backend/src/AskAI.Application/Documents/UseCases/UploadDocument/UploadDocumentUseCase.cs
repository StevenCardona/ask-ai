using System.Security.Cryptography;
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
    private const int MaxFileNameLength = 255;
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    public async Task<Result<UploadDocumentOutput>> ExecuteAsync(Guid actorId, UploadDocumentInput input, CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileName(input.FileName.Trim());

        var validationError = ValidateFile(fileName, input.SizeBytes);
        if (validationError is not null)
        {
            return validationError;
        }

        var hasPdfSignature = await HasPdfSignatureAsync(input.Content, cancellationToken);
        if (!hasPdfSignature)
        {
            return Error.Validation("document.invalid_pdf", "El archivo no es un PDF válido.");
        }

        var sha256 = await ComputeSha256Async(input.Content, cancellationToken);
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

    private Error? ValidateFile(string fileName, long sizeBytes)
    {
        if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation("document.not_pdf", "Solo se permiten archivos PDF.");
        }

        if (fileName.Length > MaxFileNameLength)
        {
            return Error.Validation("document.name_too_long", $"El nombre del archivo debe tener máximo {MaxFileNameLength} caracteres.");
        }

        if (sizeBytes <= 0)
        {
            return Error.Validation("document.empty", "El archivo está vacío.");
        }

        var maxSizeMb = uploadSettings.Value.MaxSizeMb;
        var maxSizeInBytes = maxSizeMb * 1024L * 1024L;
        if (sizeBytes > maxSizeInBytes)
        {
            return Error.Validation("document.too_large", $"El archivo supera el tamaño máximo de {maxSizeMb} MB.");
        }

        return null;
    }

    private static async Task<bool> HasPdfSignatureAsync(Stream content, CancellationToken cancellationToken)
    {
        content.Position = 0;

        var header = new byte[PdfSignature.Length];
        var bytesRead = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);

        content.Position = 0;
        return bytesRead == PdfSignature.Length && header.AsSpan().SequenceEqual(PdfSignature);
    }

    private static async Task<string> ComputeSha256Async(Stream content, CancellationToken cancellationToken)
    {
        content.Position = 0;
        var hash = await SHA256.HashDataAsync(content, cancellationToken);

        content.Position = 0;
        return Convert.ToHexStringLower(hash);
    }
}
