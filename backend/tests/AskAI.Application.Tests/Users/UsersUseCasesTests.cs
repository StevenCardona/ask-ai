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
using Microsoft.Extensions.Options;

namespace AskAI.Application.Tests.Users;

public class UsersUseCasesTests
{
    [Fact]
    public async Task CreateUser_always_creates_a_portal_user_and_records_who_created_it()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var createUserUseCase = new CreateUserUseCase(dbContext, Options.Create(new SecuritySettings()));
        var input = new CreateUserInput("Ana", "Ana@Test.dev", "Password#1", "3001234567");

        var createResult = await createUserUseCase.ExecuteAsync(admin.Id, input, CancellationToken.None);

        var createdUser = dbContext.Users.Single(user => user.Id == createResult.Value.Id);
        Assert.Equal(UserRole.User, createdUser.Role);
        Assert.Equal("ana@test.dev", createdUser.Email);
        Assert.Equal(admin.Id, createdUser.CreatedById);
        Assert.True(PasswordHasher.Verify("Password#1", createdUser.PasswordHash));
    }

    [Fact]
    public async Task CreateUser_rejects_a_duplicate_email_and_invalid_fields()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var createUserUseCase = new CreateUserUseCase(dbContext, Options.Create(new SecuritySettings()));

        var duplicateEmailResult = await createUserUseCase.ExecuteAsync(
            admin.Id, new CreateUserInput("Ana", "ADMIN@test.dev", "Password#1", "300"), CancellationToken.None);
        var invalidEmailResult = await createUserUseCase.ExecuteAsync(
            admin.Id, new CreateUserInput("Ana", "not-an-email", "Password#1", "300"), CancellationToken.None);
        var shortPasswordResult = await createUserUseCase.ExecuteAsync(
            admin.Id, new CreateUserInput("Ana", "ana@test.dev", "short", "300"), CancellationToken.None);

        Assert.Equal(ErrorType.Conflict, duplicateEmailResult.Error!.Type);
        Assert.Equal(ErrorType.Validation, invalidEmailResult.Error!.Type);
        Assert.Equal(ErrorType.Validation, shortPasswordResult.Error!.Type);
    }

    [Fact]
    public async Task GetUsers_lists_only_portal_users()
    {
        using var dbContext = TestDb.Create();
        dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        dbContext.AddUser(UserRole.User, "ana@test.dev");
        var getUsersUseCase = new GetUsersUseCase(dbContext);

        var usersResult = await getUsersUseCase.ExecuteAsync(CancellationToken.None);

        var onlyListedUser = Assert.Single(usersResult.Value);
        Assert.Equal("ana@test.dev", onlyListedUser.Email);
    }

    [Fact]
    public async Task UpdateUser_changes_data_keeps_password_when_null_and_records_who_updated_it()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var portalUser = dbContext.AddUser(UserRole.User, "ana@test.dev");
        var updateUserUseCase = new UpdateUserUseCase(dbContext, Options.Create(new SecuritySettings()));
        var input = new UpdateUserInput("Ana María", "ana.maria@test.dev", "3009999999", Password: null);

        var updateResult = await updateUserUseCase.ExecuteAsync(admin.Id, portalUser.Id, input, CancellationToken.None);

        Assert.True(updateResult.IsSuccess);
        Assert.Equal("Ana María", portalUser.FullName);
        Assert.Equal(admin.Id, portalUser.UpdatedById);
        Assert.NotNull(portalUser.UpdatedAt);
        Assert.True(PasswordHasher.Verify(TestDb.Password, portalUser.PasswordHash));
    }

    [Fact]
    public async Task UpdateUserStatus_deactivates_a_portal_user()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var portalUser = dbContext.AddUser(UserRole.User, "ana@test.dev");
        var updateUserStatusUseCase = new UpdateUserStatusUseCase(dbContext);

        var updateStatusResult = await updateUserStatusUseCase.ExecuteAsync(
            admin.Id, portalUser.Id, new UpdateUserStatusInput(IsActive: false), CancellationToken.None);

        Assert.True(updateStatusResult.IsSuccess);
        Assert.False(portalUser.IsActive);
        Assert.Equal(admin.Id, portalUser.UpdatedById);
    }

    [Fact]
    public async Task DeleteUser_removes_a_portal_user()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var portalUser = dbContext.AddUser(UserRole.User, "ana@test.dev");
        var deleteUserUseCase = new DeleteUserUseCase(dbContext, NullLogger<DeleteUserUseCase>.Instance);

        var deleteResult = await deleteUserUseCase.ExecuteAsync(admin.Id, portalUser.Id, CancellationToken.None);

        Assert.True(deleteResult.IsSuccess);
        Assert.DoesNotContain(dbContext.Users, user => user.Id == portalUser.Id);
    }

    [Fact]
    public async Task Admin_accounts_cannot_be_updated_deactivated_or_deleted()
    {
        using var dbContext = TestDb.Create();
        var admin = dbContext.AddUser(UserRole.Admin, "admin@test.dev");
        var otherAdmin = dbContext.AddUser(UserRole.Admin, "other.admin@test.dev");

        var updateResult = await new UpdateUserUseCase(dbContext, Options.Create(new SecuritySettings())).ExecuteAsync(
            admin.Id, otherAdmin.Id, new UpdateUserInput("X", "x@test.dev", "300", Password: null), CancellationToken.None);
        var updateStatusResult = await new UpdateUserStatusUseCase(dbContext).ExecuteAsync(
            admin.Id, otherAdmin.Id, new UpdateUserStatusInput(IsActive: false), CancellationToken.None);
        var deleteResult = await new DeleteUserUseCase(dbContext, NullLogger<DeleteUserUseCase>.Instance).ExecuteAsync(
            admin.Id, otherAdmin.Id, CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, updateResult.Error!.Type);
        Assert.Equal(ErrorType.Forbidden, updateStatusResult.Error!.Type);
        Assert.Equal(ErrorType.Forbidden, deleteResult.Error!.Type);
        Assert.True(otherAdmin.IsActive);
    }
}
