using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;

namespace AskAI.Application.Users.UseCases.UpdateUserStatus;

/// <summary>Activates or deactivates a portal user. A deactivated user loses its session on the next request.</summary>
public sealed class UpdateUserStatusUseCase(AppDbContext db)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid userId, UpdateUserStatusInput input, CancellationToken ct)
    {
        var found = await db.FindForManagementAsync(userId, ct);
        if (!found.IsSuccess)
        {
            return found.Error!;
        }

        var user = found.Value;
        user.IsActive = input.IsActive;
        user.UpdatedById = actorId;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
