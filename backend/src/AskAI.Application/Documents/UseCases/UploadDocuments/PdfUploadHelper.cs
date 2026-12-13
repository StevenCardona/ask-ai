using System.Security.Cryptography;
using AskAI.Application.Shared.Models;

namespace AskAI.Application.Documents.UseCases.UploadDocuments;

/// <summary>File checks used only by <see cref="UploadDocumentsUseCase"/>: name, emptiness, PDF signature and content hash.</summary>
internal static class PdfUploadHelper
{
    private const int MaxFileNameLength = 255;
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] EncryptMarker = "/Encrypt"u8.ToArray();

    /// <summary>Returns a validation error for the name or an empty file, or null when both are valid.</summary>
    public static Error? ValidateNameAndContent(string fileName, long sizeBytes)
    {
        if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation("document.not_pdf", "Solo se permiten archivos PDF.");
        }

        // Control characters (new lines, escapes…) could forge log lines or break the UI (OWASP A03 / A09).
        if (fileName.Any(char.IsControl))
        {
            return Error.Validation("document.invalid_name", "El nombre del archivo tiene caracteres no permitidos.");
        }

        if (fileName.Length > MaxFileNameLength)
        {
            return Error.Validation("document.name_too_long", $"El nombre del archivo debe tener máximo {MaxFileNameLength} caracteres.");
        }

        if (sizeBytes <= 0)
        {
            return Error.Validation("document.empty", "El archivo está vacío.");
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

    /// <summary>
    /// True when the PDF is password-protected. Every encrypted PDF declares an "/Encrypt" entry in its trailer,
    /// so one pass over the bytes is enough. Such files cannot be read for search, so they are rejected up front (OWASP A08).
    /// Leaves the stream at position 0.
    /// </summary>
    public static async Task<bool> IsPasswordProtectedAsync(Stream content, CancellationToken cancellationToken)
    {
        content.Position = 0;
        var isProtected = false;
        var buffer = new byte[64 * 1024];
        var carriedOver = 0;

        while (!isProtected)
        {
            var bytesRead = await content.ReadAsync(buffer.AsMemory(carriedOver, buffer.Length - carriedOver), cancellationToken);
            if (bytesRead == 0)
            {
                break;
            }

            var window = buffer.AsSpan(0, carriedOver + bytesRead);
            isProtected = window.IndexOf(EncryptMarker) >= 0;

            // Keep the last bytes so a marker split between two reads is still found.
            carriedOver = Math.Min(EncryptMarker.Length - 1, window.Length);
            window[^carriedOver..].CopyTo(buffer);
        }

        content.Position = 0;
        return isProtected;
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
