using AskAI.Models.Chat;
using AskAI.Models.Documents;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AskAI.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users
    {
        get { return Set<User>(); }
    }

    public DbSet<Document> Documents
    {
        get { return Set<Document>(); }
    }

    public DbSet<Conversation> Conversations
    {
        get { return Set<Conversation>(); }
    }

    public DbSet<Message> Messages
    {
        get { return Set<Message>(); }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Audit: creation time is set by the entity; who created/updated is set by the use case.
        // Login bookkeeping (failed attempts, lockout) is not an edit of the user, so it does not touch UpdatedAt.
        var modifiedUserEntries = ChangeTracker.Entries<User>().Where(entry => entry.State == EntityState.Modified);

        foreach (var modifiedUserEntry in modifiedUserEntries)
        {
            var onlyLoginBookkeepingChanged = modifiedUserEntry.Properties
                .Where(property => property.IsModified)
                .All(property => property.Metadata.Name is nameof(User.FailedLoginCount) or nameof(User.LockoutEndsAt));

            if (!onlyLoginBookkeepingChanged)
            {
                modifiedUserEntry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
