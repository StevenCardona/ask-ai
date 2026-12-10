# Frontend — Build plan

Ordered UI delivery after BC API is usable (auth + documents + chat SSE at minimum). Specs (later) map 1:1 to these units.

**Overview:** [`overview.md`](./overview.md) · **Architecture:** [`architecture.md`](./architecture.md) · **Design:** [`../../design/DESIGN.md`](../../design/DESIGN.md)

---

## Prerequisites

- BC gates for auth, documents, chat SSE green enough to develop against (local API + Scalar).
- Audio transcribe endpoint ready before mic UI gate.

## Order

| # | Unit | Outcome |
| --- | --- | --- |
| 1 | App foundation | Vite React TS, Tailwind tokens, router shell, i18n module, Vite proxy |
| 2 | Login + session | `/login`, `auth/me`, guards, logout |
| 3 | Chat base | Thread UI, composer (text+send), post message without mic |
| 4 | Chat SSE | Progress steps + duration + error handling |
| 5 | Documents admin | Multi-file upload zone with SSE progress, table, delete confirm |
| 6 | Role nav | Admin vs User menu; route protection |
| 7 | Voice dictation | Mic → transcribe → composer |
| 8 | Users admin (optional) | Create / deactivate |
| 9 | Polish | Empty states, toasts, trap-question UX, responsive chat |

## Gates (every unit)

- [ ] Tokens/components match DESIGN (dark AskAI)
- [ ] All new copy in `i18n/es.ts`
- [ ] No attachments / analytics
- [ ] Uses real BC endpoints only
- [ ] Update [`progress.md`](./progress.md)

## After frontend

Joint pass with BC on trap questions, OCR quality, and concurrency messaging (`busy`).
