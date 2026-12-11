# FE-06 — Voice dictation

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/fe-06-voice-dictation` |
| Depends on | FE-05 |

## Goal

The person taps the microphone in the composer, sees "Escuchando…" with a level animation, speaks, and the text appears in the box phrase by phrase after each short pause. They review, edit and send it as a normal text question. Audio never reaches the chat and nothing leaves the computer except to our API.

## Scope

**In:** Web Audio API capture (`getUserMedia`), level meter, phrase cut on ~0.7 s of silence, WAV encoder (mono 16 kHz PCM, Vitest), `POST /api/audio/transcribe` with `audio` + `previousText` (composer text, last 500 chars), append `text` with a space (`""` → nothing), `503 audio.busy` → keep the clip and retry after a few seconds, `400 audio.*`/`429` show `detail`, stop button, permission denied message. Confirm `whisper-small` quality with real microphone recordings (open item from BC-11).

**Out:** browser speech APIs (forbidden: they send audio to the cloud); sending audio to `/api/chat`; storing audio.

## Endpoints

`POST /api/audio/transcribe` ([api-reference §4.6](../../context/bc/api-reference.md#46-voice-dictation)).

## Acceptance criteria (draft)

- [ ] AC1 — Speaking two phrases with a pause fills the box with both, in order, while still listening.
- [ ] AC2 — During a scanned-PDF upload, `audio.busy` clips are retried and not lost.
- [ ] AC3 — WAV encoder and silence-cut tests green; no Web Speech API in the code.
- [ ] AC4 — Whisper quality with real microphone noted in the Close-out (keep `whisper-small` or propose a change).

## Follow-ups

## Close-out
