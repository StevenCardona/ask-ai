using System.Text;
using AskAI.Application.Documents.UseCases.DeleteDocument;
using AskAI.Application.Documents.UseCases.GetDocuments;
using AskAI.Application.Documents.UseCases.UploadDocument;
using AskAI.Application.Shared.Models;
using AskAI.Application.Tests.Shared;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using AskAI.Models.Documents;
using AskAI.Models.Users;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Tests.Documents;

public sealed class DocumentsUseCasesTests : IDisposable
{
    private const int MaxSizeMbForTests = 1;

    private readonly string _uploadsDirectory = Path.Combine(Path.GetTempPath(), "askai-tests", Guid.NewGuid().ToString());
    private readonly DocumentFileStorage _documentFileStorage;

    public DocumentsUseCasesTests()
    {
        _documentFileStorage = new DocumentFileStorage(_uploadsDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_uploadsDirectory))
        {
            Directory.Delete(_uploadsDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task UploadDocument_stores_the_file_and_registers_a_pending_document_with_its_uploader()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");

        var uploadResult = await UploadAsync(dbContext, admin.Id, "manual.pdf", PdfBytes("manual"));

        var storedDocument = dbContext.Documents.Single();
        Assert.True(uploadResult.IsSuccess);
        Assert.Equal(DocumentStatus.Pending, storedDocument.Status);
        Assert.Equal(admin.Id, storedDocument.UploadedById);
        Assert.Equal(64, storedDocument.Sha256.Length);
        Assert.True(File.Exists(_documentFileStorage.GetFilePath(storedDocument.Id)));
    }

    [Fact]
    public async Task UploadDocument_rejects_the_same_content_even_with_another_name()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        await UploadAsync(dbContext, admin.Id, "manual.pdf", PdfBytes("manual"));

        var duplicateResult = await UploadAsync(dbContext, admin.Id, "manual-copy.pdf", PdfBytes("manual"));

        Assert.Equal(ErrorType.Conflict, duplicateResult.Error!.Type);
        Assert.Single(dbContext.Documents);
        Assert.Single(Directory.GetFiles(_uploadsDirectory));
    }

    [Fact]
    public async Task UploadDocument_rejects_files_that_are_not_valid_pdfs()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");

        var wrongExtensionResult = await UploadAsync(dbContext, admin.Id, "notes.txt", PdfBytes("notes"));
        var fakePdfResult = await UploadAsync(dbContext, admin.Id, "fake.pdf", Encoding.UTF8.GetBytes("just text"));
        var emptyFileResult = await UploadAsync(dbContext, admin.Id, "empty.pdf", []);
        var tooLargeResult = await UploadAsync(dbContext, admin.Id, "big.pdf", PdfBytes(new string('x', (MaxSizeMbForTests * 1024 * 1024) + 1)));

        Assert.Equal("document.not_pdf", wrongExtensionResult.Error!.Code);
        Assert.Equal("document.invalid_pdf", fakePdfResult.Error!.Code);
        Assert.Equal("document.empty", emptyFileResult.Error!.Code);
        Assert.Equal("document.too_large", tooLargeResult.Error!.Code);
        Assert.Empty(dbContext.Documents);
        Assert.False(Directory.Exists(_uploadsDirectory));
    }

    [Fact]
    public async Task GetDocuments_lists_newest_first()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        await UploadAsync(dbContext, admin.Id, "older.pdf", PdfBytes("older"));
        dbContext.Documents.Single().CreatedAt = DateTime.UtcNow.AddMinutes(-5);
        await dbContext.SaveChangesAsync();
        await UploadAsync(dbContext, admin.Id, "newer.pdf", PdfBytes("newer"));

        var documentsResult = await new GetDocumentsUseCase(dbContext).ExecuteAsync(CancellationToken.None);

        Assert.Equal(["newer.pdf", "older.pdf"], documentsResult.Value.Select(document => document.FileName));
    }

    [Fact]
    public async Task DeleteDocument_removes_file_and_row_and_works_even_if_the_file_is_already_gone()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var firstUpload = await UploadAsync(dbContext, admin.Id, "first.pdf", PdfBytes("first"));
        var secondUpload = await UploadAsync(dbContext, admin.Id, "second.pdf", PdfBytes("second"));
        File.Delete(_documentFileStorage.GetFilePath(secondUpload.Value.Id));
        var deleteDocumentUseCase = new DeleteDocumentUseCase(dbContext, _documentFileStorage, NullLogger<DeleteDocumentUseCase>.Instance);

        var deleteFirstResult = await deleteDocumentUseCase.ExecuteAsync(admin.Id, firstUpload.Value.Id, CancellationToken.None);
        var deleteSecondResult = await deleteDocumentUseCase.ExecuteAsync(admin.Id, secondUpload.Value.Id, CancellationToken.None);
        var deleteAgainResult = await deleteDocumentUseCase.ExecuteAsync(admin.Id, firstUpload.Value.Id, CancellationToken.None);

        Assert.True(deleteFirstResult.IsSuccess);
        Assert.True(deleteSecondResult.IsSuccess);
        Assert.Equal(ErrorType.NotFound, deleteAgainResult.Error!.Type);
        Assert.Empty(dbContext.Documents);
        Assert.Empty(Directory.GetFiles(_uploadsDirectory));
    }

    private async Task<Result<UploadDocumentOutput>> UploadAsync(AppDbContext dbContext, Guid actorId, string fileName, byte[] content)
    {
        var uploadDocumentUseCase = new UploadDocumentUseCase(
            dbContext,
            _documentFileStorage,
            Options.Create(new UploadSettings { MaxSizeMb = MaxSizeMbForTests }),
            NullLogger<UploadDocumentUseCase>.Instance);

        using var contentStream = new MemoryStream(content);
        var input = new UploadDocumentInput(fileName, content.Length, contentStream);

        return await uploadDocumentUseCase.ExecuteAsync(actorId, input, CancellationToken.None);
    }

    private static byte[] PdfBytes(string body)
    {
        return Encoding.UTF8.GetBytes($"%PDF-1.4\n{body}\n%%EOF");
    }
}
