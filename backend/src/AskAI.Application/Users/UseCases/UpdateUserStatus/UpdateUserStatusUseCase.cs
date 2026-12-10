using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;

namespace AskAI.Application.Users.UseCases.UpdateUserStatus;

/// <summary>Activates or deactivates a portal user. A deactivated user loses its session on the next request.</summary>
public sealed class UpdateUserStatusUseCase(AppDbContext dbContext)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid userId, UpdateUserStatusInput input, CancellationToken cancellationToken)
    {
        var userResult = await dbContext.FindForManagementAsync(userId, cancellationToken);
        if (!userResult.IsSuccess)
        {
            return userResult.Error!;
        }

        var user = userResult.Value;
        user.IsActive = input.IsActive;
        user.UpdatedById = actorId;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
