using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Users.UseCases.UpdateUser;

public sealed class UpdateUserUseCase(AppDbContext db)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid userId, UpdateUserInput input, CancellationToken ct)
    {
        var email = UserFields.NormalizeEmail(input.Email);

        if (UserFields.Validate(input.FullName, email, input.PhoneNumber, input.Password) is { } error)
        {
            return error;
        }

        var found = await db.FindForManagementAsync(userId, ct);
        if (!found.IsSuccess)
        {
            return found.Error!;
        }

        if (await db.Users.AnyAsync(u => u.Email == email && u.Id != userId, ct))
        {
            return Error.Conflict("user.email_taken", "Ya existe un usuario con ese correo.");
        }

        var user = found.Value;
        user.FullName = input.FullName.Trim();
        user.Email = email;
        user.PhoneNumber = input.PhoneNumber.Trim();
        user.UpdatedById = actorId;

        if (input.Password is not null)
        {
            user.PasswordHash = PasswordHasher.Hash(input.Password);
        }

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
