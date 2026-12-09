using System.Text.Json;

namespace AskAI.Models.Chat;

public sealed class Conversation
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Title { get; set; }

    /// <summary>Free-form JSON object chosen by the client (stored as jsonb).</summary>
    public JsonDocument? Tags { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
