using AskAI.Application.Auth.UseCases.GetCurrentUser;
using AskAI.Application.Auth.UseCases.Login;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AskAI.WebApi.Auth;

[Route("api/auth")]
public sealed class AuthController(LoginUseCase login, GetCurrentUserUseCase getCurrentUser) : ApiController
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginInput input, CancellationToken ct)
    {
        var result = await login.ExecuteAsync(input, ct);
        if (!result.IsSuccess)
        {
            return ErrorResult(result.Error!);
        }

        await HttpContext.SignInAsync(CookieAuth.CreatePrincipal(result.Value.Id, result.Value.Role));
        return Ok(result.Value);
    }

    /// <summary>Only removes the cookie, so it has no use case.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken ct) =>
        FromResult(await getCurrentUser.ExecuteAsync(CurrentUserId, ct));
}
