# Frontend — Overview

Build the **AskAI React client**: dark-shell UI (board), cookie auth, chat with SSE progress + mic dictation, and admin document (and optional users) screens — on top of a stable BC API.

**Domain:** [`../knowledge-base/askai.md`](../knowledge-base/askai.md)  
**Design:** [`../../design/DESIGN.md`](../../design/DESIGN.md)  
**BC API contract:** [`../bc/api-reference.md`](../bc/api-reference.md)  
**Specs:** [`../../specs/frontend/`](../../specs/frontend/)

---

## Goal

A Vite + React + TypeScript SPA that feels like the AskAI board: sidebar workspace, chat empty-state, document management table — while respecting v0.1 product limits (no chat attachments, no analytics).

## In scope (Frontend)

| Piece | Status |
| --- | --- |
| App shell: router, auth guard, dark theme tokens from DESIGN | Not started |
| Login `/login` | Not started |
| Chat `/chat` (both roles) — text, SSE steps, duration, mic→transcribe→composer | Not started |
| Documents `/admin/documents` (Admin) — multi-file upload with live progress, delete confirm | Not started |
| Users `/admin/users` (Admin, optional) | Not started |
| `web/src/i18n/es.ts` — all user-visible Spanish strings | Not started |
| Vite dev proxy so cookie + UI share origin | Not started |

## Deferred / out of scope (v0.1)

| Item | Notes |
| --- | --- |
| Chat paperclip / file attach | Board only; forbidden by DDS |
| Analytics screen | Board only |
| Settings screen | Board only |
| Show sources in UI | Until `ShowSources` enabled in API config |
| Multi-tenant or per-doc ACL UI | Not in product |

## Product principles

- **Design tokens from DESIGN.md** — indigo/cyan on navy; Inter
- **Board = atmosphere** — adapt components to DDS rules when they conflict
- **i18n single file** — no scattered Spanish literals in components
- **Cookie session** — credentials on API client; no JWT in localStorage
- **Honest progress** — every upload step and failure message from the backend is shown
- **BC contract first** — do not invent endpoints or SSE events

## Success

- Admin can log in, upload PDFs, watch the live progress, ask a question, see SSE steps + answer timing
- User can only reach chat; mic fills composer for edit-before-send
- Empty CMS-like case: no docs → chat still fails closed with fixed no-answer when retrieval empty
- UI matches AskAI dark system without shipping analytics/attachments
