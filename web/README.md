# AskAI — Web

The React client of AskAI: login, a ChatGPT-like chat with history and voice dictation, and admin screens for documents and users. It only talks to the AskAI API. General view of the product: [`../README.md`](../README.md).

| Read next | For |
| --- | --- |
| [`docs/context/frontend/overview.md`](../docs/context/frontend/overview.md) | Screens, scope, product principles |
| [`docs/context/frontend/architecture.md`](../docs/context/frontend/architecture.md) | Stack, routes, folders, layers, HTTP client, SSE |
| [`docs/context/frontend/workflow.md`](../docs/context/frontend/workflow.md) | How to add a screen or an API call, UI checklist |
| [`docs/context/bc/api-reference.md`](../docs/context/bc/api-reference.md) | The API contract — never call an endpoint or read a field that is not there |
| [`docs/design/DESIGN.md`](../docs/design/DESIGN.md) | Colours, type, components |

---

## Stack

React 19 · Vite · TypeScript (strict) · React Router · TanStack React Query · axios · Tailwind CSS v4 · lucide-react icons · Inter (self-hosted) · Vitest · oxlint · Prettier. No state library, no component library.

## Run it

```bash
npm install
npm run dev        # http://localhost:5173 — proxies /api and /health to the API on http://localhost:5146
npm run build      # type check + production build into dist/
npm run lint       # oxlint, warnings fail
npm test           # Vitest
npm audit
```

The API must be running (see [`../backend/README.md`](../backend/README.md)). Log in with the demo accounts from `/.env`: the Admin sees Chat · Documentos · Usuarios, the User only the chat.

## Screens

| Screen | Path | Who | What |
| --- | --- | --- | --- |
| Login | `/login` | Everyone | Email + password; the session is an HttpOnly cookie |
| Chat | `/chat`, `/chat/:conversationId` | Admin, User | History sidebar (rename, tags, filter, delete), thread with live steps and streamed answer, stop, retry, edit last question, microphone |
| Documentos | `/admin/documents` | Admin | Upload several PDFs with live progress, list, open in a new tab, delete |
| Usuarios | `/admin/users` | Admin | List, create, edit, activate/deactivate, delete |

## Code layout

```text
src/
  main.tsx  index.css            Entry (providers) · Tailwind + DESIGN tokens
  i18n/es.ts                     Every visible Spanish text
  app/                           Routes and guards (App.tsx), React Query client, header layout
  shared/                        Used by 2+ modules: api/ (httpClient, ApiError, SSE reader), components/, hooks/,
                                 constants/limits.ts (API limits), utils/
  auth/  chat/  documents/  audio/  users/      One folder per module, all with the same layers:
    <Module>Page.tsx             Smart page: calls hooks, composes components
    apis/                        Only the endpoints, through httpClient
    hooks/                       One React Query hook per file + page-logic hooks
    models/                      Types
    components/                  Dumb components (props in, events out)
    utils/  tests/               Pure functions and their Vitest tests
```

Data flows **page → hooks → apis → `shared/api/httpClient` → `/api/...`**. Streams (upload progress, chat answers) are `POST` + Server-Sent Events read with `shared/api/readServerSentEvents` — never `EventSource`.

## Rules that matter

- **Session:** cookie + `GET /api/auth/me` on boot; any `401` sends to `/login`. Nothing in `localStorage`.
- **Text:** Spanish only in `i18n/es.ts`; answers and user data rendered as plain text, never HTML.
- **Style:** DESIGN tokens from `index.css` (`@theme`); no hex colours in components.
- **Errors:** show the API's `detail`/`message` as it comes; branch only on `code`.
- **TypeScript:** strict, no `any`, named exports, braces always, full names. Lint warnings fail the build check.
- **Voice:** the microphone records WAV phrases and sends them to `/api/audio/transcribe`; the text lands in the box for editing. No browser speech APIs.

Full rules: [`../AGENTS.md`](../AGENTS.md) §6–7 and [`docs/context/frontend/architecture.md`](../docs/context/frontend/architecture.md#rules).
