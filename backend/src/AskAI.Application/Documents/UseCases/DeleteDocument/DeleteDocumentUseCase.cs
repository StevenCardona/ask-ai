using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AskAI.Application.Documents.UseCases.DeleteDocument;

/// <summary>
/// Deletes a document: file first, then the row (vectors will be deleted first from BC-06).
/// A missing file does not stop the delete, so a delete that failed halfway can be repeated.
/// </summary>
public sealed class DeleteDocumentUseCase(
    AppDbContext dbContext,
    DocumentFileStorage documentFileStorage,
    ILogger<DeleteDocumentUseCase> logger)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents.FirstOrDefaultAsync(candidate => candidate.Id == documentId, cancellationToken);
        if (document is null)
        {
            return Error.NotFound("document.not_found", "No encontramos el documento.");
        }

        documentFileStorage.Delete(document.Id);

        dbContext.Documents.Remove(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {ActorId} deleted document {DocumentId} ({FileName}).", actorId, document.Id, document.FileName);
        return Result.Success();
    }
}
