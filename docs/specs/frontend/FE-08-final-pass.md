# FE-08 — Final pass

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/fe-08-final-pass` |
| Depends on | FE-07 |

## Goal

The whole app checked end to end as one product: every screen works on desktop and phone width, empty and error states are honest and consistent, basic accessibility holds, and a joint pass with the backend confirms trap questions and `busy` messages look right in the UI. Small fixes only; anything bigger becomes a follow-up.

## Checklist

| Area | What is checked |
| --- | --- |
| Responsive | Login, chat (empty, thread, drawer), documents, users at 1280 px and 390 px: nothing cut, no page-level horizontal scroll (admin tables may scroll inside their box) |
| Known issue (FE-06) | Toasts cover the chat send button → move them where they never cover the composer |
| Empty states | No documents, no chats, no users |
| Error states | API unreachable (boot, login, lists, chat), `500`, `429` → Spanish message, nothing faked |
| Accessibility basics | Every button and field has a name (accessibility tree); visible focus; keyboard-only run: log in, ask, stop, open a chat, upload, delete, Esc closes dialogs |
| Backend joint pass | Trap questions (off-topic, prompt injection, "¿qué documentos tienes?", sources) and `busy` show only what the API answers |
| Docs | Frontend overview, KB and DESIGN describe the finished app |

## Tasks

- [ ] 1. Automated browser sweep (screens × widths, accessibility tree, keyboard-only run, API blocked) + trap questions.
- [ ] 2. Fix what the sweep finds (small fixes only).
- [ ] 3. Docs; Close-out with the checklist results.

## Acceptance criteria

- [ ] AC1 — Checklist of every screen × (desktop, phone) passed and written in the Close-out.
- [ ] AC2 — Trap questions and busy cases show only backend messages; nothing invented by the UI.
- [ ] AC3 — Keyboard-only run: log in, ask, stop, upload, delete.
- [ ] AC4 — build, lint, tests, audit green.

## Follow-ups

## Close-out
