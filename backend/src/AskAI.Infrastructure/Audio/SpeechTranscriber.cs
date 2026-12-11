using AskAI.Infrastructure.Shared.Ai;
using LMKit.Media.Audio;
using LMKit.Speech;

namespace AskAI.Infrastructure.Audio;

/// <summary>
/// LM-Kit Whisper speech-to-text in Spanish (whisper-small on the GPU: 0.2–0.65 s for 3–18 s of audio).
/// The audio is read from memory and never written to disk. LM-Kit resamples any WAV to mono 16 kHz itself.
/// </summary>
public sealed class SpeechTranscriber(AiModels aiModels) : ISpeechTranscriber
{
    private const string Language = "es";

    public TimeSpan? GetWaveDuration(byte[] waveBytes)
    {
        if (!WaveFile.IsValidWaveFile(waveBytes))
        {
            return null;
        }

        using var waveFile = new WaveFile(waveBytes);
        return waveFile.Duration;
    }

    public async Task<string> TranscribeAsync(byte[] waveBytes, string? previousText, CancellationToken cancellationToken)
    {
        using var waveFile = new WaveFile(waveBytes);

        var speechToText = new SpeechToText(aiModels.SpeechModel)
        {
            // Whisper tends to invent text ("Gracias por ver…") on silence or noise; these two settings prevent it.
            SuppressHallucinations = true,
            EnableVoiceActivityDetection = true,
            Prompt = previousText ?? string.Empty
        };

        var transcription = await speechToText.TranscribeAsync(waveFile, Language, cancellationToken);
        return transcription.Text.Trim();
    }
}
