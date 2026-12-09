using AskAI.Application.Auth.UseCases.Login;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;
using Microsoft.AspNetCore.Authentication;

namespace AskAI.WebApi.Auth;

internal static class LoginEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/login", HandleAsync).AllowAnonymous();

    private static async Task<IResult> HandleAsync(LoginInput input, LoginUseCase useCase, HttpContext http, CancellationToken ct)
    {
        var result = await useCase.ExecuteAsync(input, ct);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        await http.SignInAsync(CookieAuth.CreatePrincipal(result.Value.Id, result.Value.Role));
        return Results.Ok(result.Value);
    }
}
