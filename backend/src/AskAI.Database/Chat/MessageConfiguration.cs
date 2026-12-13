using AskAI.Models.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AskAI.Database.Chat;

internal sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.Property(message => message.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(message => message.SourcesJson).HasColumnType("jsonb");

        builder.HasIndex(message => message.ConversationId);

        builder.HasOne<Conversation>().WithMany().HasForeignKey(message => message.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}
