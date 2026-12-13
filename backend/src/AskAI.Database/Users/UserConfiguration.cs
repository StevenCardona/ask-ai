using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AskAI.Database.Users;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(user => user.FullName).HasMaxLength(150);
        builder.Property(user => user.Email).HasMaxLength(256);
        builder.Property(user => user.PasswordHash).HasMaxLength(256);
        builder.Property(user => user.PhoneNumber).HasMaxLength(30);
        builder.Property(user => user.Role).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(user => user.Email).IsUnique();

        builder.HasOne<User>().WithMany().HasForeignKey(user => user.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(user => user.UpdatedById).OnDelete(DeleteBehavior.Restrict);
    }
}
