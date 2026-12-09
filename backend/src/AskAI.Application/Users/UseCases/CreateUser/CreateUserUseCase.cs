using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Users.UseCases.CreateUser;

/// <summary>Creates a portal user. The role is always <see cref="UserRole.User"/>: admins are never created through the API.</summary>
public sealed class CreateUserUseCase(AppDbContext db)
{
    public async Task<Result<CreateUserOutput>> ExecuteAsync(Guid actorId, CreateUserInput input, CancellationToken ct)
    {
        var email = UserFields.NormalizeEmail(input.Email);

        if (UserFields.Validate(input.FullName, email, input.PhoneNumber, input.Password) is { } error)
        {
            return error;
        }

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
        {
            return Error.Conflict("user.email_taken", "Ya existe un usuario con ese correo.");
        }

        var user = new User
        {
            FullName = input.FullName.Trim(),
            Email = email,
            PasswordHash = PasswordHasher.Hash(input.Password),
            PhoneNumber = input.PhoneNumber.Trim(),
            Role = UserRole.User,
            CreatedById = actorId
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return new CreateUserOutput(user.Id, user.FullName, user.Email, user.PhoneNumber, user.IsActive, user.CreatedAt);
    }
}
