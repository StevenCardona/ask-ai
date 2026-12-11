namespace AskAI.Infrastructure.Audio;

/// <summary>
/// Speech to text for voice dictation. An interface only because the use case is unit-tested with a fake:
/// the real implementation (<see cref="SpeechTranscriber"/>) needs the Whisper model on the GPU.
/// </summary>
public interface ISpeechTranscriber
{
    /// <summary>Reads the WAV header without transcribing. Returns null when the bytes are not a valid WAV file.</summary>
    TimeSpan? GetWaveDuration(byte[] waveBytes);

    /// <summary>
    /// Transcribes a WAV clip to Spanish text. <paramref name="previousText"/> (what was already dictated) is given to
    /// Whisper as context so consecutive phrases stay consistent. Callers must run inside the <see cref="Shared.Ai.GpuLock"/>.
    /// </summary>
    Task<string> TranscribeAsync(byte[] waveBytes, string? previousText, CancellationToken cancellationToken);
}
