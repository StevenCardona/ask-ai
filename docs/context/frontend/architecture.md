# Frontend — Architecture

React client structure for AskAI. The backend contract (endpoints, errors, SSE events, limits, UI rules) is [`../bc/api-reference.md`](../bc/api-reference.md) — read it before any API call. Visual tokens from [`../../design/DESIGN.md`](../../design/DESIGN.md).

---

## Stack

| Layer | Choice | Role |
| --- | --- | --- |
| App | React + Vite + TypeScript | SPA |
| Routing | react-router | Routes + role guards |
| Server state | TanStack React Query | Documents list, auth/me, history |
| SSE | `@microsoft/fetch-event-source` | POST SSE for chat (native EventSource cannot POST) |
| Styles | Tailwind CSS | Map DESIGN tokens; no heavy component library required |
| i18n | `web/src/i18n/es.ts` | All user-visible Spanish strings |
| Dev proxy | Vite server proxy | Same-origin cookies with API |

---

## Language rules

| Layer | Language |
| --- | --- |
| Source files, components, hooks, API client keys | English |
| Routes | English (`/login`, `/chat`, `/admin/documents`, `/admin/users`) |
| Visible copy | Spanish via `i18n/es.ts` |

---

## Routes

| UI label (ES) | Path | Roles |
| --- | --- | --- |
| Iniciar sesión | `/login` | Public |
| Chat | `/chat` | Admin, User |
| Documentos | `/admin/documents` | Admin |
| Usuarios | `/admin/users` | Admin (optional) |

Post-login default: `/chat`.  
Admin nav: Chat + Documentos (+ Usuarios). User nav: Chat only.

---

## Folder structure

```text
/web
  src/
    pages/         LoginPage, ChatPage, DocumentsPage, UsersPage
    api/           API client + SSE reader
    components/    shell, chat, documents, ui primitives
    i18n/es.ts     All user-visible texts (Spanish)
    styles/        Tailwind + CSS variables from DESIGN
    App.tsx        Router + guards
```

**Flow:** page (smart) → components (dumb) → `api/` hooks. Prefer React Query for remote state; local UI state for composer/mic.

---

## Auth

- Login → auth cookie from API.
- `GET /api/auth/me` on boot / route enter.
- Guards redirect anonymous → `/login`; non-admin → away from `/admin/*`.
- Logout clears session via API.

---

## Chat UX ↔ SSE

Contract: [`api-reference.md` §6.2](../bc/api-reference.md#62-chat--post-apichat).

1. User submits composer text (1000-char limit enforced client-side too).
2. Show progress labels from `i18n` mapped to `step` events; append `delta` text as it arrives.
3. On `done`, **replace** the streamed text with `answer` + “Respondido en X,X s” from `durationMs`.
4. On `error` (`chat.busy`, `chat.failed`), show its `message`; do not fake an answer. Cancel = abort the request.
5. Mic (phrase by phrase, [`api-reference.md` §4.6](../bc/api-reference.md#46-voice-dictation)): show “Escuchando…” with a level animation; capture with the Web Audio API; on a pause of ~0.7 s encode the phrase as WAV (mono 16 kHz) and `POST /api/audio/transcribe` (`audio` + `previousText` = composer text); append `text` to the composer; on `503 audio.busy` keep the audio and retry; user edits, then sends. HTTPS required except localhost.

**No attachments** in composer (ignore board paperclip).

---

## Documents UX

- Upload zone (several PDFs, 50 MB in total, checked before sending) → `POST /api/documents` and read the SSE events (`started`, `uploaded`, `failed`, `done`); show each event `message`; refetch the list on `done`.
- Delete → confirm → `DELETE /api/documents/{id}`.
- Show the OCR flag.
- Caption max size: **50 MB** (DDS), not the board’s 10 MB label.

---

## Design system mapping

| DESIGN token | Tailwind / CSS |
| --- | --- |
| background `#0F172A` | `--color-background` / `bg-background` |
| surface `#1E293B` | cards, sidebar, inputs |
| primary `#6366F1` | buttons, user bubble, active nav |
| accent `#06B6D4` | focus, progress |
| success `#22C55E` | Ready badge, success toast |
| font Inter | `font-sans` |

Shared chrome: icon sidebar + workspace. Empty chat may use robot illustration from `docs/design/assets/` when exported.

---

## Anti-patterns

- Don’t: ship Analytics/Settings routes, chat paperclip, JWT in localStorage, hardcode Spanish in JSX, call external speech APIs.
- Do: one i18n module, role-aware nav, live upload progress from SSE, DESIGN tokens consistently.
