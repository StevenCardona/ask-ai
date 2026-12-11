namespace AskAI.Application.Audio.UseCases.TranscribeAudio;

/// <param name="WaveBytes">One phrase (or the whole dictation) as a WAV file, kept in memory only.</param>
/// <param name="PreviousText">Text already dictated in the text box, used as context for consistent phrases.</param>
public sealed record TranscribeAudioInput(byte[] WaveBytes, string? PreviousText);
