using AskAI.Database;
using AskAI.Database.Users;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Tests.Shared;

/// <summary>A fresh in-memory database per test, with helpers to add users.</summary>
internal static class TestDb
{
    public const string Password = "Secret#123";

    public static AppDbContext Create() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    public static User AddUser(this AppDbContext db, UserRole role = UserRole.User, string email = "user@test.dev", bool isActive = true)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Test User",
            Email = email,
            PasswordHash = PasswordHasher.Hash(Password),
            PhoneNumber = "3000000000",
            Role = role,
            IsActive = isActive
        };

        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }
}
