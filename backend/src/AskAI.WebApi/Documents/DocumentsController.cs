using AskAI.Application.Documents.UseCases.DeleteDocument;
using AskAI.Application.Documents.UseCases.GetDocumentFile;
using AskAI.Application.Documents.UseCases.GetDocuments;
using AskAI.Application.Documents.UseCases.UploadDocuments;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;
using AskAI.WebApi.Shared.Security;
using AskAI.WebApi.Shared.Sse;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;

namespace AskAI.WebApi.Documents;

/// <summary>Document management (upload and index, list, open, delete). Admin only.</summary>
[Route("api/documents")]
[Authorize(Policy = CookieAuth.AdminPolicy)]
public sealed class DocumentsController(
    UploadDocumentsUseCase uploadDocumentsUseCase,
    GetDocumentsUseCase getDocumentsUseCase,
    GetDocumentFileUseCase getDocumentFileUseCase,
    DeleteDocumentUseCase deleteDocumentUseCase) : ApiController
{
    /// <summary>
    /// Uploads one or more PDFs and indexes them right away, one at a time.
    /// Answers with Server-Sent Events: "started", "uploaded", "failed" per file and a final "done".
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(RateLimiting.UploadPolicy)]
    [Consumes("multipart/form-data")]
    [Produces("text/event-stream")]
    public async Task<IActionResult> UploadDocuments(List<IFormFile> files, CancellationToken cancellationToken)
    {
        var requestError = uploadDocumentsUseCase.ValidateRequest(files.Select(file => file.Length).ToList());
        if (requestError is not null)
        {
            return ErrorResult(requestError);
        }

        var fileStreams = files.Select(file => file.OpenReadStream()).ToList();
        try
        {
            var uploadedFiles = files
                .Select((file, fileIndex) => new UploadedFile(file.FileName, file.Length, fileStreams[fileIndex]))
                .ToList();

            var eventsWriter = await ServerSentEventsWriter.StartAsync(Response, cancellationToken);

            var summary = await uploadDocumentsUseCase.ExecuteAsync(
                CurrentUserId,
                new UploadDocumentsInput(uploadedFiles),
                async progressEvent =>
                {
                    await eventsWriter.WriteAsync(progressEvent.Step.ToString().ToLowerInvariant(), progressEvent, cancellationToken);
                },
                cancellationToken);

            await eventsWriter.WriteAsync("done", summary, cancellationToken);
            return new EmptyResult();
        }
        finally
        {
            foreach (var fileStream in fileStreams)
            {
                await fileStream.DisposeAsync();
            }
        }
    }

    /// <summary>Lists every document, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetDocuments(CancellationToken cancellationToken)
    {
        var documentsResult = await getDocumentsUseCase.ExecuteAsync(cancellationToken);
        return FromResult(documentsResult);
    }

    /// <summary>Returns the original PDF to open in a browser tab (inline, with its file name).</summary>
    [HttpGet("{id:guid}/file")]
    [Produces("application/pdf")]
    public async Task<IActionResult> GetDocumentFile(Guid id, CancellationToken cancellationToken)
    {
        var fileResult = await getDocumentFileUseCase.ExecuteAsync(id, cancellationToken);
        if (!fileResult.IsSuccess)
        {
            return ErrorResult(fileResult.Error!);
        }

        var contentDisposition = new ContentDispositionHeaderValue("inline");
        contentDisposition.SetHttpFileName(fileResult.Value.FileName);
        Response.Headers.ContentDisposition = contentDisposition.ToString();
        return PhysicalFile(fileResult.Value.FilePath, "application/pdf", enableRangeProcessing: true);
    }

    /// <summary>Deletes a document; from then on the assistant can no longer use it.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteDocument(Guid id, CancellationToken cancellationToken)
    {
        var deleteResult = await deleteDocumentUseCase.ExecuteAsync(CurrentUserId, id, cancellationToken);
        return FromResult(deleteResult);
    }
}
