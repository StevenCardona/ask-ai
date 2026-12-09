using System.Security.Claims;
using AskAI.Application.Auth.UseCases.GetCurrentUser;
using AskAI.Models.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace AskAI.WebApi.Shared.Auth;

/// <summary>
/// Cookie authentication. Every endpoint requires an authenticated user unless it opts out with AllowAnonymous,
/// and every request is re-checked against the users table (exists, active, same role).
/// </summary>
public static class CookieAuth
{
    public const string AdminPolicy = "Admin";

    public static IServiceCollection AddCookieAuth(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "askai.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;

                // An API answers with status codes, never with redirects to a login page.
                options.Events.OnRedirectToLogin = context => SetStatus(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => SetStatus(context.Response, StatusCodes.Status403Forbidden);
                options.Events.OnValidatePrincipal = ValidateAgainstDatabaseAsync;
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(AdminPolicy, policy => policy.RequireRole(nameof(UserRole.Admin)));

        return services;
    }

    public static ClaimsPrincipal CreatePrincipal(Guid userId, UserRole role)
    {
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role.ToString())
        ];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>Id of the authenticated user. Only call it on endpoints that require authentication.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static async Task ValidateAgainstDatabaseAsync(CookieValidatePrincipalContext context)
    {
        var idClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var roleClaim = context.Principal?.FindFirstValue(ClaimTypes.Role);

        if (Guid.TryParse(idClaim, out var userId))
        {
            var getCurrentUser = context.HttpContext.RequestServices.GetRequiredService<GetCurrentUserUseCase>();
            var result = await getCurrentUser.ExecuteAsync(userId, context.HttpContext.RequestAborted);

            if (result.IsSuccess && result.Value.Role.ToString() == roleClaim)
            {
                return;
            }
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static Task SetStatus(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
