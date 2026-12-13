# FE-06 — Voice dictation

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/fe-06-voice-dictation` |
| Depends on | FE-05 |

## Goal

The person taps the microphone in the composer, sees "Escuchando…" with a level animation, speaks, and the text appears in the box phrase by phrase after each short pause. They review, edit and send it as a normal text question. Audio never reaches the chat and nothing leaves the computer except to our API.

## Screen (user decisions)

```text
  ┌──────────────────────────────────────────────────────────────────┐
  │ Escribe tu pregunta aquí…      ▁▃▆▃▁ Escuchando…  🎙(blue)  0/1000 ➤(off) │
  └──────────────────────────────────────────────────────────────────┘
After letting go:                 • • • Transcribiendo…  🎙        ➤(off)
```

**Push to talk:** hold Ctrl+D (Cmd+D) or hold the mic (mouse, touch, Space/Enter on the button) to listen; letting go stops and the last phrase is written. Send stays disabled until the dictation is over.

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `audioApi` | `audio/apis/` | `transcribe(wav, previousText)` → `{ text }` (multipart through `httpClient`) |
| Models | `audio/models/` | `Transcription`, phrase settings |
| Utils | `audio/utils/` | `encodeWav` (PCM 16-bit mono), `downsample` (to 16 kHz), `rms`, `updatePhraseDetector` (speech start, end after ~0.7 s of silence, ignore clicks shorter than ~0.25 s, cut at 55 s) (+ Vitest) |
| Hooks | `audio/hooks/` | `useTranscribe` (mutation); `useDictation` (microphone with the Web Audio API, level, phrase capture with a short pre-roll, one-at-a-time queue so phrases keep their order, `previousText` = last 500 chars of the box, `503 audio.busy` → keep the clip and retry after 3 s, other errors → `detail`, permission denied → message, stop and release the mic on leave) |
| `MicButton` | `audio/components/` | Hold to talk; filled blue while listening; on its left, bars that follow the voice (flat in silence) + "Escuchando…", then dots + "Transcribiendo…" until the text is written |
| `usePushToTalkShortcut` | `audio/hooks/` | Hold Ctrl+D (Cmd+D) to talk, release D or Ctrl to stop; key repeats ignored; leaving the window counts as releasing |
| `Composer` | `chat/components/` | `micButton` slot (composition) and `sendBlockedReason`, so the chat stays unaware of audio details |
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

- [x] 1. `encodeWav`, `downsample`, `rms`, `updatePhraseDetector` + tests.
- [x] 2. `audioApi`, `useTranscribe`, `useDictation`.
- [x] 3. `MicButton` (push to talk, voice bars), `usePushToTalkShortcut`; composer slot; wire in `ChatPage`.
- [x] 4. Browser check with a fake microphone (synthetic Spanish speech) against the API; docs; Close-out.

## Acceptance criteria

- [x] AC1 — Speaking two phrases with a pause fills the box with both, in order, while still listening; tapping the mic again stops listening.
- [x] AC2 — `audio.busy` clips are retried and not lost (unit-tested queue rule; on screen if reproducible).
- [x] AC3 — WAV encoder, downsample and phrase detector tests green; no Web Speech API in the code (grep); mic permission denied shows a message.
- [x] AC4 — Whisper quality with a real microphone: left to the user (noted in the Close-out).
- [x] AC5 — build, lint, tests, audit green; copy only in `es.ts`; same layers as the other modules.
- [x] AC6 — (user requests) Push to talk with Ctrl+D held or the mic held; the mic is filled blue and the bars move with the voice; "Escuchando…" while held, "Transcribiendo…" after; send disabled (button and Enter) until the dictation is over; holding the key never creates more than one capture.

## Follow-ups

- FE-08: on the chat page a toast covers the send button while it is visible (bottom-right toasts over the composer).
- Backend / model (not frontend): `whisper-small` garbles the synthetic Windows voice "Helena" (see Close-out). Re-check with a real microphone before deciding anything.

## Close-out

2026-12-13 — Done.

Evidence (API on 5146 + Vite on 5173, real GPU; Edge headless with a **fake microphone** that plays a WAV made with the Windows Spanish voice "Helena": 1.5 s silence, "¿Cuántos días de vacaciones tengo al año?", 2 s pause, "¿Y cuál es el horario de trabajo?", 4 s silence; 8/8 PASS):

- AC1 — Mic button in the composer; "Escuchando…" with the level bars (up to 5 of 5 lit); the first phrase appeared in the box at 7.3 s while still listening (phrase ends at 5.5 s + 0.7 s pause + ~1 s transcription); both phrases ended up in the box in order; tapping the mic again stopped listening. Network: 2 calls to `/api/audio/transcribe`, 0 to `/api/chat`.
- AC2 — `retryWhileBusy` tests: retries the same clip on `audio.busy` (3 s apart), never on other errors, gives up after the last try. Not reproduced on screen (needs an upload holding the GPU longer than the 5 s busy timeout at the same moment).
- AC3 — `wav` (RMS, concat, 48→16 kHz downsample, RIFF/PCM header, clamping) and `phraseDetector` (silence, 0.7 s end, short pauses kept, clicks dropped, 55 s cut) tests green; `grep` finds no `SpeechRecognition` / `webkitSpeech` / `speechSynthesis`; a refused `getUserMedia` shows "No tenemos permiso para usar el micrófono…".
- AC4 — **Left to the user.** The synthetic voice came back garbled ("A cuántos daes de vacaciones tengo al A más menos o. Aikwa L es el horario de trabajo."). Sending the same phrases straight to the API, without the browser, at 48 kHz and at our 16 kHz, gave the same text, so the browser capture, phrase cut and WAV encoding are faithful; the quality comes from `whisper-small` with a robotic TTS voice. A real-microphone test decides whether to keep `whisper-small` (BC-11 open item).
- AC5 — `npm run build` 0 errors, lint 0 findings, `npm test` 54/54 (+ `wav`, `phraseDetector`, `retryWhileBusy`), `npm audit` 0 vulnerabilities, Prettier clean; texts in `es.ts`; `audio/` has the same layers as the other modules.

- AC6 — A first version toggled with Ctrl+D and showed a strip under the box (clock, "Te escucho…"); the user found the strip of no use and reported the text written up to ~30 times. Cause: holding Ctrl+D sends key repeats; each repeat toggled the mic and, because opening the mic is asynchronous, several captures ran at once over the same voice. Final version (push to talk, one capture guarded by a session state, repeats ignored, release before the mic opens = nothing recorded). Browser check with the fake microphone, 17/17 PASS: **keyboard** — Ctrl+D held for 11.5 s with auto-repeats: mic blue + "Escuchando…", bars up to 20 px (3 px flat), release → "Transcribiendo…", each phrase written once and in order, exactly 2 transcribe calls, send disabled while dictating and enabled after, a quick tap records and sends nothing; **mouse** — mic held for 11.5 s: same results.

Deviations:

- The first in-browser run showed the first phrase at 12.8 s: the first Whisper call after a while is slower (cold); the next run, warm, took 7.3 s.
- Edge ignores a denied microphone permission while `--use-fake-ui-for-media-stream` is on, so the refusal was simulated by making `getUserMedia` reject with `NotAllowedError` in the page.
- The composer text has a ref mirror in `ChatPage`, so a phrase that arrives right after another one sends the latest text as `previousText` (React state would still be the old one).

Simplicity check: no new packages; capture with `ScriptProcessorNode` in one hook; pure helpers with tests; the chat composer only gained a `micButton` slot.
