using AskAI.Application.Shared.Models;
using AskAI.Application.Tests.Shared;
using AskAI.Application.Users.UseCases.CreateUser;
using AskAI.Application.Users.UseCases.DeleteUser;
using AskAI.Application.Users.UseCases.GetUsers;
using AskAI.Application.Users.UseCases.UpdateUser;
using AskAI.Application.Users.UseCases.UpdateUserStatus;
using AskAI.Database.Users;
using AskAI.Models.Users;
using Microsoft.Extensions.Logging.Abstractions;

namespace AskAI.Application.Tests.Users;

public class UsersUseCasesTests
{
    [Fact]
    public async Task CreateUser_always_creates_a_portal_user_and_records_who_created_it()
    {
        using var db = TestDb.Create();
        var admin = db.AddUser(UserRole.Admin, "admin@test.dev");

        var result = await new CreateUserUseCase(db).ExecuteAsync(
            admin.Id, new CreateUserInput("Ana", "Ana@Test.dev", "Password#1", "3001234567"), default);

        var created = db.Users.Single(u => u.Id == result.Value.Id);
        Assert.Equal(UserRole.User, created.Role);
        Assert.Equal("ana@test.dev", created.Email);
        Assert.Equal(admin.Id, created.CreatedById);
        Assert.True(PasswordHasher.Verify("Password#1", created.PasswordHash));
    }

    [Fact]
    public async Task CreateUser_rejects_a_duplicate_email_and_invalid_fields()
    {
        using var db = TestDb.Create();
        var admin = db.AddUser(UserRole.Admin, "admin@test.dev");
        var useCase = new CreateUserUseCase(db);

        var duplicate = await useCase.ExecuteAsync(admin.Id, new CreateUserInput("Ana", "ADMIN@test.dev", "Password#1", "300"), default);
        var badEmail = await useCase.ExecuteAsync(admin.Id, new CreateUserInput("Ana", "not-an-email", "Password#1", "300"), default);
        var shortPassword = await useCase.ExecuteAsync(admin.Id, new CreateUserInput("Ana", "ana@test.dev", "short", "300"), default);

        Assert.Equal(ErrorType.Conflict, duplicate.Error!.Type);
        Assert.Equal(ErrorType.Validation, badEmail.Error!.Type);
        Assert.Equal(ErrorType.Validation, shortPassword.Error!.Type);
    }

    [Fact]
    public async Task GetUsers_lists_only_portal_users()
    {
        using var db = TestDb.Create();
        db.AddUser(UserRole.Admin, "admin@test.dev");
        db.AddUser(UserRole.User, "ana@test.dev");

        var result = await new GetUsersUseCase(db).ExecuteAsync(default);

        Assert.Equal("ana@test.dev", Assert.Single(result.Value).Email);
    }

    [Fact]
    public async Task UpdateUser_changes_data_keeps_password_when_null_and_records_who_updated_it()
    {
        using var db = TestDb.Create();
        var admin = db.AddUser(UserRole.Admin, "admin@test.dev");
        var user = db.AddUser(UserRole.User, "ana@test.dev");

        var result = await new UpdateUserUseCase(db).ExecuteAsync(
            admin.Id, user.Id, new UpdateUserInput("Ana María", "ana.maria@test.dev", "3009999999", null), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana María", user.FullName);
        Assert.Equal(admin.Id, user.UpdatedById);
        Assert.NotNull(user.UpdatedAt);
        Assert.True(PasswordHasher.Verify(TestDb.Password, user.PasswordHash));
    }

    [Fact]
    public async Task UpdateUserStatus_deactivates_a_portal_user()
    {
        using var db = TestDb.Create();
        var admin = db.AddUser(UserRole.Admin, "admin@test.dev");
        var user = db.AddUser(UserRole.User, "ana@test.dev");

        var result = await new UpdateUserStatusUseCase(db).ExecuteAsync(admin.Id, user.Id, new UpdateUserStatusInput(false), default);

        Assert.True(result.IsSuccess);
        Assert.False(user.IsActive);
        Assert.Equal(admin.Id, user.UpdatedById);
    }

    [Fact]
    public async Task DeleteUser_removes_a_portal_user()
    {
        using var db = TestDb.Create();
        var admin = db.AddUser(UserRole.Admin, "admin@test.dev");
        var user = db.AddUser(UserRole.User, "ana@test.dev");

        var result = await new DeleteUserUseCase(db, NullLogger<DeleteUserUseCase>.Instance).ExecuteAsync(admin.Id, user.Id, default);

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(db.Users, u => u.Id == user.Id);
    }

    [Fact]
    public async Task Admin_accounts_cannot_be_updated_deactivated_or_deleted()
    {
        using var db = TestDb.Create();
        var admin = db.AddUser(UserRole.Admin, "admin@test.dev");
        var otherAdmin = db.AddUser(UserRole.Admin, "other.admin@test.dev");

        var update = await new UpdateUserUseCase(db).ExecuteAsync(
            admin.Id, otherAdmin.Id, new UpdateUserInput("X", "x@test.dev", "300", null), default);
        var deactivate = await new UpdateUserStatusUseCase(db).ExecuteAsync(admin.Id, otherAdmin.Id, new UpdateUserStatusInput(false), default);
        var delete = await new DeleteUserUseCase(db, NullLogger<DeleteUserUseCase>.Instance).ExecuteAsync(admin.Id, otherAdmin.Id, default);

        Assert.Equal(ErrorType.Forbidden, update.Error!.Type);
        Assert.Equal(ErrorType.Forbidden, deactivate.Error!.Type);
        Assert.Equal(ErrorType.Forbidden, delete.Error!.Type);
        Assert.True(otherAdmin.IsActive);
    }
}
