using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Users.UseCases.CreateUser;

/// <summary>Creates a portal user. The role is always <see cref="UserRole.User"/>: admins are never created through the API.</summary>
public sealed class CreateUserUseCase(AppDbContext dbContext, IOptions<SecuritySettings> securitySettings)
{
    public async Task<Result<CreateUserOutput>> ExecuteAsync(Guid actorId, CreateUserInput input, CancellationToken cancellationToken)
    {
        var normalizedEmail = UserFields.NormalizeEmail(input.Email);

        var validationError = UserFields.Validate(input.FullName, normalizedEmail, input.PhoneNumber, input.Password, securitySettings.Value.MinPasswordLength);
        if (validationError is not null)
        {
            return validationError;
        }

        var emailAlreadyExists = await dbContext.Users.AnyAsync(existingUser => existingUser.Email == normalizedEmail, cancellationToken);
        if (emailAlreadyExists)
        {
            return Error.Conflict("user.email_taken", "Ya existe un usuario con ese correo.");
        }

        var newUser = new User
        {
            FullName = input.FullName.Trim(),
            Email = normalizedEmail,
            PasswordHash = PasswordHasher.Hash(input.Password),
            PhoneNumber = input.PhoneNumber.Trim(),
            Role = UserRole.User,
            CreatedById = actorId
        };

        dbContext.Users.Add(newUser);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateUserOutput(newUser.Id, newUser.FullName, newUser.Email, newUser.PhoneNumber, newUser.IsActive, newUser.CreatedAt);
    }
}
