using AskAI.Database;
using AskAI.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AskAI.Application.Documents.UseCases.CleanUpIncompleteUploads;

/// <summary>
/// Runs at startup. An upload stores the file first, then the vectors, then the row; if the API stopped in the middle,
/// a file without row is left. Its vectors and the file are removed, so no document stays half uploaded.
/// </summary>
public sealed class CleanUpIncompleteUploadsUseCase(
    AppDbContext dbContext,
    DocumentFileStorage documentFileStorage,
    IDocumentIndex documentIndex,
    ILogger<CleanUpIncompleteUploadsUseCase> logger)
{
    /// <summary>Returns how many incomplete uploads were removed.</summary>
    public async Task<int> ExecuteAsync(CancellationToken cancellationToken)
    {
        var storedDocumentIds = documentFileStorage.GetStoredDocumentIds();
        var registeredDocumentIds = await dbContext.Documents
            .Where(document => storedDocumentIds.Contains(document.Id))
            .Select(document => document.Id)
            .ToListAsync(cancellationToken);

        var incompleteDocumentIds = storedDocumentIds.Except(registeredDocumentIds).ToList();
        foreach (var incompleteDocumentId in incompleteDocumentIds)
        {
            await documentIndex.DeleteAsync(incompleteDocumentId, cancellationToken);
            documentFileStorage.Delete(incompleteDocumentId);
            logger.LogWarning("Removed incomplete upload {DocumentId} (file without database row).", incompleteDocumentId);
        }

        return incompleteDocumentIds.Count;
    }
}
