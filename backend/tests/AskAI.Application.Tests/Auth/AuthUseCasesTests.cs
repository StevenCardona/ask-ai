using AskAI.Application.Auth.UseCases.GetCurrentUser;
using AskAI.Application.Auth.UseCases.Login;
using AskAI.Application.Shared.Models;
using AskAI.Application.Tests.Shared;

namespace AskAI.Application.Tests.Auth;

public class AuthUseCasesTests
{
    [Fact]
    public async Task Login_succeeds_with_right_credentials_and_any_email_casing()
    {
        using var db = TestDb.Create();
        var user = db.AddUser(email: "ana@test.dev");

        var result = await new LoginUseCase(db).ExecuteAsync(new LoginInput(" ANA@test.dev ", TestDb.Password), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, result.Value.Id);
    }

    [Theory]
    [InlineData("ana@test.dev", "wrong-password", true)]
    [InlineData("nobody@test.dev", TestDb.Password, true)]
    [InlineData("ana@test.dev", TestDb.Password, false)]
    public async Task Login_fails_with_the_same_error_for_wrong_password_unknown_email_or_inactive_user(string email, string password, bool isActive)
    {
        using var db = TestDb.Create();
        db.AddUser(email: "ana@test.dev", isActive: isActive);

        var result = await new LoginUseCase(db).ExecuteAsync(new LoginInput(email, password), default);

        Assert.False(result.IsSuccess);
        Assert.Equal("auth.invalid_credentials", result.Error!.Code);
    }

    [Fact]
    public async Task GetCurrentUser_rejects_inactive_or_missing_users()
    {
        using var db = TestDb.Create();
        var inactive = db.AddUser(isActive: false);
        var useCase = new GetCurrentUserUseCase(db);

        Assert.Equal(ErrorType.Unauthorized, (await useCase.ExecuteAsync(inactive.Id, default)).Error!.Type);
        Assert.Equal(ErrorType.Unauthorized, (await useCase.ExecuteAsync(Guid.NewGuid(), default)).Error!.Type);
    }
}
