using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Documents.UseCases.GetDocuments;

/// <summary>Lists every document, newest first.</summary>
public sealed class GetDocumentsUseCase(AppDbContext dbContext)
{
    public async Task<Result<IReadOnlyList<GetDocumentsOutput>>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var documents = await dbContext.Documents
            .AsNoTracking()
            .OrderByDescending(document => document.CreatedAt)
            .Select(document => new GetDocumentsOutput(
                document.Id,
                document.FileName,
                document.PageCount,
                document.SizeBytes,
                document.UsedOcr,
                document.CreatedAt))
            .ToListAsync(cancellationToken);

        return documents;
    }
}
