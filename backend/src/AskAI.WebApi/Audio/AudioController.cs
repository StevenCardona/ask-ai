using AskAI.Application.Audio.UseCases.TranscribeAudio;
using AskAI.WebApi.Shared;
using AskAI.WebApi.Shared.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AskAI.WebApi.Audio;

/// <summary>Voice dictation: audio in, text out for the chat text box. Any authenticated user.</summary>
[Route("api/audio")]
public sealed class AudioController(TranscribeAudioUseCase transcribeAudioUseCase) : ApiController
{
    /// <summary>
    /// Transcribes one phrase (or a whole dictation) sent as a WAV file in the multipart field "audio".
    /// "previousText" is the text already dictated, used as context so phrases stay consistent.
    /// </summary>
    [HttpPost("transcribe")]
    [EnableRateLimiting(RateLimiting.TranscribePolicy)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Transcribe(IFormFile audio, [FromForm] string? previousText, CancellationToken cancellationToken)
    {
        // The body limit for this route already caps the size; the bytes stay in memory and are never written to disk.
        using var audioBuffer = new MemoryStream();
        await audio.CopyToAsync(audioBuffer, cancellationToken);

        var transcriptionResult = await transcribeAudioUseCase.ExecuteAsync(
            new TranscribeAudioInput(audioBuffer.ToArray(), previousText),
            cancellationToken);

        return FromResult(transcriptionResult);
    }
}
