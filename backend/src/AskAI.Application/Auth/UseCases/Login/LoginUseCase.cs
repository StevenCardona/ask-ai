using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Auth.UseCases.Login;

/// <summary>
/// Checks the credentials. Every failure returns the same message, so nobody can learn whether an email exists,
/// whether the account is inactive or whether it is locked (OWASP A07). After too many wrong passwords in a row
/// the account is locked for a while, even for the right password.
/// </summary>
public sealed class LoginUseCase(AppDbContext dbContext, IOptions<SecuritySettings> securitySettings, ILogger<LoginUseCase> logger)
{
    public async Task<Result<LoginOutput>> ExecuteAsync(LoginInput input, CancellationToken cancellationToken)
    {
        var normalizedEmail = UserFields.NormalizeEmail(input.Email);
        var maskedEmail = SensitiveData.MaskEmail(normalizedEmail);
        var user = await dbContext.Users.FirstOrDefaultAsync(candidate => candidate.Email == normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive)
        {
            logger.LogWarning("Failed login for {MaskedEmail}: unknown or inactive account.", maskedEmail);
            return InvalidCredentials();
        }

        var now = DateTime.UtcNow;
        if (user.LockoutEndsAt > now)
        {
            logger.LogWarning("Failed login for {MaskedEmail}: account locked until {LockoutEndsAt:u}.", maskedEmail, user.LockoutEndsAt);
            return InvalidCredentials();
        }

        if (!PasswordHasher.Verify(input.Password, user.PasswordHash))
        {
            await RegisterWrongPasswordAsync(user, maskedEmail, now, cancellationToken);
            return InvalidCredentials();
        }

        if (user.FailedLoginCount > 0 || user.LockoutEndsAt is not null)
        {
            user.FailedLoginCount = 0;
            user.LockoutEndsAt = null;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return new LoginOutput(user.Id, user.FullName, user.Email, user.Role);
    }

    private async Task RegisterWrongPasswordAsync(User user, string maskedEmail, DateTime now, CancellationToken cancellationToken)
    {
        var settings = securitySettings.Value;
        user.FailedLoginCount++;

        if (user.FailedLoginCount >= settings.LockoutFailedAttempts)
        {
            user.FailedLoginCount = 0;
            user.LockoutEndsAt = now.AddMinutes(settings.LockoutMinutes);
            logger.LogWarning(
                "Account {MaskedEmail} locked for {LockoutMinutes} minutes after {Attempts} wrong passwords.",
                maskedEmail,
                settings.LockoutMinutes,
                settings.LockoutFailedAttempts);
        }
        else
        {
            logger.LogWarning("Failed login for {MaskedEmail}: wrong password ({Attempts} in a row).", maskedEmail, user.FailedLoginCount);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Error InvalidCredentials()
    {
        return Error.Unauthorized("auth.invalid_credentials", "Correo o contraseña incorrectos.");
    }
}
