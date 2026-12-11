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
2. Fetch function + React Query hook in `<context>/<context>Api.ts` using `apiClient`.
3. Page in `<context>/<Context>Page.tsx`; components next to it; shared ones only if used by 2+ contexts.
4. Texts in `i18n/es.ts`; limits in `shared/limits.ts`.
5. Route in `App.tsx` with the right guard.

## UI checklist (every spec)

- [ ] Dark navy + indigo primary + cyan accent; Inter only
- [ ] All new copy in `es.ts`; backend `detail`/`message` shown as is
- [ ] User-provided text rendered as plain text
- [ ] No paperclip, no Analytics/Settings, upload caption says 50 MB
- [ ] SSE labels match the KB table
- [ ] Admin routes hidden and blocked for `User`
- [ ] Mic never sends audio to `/api/chat`; no browser speech APIs
