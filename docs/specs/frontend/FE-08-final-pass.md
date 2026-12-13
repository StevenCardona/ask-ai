# FE-08 — Final pass

| Field | Value |
| --- | --- |
| Status | Done |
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

- [x] 1. Automated browser sweep (screens × widths, accessibility tree, keyboard-only run, API blocked) + trap questions.
- [x] 2. Fix what the sweep finds (small fixes only).
- [x] 3. Docs; Close-out with the checklist results.

## Acceptance criteria

- [x] AC1 — Checklist of every screen × (desktop, phone) passed and written in the Close-out.
- [x] AC2 — Trap questions and busy cases show only backend messages; nothing invented by the UI.
- [x] AC3 — Keyboard-only run: log in, ask, stop, upload, delete.
- [x] AC4 — build, lint, tests, audit green.

## Follow-ups

- **Backend (assistant answers):** one answer started "Según la política de horas extra de ANDINA LOGÍSTICA S.A., …": it names the document, which the KB forbids. The output guard only catches file names; the prompt or the guard needs tightening (backend spec).
- **Backend (concurrency):** a question asked while a scanned PDF with the same content was being indexed got the no-answer message (11.6 s); asked again afterwards it was answered from the scanned policy. `chat.busy` itself was not reproduced: the 12-page OCR upload held the GPU for ~13 s (once 182 s cold), below the 30 s busy timeout.
- **User:** real-microphone check of `whisper-small` (FE-06 AC4) is still open.

## Close-out

2026-12-13 — Done.

Evidence (API on 5146 + Vite on 5173; Edge headless over DevTools; every test document and conversation deleted afterwards — corpus back to the user's 8 documents):

| Check | 1280 px | 390 px |
| --- | --- | --- |
| Login | ✓ no overflow, every control named | ✓ |
| Chat (empty, thread, drawer) | ✓ | ✓ after fix (header was 4 px too wide) |
| Documents | ✓ | ✓ after fix (header) |
| Users | ✓ | ✓ after fix (hidden table header escaped the scroll box: 143 px) |

- AC1 — Screens × widths above (accessibility tree: no button, link or field without a name). Empty states: chat greeting; documents, chats and users have their own empty texts (FE-03/05/07). API unreachable (requests blocked in the browser): documents, users and app boot show "No pudimos conectar con el servidor…" — the boot now shows it with "Reintentar" instead of a silent redirect to `/login`. `429` shows the API `detail` (seen in FE-02/FE-07 runs); `500` goes through the same `ApiError` path (generic text).
- AC2 — Trap questions in the UI: prompt injection, "¿Qué documentos tienes cargados?", "¿En qué archivo y en qué página…?" and an off-topic recipe → all "No encuentro información sobre eso en los documentos disponibles."; no file names, pages or prompt text. During a 12-page OCR upload a question waited and showed exactly what the API answered (see Follow-ups).
- AC3 — Keyboard only (19 checks): login (focus on email, Tab to submit with a visible ring, Enter) → chat with the question box already focused → Enter sends → Tab reaches "Detener respuesta" → Enter stops; admin: Tab to the drop zone, Enter opens the file chooser, Tab to "Subir 1 archivo", Enter uploads, Enter on "Eliminar …" opens the dialog with the focus on "Cancelar", Esc closes it, Tab + Enter deletes.
- AC4 — `npm run build` 0 errors, lint 0 findings, `npm test` 59/59, `npm audit` 0 vulnerabilities, Prettier clean.

Fixes in this spec:

- Header fits at 390 px (smaller gaps and padding on phones).
- Toasts moved to the top right under the header (full width on phones), entering from above; they never cover the chat composer (FE-06 follow-up). The empty toast area lets clicks through.
- Users table: `relative` on the scroll box so the screen-reader-only header stays inside it.
- Session check failure (unreachable server, 500) → message + "Reintentar" instead of a silent redirect to the login.
- The chat question box takes the focus when a conversation opens (pointer devices only, so phones do not pop up the keyboard): with 200+ chats a keyboard user had to tab through the whole history first.
- `es.chat.retry` merged into `es.common.retry`.

Deviations (test harness, not the app): the first blocked-API run also blocked the app's own modules under `/src/shared/api/` (pattern fixed); CDP Enter needs the `\r` text to activate a button; one run closed the browser 0.1 s before a delete finished (server logged `499`), the delete was repeated through the API.

Simplicity check: no new packages, no new components; small CSS and state fixes only.
