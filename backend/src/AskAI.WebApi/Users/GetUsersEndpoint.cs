using AskAI.Application.Users.UseCases.GetUsers;
using AskAI.WebApi.Shared;

namespace AskAI.WebApi.Users;

internal static class GetUsersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync);

    private static async Task<IResult> HandleAsync(GetUsersUseCase useCase, CancellationToken ct) =>
        (await useCase.ExecuteAsync(ct)).ToHttpResult();
}
