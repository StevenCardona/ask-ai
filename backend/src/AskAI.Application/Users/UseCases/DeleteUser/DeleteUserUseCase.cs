using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.Extensions.Logging;

namespace AskAI.Application.Users.UseCases.DeleteUser;

/// <summary>Permanently deletes a portal user and its conversations. The row is gone, so the actor is kept in the logs.</summary>
public sealed class DeleteUserUseCase(AppDbContext dbContext, ILogger<DeleteUserUseCase> logger)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid userId, CancellationToken cancellationToken)
    {
        var userResult = await dbContext.FindForManagementAsync(userId, cancellationToken);
        if (!userResult.IsSuccess)
        {
            return userResult.Error!;
        }

        var user = userResult.Value;
        dbContext.Users.Remove(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {ActorId} deleted user {UserId} ({MaskedEmail}).", actorId, userId, SensitiveData.MaskEmail(user.Email));
        return Result.Success();
    }
}
