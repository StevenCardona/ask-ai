# BC-09 — Voice dictation

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-09-audio-transcription` |
| Depends on | BC-08 |

## Goal

The user presses the microphone, sees that the app is listening, speaks, and the words appear in the chat text box **phrase by phrase while they keep talking**. They can edit the text and then send it as a normal question. Transcription runs locally with LM-Kit Whisper: no paid API, no cloud, and the chat still only receives text (KB §5).

## Options considered

| Option | Live text | Local / free | Verdict |
| --- | --- | --- | --- |
| Browser Web Speech API (`SpeechRecognition`) | Word by word | **No**: Chrome sends the audio to Google, Edge to Microsoft; not in Firefox | Rejected (KB: no external AI) |
| Whisper inside the browser (WebAssembly) | Phrase by phrase | Yes, but 40–800 MB download per browser and slow on CPU | Rejected (heavy, outside LM-Kit) |
| **LM-Kit Whisper on the backend, phrase by phrase** | Phrase by phrase, ~0.3 s after each pause | Yes | **Chosen** |
| LM-Kit Whisper, one request when the user stops | Only at the end | Yes | Kept as the simple fallback (same endpoint) |

## How it works

```text
Frontend (BC frontend phase)                                Backend (this spec)
mic on → "Escuchando…" + level animation
capture audio (Web Audio API, mono 16 kHz)
pause of ~0.7 s detected → phrase WAV ───────────────►  POST /api/audio/transcribe (audio + previousText)
                                                          Whisper (GPU, Spanish) ──► { "text": "…" }
append text to the text box  ◄────────────────────────────
… repeat per phrase …
mic off → last phrase → final text; user edits → sends to /api/chat as text
```

The frontend sends **WAV** produced in the browser, so the server needs **no ffmpeg** (LM-Kit reads WAV directly; the KB plan for ffmpeg is dropped). `previousText` (the text already dictated) is given to Whisper as context, so phrases stay consistent (names, punctuation).

## Spike results (this laptop, 2026-12-11)

Spanish clips generated with the Windows voice "Helena", WAV mono 16 kHz; warm timings; chat + embedding models loaded as in the API.

| Model | Device | 3 s audio | 7 s | 18 s | Text | Free VRAM with chat + embeddings + Whisper |
| --- | --- | --- | --- | --- | --- | --- |
| **whisper-small** (252 MB) | GPU | **0.20 s** | 0.35 s | 0.65 s | Near perfect (one missing accent) | **1.7 GB** |
| whisper-large-turbo3 (833 MB) | GPU | ~0.3 s | 0.37 s | 0.54 s | Perfect | 1.15 GB |
| whisper-small | CPU | 9 s | 9 s | 11 s | Near perfect | — |
| whisper-base (77 MB) | CPU | — | 2.6 s | 3.1 s | Some errors | — |

Chat answers kept working with Whisper loaded (3 rounds of chat + transcription, no memory pressure). **Decision:** `whisper-small` on the GPU (fast, accurate, keeps the most memory for chat); `whisper-large-turbo3` is a config change if accuracy is not enough.

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `Ai:SpeechModel` = `whisper-small` | `appsettings.json`, `AiModels` | Loaded once at startup with the other models |
| `SpeechTranscriber` (+ `ISpeechTranscriber`) | `Infrastructure/Audio` | LM-Kit `SpeechToText`: Spanish, `SuppressHallucinations`, voice activity detection; `previousText` as Whisper prompt |
| `TranscribeAudio` | `Application/Audio/UseCases` | Validation, GPU lock with a short wait, returns the text |
| `AudioController` | `WebApi/Audio` | `POST /api/audio/transcribe` (multipart: `audio`, optional `previousText`) → `200 { text }` |
| Limits | config | `Audio:MaxSeconds` 60, `Audio:MaxSizeMb` 10, `previousText` ≤ 500 chars; body limit for this route; rate limit `transcribe` 60 per minute per user (phrase mode sends many small requests) |

**Rules:**

- Any authenticated user (admin or user).
- The audio is processed in memory and **never stored**; its content is never logged.
- Not a valid WAV, longer than `MaxSeconds`, bigger than `MaxSizeMb` → `400` with a Spanish message. Silence → `{ "text": "" }`.
- GPU busy (an upload is indexing) longer than a few seconds → `503` "El dictado está ocupado…" (the frontend can retry).

**Out:** the microphone UI, pause detection and WAV encoding (frontend phase); voice commands; other languages.

## Decisions

| Decision | Reason |
| --- | --- |
| Backend Whisper, phrase by phrase | Local and free (KB), feels live, accurate (Whisper needs whole phrases) |
| WAV from the browser, no ffmpeg | One less system dependency; LM-Kit reads WAV and resamples if needed |
| `whisper-small` on GPU | Spike: 0.2–0.65 s, near perfect, leaves 1.7 GB for chat |
| `ISpeechTranscriber` interface | Same testing reason as `IDocumentIndex` / `IChatEngine` |
| Same `GpuLock`; short wait (`Audio:BusyTimeoutSeconds`, 5 s) | One heavy GPU task at a time (BC-05); dictation must not hang |

## Tasks

- [x] 1. `Ai:SpeechModel`, load in `AiModels`; `ISpeechTranscriber` + `SpeechTranscriber`.
- [x] 2. `TranscribeAudio` use case + `AudioController`; body limit and rate limit for the route.
- [x] 3. Unit tests with a fake transcriber: valid clip, too long, too big, not WAV, silence, `previousText` too long, busy.
- [x] 4. Manual check with the generated Spanish clips: phrase-by-phrase sequence with `previousText`, limits, busy during an upload; nothing written to disk.
- [x] 5. KB §5 (voice), `architecture.md`, `security.md` (new endpoint); progress + Close-out.

## Acceptance criteria

- [x] AC1 — The 3 Spanish clips are transcribed correctly in under 1 s each.
- [x] AC2 — Three phrases sent one after another with `previousText` produce coherent text.
- [x] AC3 — Invalid, too long and too big audio → `400` in Spanish; silence → empty text.
- [x] AC4 — During an upload, a transcription waits up to 5 s, then `503`; the rate limit answers `429` after 60 requests in a minute.
- [x] AC5 — No audio file is written to disk and no transcribed text appears in the logs.
- [x] AC6 — Build (style rules) + tests green; no vulnerable packages.

## Follow-ups

- Frontend: microphone UI with "Escuchando…" and a level animation, pause detection (~0.7 s), WAV encoding (mono 16 kHz), `previousText` = composer text, append each phrase; check size/duration before sending; on `503 audio.busy` keep the phrase and retry. Whisper capitalizes each phrase as a sentence ("Hola. Quisiera saber ¿Cuántos días…"): the frontend may join phrases with a space and let the user edit.
- BC-10: real microphone recordings (noise, accents) to confirm `whisper-small` vs `whisper-large-turbo3`; also check the reliability of the first request after startup (1.5 s warm-up).

## Close-out

2026-12-11 — Done.

Evidence (API on Neon `dev`, three models on the RTX 3050; Spanish clips from the Windows voice "Helena", WAV mono 16 kHz):

- Startup: `Loaded model whisper-small in 1.3s (12/12 layers on GPU)` next to the chat and embedding models.
- AC1 — Phrases transcribed in 615–640 ms end to end (Whisper 0.2 s; first request 1.5 s warm-up): "Hola. Quisiera saber", "¿Cuántos días de vacaciones tengo al año?", "Y con cuanta anticipación las tengo que pedir."
- AC2 — Sent one after another with `previousText` = text so far → coherent text box: "Hola. Quisiera saber ¿Cuántos días de vacaciones tengo al año? Y con cuanta anticipación las tengo que pedir."
- AC3 — 3 s of silence → `""`; text file named `.wav` → 400 "El audio debe enviarse en formato WAV."; 71 s clip → 400 "El audio supera la duración máxima de 60 segundos."; 10.5 MB → 400 "El audio supera el tamaño máximo de 10 MB."; `previousText` of 501 chars → 400; anonymous → 401. (12 MB is cut by the route body limit before the use case, ASP.NET validation 400, same as uploads.)
- AC4 — During a 15-page OCR upload → 503 "El dictado está ocupado…" after 5.4 s; after the upload the same phrase → 200. Rate limit → 429 within the minute (60 per user).
- AC5 — No `.wav` file under the API folder; "vacaciones" appears 0 times in the API log; log lines only say `Transcribed 92 KB of audio in 213 ms.`
- AC6 — Build with style rules: 0 warnings, 0 errors. Tests: 59/59. No vulnerable packages.

Deviations:

- No ffmpeg (the KB planned webm → ffmpeg → WAV): the browser sends WAV and LM-Kit reads it from memory. KB §5, `architecture.md`, frontend contract and `security.md` updated.
- `RequestBodyLimits.UseUploadBodyLimit` generalized to `UseRouteBodyLimits` (uploads and dictation each have their own limit).
- New interface `ISpeechTranscriber` (testing reason, same rule as `IDocumentIndex` / `IChatEngine`).

Simplicity check: one endpoint, one use case, one transcriber class; no new packages; all limits in `appsettings.json`.
