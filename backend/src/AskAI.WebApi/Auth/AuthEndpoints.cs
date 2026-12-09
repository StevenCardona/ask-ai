namespace AskAI.WebApi.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        LoginEndpoint.Map(group);
        LogoutEndpoint.Map(group);
        GetCurrentUserEndpoint.Map(group);
    }
}
