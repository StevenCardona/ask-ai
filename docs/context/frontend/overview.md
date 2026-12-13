# Frontend — Overview

The **AskAI React client**: dark AskAI look, cookie session, header navigation by role, a ChatGPT-like chat with history, live progress and voice dictation, and admin screens for documents and users — on top of the finished backend API.

| Read next | For |
| --- | --- |
| [`architecture.md`](./architecture.md) | Stack, routes, layout, folders, rules |
| [`workflow.md`](./workflow.md) | How to work on the client |
| [`../bc/api-reference.md`](../bc/api-reference.md) | The API contract — never call anything that is not there |
| [`../../design/DESIGN.md`](../../design/DESIGN.md) + `design-system.png` | Tokens, components, screens |
| [`../knowledge-base/askai.md`](../knowledge-base/askai.md) | Product rules and Spanish texts |
| [`../../specs/frontend/README.md`](../../specs/frontend/README.md) | Spec order and status (the only place status is tracked) |

---

## Screens

| Screen | Path | Roles |
| --- | --- | --- |
| Login | `/login` | Public |
| Chat (history sidebar, thread, composer with mic) | `/chat`, `/chat/:conversationId` | Admin, User |
| Gestión de Documentos | `/admin/documents` | Admin |
| Usuarios | `/admin/users` | Admin |

## Out of scope (v0.1)

| Item | Notes |
| --- | --- |
| Chat paperclip / attachments | On the board only; forbidden by the DDS |
| Analytics, Settings, theme toggle, "¿Necesitas más ayuda?" | On the board only |
| Sources in answers | Until `ShowSources` is enabled in the API |
| Per-document permissions, multi-tenant | Not in the product |
| Deployment / production hosting | Not planned yet |

## Product principles

- **DESIGN tokens** — indigo/cyan on navy, Inter, dark only.
- **Board = atmosphere** — when it conflicts with the KB/DDS (attachments, analytics, 10 MB), the KB wins.
- **One texts file** — `i18n/es.ts`; no Spanish literals in components.
- **Cookie session** — nothing stored in `localStorage`.
- **Honest progress** — every upload and chat step and every backend message is shown; nothing faked.
- **API contract first** — no invented endpoints, fields or events.

## Success

- Admin logs in, uploads PDFs and watches the live progress, asks a question and sees the steps, the streamed answer and its time.
- User only reaches the chat; dictation fills the box for edit-before-send; history shows only their own chats.
