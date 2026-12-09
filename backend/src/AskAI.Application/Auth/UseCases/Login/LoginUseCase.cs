using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Auth.UseCases.Login;

public sealed class LoginUseCase(AppDbContext db)
{
    public async Task<Result<LoginOutput>> ExecuteAsync(LoginInput input, CancellationToken ct)
    {
        var email = UserFields.NormalizeEmail(input.Email);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);

        // Same message for every failure: never reveal whether the email exists or the account is inactive.
        if (user is null || !user.IsActive || !PasswordHasher.Verify(input.Password, user.PasswordHash))
        {
            return Error.Unauthorized("auth.invalid_credentials", "Correo o contraseña incorrectos.");
        }

        return new LoginOutput(user.Id, user.FullName, user.Email, user.Role);
    }
}
