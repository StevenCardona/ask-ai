using System.Security.Cryptography;
using AskAI.Application.Shared.Models;

namespace AskAI.Application.Documents.UseCases.UploadDocument;

/// <summary>File checks used only by <see cref="UploadDocumentUseCase"/>: name, size, PDF signature and content hash.</summary>
internal static class PdfUploadHelper
{
    private const int MaxFileNameLength = 255;
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    /// <summary>Returns a validation error for the name or size, or null when both are valid.</summary>
    public static Error? ValidateNameAndSize(string fileName, long sizeBytes, int maxSizeMb)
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

        var maxSizeInBytes = maxSizeMb * 1024L * 1024L;
        if (sizeBytes > maxSizeInBytes)
        {
            return Error.Validation("document.too_large", $"El archivo supera el tamaño máximo de {maxSizeMb} MB.");
        }

        return null;
    }

    /// <summary>True when the content starts with "%PDF-". Leaves the stream at position 0.</summary>
    public static async Task<bool> HasPdfSignatureAsync(Stream content, CancellationToken cancellationToken)
    {
        content.Position = 0;

        var header = new byte[PdfSignature.Length];
        var bytesRead = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);

        content.Position = 0;
        return bytesRead == PdfSignature.Length && header.AsSpan().SequenceEqual(PdfSignature);
    }

    /// <summary>SHA-256 of the content as 64 lowercase hex characters. Leaves the stream at position 0.</summary>
    public static async Task<string> ComputeSha256Async(Stream content, CancellationToken cancellationToken)
    {
        content.Position = 0;
        var hash = await SHA256.HashDataAsync(content, cancellationToken);

        content.Position = 0;
        return Convert.ToHexStringLower(hash);
    }
}
