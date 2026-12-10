using AskAI.Application.Documents.UseCases.DeleteDocument;
using AskAI.Application.Documents.UseCases.GetDocuments;
using AskAI.Application.Documents.UseCases.UploadDocument;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AskAI.WebApi.Documents;

/// <summary>Document management (upload, list, delete). Admin only.</summary>
[Route("api/documents")]
[Authorize(Policy = CookieAuth.AdminPolicy)]
public sealed class DocumentsController(
    UploadDocumentUseCase uploadDocumentUseCase,
    GetDocumentsUseCase getDocumentsUseCase,
    DeleteDocumentUseCase deleteDocumentUseCase) : ApiController
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadDocument(IFormFile file, CancellationToken cancellationToken)
    {
        await using var fileStream = file.OpenReadStream();
        var input = new UploadDocumentInput(file.FileName, file.Length, fileStream);

        var uploadResult = await uploadDocumentUseCase.ExecuteAsync(CurrentUserId, input, cancellationToken);
        if (!uploadResult.IsSuccess)
        {
            return ErrorResult(uploadResult.Error!);
        }

        // 202: the document is stored and waits for processing (status Pending).
        return Accepted($"/api/documents/{uploadResult.Value.Id}", uploadResult.Value);
    }

    [HttpGet]
    public async Task<IActionResult> GetDocuments(CancellationToken cancellationToken)
    {
        var documentsResult = await getDocumentsUseCase.ExecuteAsync(cancellationToken);
        return FromResult(documentsResult);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteDocument(Guid id, CancellationToken cancellationToken)
    {
        var deleteResult = await deleteDocumentUseCase.ExecuteAsync(CurrentUserId, id, cancellationToken);
        return FromResult(deleteResult);
    }
}
