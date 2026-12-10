using AskAI.Application.Shared.Helpers;
using AskAI.Application.Shared.Models;
using AskAI.Database;

namespace AskAI.Application.Chat.UseCases.UpdateConversation;

/// <summary>Renames one of the caller's conversations and sets its tags (to group and filter the history).</summary>
public sealed class UpdateConversationUseCase(AppDbContext dbContext)
{
    private const int MaxTitleLength = 200;
    private const int MaxTags = 10;
    private const int MaxTagLength = 30;

    public async Task<Result> ExecuteAsync(Guid actorId, Guid conversationId, UpdateConversationInput input, CancellationToken cancellationToken)
    {
        var title = input.Title?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > MaxTitleLength)
        {
            return Error.Validation("conversation.invalid_title", $"El nombre del chat es obligatorio y debe tener máximo {MaxTitleLength} caracteres.");
        }

        var tags = (input.Tags ?? [])
            .Select(tag => tag?.Trim() ?? string.Empty)
            .Where(tag => tag.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (tags.Count > MaxTags || tags.Any(tag => tag.Length > MaxTagLength))
        {
            return Error.Validation("conversation.invalid_tags", $"Puedes usar máximo {MaxTags} etiquetas de hasta {MaxTagLength} caracteres.");
        }

        var conversationResult = await dbContext.FindOwnedAsync(actorId, conversationId, cancellationToken);
        if (!conversationResult.IsSuccess)
        {
            return conversationResult.Error!;
        }

        var conversation = conversationResult.Value;
        conversation.Title = title;
        conversation.Tags = tags;
        conversation.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
