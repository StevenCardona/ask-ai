using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Documents.UseCases.GetDocumentFile;

/// <summary>
/// Finds the stored PDF of a document so the admin can open it. The path always comes from the document id in the
/// database, never from the request.
/// </summary>
public sealed class GetDocumentFileUseCase(AppDbContext dbContext, DocumentFileStorage documentFileStorage)
{
    public async Task<Result<GetDocumentFileOutput>> ExecuteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == documentId, cancellationToken);
        var filePath = documentFileStorage.GetFilePath(documentId);

        if (document is null || !File.Exists(filePath))
        {
            return Error.NotFound("document.not_found", "No encontramos el documento.");
        }

        return new GetDocumentFileOutput(filePath, document.FileName);
    }
}
