# AskAI

A web app where an admin uploads company PDFs and people ask questions in a chat. A local AI answers from those PDFs: every fact comes from the documents, and the assistant applies them to the person's situation (calculates, compares, guides). Everything runs on one machine with a 4 GB NVIDIA GPU — no external AI services.

| | |
| --- | --- |
| Backend | ASP.NET Core (.NET 10) · PostgreSQL on Neon · LM-Kit.NET for all AI → [`backend/README.md`](backend/README.md) |
| Frontend | React · Vite · TypeScript · Tailwind → [`web/README.md`](web/README.md) |
| Status | Backend specs BC-01…BC-12 and frontend specs FE-01…FE-08 done — ready for user testing |

---

## What it does

| Who | Can |
| --- | --- |
| **Admin** | Upload several PDFs at once with live progress (scanned pages go through OCR), list, open and delete them · manage portal users (create, edit, activate/deactivate, delete) · use the chat |
| **User** | Chat: ask in writing or by voice, see each step while the answer is written word by word, cancel, edit the last question · own history with names and tags |

How a question is answered: the question is turned into a vector, the most similar fragments of the PDFs are found, and the model answers with only those fragments, today's date and the rules in `assistant.json`. If nothing related is found, it answers a fixed "No encuentro información…" without calling the model. Off-topic questions (general culture, poems, unrelated math) get the same message. Details: [`docs/context/bc/architecture.md`](docs/context/bc/architecture.md#query-flow-rag).

### AI models (all local, LM-Kit.NET)

| Job | Model |
| --- | --- |
| Answers | `qwen3.5:4b` (part on the GPU, part on the CPU) |
| Document search | `embeddinggemma-2` |
| Voice dictation | `whisper-small` |
| Scanned pages | LM-Kit native OCR |

---

## Run it

Requirements: .NET 10 SDK, Node.js 24, an NVIDIA GPU with 4 GB (CUDA), a Neon (PostgreSQL) database.

```bash
cp .env.example .env                                   # fill in the connection string and the two demo accounts
dotnet ef database update -p backend/src/AskAI.Database -s backend/src/AskAI.WebApi
dotnet run --project backend/src/AskAI.WebApi          # API on http://localhost:5146 · docs at /scalar/v1
cd web && npm install && npm run dev                   # app on http://localhost:5173
```

The first start downloads the AI models (~4 GB) to LM-Kit's folder in `%LOCALAPPDATA%`. If Neon is asleep, the API retries the connection for a few seconds before starting. More: [`backend/README.md`](backend/README.md), [`web/README.md`](web/README.md).

---

## Repository

```text
README.md                This file
AGENTS.md  CLAUDE.md     Rules for anyone (person or AI agent) who changes the code — read before working
.env.example             Configuration template (the real .env is never committed)
backend/                 .NET solution: API, use cases, database, AI, tests
web/                     React app
docs/
  context/
    knowledge-base/      Product truth (Spanish): rules, limits, texts
    bc/                  Backend: overview, architecture, API reference, security, workflow
    frontend/            Frontend: overview, architecture, workflow
    future/              Ideas for later — not planned yet
  specs/                 What was built, spec by spec, with its evidence (bc/, frontend/)
  design/                Visual system (DESIGN.md)
```

## Documentation map

| I want to… | Read |
| --- | --- |
| Understand the product and its rules | [`docs/context/knowledge-base/askai.md`](docs/context/knowledge-base/askai.md) |
| See what the backend does and its known limits | [`docs/context/bc/overview.md`](docs/context/bc/overview.md) |
| Call the API (endpoints, errors, SSE events) | [`docs/context/bc/api-reference.md`](docs/context/bc/api-reference.md) |
| Know how security is handled (OWASP) | [`docs/context/bc/security.md`](docs/context/bc/security.md) |
| See how the React app is built | [`docs/context/frontend/overview.md`](docs/context/frontend/overview.md) |
| Know what was built, when and why | [`docs/specs/bc/README.md`](docs/specs/bc/README.md) · [`docs/specs/frontend/README.md`](docs/specs/frontend/README.md) |
| Propose or plan something new | [`docs/context/future/README.md`](docs/context/future/README.md) |
| Change code | [`AGENTS.md`](AGENTS.md) first |

## How the work was done

Work is split into **specs**: one spec = one outcome = one branch, merged into `dev` after its acceptance criteria are checked; `main` holds the stable version. Every spec file keeps its plan, decisions, evidence and a close-out.

| Phase | Specs | Result |
| --- | --- | --- |
| Backend core | BC-01 … BC-12 | Foundation, database, auth and users, document upload with indexing and OCR, chat with streamed answers and history, OWASP security baseline, voice dictation, docs, calibration with realistic documents, an assistant that reasons with the documents |
| Frontend | FE-01 … FE-08 | Foundation, login and session, documents, chat, history sidebar, voice dictation, users admin, final pass (responsive, empty/error states, accessibility) |

## Known limits

- Answers take about 5–28 s (the 4B model does not fully fit in 4 GB); one question at a time uses the GPU.
- Dates and arithmetic with limits are not always right — next planned improvement: [exact calculations](docs/context/future/README.md#1-exact-calculations).
- Noisy scans (photocopies, grey paper) are read with errors by the OCR.

Full list: [`docs/context/bc/overview.md`](docs/context/bc/overview.md#known-limits-measured-in-bc-11-and-bc-12).
