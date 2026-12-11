# FE-08 — Final pass

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/fe-08-final-pass` |
| Depends on | FE-07 |

## Goal

The whole app checked end to end as one product: every screen works on desktop and phone width, empty and error states are honest and consistent, basic accessibility holds, and a joint pass with the backend confirms trap questions and `busy` messages look right in the UI.

## Scope

**In:** responsive review of every screen; empty states (no documents, no conversations, no users); error states (`500`, network down, `429`); accessibility basics (focus visible, labels, keyboard for composer, dialogs and menus, contrast of tokens); trap questions (off-topic, prompt injection, "¿qué documentos tienes?") and concurrency (`chat.busy`, `audio.busy` during uploads) seen in the UI; docs match the app. Fixes found are small; anything bigger becomes a follow-up.

**Out:** new features; analytics/settings screens; deployment.

## Acceptance criteria (draft)

- [ ] AC1 — Checklist of every screen × (desktop, phone) passed and written in the Close-out.
- [ ] AC2 — Trap questions and busy cases show only backend messages; nothing invented by the UI.
- [ ] AC3 — Keyboard-only run: log in, ask, cancel, upload, delete.

## Follow-ups

## Close-out
