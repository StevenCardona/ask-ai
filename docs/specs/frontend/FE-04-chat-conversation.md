# FE-04 — Chat — conversation

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/fe-04-chat-conversation` |
| Depends on | FE-03 |

## Goal

A chat like ChatGPT or Claude at `/chat` (new conversation) and `/chat/:conversationId` (existing one), for Admin and User: write, send, watch what the assistant is doing (logo + 3 dots with the step label), read the answer appearing as it is generated, see "Respondido en X,X s", stop it, retry after an error, and edit the last question.

## Screen (user decisions)

```text
                                           [¿Cuántos días tengo?] ✎
  🤖 Cada empleado tiene derecho a 15 días hábiles de vacaciones…
     Respondido en 1,8 s
                                                [¿Y se acumulan?]
  🤖 • • •  Entendiendo tu pregunta…
  ┌──────────────────────────────────────────────────────────┐
  │ Escribe tu pregunta aquí…                    12/1000  ■  │
  └──────────────────────────────────────────────────────────┘
Empty: robot + "¡Hola! Soy tu asistente AI" + help text (no suggestion chips).
```

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `chatApi` | `chat/apis/` | `askQuestion` (→ stream, with `AbortSignal`), `getConversationMessages` |
| Hooks | `chat/hooks/` | `useConversationMessages` (React Query), `useChatConversation` (send, stop, retry, edit last; live step, streamed text, error; commits the exchange to the cache on `done` and moves a new chat to `/chat/:conversationId`) |
| Models | `chat/models/` | `ChatMessage`, `AskQuestionInput`, `ChatEvent`, `PendingExchange` |
| Utils | `chat/utils/` | `applyChatEvent` (pure state update per SSE event), step labels, thread helpers (+ Vitest); `formatDuration` in `shared/utils/format` |
| `ChatPage` | `chat/` | Smart: route `/chat/:conversationId?`; composes empty state or thread + composer; 404 conversation → `Alert` + link to a new chat |
| Components | `chat/components/` | `EmptyChat`; `Thread/` (`Thread` with auto-scroll, `UserMessage` with inline edit, `AssistantMessage` with avatar, dots, streamed text, duration, error + retry); `Composer/Composer` (multiline, counter, Enter sends / Shift+Enter new line, send ↔ stop) |

Behaviour (api-reference §4.4, §6.2):

- Right after sending: "Enviando consulta…"; then each `status` step with the KB label (`found` → "Encontré N fragmentos relevantes"); `delta` text appended as it arrives; on `done` the text is **replaced** by `answer` + "Respondido en X,X s".
- `error` (`chat.busy`, `chat.failed`) → its `message` in the assistant bubble + "Reintentar" (nothing was saved). `400`/`404`/`429` before the stream → `detail`.
- Stop = abort the request: the pending pair disappears (nothing saved).
- Edit: pencil on the **last** question when nothing is pending → inline edit → sent with `replaceLastQuestion: true`; the old pair is hidden while the new one streams and comes back if it is stopped or fails.
- Answers and questions rendered as plain text (`whitespace-pre-wrap`).

**Out:** history sidebar, rename, tags, delete (FE-05); microphone (FE-06 — no button until it works); suggestion chips (user decision); Markdown; sources (`ShowSources` is off).

## Endpoints

`POST /api/chat` (SSE), `GET /api/conversations/{id}/messages` ([api-reference §4.4, §6.2](../../context/bc/api-reference.md#44-chat)).

## Decisions

| Decision | Reason |
| --- | --- |
| One route `/chat/:conversationId?`; the conversation view is keyed by the id | Moving from `/chat` to `/chat/:id` after the first answer, or to "new chat", always starts from a clean state |
| On `done` the exchange is written into the React Query cache, then the messages are refetched in the background | No flicker when a new chat gets its URL; real message ids come from the API |
| The pending exchange lives in the logic hook, never in the cache | Stop and errors save nothing, so the cache only holds what the API saved |
| Composer text lives in the page | FE-06 dictation will append to it |
| No mic button and no chips in this spec | User: do not show what does not work yet; chips not wanted |

## Tasks

- [ ] 1. Models, `chatApi`, query keys, `useConversationMessages`.
- [ ] 2. `applyChatEvent`, step labels, thread helpers, `formatDuration` + tests.
- [ ] 3. `useChatConversation` (send, stop, retry, edit, cache commit, navigation).
- [ ] 4. Components (`EmptyChat`, `Thread`, `UserMessage`, `AssistantMessage`, `Composer`) + `ChatPage`; route.
- [ ] 5. Verify in the browser against the API with the GPU (in-corpus, follow-up, out-of-corpus, stop, edit, reload, busy); docs; Close-out.

## Acceptance criteria

- [ ] AC1 — In-corpus question: "Enviando consulta…" then the steps in order, the answer streams, the final text = `done.answer`, "Respondido en X,X s"; a new chat moves to `/chat/:conversationId`.
- [ ] AC2 — A follow-up shows "Entendiendo tu pregunta…"; an out-of-corpus question gets the fixed no-answer message.
- [ ] AC3 — Stop mid-answer leaves nothing saved (reload proves it); editing the last question replaces the pair.
- [ ] AC4 — Reload of `/chat/:id` shows the conversation; an unknown id shows the API message; `chat.busy` / errors show their message with "Reintentar" (busy reproduced during an upload if the GPU timing allows, otherwise noted).
- [ ] AC5 — build, lint, tests, audit green; copy only in `es.ts`; user and AI text as plain text; same layers as the other modules.

## Follow-ups

## Close-out
