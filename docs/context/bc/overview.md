# BC — Overview

Build the **backend core** of AskAI: local RAG API with PDF ingestion, retrieval rules, and OCR — validated before the React UI.

**Domain:** [`../knowledge-base/askai.md`](../knowledge-base/askai.md)  
**Design:** [`../../design/DESIGN.md`](../../design/DESIGN.md)  
**Specs:** [`../../specs/bc/`](../../specs/bc/README.md)  
**Agent rules:** [`../../../AGENTS.md`](../../../AGENTS.md)  
**Next phase:** [`../frontend/overview.md`](../frontend/overview.md)

---

## Goal

An ASP.NET Core API (.NET 10) that:

- Accepts PDF uploads, extracts text (OCR when needed), chunks, embeds, and stores vectors locally via LM-Kit.
- Answers questions only from document context (SSE progress + strict response rules).
- Persists users, documents, conversations, and messages in PostgreSQL (Neon); original PDFs on disk.
- Exposes auth, chat, documents, users, and audio transcription endpoints for the frontend phase.

## In scope (BC)

| Piece | DDS map | Status |
| --- | --- | --- |
| Solution skeleton (`Models` / `Database` / `Infrastructure` / `Application` / `WebApi`) + Neon Postgres | Foundation (BC-01/02) | Not started |
| LM-Kit spikes (vector delete-per-doc, OCR per page, speech input format) | Fase 0 | Not started |
| Ingestion pipeline + document CRUD API | Fase 1 | Not started |
| Chat RAG + response rules + Scalar/OpenAPI verification | Fase 1 | Not started |
| Scanned PDFs (OCR) + `MinScore` calibration | Fase 2 | Not started |
| Auth (own users table, cookie, roles), seed users, users API | Needed by frontend | Not started |
| Voice dictation endpoint (LM-Kit Whisper, phrase by phrase) | Needed by frontend voz | Done (BC-09) |
| SSE contract for chat progress | Needed by frontend | Not started |

## Deferred to frontend phase

| Item | Notes |
| --- | --- |
| React app (login, chat, documents, users UI) | [`../frontend/`](../frontend/) |
| Vite proxy, i18n screens, MediaRecorder UX | Frontend |
| End-to-end polish / trap-question UX pass | Shared; tracked in frontend build-plan |

## Product principles

- **Local-only AI** — LM-Kit on box; no external LLM APIs
- **Postgres for app data; FileSystemVectorStore for vectors** — not interchangeable; no Qdrant in v0.1
- **English everywhere technical** — Spanish only in user-visible strings (`NoAnswerMessage`, later `i18n`)
- **Strict RAG** — below `MinScore` → fixed Spanish no-answer; never invent
- **Admin-approved corpus** — every PDF is visible to all authenticated users
- **BC before UI** — if answers are weak, fix RAG before building screens on top

## Success

- Spikes closed (delete vectors, OCR page path, speech format)
- Upload → indexed document (one step); ask in-corpus question → grounded answer via Scalar/SSE
- Out-of-corpus / injection attempts → fixed no-answer message
- Scanned PDF reaches `Ready` with `used_ocr = true` when applicable
- Admin seed login works; role policies enforce document/user routes
