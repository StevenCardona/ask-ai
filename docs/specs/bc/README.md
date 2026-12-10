# BC specs — backend core

Order is mandatory. Each spec branches from `dev` and merges back into `dev` (see [`../../../AGENTS.md`](../../../AGENTS.md) §5).

| # | Spec | Status | Outcome |
| --- | --- | --- | --- |
| 01 | [Backend foundation](./BC-01-backend-foundation.md) | Done | Solution runs; Neon connected; Serilog + Scalar |
| 02 | [Domain model & database](./BC-02-domain-model-and-database.md) | Done | Entities, EF, first migration on Neon, admin seed |
| 03 | [Auth & users](./BC-03-auth-and-users.md) | Done | First use cases; cookie auth; users admin |
| 04 | [Documents storage API](./BC-04-documents-storage-api.md) | Done | Upload/list/delete PDFs (disk + DB), no AI yet |
| 05 | [LM-Kit foundation & spikes](./BC-05-lmkit-foundation-and-spikes.md) | Done | Models load at startup; DocumentRag, OCR and delete validated |
| 06 | [Upload and index](./BC-06-ingestion-pipeline.md) | In progress | Upload = index, one by one, all or nothing, SSE progress |
| 07 | [Chat RAG & SSE](./BC-07-chat-rag-and-sse.md) | Draft | Grounded answers via SSE; history |
| 08 | [Audio transcription](./BC-08-audio-transcription.md) | Draft | Audio → text endpoint |
| 09 | [Hardening & calibration](./BC-09-hardening-and-calibration.md) | Draft | Rate limits, calibrated MinScore, trap tests |

Track:

```text
Foundation ─────────────── Features (no AI) ─────────── AI track (LM-Kit) ───────────────────────── Quality
BC-01 ──► BC-02 ──────────► BC-03 ──► BC-04 ──────────► BC-05 ──► BC-06 ──► BC-07 ──► BC-08 ──────► BC-09
```

`Draft` specs are intentionally lighter; each is refined and promoted to `Ready` with the user right before it starts.
