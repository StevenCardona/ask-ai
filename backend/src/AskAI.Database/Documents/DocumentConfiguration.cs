using AskAI.Models.Documents;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AskAI.Database.Documents;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.Property(document => document.FileName).HasMaxLength(255);
        builder.Property(document => document.Sha256).HasMaxLength(64).IsFixedLength();
        builder.Property(document => document.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(document => document.Sha256).IsUnique();

        builder.HasOne<User>().WithMany().HasForeignKey(document => document.UploadedById).OnDelete(DeleteBehavior.Restrict);
    }
}
