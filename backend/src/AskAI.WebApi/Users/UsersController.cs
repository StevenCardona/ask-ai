using AskAI.Application.Users.UseCases.CreateUser;
using AskAI.Application.Users.UseCases.DeleteUser;
using AskAI.Application.Users.UseCases.GetUsers;
using AskAI.Application.Users.UseCases.UpdateUser;
using AskAI.Application.Users.UseCases.UpdateUserStatus;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AskAI.WebApi.Users;

/// <summary>Management of portal users. Admin only; admin accounts are never managed here.</summary>
[Route("api/users")]
[Authorize(Policy = CookieAuth.AdminPolicy)]
public sealed class UsersController(
    GetUsersUseCase getUsers,
    CreateUserUseCase createUser,
    UpdateUserUseCase updateUser,
    UpdateUserStatusUseCase updateUserStatus,
    DeleteUserUseCase deleteUser) : ApiController
{
    [HttpGet]
    public async Task<IActionResult> GetUsers(CancellationToken ct) =>
        FromResult(await getUsers.ExecuteAsync(ct));

    [HttpPost]
    public async Task<IActionResult> CreateUser(CreateUserInput input, CancellationToken ct)
    {
        var result = await createUser.ExecuteAsync(CurrentUserId, input, ct);

        return result.IsSuccess
            ? Created($"/api/users/{result.Value.Id}", result.Value)
            : ErrorResult(result.Error!);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, UpdateUserInput input, CancellationToken ct) =>
        FromResult(await updateUser.ExecuteAsync(CurrentUserId, id, input, ct));

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateUserStatus(Guid id, UpdateUserStatusInput input, CancellationToken ct) =>
        FromResult(await updateUserStatus.ExecuteAsync(CurrentUserId, id, input, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct) =>
        FromResult(await deleteUser.ExecuteAsync(CurrentUserId, id, ct));
}
