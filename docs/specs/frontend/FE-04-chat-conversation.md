# FE-04 — Chat — conversation

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/fe-04-chat-conversation` |
| Depends on | FE-03 |

## Goal

A chat like ChatGPT or Claude at `/chat` (new conversation) and `/chat/:conversationId` (existing one), for Admin and User: write, send, watch what the assistant is doing (logo + 3 dots with the step label), read the answer appearing word by word, see "Respondido en X,X s", cancel, and edit the last question.

## Scope

**In:** empty state (robot illustration, "¡Hola! Soy tu asistente AI", suggestion chips that only fill the composer); thread (user bubble right in `primary`, assistant left in `surface`, always plain text); load messages of `:conversationId`; composer (multiline, 1000-char counter, Enter sends / Shift+Enter new line, send button; mic button placeholder for FE-06; **no paperclip**); `POST /api/chat` over the SSE reader: "Enviando consulta…" right after sending, `status` steps with KB labels, `delta` appended, `done` replaces the text with `answer` + duration and moves to `/chat/:conversationId`, `error` (`chat.busy`, `chat.failed`) shows `message` with retry; cancel = `AbortController` (nothing saved, the pair disappears); edit last question → `replaceLastQuestion: true`; `400`/`404`/`429` before the stream show `detail`. Chat layout reserves the left column for the FE-05 sidebar.

**Out:** history sidebar (FE-05), dictation (FE-06), sources (`ShowSources` is off), Markdown rendering (answers are plain text).

## Endpoints

`POST /api/chat` (SSE), `GET /api/conversations/{id}/messages` ([api-reference §4.4, §6.2](../../context/bc/api-reference.md#44-chat)).

## Acceptance criteria (draft)

- [ ] AC1 — In-corpus question: steps appear in order, answer streams, final text = `done.answer`, duration shown.
- [ ] AC2 — Follow-up shows "Entendiendo tu pregunta…"; out-of-corpus gets the fixed no-answer message.
- [ ] AC3 — Cancel mid-answer leaves nothing saved (reload proves it); editing the last question replaces the pair.
- [ ] AC4 — `chat.busy` during an upload shows its message; reload of `/chat/:id` shows the conversation.

## Follow-ups

## Close-out
