using System.Diagnostics;
using AskAI.Application.Shared.Models;
using AskAI.Infrastructure.Audio;
using AskAI.Infrastructure.Shared.Ai;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Audio.UseCases.TranscribeAudio;

/// <summary>
/// Voice dictation (KB §5): turns a spoken phrase into text for the chat text box. The chat itself never receives audio.
/// The audio stays in memory, is never stored, and neither it nor the transcribed text is logged.
/// </summary>
public sealed class TranscribeAudioUseCase(
    ISpeechTranscriber speechTranscriber,
    GpuLock gpuLock,
    IOptions<AudioSettings> audioSettings,
    ILogger<TranscribeAudioUseCase> logger)
{
    public async Task<Result<TranscribeAudioOutput>> ExecuteAsync(TranscribeAudioInput input, CancellationToken cancellationToken)
    {
        var settings = audioSettings.Value;

        var validationError = Validate(input, settings);
        if (validationError is not null)
        {
            return validationError;
        }

        try
        {
            var stopwatch = Stopwatch.StartNew();
            var text = await gpuLock.RunAsync(
                async () =>
                {
                    return await speechTranscriber.TranscribeAsync(input.WaveBytes, input.PreviousText, cancellationToken);
                },
                TimeSpan.FromSeconds(settings.BusyTimeoutSeconds),
                cancellationToken);

            logger.LogInformation("Transcribed {AudioKilobytes} KB of audio in {Milliseconds} ms.", input.WaveBytes.Length / 1024, stopwatch.ElapsedMilliseconds);
            return new TranscribeAudioOutput(text);
        }
        catch (GpuBusyException)
        {
            logger.LogWarning("Transcription rejected: the GPU stayed busy for {Seconds}s.", settings.BusyTimeoutSeconds);
            return Error.Busy("audio.busy", "El dictado está ocupado en este momento. Intenta de nuevo en unos segundos.");
        }
    }

    private Error? Validate(TranscribeAudioInput input, AudioSettings settings)
    {
        if (input.WaveBytes.Length == 0)
        {
            return Error.Validation("audio.empty", "No recibimos audio.");
        }

        if (input.WaveBytes.Length > settings.MaxSizeMb * 1024L * 1024L)
        {
            return Error.Validation("audio.too_large", $"El audio supera el tamaño máximo de {settings.MaxSizeMb} MB.");
        }

        if (input.PreviousText is not null && input.PreviousText.Length > settings.MaxPreviousTextChars)
        {
            return Error.Validation("audio.previous_text_too_long", $"El texto anterior debe tener máximo {settings.MaxPreviousTextChars} caracteres.");
        }

        var duration = speechTranscriber.GetWaveDuration(input.WaveBytes);
        if (duration is null)
        {
            return Error.Validation("audio.invalid_format", "El audio debe enviarse en formato WAV.");
        }

        if (duration.Value.TotalSeconds > settings.MaxSeconds)
        {
            return Error.Validation("audio.too_long", $"El audio supera la duración máxima de {settings.MaxSeconds} segundos.");
        }

        return null;
    }
}
