# BC specs — backend core

Order is mandatory. Each spec branches from `dev` and merges back into `dev` (see [`../../../AGENTS.md`](../../../AGENTS.md) §5).

| # | Spec | Status | Outcome |
| --- | --- | --- | --- |
| 01 | [Backend foundation](./BC-01-backend-foundation.md) | Done | Solution runs; Neon connected; Serilog + Scalar |
| 02 | [Domain model & database](./BC-02-domain-model-and-database.md) | Done | Entities, EF, first migration on Neon, admin seed |
| 03 | [Auth & users](./BC-03-auth-and-users.md) | Done | First use cases; cookie auth; users admin |
| 04 | [Documents storage API](./BC-04-documents-storage-api.md) | Done | Upload/list/delete PDFs (disk + DB), no AI yet |
| 05 | [LM-Kit foundation & spikes](./BC-05-lmkit-foundation-and-spikes.md) | Done | Models load at startup; DocumentRag, OCR and delete validated |
| 06 | [Upload and index](./BC-06-ingestion-pipeline.md) | Done | Upload = index, one by one, all or nothing, SSE progress |
| 07 | [Chat RAG & SSE](./BC-07-chat-rag-and-sse.md) | Done | ChatGPT-like chat, streamed grounded answers, history with tags, LLM protections |
| 08 | [Security baseline (OWASP)](./BC-08-security-baseline.md) | Done | Rate limits, lockout, headers, upload hardening, access-control tests |
| 09 | [Voice dictation](./BC-09-audio-transcription.md) | Done | Whisper phrase by phrase → text box |
| 10 | [Documentation & simplification](./BC-10-documentation-and-simplification.md) | Done | API reference for the frontend, docs and agent instructions match the code, small simplifications |
| 11 | [Calibration with realistic documents](./BC-11-calibration.md) | Done | Retrieval values from measured scores, trap questions safe, Neon retries |
| 12 | [The assistant reasons](./BC-12-assistant-reasoning.md) | Done | Facts only from the documents, but it reasons with them; `qwen3.5:4b`; dates and math still weak (62 %) |

Track:

```text
Foundation ─────────────── Features (no AI) ─────────── AI track (LM-Kit) ───────────────────────── Quality
BC-01 ──► BC-02 ──────────► BC-03 ──► BC-04 ──────────► BC-05 ──► BC-06 ──► BC-07 ──► BC-08 ──► BC-09 ──► BC-10 ──────► BC-11 ──► BC-12
```

Numbering changed on 2026-12-10 (security became BC-08, audio BC-09) and on 2026-12-11 (BC-10 became documentation and simplification, calibration moved to BC-11). Closed specs may still say "BC-09" or "BC-10" for calibration.

`Draft` specs are intentionally lighter; each is refined and promoted to `Ready` with the user right before it starts.
