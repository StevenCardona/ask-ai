using Microsoft.AspNetCore.Authentication;

namespace AskAI.WebApi.Auth;

/// <summary>Logout only removes the cookie, so it has no use case.</summary>
internal static class LogoutEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/logout", HandleAsync);

    private static async Task HandleAsync(HttpContext http)
    {
        await http.SignOutAsync();
        http.Response.StatusCode = StatusCodes.Status204NoContent;
    }
}
