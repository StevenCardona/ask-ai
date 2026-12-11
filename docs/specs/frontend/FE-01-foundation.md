# FE-01 — Foundation

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/fe-01-foundation` |
| Depends on | BC-11 (backend complete) |

## Goal

A Vite + React + TypeScript app in `web/` that builds clean, runs, and talks to the running API through the Vite proxy (same origin, cookies work). It has the AskAI dark theme from [`DESIGN.md`](../../design/DESIGN.md) as Tailwind tokens, Inter, the icon set, the folder structure every later spec follows, the API client, the base UI components of the board and the header layout with placeholder pages. No login, no real screens yet.

## Scope

**In:** scaffold, packages, Tailwind v4 tokens, Inter, Vite proxy, folder structure, `i18n/es.ts`, `shared/limits.ts`, `apiClient` + test, base UI components, `AppLayout` + `Header`, placeholder routes, dev-only `/dev/ui` preview, favicon and logos, npm scripts, ESLint + Prettier.

**Out:** login, guards, navigation by role (FE-02); SSE reader (FE-03, with its first use); any real screen (FE-02…FE-07); production hosting (not planned).

## Decisions

| Decision | Reason |
| --- | --- |
| npm | Installed with Node 24; pnpm is not |
| Tailwind v4 with `@tailwindcss/vite`, tokens in `index.css` `@theme` | No config file; DESIGN tokens become classes (`bg-background`, `text-on-surface-muted`, `rounded-lg`) |
| React Router, declarative `<Routes>` | Simple routes + guards; no data loaders needed |
| TanStack React Query for server state | Caching, refetch after mutations, one place for loading/error |
| `lucide-react` icons | Same line style as the board icons |
| Inter self-hosted (`@fontsource-variable/inter`) | No call to Google Fonts; works offline |
| Own `fetch` client, no axios | `fetch` is enough: credentials, JSON, ProblemDetails |
| No `@microsoft/fetch-event-source`; own small SSE reader in FE-03 | Unmaintained since 2021, retries and closes on hidden tabs by default; reading `event:`/`data:` lines over `fetch` is ~40 lines and testable |
| Context folders like the backend (`auth/`, `documents/`, `chat/`, `users/`, `audio/`) + `shared/` | Same mental model in both halves of the repo; each folder appears with its first real file |
| Spanish texts in one typed object `i18n/es.ts`, no i18n library | One language; typed keys catch typos at build time |
| API limits in `shared/limits.ts`, each with the backend config key in a comment | api-reference §5: change the frontend constant when the backend value changes |
| Logos: resized copies with ASCII names in `web/src/assets/`; black background hidden with `mix-blend-mode: screen` | Originals have spaces/accents and a black background; no image tool added to the repo |
| Vitest for logic only | User decision: tests for rules (API errors, SSE, WAV, upload checks); screens are checked by hand against the API |
| Dark only, no theme toggle | DESIGN: dark utility product; the board's moon icon is not shipped |
| `/dev/ui` route only in development (`import.meta.env.DEV`) | Lets the user check every base component against the board; not in the production build |

## Packages

| Kind | Packages |
| --- | --- |
| Runtime | `react`, `react-dom`, `react-router`, `@tanstack/react-query`, `lucide-react`, `@fontsource-variable/inter` |
| Dev | `vite`, `@vitejs/plugin-react`, `typescript`, ESLint (template config), `tailwindcss`, `@tailwindcss/vite`, `vitest`, `prettier` |

Nothing else in this spec.

## Expected result

```text
web/
  index.html  package.json  vite.config.ts  tsconfig*.json  eslint.config.js  .prettierrc
  public/favicon.ico
  src/
    main.tsx              QueryClientProvider + BrowserRouter + ToastProvider
    App.tsx               Routes: /login, /chat, /admin/documents, /admin/users (placeholders), /dev/ui (dev), * → /chat
    index.css             @import "tailwindcss"; @theme tokens; Inter; base styles; keyframes (dots, pulse)
    i18n/es.ts            Every visible text
    assets/               logo-mark.png, logo-wordmark.png
    shared/
      limits.ts
      api/apiClient.ts    request<T>(): credentials, JSON, ProblemDetails → ApiError
      api/apiClient.test.ts
      ui/                 Button, TextField, Badge, Spinner, ProgressBar, LoadingDots, Logo, Toast, ConfirmDialog
      layout/             AppLayout (Header + <Outlet/>), Header
      dev/UiPreviewPage.tsx
```

`apiClient`: sends `credentials: 'include'`, JSON body with `Content-Type`, `FormData` as is; on error reads ProblemDetails and throws `ApiError { status, code?, detail, retryAfterSeconds? }` (`detail` falls back to a generic Spanish text from `es.ts` when the response has none, e.g. `401`/`500`); `204` returns nothing.

Base components (board "Componentes clave"):

| Component | Variants / use |
| --- | --- |
| `Button` | `primary` (Enviar, Subir PDF), `secondary` (Cancelar), `destructive`, `icon` (send, mic, menu); optional lucide icon; disabled/loading |
| `TextField` | Label, optional leading icon (search), error text; `surface` field, `accent` focus ring |
| `Badge` | Pill with dot/spinner: `success` (Procesado), `processing`, `warning`, `error` |
| `Spinner`, `ProgressBar` | Accent colour; progress for uploads |
| `LoadingDots` | Logo mark + 3 animated dots — the chat "thinking" state |
| `Logo` | `mark` or `wordmark` |
| `Toast` (+ provider + hook) | Success / error, auto-dismiss, slide-in, close button |
| `ConfirmDialog` | Native `<dialog>`: title, text, confirm (destructive) + cancel |

## Tasks

- [ ] 1. Scaffold Vite `react-ts` in `web/`; remove demo files; strict TS; `@/` alias; npm scripts `dev`, `build` (`tsc -b && vite build`), `lint`, `test`, `format`.
- [ ] 2. Tailwind v4 + DESIGN tokens (colors, typography, radius, spacing) + Inter; ESLint `curly: all` and no `any`; Prettier.
- [ ] 3. Vite proxy `/api` and `/health` → `http://localhost:5146`.
- [ ] 4. `i18n/es.ts`, `shared/limits.ts`, `apiClient` + tests (ProblemDetails with code, without code, 204, `Retry-After`).
- [ ] 5. Base UI components; `AppLayout` + `Header` (logo; nav comes in FE-02); placeholder pages; `/dev/ui`.
- [ ] 6. Favicon and logos (resized ASCII copies of `docs/design/assets/`).
- [ ] 7. Update AGENTS.md commands and `architecture.md` only if something changed during the work; Close-out.

## Acceptance criteria

- [ ] AC1 — `npm run build` 0 errors; `npm run lint` 0 warnings; `npm test` green; `npm audit` no high/critical.
- [ ] AC2 — `npm run dev` opens `http://localhost:5173`: navy canvas, Inter, header with the AskAI logo, placeholder page.
- [ ] AC3 — `/dev/ui` shows every base component matching the board (Enviar, Cancelar, Procesado badge, search field, toast, dialog, logo + dots, progress bar).
- [ ] AC4 — With the API running, `/health` through the dev server answers `Healthy` (proxy, same origin).
- [ ] AC5 — No Spanish literal in `.tsx` files, no `any`; `git status` shows every new source file and no `node_modules/` or `dist/`.

## Follow-ups

## Close-out
