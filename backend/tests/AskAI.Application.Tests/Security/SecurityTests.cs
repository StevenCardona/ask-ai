using System.Reflection;
using System.Text;
using AskAI.Application.Auth.UseCases.Login;
using AskAI.Application.Documents.UseCases.UploadDocuments;
using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Application.Tests.Shared;
using AskAI.Application.Users.UseCases.CreateUser;
using AskAI.Database;
using AskAI.Infrastructure.Documents;
using AskAI.Models.Users;
using AskAI.WebApi.Audio;
using AskAI.WebApi.Auth;
using AskAI.WebApi.Chat;
using AskAI.WebApi.Documents;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;
using AskAI.WebApi.Shared.Security;
using AskAI.WebApi.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Tests.Security;

/// <summary>The BC-08 security baseline (docs/context/bc/security.md), one test per protection that can be unit-tested.</summary>
public sealed class SecurityTests : IDisposable
{
    private const string RightPassword = TestDb.Password;

    private readonly AppDbContext _dbContext = TestDb.Create();
    private readonly SecuritySettings _securitySettings = new() { MinPasswordLength = 10, LockoutFailedAttempts = 5, LockoutMinutes = 15 };

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_even_for_the_right_password_with_the_same_generic_message()
    {
        var user = _dbContext.AddUser(email: "ana@test.dev");
        var loginUseCase = CreateLoginUseCase();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await loginUseCase.ExecuteAsync(new LoginInput("ana@test.dev", "wrong-password"), CancellationToken.None);
        }

        var lockedResult = await loginUseCase.ExecuteAsync(new LoginInput("ana@test.dev", RightPassword), CancellationToken.None);

        Assert.Equal("auth.invalid_credentials", lockedResult.Error!.Code);
        Assert.True(user.LockoutEndsAt > DateTime.UtcNow.AddMinutes(14));
        Assert.Null(user.UpdatedAt);
    }

    [Fact]
    public async Task After_the_lockout_ends_the_right_password_works_and_the_counters_reset()
    {
        var user = _dbContext.AddUser(email: "ana@test.dev");
        user.FailedLoginCount = 3;
        user.LockoutEndsAt = DateTime.UtcNow.AddSeconds(-1);
        await _dbContext.SaveChangesAsync();

        var loginResult = await CreateLoginUseCase().ExecuteAsync(new LoginInput("ana@test.dev", RightPassword), CancellationToken.None);

        Assert.True(loginResult.IsSuccess);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockoutEndsAt);
    }

    [Fact]
    public async Task Passwords_shorter_than_the_configured_minimum_are_rejected()
    {
        var admin = _dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var createUserUseCase = new CreateUserUseCase(_dbContext, Options.Create(_securitySettings));

        var nineCharactersResult = await createUserUseCase.ExecuteAsync(
            admin.Id, new CreateUserInput("Ana", "ana@test.dev", "Clave1234", "300"), CancellationToken.None);
        var tenCharactersResult = await createUserUseCase.ExecuteAsync(
            admin.Id, new CreateUserInput("Ana", "ana@test.dev", "Clave12345", "300"), CancellationToken.None);

        Assert.Equal("user.invalid_password", nineCharactersResult.Error!.Code);
        Assert.True(tenCharactersResult.IsSuccess);
    }

    [Theory]
    [InlineData("ana.maria@askai.dev", "a***@askai.dev")]
    [InlineData("x@test.dev", "x***@test.dev")]
    [InlineData("no-email", "***")]
    public void Emails_are_masked_before_reaching_the_logs(string email, string expectedMaskedEmail)
    {
        Assert.Equal(expectedMaskedEmail, SensitiveData.MaskEmail(email));
    }

    [Fact]
    public void Control_characters_in_user_text_cannot_forge_log_lines()
    {
        Assert.Equal("informe??[ERR] falso.pdf", SensitiveData.ForLog("informe\r\n[ERR] falso.pdf"));
    }

    [Fact]
    public async Task Password_protected_pdfs_are_detected_even_when_the_marker_crosses_a_read_boundary()
    {
        var filler = new string('x', (64 * 1024) - 12);
        using var protectedPdf = new MemoryStream(Encoding.ASCII.GetBytes($"%PDF-1.7\n{filler}trailer << /Encrypt 5 0 R >>"));
        using var plainPdf = new MemoryStream(Encoding.ASCII.GetBytes($"%PDF-1.7\n{filler}trailer << /Root 1 0 R >>"));

        Assert.True(await PdfUploadHelper.IsPasswordProtectedAsync(protectedPdf, CancellationToken.None));
        Assert.False(await PdfUploadHelper.IsPasswordProtectedAsync(plainPdf, CancellationToken.None));
        Assert.Equal(0, protectedPdf.Position);
    }

    [Fact]
    public void File_names_with_control_characters_are_rejected()
    {
        var validationError = PdfUploadHelper.ValidateNameAndContent("informe\r\nfalso.pdf", sizeBytes: 10);

        Assert.Equal("document.invalid_name", validationError!.Code);
    }

    [Fact]
    public async Task Pdfs_over_the_page_limit_and_password_protected_pdfs_fail_without_retry_and_leave_nothing()
    {
        var admin = _dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var uploadsDirectory = Path.Combine(Path.GetTempPath(), "askai-tests", Guid.NewGuid().ToString());
        var documentIndex = new FakeDocumentIndex { PageCount = 301 };
        var uploadDocumentsUseCase = new UploadDocumentsUseCase(
            _dbContext,
            new DocumentFileStorage(uploadsDirectory),
            documentIndex,
            Options.Create(new UploadSettings { MaxSizeMb = 1, MaxPagesPerDocument = 300 }),
            NullLogger<UploadDocumentsUseCase>.Instance);

        using var longPdf = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.7\nmuy largo\n%%EOF"));
        using var protectedPdf = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.7\n<< /Encrypt 5 0 R >>\n%%EOF"));
        var summary = await uploadDocumentsUseCase.ExecuteAsync(
            admin.Id,
            new UploadDocumentsInput([new UploadedFile("largo.pdf", longPdf.Length, longPdf), new UploadedFile("cifrado.pdf", protectedPdf.Length, protectedPdf)]),
            _ => Task.CompletedTask,
            CancellationToken.None);

        Assert.Equal(["document.password_protected", "document.too_many_pages"], summary.Failed.Select(failedUpload => failedUpload.Code));
        Assert.Contains("301 páginas", summary.Failed[1].Message);
        Assert.Empty(_dbContext.Documents);
        Assert.Empty(documentIndex.IndexedDocumentIds);
        Assert.Empty(Directory.GetFiles(uploadsDirectory));
        Directory.Delete(uploadsDirectory, recursive: true);
    }

    [Fact]
    public void Every_endpoint_requires_authentication_except_login_and_admin_areas_require_the_admin_policy()
    {
        var controllerTypes = typeof(ApiController).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(ApiController)) && !type.IsAbstract)
            .ToList();

        var anonymousActions = new List<string>();
        foreach (var controllerType in controllerTypes)
        {
            foreach (var action in controllerType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (action.GetCustomAttribute<HttpMethodAttribute>() is null)
                {
                    continue;
                }

                var isAnonymous = action.GetCustomAttribute<AllowAnonymousAttribute>() is not null
                    || controllerType.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
                if (isAnonymous)
                {
                    anonymousActions.Add($"{controllerType.Name}.{action.Name}");
                }
            }
        }

        Assert.Equal(["AuthController.Login"], anonymousActions);
        Assert.Equal(CookieAuth.AdminPolicy, typeof(UsersController).GetCustomAttribute<AuthorizeAttribute>()!.Policy);
        Assert.Equal(CookieAuth.AdminPolicy, typeof(DocumentsController).GetCustomAttribute<AuthorizeAttribute>()!.Policy);
    }

    [Fact]
    public void The_fallback_policy_requires_an_authenticated_user()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddCookieAuth(isDevelopment: false);

        var authorizationOptions = services.BuildServiceProvider().GetRequiredService<IOptions<AuthorizationOptions>>().Value;

        Assert.Contains(authorizationOptions.FallbackPolicy!.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public void Every_gpu_endpoint_and_login_are_rate_limited()
    {
        Assert.Equal(RateLimiting.LoginPolicy, RateLimitPolicyOf(typeof(AuthController), nameof(AuthController.Login)));
        Assert.Equal(RateLimiting.ChatPolicy, RateLimitPolicyOf(typeof(ChatController), nameof(ChatController.AskQuestion)));
        Assert.Equal(RateLimiting.UploadPolicy, RateLimitPolicyOf(typeof(DocumentsController), nameof(DocumentsController.UploadDocuments)));
        Assert.Equal(RateLimiting.TranscribePolicy, RateLimitPolicyOf(typeof(AudioController), nameof(AudioController.Transcribe)));
    }

    private LoginUseCase CreateLoginUseCase()
    {
        return new LoginUseCase(_dbContext, Options.Create(_securitySettings), NullLogger<LoginUseCase>.Instance);
    }

    private static string? RateLimitPolicyOf(Type controllerType, string actionName)
    {
        return controllerType.GetMethod(actionName)!.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName;
    }
}
