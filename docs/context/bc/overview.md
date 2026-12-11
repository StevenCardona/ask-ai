# BC — Overview

What the AskAI backend does today. Status of each spec: [`specs/bc/README.md`](../../specs/bc/README.md).

| Read next | For |
| --- | --- |
| [`api-reference.md`](./api-reference.md) | Every endpoint, error code, SSE event and limit — the frontend contract |
| [`architecture.md`](./architecture.md) | How it is built: projects, flows, configuration |
| [`security.md`](./security.md) | Every OWASP protection, with code and verification |
| [`workflow.md`](./workflow.md) | How to add a use case or endpoint |
| [`../knowledge-base/askai.md`](../knowledge-base/askai.md) | Product rules and Spanish texts |

---

## What it does

An ASP.NET Core API (.NET 10) on PostgreSQL (Neon) with all AI running locally through LM-Kit.NET on one 4 GB GPU.

| Area | Behaviour |
| --- | --- |
| **Auth** | Email + password, cookie session checked against the database on every request. Roles `Admin` / `User`. Two demo accounts seeded from config. Lockout after 5 wrong passwords |
| **Users** (Admin) | List, create, edit, activate/deactivate and delete portal users. Admin accounts are never managed through the API |
| **Documents** (Admin) | Upload several PDFs in one request; each is checked, saved and indexed right away (one at a time, all or nothing), with live progress over SSE. Scanned pages go through OCR. List and delete |
| **Chat** (any user) | ChatGPT-like: questions answered **only** from the documents, streamed word by word over SSE, with follow-up context, edit-last-question and cancel. Fixed no-answer message when nothing matches. Answers never mention files or pages |
| **History** | Each user sees only their own conversations: rename, tag, filter by tag, delete one or all |
| **Voice dictation** | WAV phrase in, Spanish text out (Whisper) to fill the chat box. Audio is never stored |
| **Security** | OWASP Top 10 + LLM Top 10 baseline: rate limits, body limits, headers, HTTPS outside development, prompt-injection and leak protections |

## AI on one GPU

| Job | Model / tool |
| --- | --- |
| Chat answers and follow-up rewriting | `qwen3.5:2b` (greedy, reasoning off) |
| Embeddings | `embeddinggemma-2` |
| OCR | LM-Kit native OCR (CPU, Spanish), only on pages without text |
| Dictation | `whisper-small` |

All models load once at startup. One heavy task uses the GPU at a time (`GpuLock`): uploads wait their turn; questions and dictation answer "busy" if they would wait too long.

## Not in the backend (yet)

| Item | Where |
| --- | --- |
| React app | Frontend phase ([`../frontend/overview.md`](../frontend/overview.md)) |
| Whisper model confirmation with real microphone recordings | Frontend phase (BC-11 decision) |
| Deployment (hosting, HTTPS certificate, production Neon branch) | Not planned yet |

## Known limits (measured in BC-11)

- **Noisy scans** (photocopies, grey paper, specks) are read with word errors by the native OCR, so some of their answers are missed or incomplete. Clean scans and text PDFs are exact. A vision OCR model fixes it but needs a GPU with more than 4 GB.
- **Follow-ups that drop the subject** ("¿Y para mi esposa?") are sometimes not understood; the assistant then says it found nothing — it does not invent.

## Principles

- **Local-only AI** — LM-Kit only; no external AI APIs or paid services.
- **Strict RAG** — answer from the documents or say so with the fixed message; never invent.
- **One shared corpus** — every document is visible to every authenticated user.
- **Simple and professional** — the golden rule in [`AGENTS.md`](../../../AGENTS.md) §1.
