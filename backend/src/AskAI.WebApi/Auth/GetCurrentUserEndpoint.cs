using System.Security.Claims;
using AskAI.Application.Auth.UseCases.GetCurrentUser;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;

namespace AskAI.WebApi.Auth;

internal static class GetCurrentUserEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/me", HandleAsync);

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, GetCurrentUserUseCase useCase, CancellationToken ct) =>
        (await useCase.ExecuteAsync(user.GetUserId(), ct)).ToHttpResult();
}
