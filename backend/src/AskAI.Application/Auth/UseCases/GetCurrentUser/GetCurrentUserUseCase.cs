using AskAI.Application.Shared.Models;
using AskAI.Database;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Auth.UseCases.GetCurrentUser;

/// <summary>
/// Loads the authenticated user from the database. Also used on every request to check that the
/// session still matches a real, active user.
/// </summary>
public sealed class GetCurrentUserUseCase(AppDbContext dbContext)
{
    public async Task<Result<GetCurrentUserOutput>> ExecuteAsync(Guid userId, CancellationToken cancellationToken)
    {
        var currentUser = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == userId && user.IsActive)
            .Select(user => new GetCurrentUserOutput(user.Id, user.FullName, user.Email, user.PhoneNumber, user.Role))
            .FirstOrDefaultAsync(cancellationToken);

        if (currentUser is null)
        {
            return Error.Unauthorized("auth.session_invalid", "Tu sesión ya no es válida. Inicia sesión de nuevo.");
        }

        return currentUser;
    }
}
