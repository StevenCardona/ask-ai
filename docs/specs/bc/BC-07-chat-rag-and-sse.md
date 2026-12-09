# BC-07 — Chat RAG & SSE

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-07-chat-rag-and-sse` |
| Depends on | BC-06 |

## Goal

A logged-in user asks a question and gets, over SSE, the progress steps and a full answer based only on the documents — or the fixed no-answer message. Every Q&A is saved and users can read their own history.

## Scope

**In:**

| Use case | Endpoint |
| --- | --- |
| `AskQuestion` | `POST /api/chat` (SSE) |
| `GetConversations` | `GET /api/conversations` |
| `GetConversationMessages` | `GET /api/conversations/{id}/messages` |

Follows [architecture.md › Query flow and SSE contract](../../context/bc/architecture.md): `MinScore` gate, strict prompt, full answer, saved message, `sources` only if `ShowSources`, `busy` error when inference is taken.

**Out:** rate limiting and calibration (BC-09), token streaming.

## Acceptance criteria

- [ ] AC1 — In-corpus question → all SSE steps, Spanish answer, `durationMs`.
- [ ] AC2 — Out-of-corpus question → exact `NoAnswerMessage`; model not called.
- [ ] AC3 — Instructions written inside a PDF are not obeyed.
- [ ] AC4 — A user cannot read another user's conversation (404).

## Follow-ups

## Close-out
