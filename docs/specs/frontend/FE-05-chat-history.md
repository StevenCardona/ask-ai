# FE-05 — Chat — history sidebar

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/fe-05-chat-history` |
| Depends on | FE-04 |

## Goal

The left sidebar of the chat lists the person's own conversations (most recent activity first), like ChatGPT or Claude: open one, start a new chat, rename, set tags and filter by tag, delete one or all. On mobile it is a drawer.

## Scope

**In:** "Nuevo chat" button; list with active item highlighted; refresh after `done` (new conversation appears); per-item menu: rename, edit tags, delete (confirm); tag filter (`?tag=`); "Borrar todos los chats" (confirm); field errors from `detail`; deleting the open conversation goes to `/chat`; drawer + toggle on small screens.

**Out:** search by text (no endpoint); grouping by date (not asked).

## Endpoints

`GET /api/conversations?tag=`, `PATCH /api/conversations/{id}`, `DELETE /api/conversations/{id}`, `DELETE /api/conversations` ([api-reference §4.5](../../context/bc/api-reference.md#45-conversations-always-the-callers-own)).

## Acceptance criteria (draft)

- [ ] AC1 — A new question adds its conversation at the top; clicking an item opens it.
- [ ] AC2 — Rename and tags persist after reload; filtering by tag shows only matching conversations.
- [ ] AC3 — Delete one / delete all ask first and update the list; another user never sees them.
- [ ] AC4 — On a phone-width screen the sidebar opens and closes as a drawer.

## Follow-ups

## Close-out
