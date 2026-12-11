namespace AskAI.Models.Chat;

public sealed class Conversation
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Title { get; set; }

    /// <summary>Labels the user gives the chat to group and filter the history (stored as a jsonb array).</summary>
    public List<string> Tags { get; set; } = [];

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Last activity (new message, rename, tags), used to order the history.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
