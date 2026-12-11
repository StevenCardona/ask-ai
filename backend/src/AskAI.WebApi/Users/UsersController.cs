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
    GetUsersUseCase getUsersUseCase,
    CreateUserUseCase createUserUseCase,
    UpdateUserUseCase updateUserUseCase,
    UpdateUserStatusUseCase updateUserStatusUseCase,
    DeleteUserUseCase deleteUserUseCase) : ApiController
{
    /// <summary>Lists portal users (role User).</summary>
    [HttpGet]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var usersResult = await getUsersUseCase.ExecuteAsync(cancellationToken);
        return FromResult(usersResult);
    }

    /// <summary>Creates a portal user (always role User).</summary>
    [HttpPost]
    public async Task<IActionResult> CreateUser(CreateUserInput input, CancellationToken cancellationToken)
    {
        var createResult = await createUserUseCase.ExecuteAsync(CurrentUserId, input, cancellationToken);
        if (!createResult.IsSuccess)
        {
            return ErrorResult(createResult.Error!);
        }

        return Created($"/api/users/{createResult.Value.Id}", createResult.Value);
    }

    /// <summary>Edits name, email and phone; the password changes only when "password" is sent.</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, UpdateUserInput input, CancellationToken cancellationToken)
    {
        var updateResult = await updateUserUseCase.ExecuteAsync(CurrentUserId, id, input, cancellationToken);
        return FromResult(updateResult);
    }

    /// <summary>Activates or deactivates a user; a deactivated user loses its session on its next request.</summary>
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateUserStatus(Guid id, UpdateUserStatusInput input, CancellationToken cancellationToken)
    {
        var updateStatusResult = await updateUserStatusUseCase.ExecuteAsync(CurrentUserId, id, input, cancellationToken);
        return FromResult(updateStatusResult);
    }

    /// <summary>Permanently deletes a user and its conversations.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken cancellationToken)
    {
        var deleteResult = await deleteUserUseCase.ExecuteAsync(CurrentUserId, id, cancellationToken);
        return FromResult(deleteResult);
    }
}
