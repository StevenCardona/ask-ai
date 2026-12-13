using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AskAI.Database.Users;

/// <summary>Demo user data read from configuration (<c>Seed:Admin</c>, <c>Seed:User</c>).</summary>
public sealed record SeedUser(string FullName, string Email, string Password, string PhoneNumber);

/// <summary>Creates the demo admin and demo user if their email does not exist yet. Safe to run on every startup.</summary>
public sealed class UserSeeder(AppDbContext dbContext, ILogger<UserSeeder> logger)
{
    public async Task SeedAsync(SeedUser? adminSeed, SeedUser? userSeed, CancellationToken cancellationToken = default)
    {
        await AddIfMissingAsync(adminSeed, UserRole.Admin, cancellationToken);
        await AddIfMissingAsync(userSeed, UserRole.User, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task AddIfMissingAsync(SeedUser? seedUser, UserRole role, CancellationToken cancellationToken)
    {
        if (seedUser is null)
        {
            logger.LogWarning("Seed {Role} user is not configured; skipping.", role);
            return;
        }

        var normalizedEmail = seedUser.Email.Trim().ToLowerInvariant();
        var emailAlreadyExists = await dbContext.Users.AnyAsync(existingUser => existingUser.Email == normalizedEmail, cancellationToken);

        if (emailAlreadyExists)
        {
            return;
        }

        dbContext.Users.Add(new User
        {
            FullName = seedUser.FullName,
            Email = normalizedEmail,
            PasswordHash = PasswordHasher.Hash(seedUser.Password),
            PhoneNumber = seedUser.PhoneNumber,
            Role = role
        });

        logger.LogInformation("Seeded {Role} user {Email}.", role, normalizedEmail);
    }
}
