# Frontend specs — React app

Order is mandatory. Each spec branches from `dev` and merges back into `dev` (see [`../../../AGENTS.md`](../../../AGENTS.md) §5). The next spec starts only after the previous one is merged.

| # | Spec | Status | Outcome |
| --- | --- | --- | --- |
| 01 | [Foundation](./FE-01-foundation.md) | Done | `web/` runs: Vite + React + TS, Tailwind tokens, proxy to the API, API client, base UI components, header layout |
| 02 | [Login & session](./FE-02-login-and-session.md) | Done | `/login`, session on boot, guards and navigation by role, logout, 401 → login |
| 03 | [Documents (Admin)](./FE-03-documents.md) | Done | Upload several PDFs with live progress, documents panel, open in a new tab, delete; axios client and layered modules |
| 04 | [Chat — conversation](./FE-04-chat-conversation.md) | Done | ChatGPT-like thread: streamed answers with progress steps, stop, retry, edit last question |
| 05 | [Chat — history sidebar](./FE-05-chat-history.md) | In progress | Own conversations on the left: open, rename, tags and filter, delete |
| 06 | [Voice dictation](./FE-06-voice-dictation.md) | Draft | Microphone fills the text box phrase by phrase |
| 07 | [Users (Admin)](./FE-07-users.md) | Draft | List, create, edit, activate/deactivate and delete portal users |
| 08 | [Final pass](./FE-08-final-pass.md) | Draft | Responsive, empty/error states, accessibility basics, joint check with the backend |

Track:

```text
Foundation ─────────── Admin ───────── Chat ──────────────────────────── Admin ───── Quality
FE-01 ──► FE-02 ──────► FE-03 ────────► FE-04 ──► FE-05 ──► FE-06 ──────► FE-07 ────► FE-08
```

`Draft` specs are intentionally lighter; each is refined and promoted to `Ready` with the user right before it starts.

The whole backend is done ([`../bc/README.md`](../bc/README.md)), so no frontend spec waits for the API.
