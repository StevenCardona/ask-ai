# FE-06 — Voice dictation

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/fe-06-voice-dictation` |
| Depends on | FE-05 |

## Goal

The person taps the microphone in the composer, sees "Escuchando…" with a level animation, speaks, and the text appears in the box phrase by phrase after each short pause. They review, edit and send it as a normal text question. Audio never reaches the chat and nothing leaves the computer except to our API.

## Screen

```text
  ▮▮▮▯▯ Escuchando…   (· Transcribiendo… while a phrase is on its way)
  ┌───────────────────────────────────────────────────────────┐
  │ ¿Cuántos días de vacaciones tengo al año?   🎙(red)  41/1000 ➤ │
  └───────────────────────────────────────────────────────────┘
Tap the mic again to stop listening; phrases already captured still arrive.
```

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `audioApi` | `audio/apis/` | `transcribe(wav, previousText)` → `{ text }` (multipart through `httpClient`) |
| Models | `audio/models/` | `Transcription`, phrase settings |
| Utils | `audio/utils/` | `encodeWav` (PCM 16-bit mono), `downsample` (to 16 kHz), `rms`, `updatePhraseDetector` (speech start, end after ~0.7 s of silence, ignore clicks shorter than ~0.25 s, cut at 55 s) (+ Vitest) |
| Hooks | `audio/hooks/` | `useTranscribe` (mutation); `useDictation` (microphone with the Web Audio API, level, phrase capture with a short pre-roll, one-at-a-time queue so phrases keep their order, `previousText` = last 500 chars of the box, `503 audio.busy` → keep the clip and retry after 3 s, other errors → `detail`, permission denied → message, stop and release the mic on leave) |
| `MicButton`, `DictationStatus` | `audio/components/` | Mic toggle (red + pulse while listening, spinner while the last phrases arrive) and the "Escuchando…" line with 5 level bars |
| `Composer` | `chat/components/` | `micButton` slot (composition), so the chat stays unaware of audio details |
| `ChatPage` | `chat/` | Wires dictation to the composer text (append with a space) |

**Out:** browser speech APIs (forbidden: they send audio to the cloud); sending audio to `/api/chat`; storing audio; choosing the microphone device; auto-send after dictation.

## Endpoints

`POST /api/audio/transcribe` ([api-reference §4.6](../../context/bc/api-reference.md#46-voice-dictation)).

## Decisions

| Decision | Reason |
| --- | --- |
| Capture with `ScriptProcessorNode` | Gives raw samples in one file without a separate worklet module; enough for short phrases. Swap for an `AudioWorklet` only if it causes trouble |
| Phrase detection = fixed energy threshold + 0.7 s silence (pure function) | Simple, testable; matches the KB ("tras cada pausa corta") |
| WAV encoded in the browser (mono 16 kHz PCM) | api-reference §4.6; no ffmpeg, no extra package |
| Phrases sent one at a time | `previousText` must include the previous phrase, and the text must arrive in order |
| Browser check with a synthetic voice (Windows "Helena", es-ES) as fake microphone | Repeatable end-to-end proof; the real-microphone quality check is the user's (BC-11 open item) |

## Tasks

- [ ] 1. `encodeWav`, `downsample`, `rms`, `updatePhraseDetector` + tests.
- [ ] 2. `audioApi`, `useTranscribe`, `useDictation`.
- [ ] 3. `MicButton`, `DictationStatus`; composer slot; wire in `ChatPage`.
- [ ] 4. Browser check with a fake microphone (synthetic Spanish speech) against the API; docs; Close-out.

## Acceptance criteria

- [ ] AC1 — Speaking two phrases with a pause fills the box with both, in order, while still listening; tapping the mic again stops listening.
- [ ] AC2 — `audio.busy` clips are retried and not lost (unit-tested queue rule; on screen if reproducible).
- [ ] AC3 — WAV encoder, downsample and phrase detector tests green; no Web Speech API in the code (grep); mic permission denied shows a message.
- [ ] AC4 — Whisper quality with a real microphone: left to the user (noted in the Close-out).
- [ ] AC5 — build, lint, tests, audit green; copy only in `es.ts`; same layers as the other modules.

## Follow-ups

## Close-out
