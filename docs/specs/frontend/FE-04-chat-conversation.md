# FE-04 — Chat — conversation

| Field | Value |
| --- | --- |
| Status | Done |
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

- [x] 1. Models, `chatApi`, query keys, `useConversationMessages`.
- [x] 2. `applyChatEvent`, step labels, thread helpers, `formatDuration` + tests.
- [x] 3. `useChatConversation` (send, stop, retry, edit, cache commit, navigation).
- [x] 4. Components (`EmptyChat`, `Thread`, `UserMessage`, `AssistantMessage`, `Composer`) + `ChatPage`; route.
- [x] 5. Verify in the browser against the API with the GPU (in-corpus, follow-up, out-of-corpus, stop, edit, reload, busy); docs; Close-out.

## Acceptance criteria

- [x] AC1 — In-corpus question: "Enviando consulta…" then the steps in order, the answer streams, the final text = `done.answer`, "Respondido en X,X s"; a new chat moves to `/chat/:conversationId`.
- [x] AC2 — A follow-up shows "Entendiendo tu pregunta…"; an out-of-corpus question gets the fixed no-answer message.
- [x] AC3 — Stop mid-answer leaves nothing saved (reload proves it); editing the last question replaces the pair.
- [x] AC4 — Reload of `/chat/:id` shows the conversation; an unknown id shows the API message; `chat.busy` / errors show their message with "Reintentar" (busy reproduced during an upload if the GPU timing allows, otherwise noted).
- [x] AC5 — build, lint, tests, audit green; copy only in `es.ts`; user and AI text as plain text; same layers as the other modules.

## Follow-ups

## Close-out

2026-12-11 — Done.

Evidence (the user's API from Visual Studio on 5146 + Vite on 5173, real GPU; Edge headless over DevTools as the demo User; 15/15 PASS; the test conversation was deleted at the end):

- AC1 — "¿Cuántos días de vacaciones tengo al año?": Enviando consulta… → Buscando en los documentos… → Generando respuesta…; the answer streamed with the caret ("Tienes derecho a 15 días hábiles de vacaci▌"); final "Tienes derecho a 15 días hábiles de vacaciones remuneradas por cada año de servicio." + "Respondido en 3,8 s"; URL moved to `/chat/cbc39e38-…`.
- AC2 — Follow-up "¿Y se pueden acumular?" showed "Entendiendo tu pregunta…" before searching. Out of corpus ("¿Quién ganó el mundial de fútbol de 2018?") → "No encuentro información sobre eso en los documentos disponibles." (0,6 s).
- AC3 — Stop while streaming removed the pending pair; after a reload the stopped question was not there (6 items before and after). Editing the last question ("…mundial…" → "¿Quién es el presidente de Colombia?") replaced the pair (still 6 items, old question gone).
- AC4 — Reload of `/chat/:id` showed the conversation; `/chat/00000000-…` showed "No encontramos la conversación." + "Empezar un chat nuevo". `chat.busy` was not reproduced (an upload only holds the GPU briefly, below the 30 s busy timeout); the error state + "Reintentar" is covered by the `applyChatEvent` test, not seen on screen.
- AC5 — `npm run build` 0 errors, lint 0 findings, `npm test` 37/37 (+ `chatStream`, `formatDuration`), `npm audit` 0 vulnerabilities, Prettier clean; questions and answers rendered as plain text (`whitespace-pre-wrap`); `chat/` has the same layers as the other modules.

Observations:

- "Encontré N fragmentos relevantes" was not caught by the 80 ms poll: the backend goes from `found` to `generating` almost at once. The label is covered by tests.
- The follow-up "¿Y se pueden acumular?" got the no-answer message although the vacation policy says "máximo dos períodos": this is the known backend limit measured in BC-11 (follow-ups that drop the subject). The UI showed exactly what the API answered.

Simplicity check: no new packages; one logic hook, pure stream helpers with tests; no mic button and no chips until they are wanted.
