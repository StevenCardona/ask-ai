using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Auth.UseCases.Login;

public sealed class LoginUseCase(AppDbContext dbContext)
{
    public async Task<Result<LoginOutput>> ExecuteAsync(LoginInput input, CancellationToken cancellationToken)
    {
        var normalizedEmail = UserFields.NormalizeEmail(input.Email);
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Email == normalizedEmail, cancellationToken);

        // Same message for every failure: never reveal whether the email exists or the account is inactive.
        if (user is null || !user.IsActive || !PasswordHasher.Verify(input.Password, user.PasswordHash))
        {
            return Error.Unauthorized("auth.invalid_credentials", "Correo o contraseña incorrectos.");
        }

        return new LoginOutput(user.Id, user.FullName, user.Email, user.Role);
    }
}
