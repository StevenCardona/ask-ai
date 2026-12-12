# Frontend — Architecture

How the React client is built. The backend contract (endpoints, errors, SSE events, limits, UI rules) is [`../bc/api-reference.md`](../bc/api-reference.md) — read it before any API call. Visual tokens and components: [`../../design/DESIGN.md`](../../design/DESIGN.md). Specs and status: [`../../specs/frontend/README.md`](../../specs/frontend/README.md).

---

## Stack

| Layer | Choice | Role |
| --- | --- | --- |
| App | React + Vite + TypeScript (strict) | SPA in `web/` |
| Routing | React Router (declarative `<Routes>`) | Routes + role guards |
| Server state | TanStack React Query | Session (`me`), documents, conversations, messages, users |
| HTTP | Own `fetch` client (`shared/api/apiClient.ts`) | Cookies, JSON, ProblemDetails → `ApiError` |
| SSE | Own reader over `fetch` (`shared/api/readServerSentEvents.ts`) | Upload and chat streams are `POST`, so `EventSource` cannot be used |
| Styles | Tailwind CSS v4, tokens in `index.css` `@theme` | DESIGN tokens as classes; no component library |
| Icons / font | `lucide-react` · Inter self-hosted (`@fontsource-variable/inter`) | Board style; no external font call |
| Texts | `src/i18n/es.ts` | Every visible Spanish string |
| Tests | Vitest | Logic only: API errors, SSE reader, WAV encoder, upload checks |
| Dev proxy | Vite `server.proxy` `/api`, `/health` → `http://localhost:5146` | Same origin, so the session cookie just works |

---

## Routes and layout

| UI label (ES) | Path | Roles |
| --- | --- | --- |
| Iniciar sesión | `/login` | Public |
| Chat | `/chat`, `/chat/:conversationId` | Admin, User |
| Documentos | `/admin/documents` | Admin |
| Usuarios | `/admin/users` | Admin |

- Post-login default: `/chat`. Unknown path → `/chat`.
- **Header** (every page except login): logo with name, navigation for Admin (Chat · Documentos · Usuarios; a User has no navigation), and on the right the user block (initials avatar, name, small role, logout button).
- **Chat page:** left **sidebar with the conversation history** (new chat, list, tags filter) + thread + composer. Drawer on small screens.
- Admin pages: page title + content full width under the header.

---

## Folder structure

Same idea as the backend: one folder per context + `shared/`. A context folder appears with its first real file.

```text
web/
  index.html  package.json  vite.config.ts  tsconfig*.json  .oxlintrc.json  .prettierrc
  public/favicon.ico
  src/
    main.tsx            Providers (React Query, Router, Toasts)
    App.tsx             Routes + guards
    index.css           Tailwind + DESIGN tokens + Inter + keyframes
    i18n/es.ts          All visible texts
    assets/             Logos, robot illustration
    shared/
      limits.ts         API limits (each with its backend config key)
      api/              apiClient, readServerSentEvents (+ tests)
      ui/               Button, TextField, Badge, Spinner, ProgressBar, LoadingDots, Logo, Toast, ConfirmDialog
      layout/           AppLayout, Header
      dev/              UiPreviewPage (`/dev/ui`, development only)
    auth/               LoginPage, authApi (me, login, logout), guards
    documents/          DocumentsPage, UploadZone, UploadProgress, DocumentsTable, documentsApi
    chat/               ChatPage, ChatSidebar, Thread, Composer, chatApi
    audio/              Recorder, WAV encoder, audioApi
    users/              UsersPage, UserForm, usersApi
```

**Flow:** page (owns state, calls hooks) → components (props in, events out) → `<context>Api.ts` (fetch functions + React Query hooks) → `apiClient`. A helper used by one context lives in it; used by two or more → `shared/`.

---

## Rules

| Topic | Rule |
| --- | --- |
| Session | Cookie only (never stored in JS). `GET /api/auth/me` on boot; any `401` outside login clears the cache and goes to `/login` |
| Errors | Show `detail`/`message` as it comes; branch only on `code`. Texts of our own come from `es.ts` |
| Plain text | Answers, titles, tags, file names and user data are rendered as text, never `dangerouslySetInnerHTML` |
| Limits | Checked before sending, from `shared/limits.ts` |
| Language | Code, files, routes, keys in English; visible copy in Spanish via `es.ts` |
| Product | No chat attachments, no analytics/settings screens, no sources, no browser speech APIs |

---

## Chat UX ↔ SSE

Contract: [`api-reference.md` §6.2](../bc/api-reference.md#62-chat--post-apichat).

1. Composer text (≤ 1000 chars) → `POST /api/chat`; show "Enviando consulta…" at once.
2. While waiting: **logo + 3 animated dots** with the label of the last `status` step (KB §5). Append `delta` text as it arrives.
3. On `done`, **replace** the streamed text with `answer`, show "Respondido en X,X s" from `durationMs`, keep `conversationId` (URL `/chat/:conversationId`) and refresh the history.
4. On `error` (`chat.busy`, `chat.failed`), show its `message`; never fake an answer. Cancel = abort the request (nothing saved). Edit the last question → `replaceLastQuestion: true`.
5. Mic ([`api-reference.md` §4.6](../bc/api-reference.md#46-voice-dictation)): "Escuchando…" + level animation; Web Audio capture; on a pause of ~0.7 s encode the phrase as WAV (mono 16 kHz) and `POST /api/audio/transcribe` (`audio` + `previousText`); append `text` to the composer; on `503 audio.busy` keep the clip and retry. HTTPS required except on localhost.

## Documents UX ↔ SSE

Contract: [`api-reference.md` §6.1](../bc/api-reference.md#61-upload--post-apidocuments).

- Drop zone: several PDFs, 50 MB in total, checked before sending → `POST /api/documents`.
- Live list per file from the events (`started` → spinner, `uploaded` → Procesado, `failed` → error + `message`, `willRetry`), overall progress bar from `position`/`total`; `done` → summary toast + refetch. No polling: documents have no background status.
- Delete → confirm → `DELETE /api/documents/{id}`. OCR badge from `usedOcr`.
