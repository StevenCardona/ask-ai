using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AskAI.Application.Documents.UseCases.DeleteDocument;

/// <summary>
/// Deletes a document: vectors first (so the AI can no longer use it), then the file, then the row.
/// Missing vectors or file do not stop the delete, so a delete that failed halfway can be repeated.
/// </summary>
public sealed class DeleteDocumentUseCase(
    AppDbContext dbContext,
    DocumentFileStorage documentFileStorage,
    IDocumentIndex documentIndex,
    ILogger<DeleteDocumentUseCase> logger)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents.FirstOrDefaultAsync(candidate => candidate.Id == documentId, cancellationToken);
        if (document is null)
        {
            return Error.NotFound("document.not_found", "No encontramos el documento.");
        }

        await documentIndex.DeleteAsync(document.Id, cancellationToken);
        documentFileStorage.Delete(document.Id);

        dbContext.Documents.Remove(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {ActorId} deleted document {DocumentId} ({FileName}).", actorId, document.Id, document.FileName);
        return Result.Success();
    }
}
