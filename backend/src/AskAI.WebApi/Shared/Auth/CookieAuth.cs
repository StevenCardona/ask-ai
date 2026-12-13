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

    public static IServiceCollection AddCookieAuth(this IServiceCollection services, bool isDevelopment)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "askai.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;

                // OWASP A02: outside Development the cookie only travels over HTTPS.
                options.Cookie.SecurePolicy = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;

                // An API answers with status codes, never with redirects to a login page.
                options.Events.OnRedirectToLogin = context =>
                {
                    return SetStatusCode(context.Response, StatusCodes.Status401Unauthorized);
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    // OWASP A09: a user reaching an admin route is worth a trace.
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Security");
                    logger.LogWarning(
                        "Forbidden: user {UserId} tried {Method} {Path}.",
                        context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier),
                        context.Request.Method,
                        context.Request.Path);

                    return SetStatusCode(context.Response, StatusCodes.Status403Forbidden);
                };
                options.Events.OnValidatePrincipal = ValidateSessionAgainstDatabaseAsync;
            });

        var authenticatedUserPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(authenticatedUserPolicy)
            .AddPolicy(AdminPolicy, policy =>
            {
                policy.RequireRole(nameof(UserRole.Admin));
            });

        return services;
    }

    public static ClaimsPrincipal CreatePrincipal(Guid userId, UserRole role)
    {
        Claim[] claims =
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role.ToString())
        ];

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    /// <summary>Id of the authenticated user. Only call it on endpoints that require authentication.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!);
    }

    private static async Task ValidateSessionAgainstDatabaseAsync(CookieValidatePrincipalContext context)
    {
        var userIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var roleClaim = context.Principal?.FindFirstValue(ClaimTypes.Role);

        if (Guid.TryParse(userIdClaim, out var userId))
        {
            var getCurrentUserUseCase = context.HttpContext.RequestServices.GetRequiredService<GetCurrentUserUseCase>();
            var currentUserResult = await getCurrentUserUseCase.ExecuteAsync(userId, context.HttpContext.RequestAborted);

            var sessionMatchesDatabase = currentUserResult.IsSuccess && currentUserResult.Value.Role.ToString() == roleClaim;
            if (sessionMatchesDatabase)
            {
                return;
            }
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static Task SetStatusCode(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
