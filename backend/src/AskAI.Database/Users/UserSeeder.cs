using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AskAI.Database.Users;

/// <summary>Demo user data read from configuration (<c>Seed:Admin</c>, <c>Seed:User</c>).</summary>
public sealed record SeedUser(string FullName, string Email, string Password, string PhoneNumber);

/// <summary>Creates the demo admin and demo user if their email does not exist yet. Safe to run on every startup.</summary>
public sealed class UserSeeder(AppDbContext db, ILogger<UserSeeder> logger)
{
    public async Task SeedAsync(SeedUser? admin, SeedUser? user, CancellationToken ct = default)
    {
        await AddIfMissingAsync(admin, UserRole.Admin, ct);
        await AddIfMissingAsync(user, UserRole.User, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task AddIfMissingAsync(SeedUser? seed, UserRole role, CancellationToken ct)
    {
        if (seed is null)
        {
            logger.LogWarning("Seed {Role} user is not configured; skipping.", role);
            return;
        }

        var email = seed.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
        {
            return;
        }

        db.Users.Add(new User
        {
            FullName = seed.FullName,
            Email = email,
            PasswordHash = PasswordHasher.Hash(seed.Password),
            PhoneNumber = seed.PhoneNumber,
            Role = role
        });

        logger.LogInformation("Seeded {Role} user {Email}.", role, email);
    }
}
