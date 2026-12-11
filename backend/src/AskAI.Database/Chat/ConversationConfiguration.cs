using System.Text.Json;
using AskAI.Models.Chat;
using AskAI.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AskAI.Database.Chat;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.Property(conversation => conversation.Title).HasMaxLength(200);

        // Tags are a list of strings stored as a jsonb array.
        var tagsComparer = new ValueComparer<List<string>>(
            (leftTags, rightTags) => leftTags!.SequenceEqual(rightTags!),
            tags => tags.Aggregate(0, (hash, tag) => HashCode.Combine(hash, tag.GetHashCode())),
            tags => tags.ToList());

        builder.Property(conversation => conversation.Tags)
            .HasColumnType("jsonb")
            .HasConversion(
                tags => JsonSerializer.Serialize(tags, JsonSerializerOptions.Default),
                json => JsonSerializer.Deserialize<List<string>>(json, JsonSerializerOptions.Default) ?? new List<string>(),
                tagsComparer);

        builder.HasIndex(conversation => conversation.UserId);

        builder.HasOne<User>().WithMany().HasForeignKey(conversation => conversation.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
