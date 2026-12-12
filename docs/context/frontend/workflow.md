# Frontend — Workflow

How humans and agents work on the AskAI web client. Branches and spec flow: [`AGENTS.md`](../../../AGENTS.md) §5 (same as backend).

---

## Before any change

1. Read [`overview.md`](./overview.md) → [`architecture.md`](./architecture.md) → this file → the active spec in [`../../specs/frontend/`](../../specs/frontend/README.md).
2. Check the API contract in [`../bc/api-reference.md`](../bc/api-reference.md) — do not invent API shapes.
3. Visuals from [`../../design/DESIGN.md`](../../design/DESIGN.md) + `design-system.png`; domain facts and Spanish texts from [`../knowledge-base/askai.md`](../knowledge-base/askai.md).
4. If the board conflicts with the KB/DDS (attachments, analytics, 10 MB), **the KB wins**.

## Running it

- API: `dotnet run --project backend/src/AskAI.WebApi` (from scripts: `--no-launch-profile`, see [`../bc/workflow.md`](../bc/workflow.md#practical-tips)). Demo accounts come from `.env`.
- Web: `npm run dev` in `web/` → `http://localhost:5173`; the Vite proxy sends `/api` and `/health` to `http://localhost:5146`.
- Verify every spec in the browser against the running API, not only with tests.

## Adding a screen or API call

1. Find the endpoint and its errors in `api-reference.md`.
2. Types in `<module>/models/`; the endpoint in `<module>/apis/<module>Api.ts` through `httpClient` (nothing else there).
3. One React Query hook per file in `<module>/hooks/` (query key in `<module>QueryKeys.ts`); page logic that would bloat the page → a logic hook there too.
4. Dumb components in `<module>/components/` (a folder when a component has subcomponents); the smart `<Module>Page.tsx` calls the hooks and composes them. Shared components only when 2+ modules use them.
5. Pure helpers in `<module>/utils/` with Vitest in `<module>/tests/`.
6. Texts in `i18n/es.ts`; limits in `shared/constants/limits.ts`.
7. Route in `app/App.tsx` with the right guard.

## UI checklist (every spec)

- [ ] Dark navy + indigo primary + cyan accent; Inter only
- [ ] All new copy in `es.ts`; backend `detail`/`message` shown as is
- [ ] User-provided text rendered as plain text
- [ ] No paperclip, no Analytics/Settings, upload caption says 50 MB
- [ ] SSE labels match the KB table
- [ ] Admin routes hidden and blocked for `User`
- [ ] Mic never sends audio to `/api/chat`; no browser speech APIs
