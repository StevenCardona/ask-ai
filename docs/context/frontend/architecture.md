# Frontend — Architecture

How the React client is built. The backend contract (endpoints, errors, SSE events, limits, UI rules) is [`../bc/api-reference.md`](../bc/api-reference.md) — read it before any API call. Visual tokens and components: [`../../design/DESIGN.md`](../../design/DESIGN.md). Specs and status: [`../../specs/frontend/README.md`](../../specs/frontend/README.md).

---

## Stack

| Layer | Choice | Role |
| --- | --- | --- |
| App | React + Vite + TypeScript (strict) | SPA in `web/` |
| Routing | React Router (declarative `<Routes>`) | Routes + role guards |
| Server state | TanStack React Query | Session (`me`), documents, conversations, messages, users |
| HTTP | axios, wrapped once in `shared/api/httpClient.ts` | `httpClient.get/post/put/patch/delete<T>` return the data; cookie sent; every error → `ApiError` |
| SSE | `httpClient.stream` (axios `fetch` adapter) + own reader `shared/api/readServerSentEvents.ts` | Upload and chat streams are `POST`, so `EventSource` cannot be used |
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
- **Chat page:** left **sidebar with the conversation history** (new chat, tag filter, list with edit name + tags and delete, delete all) + thread + composer. Drawer on small screens. The tag filter works on the full list on the client (same rule as `?tag=`).
- Admin pages: page title + content full width under the header.

---

## Folder structure

Same idea as the backend: one folder per module (`auth`, `documents`, `chat`, `audio`, `users`) + `shared/` + `app/`. **Every module has the same layers**; a layer folder appears with its first file.

```text
web/
  index.html  package.json  vite.config.ts  tsconfig*.json  .oxlintrc.json  .prettierrc
  public/favicon.ico
  src/
    main.tsx                 Vite entry: providers (React Query, Router, Toasts) + <App/>
    index.css                Tailwind + DESIGN tokens + Inter + keyframes
    i18n/es.ts               All visible texts
    assets/                  Logos
    app/                     App shell (may use any module)
      App.tsx                Routes + guards
      queryClient.ts         React Query client; any 401 ends the session
      layout/                AppLayout (smart) → Header → UserMenu; PlaceholderPage (until each screen exists)
    shared/                  Used by 2+ modules; never imports a module
      api/                   httpClient (axios), apiError (ApiError), readServerSentEvents
      components/            Button, TextField, PasswordField, Badge, Alert, Spinner, ProgressBar, LoadingDots,
                             Logo, PageHeader, Dialog (+ ConfirmDialog on top of it), ToastProvider
      hooks/                 useToast
      constants/limits.ts    API limits (each with its backend config key)
      utils/                 format (sizes, dates), initials
      tests/
      dev/                   UiPreviewPage (`/dev/ui`, development only)
    <module>/                e.g. documents/
      DocumentsPage.tsx      The route page (smart)
      apis/                  documentsApi.ts — only the endpoints
      hooks/                 useDocuments.ts, useDeleteDocument.ts, useUploadDocuments.ts, useDocumentUpload.ts,
                             documentsQueryKeys.ts
      models/                document.ts, upload.ts — types only
      components/            UploadZone/ (UploadZone, SelectedFiles, SelectedFileChip), UploadProgress/ (…Row),
                             DocumentList/ (DocumentList, DocumentListItem)
      utils/                 uploadRows.ts, fileSelection.ts — pure functions
      tests/                 uploadRows.test.ts, fileSelection.test.ts
```

## Layers

| Layer | Contains | Never |
| --- | --- | --- |
| `apis/` | One object per module (`documentsApi`), one method per endpoint, typed with `models/`, calling `httpClient` | React, state, toasts, React Query |
| `hooks/` | One React Query hook per file (`useDocuments`, `useDeleteDocument`…) + the module's query keys; logic hooks that keep a page thin (`useDocumentUpload`) | JSX |
| `models/` | Types and interfaces of the module | Logic |
| `components/` | **Dumb** components: props in, events out, only UI state (open, hover, drag). A folder per component when it has subcomponents | Data hooks, API calls |
| `<Module>Page.tsx` | **Smart**: calls the hooks, owns the page state, composes the components | Raw API calls |
| `utils/` | Pure functions | React |
| `tests/` | Vitest for `utils/`, the API layer and other logic | Screen tests (decided: logic only) |

Smart by nature (documented exceptions): route guards (`RequireSession`, `RequireAdmin`) and `AppLayout`.

**Flow:** `Page` → `hooks/` → `apis/` → `shared/api/httpClient` → `/api/...`.

**Composition:** containers take `children` instead of data lists: the page composes `<DocumentList>{documents.map(… <DocumentListItem/>)}</DocumentList>` and `<UploadProgress>{… <UploadProgressRow/>}</UploadProgress>`; `PageHeader` takes an `actions` slot; `PasswordField` wraps `TextField`.

**Imports:** `@/…` for `shared/`, `app/`, `i18n/` and other modules; relative (`./`, `../`) inside a module.

## HTTP client

`shared/api/httpClient.ts` is the only place that knows axios:

- `axios.create({ baseURL: '/api', withCredentials: true })`; no timeout (uploads take minutes). Paths are relative (`'/documents'`), never absolute URLs.
- A response interceptor turns every failure into `ApiError { status, code?, detail, retryAfterSeconds? }` (`apiError.ts`: ProblemDetails, `Retry-After`, network → status 0). A cancelled request (`AbortSignal`) rejects with axios' `CanceledError`.
- `get/post/put/patch/delete<T>()` resolve with `response.data`; `FormData` bodies are sent as multipart.
- `stream()` posts with the `fetch` adapter and `responseType: 'stream'` and resolves with the body stream for `readServerSentEvents`.

---

## Rules

| Topic | Rule |
| --- | --- |
| Session | Cookie only (never stored in JS). `GET /api/auth/me` on boot; any `401` outside login clears the cache and goes to `/login` |
| Errors | Show `detail`/`message` as it comes; branch only on `code`. Texts of our own come from `es.ts` |
| Plain text | Answers, titles, tags, file names and user data are rendered as text, never `dangerouslySetInnerHTML` |
| Limits | Checked before sending, from `shared/constants/limits.ts` |
| Language | Code, files, routes, keys in English; visible copy in Spanish via `es.ts` |
| Product | No chat attachments, no analytics/settings screens, no sources, no browser speech APIs |

---

## Chat UX ↔ SSE

Contract: [`api-reference.md` §6.2](../bc/api-reference.md#62-chat--post-apichat).

1. Composer text (≤ 1000 chars) → `POST /api/chat`; show "Enviando consulta…" at once.
2. While waiting: **logo + 3 animated dots** with the label of the last `status` step (KB §5). Append `delta` text as it arrives.
3. On `done`, **replace** the streamed text with `answer`, show "Respondido en X,X s" from `durationMs`, keep `conversationId` (URL `/chat/:conversationId`) and refresh the history.
4. On `error` (`chat.busy`, `chat.failed`), show its `message` with "Reintentar"; never fake an answer. Stop = abort the request (nothing saved). Edit the last question → `replaceLastQuestion: true` (the old pair is hidden meanwhile and comes back if it fails or is stopped). The exchange being answered lives only in `useChatConversation`; the React Query cache holds only what the API saved.
5. Mic ([`api-reference.md` §4.6](../bc/api-reference.md#46-voice-dictation)): "Escuchando…" + level animation; Web Audio capture; on a pause of ~0.7 s encode the phrase as WAV (mono 16 kHz) and `POST /api/audio/transcribe` (`audio` + `previousText`); append `text` to the composer; on `503 audio.busy` keep the clip and retry every 3 s (up to 5 tries). Phrases go one at a time so `previousText` (last 500 chars of the box) includes the previous one. Push to talk: hold Ctrl+D or hold the mic; letting go stops and the last phrase is written. Lives in the `audio/` module (`useDictation`, `usePushToTalkShortcut`, `MicButton` with the voice bars and "Escuchando…" / "Transcribiendo…"); the composer only offers a `micButton` slot and `sendBlockedReason` (send disabled while dictating). Capture uses a `ScriptProcessorNode` (no separate worklet module); one capture at a time. HTTPS required except on localhost.

## Documents UX ↔ SSE

Contract: [`api-reference.md` §6.1](../bc/api-reference.md#61-upload--post-apidocuments).

- Drop zone: several PDFs, 50 MB in total, checked before sending → `POST /api/documents`.
- Live list per file from the events (`started` → spinner, `uploaded` → Procesado, `failed` → error + `message`, `willRetry`), overall progress bar = finished files / selected files; `done` → summary toast + refetch. No polling: documents have no background status.
- Left panel with the documents: **Ver** opens `GET /api/documents/{id}/file` in a new tab (browser viewer: view, download, print); **Eliminar** → confirm → `DELETE /api/documents/{id}`. No OCR flag.
