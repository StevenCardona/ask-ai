# BC-05 — LM-Kit foundation & spikes

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-05-lmkit-foundation` |
| Depends on | BC-04 |

## Goal

Answer the LM-Kit unknowns before building on it: models load once at startup, inference is limited to `MaxConcurrentInferences`, and the two open questions have written answers.

## Scope

**In:**

- LM-Kit.NET package; `Ai` config; model loading in `AskAI.Infrastructure/Shared`.
- Choose models for this machine (RAM/GPU) and record them in `appsettings.json`.
- **Spike A — vector delete:** can `FileSystemVectorStore` delete one document's chunks? If not → one collection per document.
- **Spike B — OCR:** a page without text goes through vision OCR; note time per page.
- Results written in this spec and in `architecture.md`.

**Out:** ingestion (BC-06), chat (BC-07), Whisper (BC-08).

## Acceptance criteria

- [ ] AC1 — App starts and logs each model loaded.
- [ ] AC2 — Spike A answered and the chosen design documented.
- [ ] AC3 — Spike B answered with timing.
- [ ] AC4 — LM-Kit license terms reviewed and noted.

## Follow-ups

## Close-out
