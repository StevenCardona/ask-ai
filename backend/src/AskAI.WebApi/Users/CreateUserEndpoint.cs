using System.Security.Claims;
using AskAI.Application.Users.UseCases.CreateUser;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Auth;

namespace AskAI.WebApi.Users;

internal static class CreateUserEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync);

    private static async Task<IResult> HandleAsync(CreateUserInput input, ClaimsPrincipal user, CreateUserUseCase useCase, CancellationToken ct)
    {
        var result = await useCase.ExecuteAsync(user.GetUserId(), input, ct);

        return result.IsSuccess
            ? Results.Created($"/api/users/{result.Value.Id}", result.Value)
            : result.Error!.ToProblem();
    }
}
