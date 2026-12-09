using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Users.UseCases.GetUsers;

/// <summary>Lists portal users (role User). Admin accounts are not part of this list.</summary>
public sealed class GetUsersUseCase(AppDbContext db)
{
    public async Task<Result<IReadOnlyList<GetUsersOutput>>> ExecuteAsync(CancellationToken ct)
    {
        var users = await db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.User)
            .OrderBy(u => u.FullName)
            .Select(u => new GetUsersOutput(u.Id, u.FullName, u.Email, u.PhoneNumber, u.IsActive, u.CreatedAt, u.UpdatedAt))
            .ToListAsync(ct);

        return users;
    }
}
