# BC-08 — Audio transcription

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-08-audio-transcription` |
| Depends on | BC-07 |

## Goal

`POST /api/audio/transcribe` turns a short browser recording into text locally (ffmpeg + Whisper). It never calls the chat.

## Scope

**In:**

- Spike: browser formats (webm/ogg) → ffmpeg → WAV mono 16 kHz → Whisper; write the result here.
- Use case `TranscribeAudio`; limits 60 s and 10 MB (KB §5); temp files always deleted.

**Out:** mic UI (frontend), rate limiting (BC-09).

## Acceptance criteria

- [ ] AC1 — Spanish webm recording → `{ "text": "..." }` with a reasonable transcript.
- [ ] AC2 — Over 60 s or 10 MB → 400 with a Spanish message.
- [ ] AC3 — No temp files left behind.

## Follow-ups

## Close-out
