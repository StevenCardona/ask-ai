using AskAI.Application.Auth.UseCases.GetCurrentUser;
using AskAI.Application.Auth.UseCases.Login;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;
using AskAI.WebApi.Shared.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AskAI.WebApi.Auth;

[Route("api/auth")]
public sealed class AuthController(
    LoginUseCase loginUseCase,
    GetCurrentUserUseCase getCurrentUserUseCase) : ApiController
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiting.LoginPolicy)]
    public async Task<IActionResult> Login(LoginInput input, CancellationToken cancellationToken)
    {
        var loginResult = await loginUseCase.ExecuteAsync(input, cancellationToken);
        if (!loginResult.IsSuccess)
        {
            return ErrorResult(loginResult.Error!);
        }

        var principal = CookieAuth.CreatePrincipal(loginResult.Value.Id, loginResult.Value.Role);
        await HttpContext.SignInAsync(principal);

        return Ok(loginResult.Value);
    }

    /// <summary>Only removes the cookie, so it has no use case.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var currentUserResult = await getCurrentUserUseCase.ExecuteAsync(CurrentUserId, cancellationToken);
        return FromResult(currentUserResult);
    }
}
