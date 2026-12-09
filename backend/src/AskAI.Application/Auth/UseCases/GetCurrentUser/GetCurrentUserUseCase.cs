using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Auth.UseCases.GetCurrentUser;

/// <summary>
/// Loads the authenticated user from the database. Also used on every request to check that the
/// session still matches a real, active user.
/// </summary>
public sealed class GetCurrentUserUseCase(AppDbContext db)
{
    public async Task<Result<GetCurrentUserOutput>> ExecuteAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => new GetCurrentUserOutput(u.Id, u.FullName, u.Email, u.PhoneNumber, u.Role))
            .FirstOrDefaultAsync(ct);

        if (user is null)
        {
            return Error.Unauthorized("auth.session_invalid", "Tu sesión ya no es válida. Inicia sesión de nuevo.");
        }

        return user;
    }
}
