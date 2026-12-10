using AskAI.Database;
using AskAI.Database.Users;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Application.Tests.Shared;

/// <summary>A fresh in-memory database per test, with a helper to add users.</summary>
internal static class TestDb
{
    public const string Password = "Secret#123";

    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    public static User AddUser(this AppDbContext dbContext, UserRole role = UserRole.User, string email = "user@test.dev", bool isActive = true)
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

        dbContext.Users.Add(user);
        dbContext.SaveChanges();
        return user;
    }
}
