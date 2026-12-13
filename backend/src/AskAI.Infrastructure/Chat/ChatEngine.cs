using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using AskAI.Infrastructure.Shared.Ai;
using LMKit.TextGeneration;
using LMKit.TextGeneration.Chat;
using LMKit.TextGeneration.Sampling;
using Microsoft.Extensions.Options;

namespace AskAI.Infrastructure.Chat;

/// <summary>
/// Chat model calls with greedy decoding and reasoning off (fast and repeatable; the model's own reasoning was measured
/// in BC-12: too slow and it rarely finishes on this GPU). Every prompt comes from
/// <see cref="AssistantSettings"/> (assistant.json); this class only fills the templates.
/// </summary>
public sealed partial class ChatEngine(AiModels aiModels, IOptionsMonitor<AssistantSettings> assistantSettings) : IChatEngine
{
    /// <summary>
    /// Room for the prompt (rules, history, TopK fragments and a 1,000-character question). The context window is this
    /// plus the completion limit (LM-Kit's default window of 2,048 tokens is too small for a full prompt plus a longer answer).
    /// </summary>
    private const int PromptTokenAllowance = 4096;

    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-CO");

    public async Task<string> RewriteQuestionAsync(string question, IReadOnlyList<ChatTurn> history, CancellationToken cancellationToken)
    {
        var settings = assistantSettings.CurrentValue;
        var input = settings.RewriteInputTemplate
            .Replace("{History}", FormatHistory(history, settings))
            .Replace("{Question}", RemovePromptDelimiters(question));

        var conversation = CreateConversation(settings.RewriteSystemPrompt, settings.Generation.MaxRewriteTokens);
        var result = await conversation.SubmitAsync(input, cancellationToken);

        var rewrittenQuestion = result.Completion.Trim();
        if (string.IsNullOrWhiteSpace(rewrittenQuestion))
        {
            return question;
        }

        return rewrittenQuestion;
    }

    public async Task<string> GenerateAnswerAsync(
        string question,
        IReadOnlyList<string> contextFragments,
        IReadOnlyList<ChatTurn> history,
        Func<string, Task> onTextChunk,
        CancellationToken cancellationToken)
    {
        var settings = assistantSettings.CurrentValue;
        var systemPrompt = settings.SystemPrompt
            .Replace("{Tone}", settings.Tone)
            .Replace("{Style}", settings.Style)
            .Replace("{NoAnswerMessage}", settings.NoAnswerMessage)
            .Replace("{Today}", FormatToday(settings.TimeZone));

        var context = string.Join(
            "\n",
            contextFragments.Select(fragment =>
            {
                return settings.ContextFragmentTemplate.Replace("{Text}", RemovePromptDelimiters(fragment));
            }));

        var input = settings.AnswerInputTemplate
            .Replace("{History}", FormatHistory(history, settings))
            .Replace("{Context}", context)
            .Replace("{Question}", RemovePromptDelimiters(question));

        var conversation = CreateConversation(systemPrompt, settings.Generation.MaxAnswerTokens);

        // LM-Kit raises an event per generated piece of text; a channel hands the pieces to the async caller in order.
        var textChunks = Channel.CreateUnbounded<string>();
        conversation.AfterTextCompletion += (sender, textCompletion) =>
        {
            if (textCompletion.SegmentType == TextSegmentType.UserVisible)
            {
                textChunks.Writer.TryWrite(textCompletion.Text);
            }
        };

        var forwardTask = ForwardTextChunksAsync(textChunks.Reader, onTextChunk, cancellationToken);
        try
        {
            var result = await conversation.SubmitAsync(input, cancellationToken);
            return result.Completion.Trim();
        }
        finally
        {
            textChunks.Writer.TryComplete();
            await forwardTask;
        }
    }

    private SingleTurnConversation CreateConversation(string systemPrompt, int maximumCompletionTokens)
    {
        return new SingleTurnConversation(aiModels.ChatModel)
        {
            SystemPrompt = systemPrompt,
            SamplingMode = new GreedyDecoding(),
            ReasoningLevel = ReasoningLevel.None,
            MaximumCompletionTokens = maximumCompletionTokens,
            MaximumContextLength = PromptTokenAllowance + maximumCompletionTokens
        };
    }

    /// <summary>Today in the company's time zone, in Spanish with the weekday, so the model can calculate dates from it.</summary>
    private static string FormatToday(string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);
        return today.ToString("dddd d 'de' MMMM 'de' yyyy", SpanishCulture);
    }

    private static async Task ForwardTextChunksAsync(ChannelReader<string> textChunks, Func<string, Task> onTextChunk, CancellationToken cancellationToken)
    {
        await foreach (var textChunk in textChunks.ReadAllAsync(cancellationToken))
        {
            await onTextChunk(textChunk);
        }
    }

    private static string FormatHistory(IReadOnlyList<ChatTurn> history, AssistantSettings settings)
    {
        return string.Join(
            "\n",
            history.Select(turn =>
            {
                return settings.HistoryTurnTemplate
                    .Replace("{Question}", RemovePromptDelimiters(turn.Question))
                    .Replace("{Answer}", RemovePromptDelimiters(turn.Answer));
            }));
    }

    /// <summary>
    /// OWASP LLM01: user text, history and document fragments must not be able to close or open the prompt sections
    /// (&lt;context&gt;, &lt;conversation&gt;), so look-alike tags are removed before they reach the model.
    /// </summary>
    private static string RemovePromptDelimiters(string text)
    {
        return PromptDelimiterPattern().Replace(text, string.Empty);
    }

    [GeneratedRegex(@"<\s*/?\s*(context|conversation)\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex PromptDelimiterPattern();
}
