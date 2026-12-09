using System.Security.Claims;
using AskAI.Application.Users.UseCases.DeleteUser;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;

namespace AskAI.WebApi.Users;

internal static class DeleteUserEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", HandleAsync);

    private static async Task<IResult> HandleAsync(Guid id, ClaimsPrincipal user, DeleteUserUseCase useCase, CancellationToken ct) =>
        (await useCase.ExecuteAsync(user.GetUserId(), id, ct)).ToHttpResult();
}
