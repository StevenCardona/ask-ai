namespace AskAI.Models.Chat;

public sealed class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public MessageRole Role { get; set; }
    public required string Content { get; set; }
    public int? DurationMs { get; set; }
    public double? TopScore { get; set; }

    /// <summary>Sources used for the answer, as JSON (stored as jsonb).</summary>
    public string? SourcesJson { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
