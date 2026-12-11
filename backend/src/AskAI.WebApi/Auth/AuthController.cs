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

/// <summary>Cookie session: log in, log out and who am I.</summary>
[Route("api/auth")]
public sealed class AuthController(
    LoginUseCase loginUseCase,
    GetCurrentUserUseCase getCurrentUserUseCase) : ApiController
{
    /// <summary>Checks email and password and sets the session cookie. Every failure answers with the same message.</summary>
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

    /// <summary>Ends the session (removes the cookie; there is no use case behind it).</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    /// <summary>The logged-in user (id, name, email, phone, role). 401 when there is no valid session.</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var currentUserResult = await getCurrentUserUseCase.ExecuteAsync(CurrentUserId, cancellationToken);
        return FromResult(currentUserResult);
    }
}
