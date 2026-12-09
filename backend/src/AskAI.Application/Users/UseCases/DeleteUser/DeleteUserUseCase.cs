using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.Extensions.Logging;

namespace AskAI.Application.Users.UseCases.DeleteUser;

/// <summary>Permanently deletes a portal user and its conversations. The row is gone, so the actor is kept in the logs.</summary>
public sealed class DeleteUserUseCase(AppDbContext db, ILogger<DeleteUserUseCase> logger)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid userId, CancellationToken ct)
    {
        var found = await db.FindForManagementAsync(userId, ct);
        if (!found.IsSuccess)
        {
            return found.Error!;
        }

        db.Users.Remove(found.Value);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("User {ActorId} deleted user {UserId} ({Email}).", actorId, userId, found.Value.Email);
        return Result.Success();
    }
}
