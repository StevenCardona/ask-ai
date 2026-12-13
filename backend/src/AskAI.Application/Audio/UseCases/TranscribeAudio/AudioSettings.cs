namespace AskAI.Application.Audio.UseCases.TranscribeAudio;

/// <summary>Configuration section "Audio" (voice dictation limits, KB §5).</summary>
public sealed class AudioSettings
{
    public int MaxSeconds { get; set; } = 60;
    public int MaxSizeMb { get; set; } = 10;

    /// <summary>Context sent back by the frontend (text already dictated); longer text is rejected.</summary>
    public int MaxPreviousTextChars { get; set; } = 500;

    /// <summary>Dictation must not hang: if an upload holds the GPU longer than this, the request answers "busy".</summary>
    public int BusyTimeoutSeconds { get; set; } = 5;
}
