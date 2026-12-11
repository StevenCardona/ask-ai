namespace AskAI.Application.Audio.UseCases.TranscribeAudio;

/// <param name="Text">Transcribed Spanish text; empty when the clip had no speech.</param>
public sealed record TranscribeAudioOutput(string Text);
