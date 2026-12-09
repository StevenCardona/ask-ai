using AskAI.WebApi.Shared.Auth;

namespace AskAI.WebApi.Users;

public static class UsersEndpoints
{
    public static void MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(CookieAuth.AdminPolicy);

        GetUsersEndpoint.Map(group);
        CreateUserEndpoint.Map(group);
        UpdateUserEndpoint.Map(group);
        UpdateUserStatusEndpoint.Map(group);
        DeleteUserEndpoint.Map(group);
    }
}
