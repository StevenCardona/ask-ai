using System.Security.Claims;
using AskAI.Application.Users.UseCases.UpdateUserStatus;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;

namespace AskAI.WebApi.Users;

internal static class UpdateUserStatusEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPatch("/{id:guid}/status", HandleAsync);

    private static async Task<IResult> HandleAsync(Guid id, UpdateUserStatusInput input, ClaimsPrincipal user, UpdateUserStatusUseCase useCase, CancellationToken ct) =>
        (await useCase.ExecuteAsync(user.GetUserId(), id, input, ct)).ToHttpResult();
}
