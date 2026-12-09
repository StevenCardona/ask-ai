using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Shared.Helpers;

/// <summary>
/// Loads a user that the admin is allowed to manage: it must exist and be a portal user (role <see cref="UserRole.User"/>).
/// Admin accounts are never managed through the API.
/// </summary>
public static class PortalUsers
{
    public static async Task<Result<User>> FindForManagementAsync(this AppDbContext db, Guid userId, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
        {
            return Error.NotFound("user.not_found", "No encontramos el usuario.");
        }

        if (user.Role == UserRole.Admin)
        {
            return Error.Forbidden("user.admin_protected", "Las cuentas de administrador no se pueden modificar desde el portal.");
        }

        return user;
    }
}
