using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Users.UseCases.GetUsers;

/// <summary>Lists portal users (role User). Admin accounts are not part of this list.</summary>
public sealed class GetUsersUseCase(AppDbContext dbContext)
{
    public async Task<Result<IReadOnlyList<GetUsersOutput>>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var portalUsers = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.Role == UserRole.User)
            .OrderBy(user => user.FullName)
            .Select(user => new GetUsersOutput(
                user.Id,
                user.FullName,
                user.Email,
                user.PhoneNumber,
                user.IsActive,
                user.CreatedAt,
                user.UpdatedAt))
            .ToListAsync(cancellationToken);

        return portalUsers;
    }
}
