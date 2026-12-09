# Frontend — Workflow

How humans and agents must work on the AskAI web client.

---

## Before any change

1. Read [`overview.md`](./overview.md) → [`architecture.md`](./architecture.md) → this file → the **open frontend spec** → [`progress.md`](./progress.md).
2. Confirm BC contract in [`../bc/architecture.md`](../bc/architecture.md) — do not invent API shapes.
3. Visuals from [`../../design/DESIGN.md`](../../design/DESIGN.md) + `design-system.png`. Domain facts from [`../knowledge-base/askai.md`](../knowledge-base/askai.md).
4. If DESIGN board conflicts with KB/DDS (attachments, analytics, 10 MB), **KB/DDS wins**.

## Spec discipline

- One screen/feature ↔ one spec under `docs/specs/frontend/` (later).
- Follow [`build-plan.md`](./build-plan.md) order; close gate → update progress.

## Current focus

Blocked on BC usability for the unit under work. Foundation (tokens, router, i18n) can start once repo scaffolding exists.

## UI congruence checklist

- [ ] Dark navy + indigo primary + cyan accent
- [ ] Inter only
- [ ] No paperclip on chat
- [ ] No Analytics/Settings nav items
- [ ] Upload helper shows 50 MB (DDS)
- [ ] SSE labels match KB table
- [ ] Admin-only routes hidden/blocked for User

## Coding practices

- English identifiers; Spanish only via `i18n/es.ts`.
- Cookie credentials on fetch; Vite proxy in dev.
- Poll documents only while processing.
- Mic never sends audio into `/api/chat`.
