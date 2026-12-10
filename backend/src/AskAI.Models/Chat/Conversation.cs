namespace AskAI.Models.Chat;

public sealed class Conversation
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Title { get; set; }

    /// <summary>Free-form JSON object chosen by the client, as JSON text (stored as jsonb).</summary>
    public string? Tags { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
