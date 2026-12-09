using System.Security.Claims;
using AskAI.Application.Users.UseCases.UpdateUser;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;

namespace AskAI.WebApi.Users;

internal static class UpdateUserEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", HandleAsync);

    private static async Task<IResult> HandleAsync(Guid id, UpdateUserInput input, ClaimsPrincipal user, UpdateUserUseCase useCase, CancellationToken ct) =>
        (await useCase.ExecuteAsync(user.GetUserId(), id, input, ct)).ToHttpResult();
}
