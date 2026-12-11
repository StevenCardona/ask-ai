using AskAI.Application.Auth.UseCases.GetCurrentUser;
using AskAI.Application.Auth.UseCases.Login;
using AskAI.Application.Shared.Models;
using AskAI.Application.Tests.Shared;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Tests.Auth;

public class AuthUseCasesTests
{
    [Fact]
    public async Task Login_succeeds_with_right_credentials_and_any_email_casing()
    {
        using var dbContext = TestDb.Create();
        var existingUser = dbContext.AddUser(email: "ana@test.dev");
        var loginUseCase = new LoginUseCase(dbContext, Options.Create(new SecuritySettings()), NullLogger<LoginUseCase>.Instance);

        var loginResult = await loginUseCase.ExecuteAsync(new LoginInput(" ANA@test.dev ", TestDb.Password), CancellationToken.None);

        Assert.True(loginResult.IsSuccess);
        Assert.Equal(existingUser.Id, loginResult.Value.Id);
    }

    [Theory]
    [InlineData("ana@test.dev", "wrong-password", true)]
    [InlineData("nobody@test.dev", TestDb.Password, true)]
    [InlineData("ana@test.dev", TestDb.Password, false)]
    public async Task Login_fails_with_the_same_error_for_wrong_password_unknown_email_or_inactive_user(string email, string password, bool isActive)
    {
        using var dbContext = TestDb.Create();
        dbContext.AddUser(email: "ana@test.dev", isActive: isActive);
        var loginUseCase = new LoginUseCase(dbContext, Options.Create(new SecuritySettings()), NullLogger<LoginUseCase>.Instance);

        var loginResult = await loginUseCase.ExecuteAsync(new LoginInput(email, password), CancellationToken.None);

        Assert.False(loginResult.IsSuccess);
        Assert.Equal("auth.invalid_credentials", loginResult.Error!.Code);
    }

    [Fact]
    public async Task GetCurrentUser_rejects_inactive_or_missing_users()
    {
        using var dbContext = TestDb.Create();
        var inactiveUser = dbContext.AddUser(isActive: false);
        var getCurrentUserUseCase = new GetCurrentUserUseCase(dbContext);

        var inactiveUserResult = await getCurrentUserUseCase.ExecuteAsync(inactiveUser.Id, CancellationToken.None);
        var missingUserResult = await getCurrentUserUseCase.ExecuteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(ErrorType.Unauthorized, inactiveUserResult.Error!.Type);
        Assert.Equal(ErrorType.Unauthorized, missingUserResult.Error!.Type);
    }
}
