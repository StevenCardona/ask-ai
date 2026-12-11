using AskAI.Application.Audio.UseCases.TranscribeAudio;
using AskAI.Application.Shared.Models;
using AskAI.Infrastructure.Audio;
using AskAI.Infrastructure.Shared.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AskAI.Application.Tests.Audio;

public sealed class TranscribeAudioUseCaseTests : IDisposable
{
    private static readonly byte[] ValidWave = [1, 2, 3, 4];

    private readonly FakeSpeechTranscriber _speechTranscriber = new();
    private readonly GpuLock _gpuLock = new();
    private readonly AudioSettings _settings = new() { MaxSeconds = 60, MaxSizeMb = 1, MaxPreviousTextChars = 20, BusyTimeoutSeconds = 0 };

    public void Dispose()
    {
        _gpuLock.Dispose();
    }

    [Fact]
    public async Task A_valid_clip_is_transcribed_with_the_previous_text_as_context()
    {
        var transcriptionResult = await TranscribeAsync(new TranscribeAudioInput(ValidWave, "Hola,"));

        Assert.Equal("¿cuántos días de vacaciones tengo?", transcriptionResult.Value.Text);
        Assert.Equal("Hola,", _speechTranscriber.ReceivedPreviousText);
    }

    [Fact]
    public async Task Invalid_audio_is_rejected_before_transcribing()
    {
        var emptyResult = await TranscribeAsync(new TranscribeAudioInput([], null));
        var tooLargeResult = await TranscribeAsync(new TranscribeAudioInput(new byte[(1024 * 1024) + 1], null));
        var longPreviousTextResult = await TranscribeAsync(new TranscribeAudioInput(ValidWave, new string('a', 21)));

        _speechTranscriber.WaveDuration = null;
        var notWaveResult = await TranscribeAsync(new TranscribeAudioInput(ValidWave, null));

        _speechTranscriber.WaveDuration = TimeSpan.FromSeconds(61);
        var tooLongResult = await TranscribeAsync(new TranscribeAudioInput(ValidWave, null));

        Assert.Equal("audio.empty", emptyResult.Error!.Code);
        Assert.Equal("audio.too_large", tooLargeResult.Error!.Code);
        Assert.Equal("audio.previous_text_too_long", longPreviousTextResult.Error!.Code);
        Assert.Equal("audio.invalid_format", notWaveResult.Error!.Code);
        Assert.Equal("audio.too_long", tooLongResult.Error!.Code);
        Assert.Equal(0, _speechTranscriber.TranscribeCalls);
    }

    [Fact]
    public async Task Silence_returns_empty_text()
    {
        _speechTranscriber.Text = string.Empty;

        var transcriptionResult = await TranscribeAsync(new TranscribeAudioInput(ValidWave, null));

        Assert.True(transcriptionResult.IsSuccess);
        Assert.Equal(string.Empty, transcriptionResult.Value.Text);
    }

    [Fact]
    public async Task While_the_gpu_is_busy_the_request_answers_busy()
    {
        using var releaseGpu = new SemaphoreSlim(0);
        var uploadHoldingTheGpu = _gpuLock.RunAsync(
            async () =>
            {
                await releaseGpu.WaitAsync();
                return true;
            },
            CancellationToken.None);

        var transcriptionResult = await TranscribeAsync(new TranscribeAudioInput(ValidWave, null));
        releaseGpu.Release();
        await uploadHoldingTheGpu;

        Assert.Equal(ErrorType.Busy, transcriptionResult.Error!.Type);
        Assert.Equal("audio.busy", transcriptionResult.Error.Code);
    }

    private async Task<Result<TranscribeAudioOutput>> TranscribeAsync(TranscribeAudioInput input)
    {
        var useCase = new TranscribeAudioUseCase(_speechTranscriber, _gpuLock, Options.Create(_settings), NullLogger<TranscribeAudioUseCase>.Instance);
        return await useCase.ExecuteAsync(input, CancellationToken.None);
    }

    private sealed class FakeSpeechTranscriber : ISpeechTranscriber
    {
        public TimeSpan? WaveDuration { get; set; } = TimeSpan.FromSeconds(3);
        public string Text { get; set; } = "¿cuántos días de vacaciones tengo?";
        public string? ReceivedPreviousText { get; private set; }
        public int TranscribeCalls { get; private set; }

        public TimeSpan? GetWaveDuration(byte[] waveBytes)
        {
            return WaveDuration;
        }

        public Task<string> TranscribeAsync(byte[] waveBytes, string? previousText, CancellationToken cancellationToken)
        {
            TranscribeCalls++;
            ReceivedPreviousText = previousText;
            return Task.FromResult(Text);
        }
    }
}
