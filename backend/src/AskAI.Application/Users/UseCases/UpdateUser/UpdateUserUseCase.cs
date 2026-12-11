using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Users.UseCases.UpdateUser;

/// <summary>Edits a portal user's name, email and phone, and its password only when a new one is sent.</summary>
public sealed class UpdateUserUseCase(AppDbContext dbContext, IOptions<SecuritySettings> securitySettings)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid userId, UpdateUserInput input, CancellationToken cancellationToken)
    {
        var normalizedEmail = UserFields.NormalizeEmail(input.Email);

        var validationError = UserFields.Validate(input.FullName, normalizedEmail, input.PhoneNumber, input.Password, securitySettings.Value.MinPasswordLength);
        if (validationError is not null)
        {
            return validationError;
        }

        var userResult = await dbContext.FindForManagementAsync(userId, cancellationToken);
        if (!userResult.IsSuccess)
        {
            return userResult.Error!;
        }

        var emailUsedByAnotherUser = await dbContext.Users.AnyAsync(
            existingUser => existingUser.Email == normalizedEmail && existingUser.Id != userId,
            cancellationToken);
        if (emailUsedByAnotherUser)
        {
            return Error.Conflict("user.email_taken", "Ya existe un usuario con ese correo.");
        }

        var user = userResult.Value;
        user.FullName = input.FullName.Trim();
        user.Email = normalizedEmail;
        user.PhoneNumber = input.PhoneNumber.Trim();
        user.UpdatedById = actorId;

        if (input.Password is not null)
        {
            user.PasswordHash = PasswordHasher.Hash(input.Password);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
