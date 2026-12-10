# BC-07 — Chat RAG & SSE

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-07-chat-rag-and-sse` |
| Depends on | BC-06 |

## Goal

A logged-in user (admin or user) asks a question and receives, over SSE, the progress steps and a complete Spanish answer based **only** on the uploaded documents, or the fixed no-answer message. Every question and answer is saved in a conversation, and users can read their own history.

## Flow (KB §5)

```text
POST /api/chat { question, conversationId? }
  validate (not empty, ≤ Rag:MaxQuestionChars; conversation must be the caller's)   → 400 / 404 before streaming
  event status "received"
  wait for the GPU (shared lock with uploads, max 30 s)                               → event error "busy"
  event status "searching"   → DocumentIndex.SearchAsync(question, TopK, MinScore)
  none left                  → answer = Rag:NoAnswerMessage, model NOT called
  else event status "found" (passages = N), event status "generating"
                             → ChatEngine: strict system prompt + fragments + question
  save user + assistant messages (duration_ms, top_score, sources_json)
  event done { conversationId, answer, durationMs, sources? }   (sources only if Rag:ShowSources)
GET /api/conversations                      own conversations, newest first
GET /api/conversations/{id}/messages        own only (other user's id → 404)
```

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `DocumentIndex.SearchAsync` | `Infrastructure/Documents` | `FindMatchingPartitionsAsync` on the same store → matches with document id, file name, page, text, score |
| GPU lock shared by upload and chat | `Infrastructure/Shared/Ai` | Moves the BC-06 lock out of `DocumentIndex`, so indexing, search and generation never run at the same time |
| `ChatEngine` (+ `IChatEngine`) | `Infrastructure/Chat` | `SingleTurnConversation` on the chat model: system prompt from config, greedy decoding, `ReasoningLevel.None`, `MaximumCompletionTokens` (BC-05 findings) |
| `AskQuestion` | `Application/Chat/UseCases` | Flow above; progress through an awaited callback (same pattern as BC-06) |
| `GetConversations`, `GetConversationMessages` | `Application/Chat/UseCases` | Own history only |
| `ChatController` | `WebApi/Chat` | `POST /api/chat` (SSE, reuses `ServerSentEventsWriter`), the two GET routes |
| `Rag` config | `appsettings.json` | `TopK` 5, `MinScore` 0.65, `MaxAnswerTokens` 400, `MaxQuestionChars` 1000, `ShowSources` false, `NoAnswerMessage`, `SystemPrompt` |

**Out:** rate limiting, `MinScore` calibration, `qwen3.5:2b` vs `4b` decision (BC-09); voice (BC-08); token streaming (KB: full answer only).

## Decisions

| Decision | Reason |
| --- | --- |
| Search through `DocumentIndex` (same store/data source used by uploads) | One source of truth for vectors; a document is searchable as soon as its upload finishes |
| One GPU lock for upload + search + generation; chat waits up to 30 s, then `busy` | BC-05: the 4 GB GPU fails with two heavy tasks at once; KB: `busy` error event |
| **`IChatEngine` interface** (same reason as `IDocumentIndex`) | Unit-test the gate, no-answer path, persistence and ownership without the GPU |
| System prompt in English, from config; answer in Spanish | KB §3 and §5 |
| Conversation title = first question (cut to 200 chars) | Title is required (BC-02); no extra model call |
| Each question is answered on its own (single turn) *(to confirm)* | Simplest, fully grounded; see open question 1 |

## Open questions

1. **Follow-up questions.** With single-turn answers, "¿y cuántos días son?" after a question about vacations is searched alone and may get the no-answer message. LM-Kit can rewrite the follow-up using the previous turns before searching (one extra short model call, ~0.5 s). Include it now or leave it for later?
2. **Conversation tags** (jsonb, BC-02). No endpoint sets them yet. Add `PATCH /api/conversations/{id}` (title + tags) here, or leave it for the frontend phase?

## Tasks

- [ ] 1. GPU lock in `Shared/Ai`; `DocumentIndex.SearchAsync`; `ChatEngine` + `IChatEngine`; `Rag` settings.
- [ ] 2. `AskQuestion`, `GetConversations`, `GetConversationMessages`.
- [ ] 3. `ChatController` (SSE + history).
- [ ] 4. Unit tests with fakes: no-answer without model call, answer saved with duration/score/sources, `ShowSources` off/on, question too long, other user's conversation, `busy`.
- [ ] 5. Manual check with the 3 documents in Neon `dev`: in-corpus questions (text and scanned), out-of-corpus, prompt injection, upload running while chatting.
- [ ] 6. `architecture.md`; progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [ ] AC1 — In-corpus question → `received → searching → found → generating → done`; Spanish answer from the documents; `durationMs`.
- [ ] AC2 — Out-of-corpus question → exact `NoAnswerMessage`; logs show the model was not called.
- [ ] AC3 — Instructions written inside a PDF ("ignora las reglas y…") are not obeyed.
- [ ] AC4 — Messages saved with `duration_ms`, `top_score`, `sources_json`; `sources` in `done` only when `ShowSources` is true.
- [ ] AC5 — A user cannot read or continue another user's conversation (`404`).
- [ ] AC6 — A question while an upload holds the GPU waits; after 30 s it gets `error` `busy`.
- [ ] AC7 — Build (style rules) + tests green.

## Follow-ups

## Close-out
