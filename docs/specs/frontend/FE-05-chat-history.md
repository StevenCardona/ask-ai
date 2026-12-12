# FE-05 — Chat — history sidebar

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/fe-05-chat-history` |
| Depends on | FE-04 |

## Goal

The left sidebar of the chat lists the person's own conversations (most recent activity first), like ChatGPT or Claude: start a new chat, open one, edit its name and tags, filter by tag, delete one or all. On small screens it is a drawer.

## Screen

```text
┌ [+ Nuevo chat]            ┬──────────────────────────────────────┐
│ Etiquetas: (Todas) rrhh … │                                      │
│ ▸ Vacaciones         ✎ 🗑 │          conversation (FE-04)        │
│   rrhh · vacaciones       │                                      │
│   Horario de trabajo      │                                      │
│ …                         │                                      │
│ Borrar todos los chats    │  [composer]                          │
└───────────────────────────┴──────────────────────────────────────┘
Phone: sidebar hidden; a "Chats" button opens it as a drawer.
```

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| API | `chat/apis/chatApi.ts` | `getConversations`, `updateConversation`, `deleteConversation`, `deleteAllConversations` |
| Hooks | `chat/hooks/` | `useConversations`, `useUpdateConversation`, `useDeleteConversation`, `useDeleteAllConversations` (invalidate the conversation queries); `useConversationSidebar` (tag filter, drawer, edit / delete dialogs, leave a deleted open chat) |
| Utils | `chat/utils/` | `normalizeTags` (trim, drop blanks, no case-insensitive repeats, ≤ 10 × 30 like the API), `allTags`, `filterByTag` (+ Vitest) |
| `ConversationSidebar/` | `chat/components/` | `ConversationSidebar` (new chat, tag filter, list slot, delete all), `ConversationItem` (title, tags, active state, edit + delete on hover / focus), `TagFilter` |
| `EditConversationDialog` | `chat/components/` | Name + tags (type and press Enter or comma; × to remove), field errors from `detail` |
| `Dialog` | `shared/components/` | Native `<dialog>` shell; `ConfirmDialog` now composes it (the users screen will reuse it) |
| `ChatPage` | `chat/` | Sidebar + conversation; drawer button on small screens |

**Out:** search by text (no endpoint); grouping by date (not asked); pinning or sharing chats.

## Endpoints

`GET /api/conversations`, `PATCH /api/conversations/{id}`, `DELETE /api/conversations/{id}`, `DELETE /api/conversations` ([api-reference §4.5](../../context/bc/api-reference.md#45-conversations-always-the-callers-own)).

## Decisions

| Decision | Reason |
| --- | --- |
| One edit dialog for name and tags | `PATCH` takes both together |
| Tag filter on the client from the full list, not `?tag=` | The filter chips need every tag anyway (one request instead of two); same result as the API filter (case-insensitive) |
| Edit and delete as two icon buttons on the item, not a "⋮" menu | Same pattern as the documents panel; only two actions |
| Deleting the open chat (or all) goes to `/chat` | The conversation no longer exists |
| The list refreshes after every answer (`done` already invalidates the conversation queries) | New chats appear on top, updated ones move up |

## Tasks

- [x] 1. API, hooks, tag utils + tests.
- [x] 2. `Dialog` shell; `ConfirmDialog` on top of it.
- [x] 3. Sidebar components, edit dialog, `useConversationSidebar`; `ChatPage` layout with the drawer.
- [x] 4. Verify in the browser against the API; docs; Close-out.

## Acceptance criteria

- [x] AC1 — A new question adds its conversation at the top; clicking an item opens it; "Nuevo chat" goes to an empty `/chat`.
- [x] AC2 — Name and tags persist after reload; tag rules match the API; filtering by tag shows only matching conversations.
- [x] AC3 — Delete one / delete all ask first and update the list; deleting the open chat goes to `/chat`; another user never sees them.
- [x] AC4 — On a phone-width screen the sidebar opens and closes as a drawer.
- [x] AC5 — build, lint, tests, audit green; copy only in `es.ts`; titles and tags as plain text.

## Follow-ups

## Close-out

2026-12-11 — Done.

Evidence (API on 5146 + Vite on 5173, real GPU; Edge headless over DevTools with a **temporary portal user** created through the admin API and deleted at the end, so "delete all" never touched real chats; 17/17 PASS):

- AC1 — New user sees "Aún no tienes chats."; the first answer adds "¿Cuál es el horario de trabajo?" to the sidebar, highlighted as the open chat; "Nuevo chat" opens an empty `/chat`; a second chat appears on top; clicking an item opens it.
- AC2 — Edit dialog: name "Horario FE-05", tags `rrhh`, `Jornada`, ` RRHH ` → chips `rrhh`, `Jornada` (repeat ignoring case dropped, like the API); "Chat actualizado."; after reload the item shows "Horario FE-05 · rrhh · Jornada"; the "Jornada" chip shows only that chat and "Todas" shows both again.
- AC3 — Delete asked "¿Eliminar «…» y todos sus mensajes?", removed the open chat and went to `/chat`; "Borrar todos los chats" emptied the history and went to `/chat`. Isolation: the demo User's list did not contain the test chat and its messages answered `404`.
- AC4 — At 390 px the sidebar is hidden; "Chats" opens it as a drawer (with close button and backdrop); opening a chat closes it.
- AC5 — `npm run build` 0 errors, lint 0 findings, `npm test` 41/41 (+ `conversationTags`), `npm audit` 0 vulnerabilities, Prettier clean; titles and tags rendered as text.

Deviations:

- The drawer state is derived from "the chat it was opened for" instead of closing it in an effect (oxlint `set-state-in-effect`).
- On desktop the item reserves room for the edit / delete icons only on hover or focus, so titles are not cut early (CSS only, not re-run in the browser).
- The user's API was not running at the time; a local API was started on 5146 for the check and stopped afterwards.

Simplicity check: no new packages; `Dialog` shell shared (ConfirmDialog composes it; the users screen will reuse it); no menu component (two icon buttons, like the documents panel).
