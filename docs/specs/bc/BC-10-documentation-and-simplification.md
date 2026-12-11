# BC-10 — Documentation and simplification

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-10-documentation-and-simplification` |
| Depends on | BC-09 |

## Goal

Close the backend core so that anyone (a person, a coding agent, or the frontend phase) understands it quickly and can build on it safely:

1. **One API reference for the frontend**: every endpoint, contract, validation, error code, SSE event, rule and security behaviour in one document.
2. **Code that explains itself**: review comments and naming; simplify what is over-built; no behaviour change.
3. **Docs and agent instructions that match what was built**, with no repetition between files.

## Review findings (read-only pass, 2026-12-11)

Backend: ~3,600 lines in 70 files. No dead code (every method and error factory is used). Findings:

| # | Finding | Proposal | Value |
| --- | --- | --- | --- |
| F1 | `Program.cs` is 148 lines; the security wiring (headers, body limits, HTTPS/HSTS, CORS, rate limiter, 413 mapping) is spread through it | Two extensions in `WebApi/Shared/Security`: `AddApiSecurity(...)` and `UseApiSecurity(...)`; `Program.cs` reads top-down in ~80 lines | Readability |
| F2 | Status is tracked in three places: `specs/bc/README.md`, `context/bc/progress.md`, `context/bc/build-plan.md` | (decided: yes) Keep **one** place, `specs/bc/README.md` (status + outcome per spec); delete `progress.md` and `build-plan.md`; update `AGENTS.md` §5 | Less to maintain |
| F3 | `context/bc/overview.md` still describes the plan ("Not started", "spikes", ffmpeg) | Rewrite as "what the backend does today" in one page | Accuracy |
| F4 | Scalar shows endpoints without descriptions; the C# XML comments already describe them | Turn on XML documentation for the WebApi project so Scalar/OpenAPI show the summaries (`GenerateDocumentationFile`, CS1591 silenced for undocumented members) | Helps the frontend |
| F5 | Settings classes live in different projects (`AiSettings`, `AssistantSettings`, `SecuritySettings`, `UploadSettings`, `AudioSettings`, `RateLimitSettings`) | Keep them where their main user is, but write the rule and a table "config section → class → file" in `architecture.md` | Findability |
| F6 | The test project is named `AskAI.Application.Tests` but also tests WebApi security | Rename to `AskAI.Tests` (decided: yes) | Naming accuracy |
| F7 | Small leftovers: `DocumentIndex.DataSourceId` is public but only used inside; a few comments still mention "BC-0x" plans instead of behaviour | Tighten visibility; make comments describe behaviour | Clean code |

Nothing above changes behaviour; every step is checked with the full test suite and a smoke run of the API.

## Deliverables

| File | Content |
| --- | --- |
| **`docs/context/bc/api-reference.md`** (new) | For the frontend: base URL and proxy, cookie session, CORS/CSRF notes; error format (ProblemDetails + `code`) and the **error-code catalog**; rate limits and `Retry-After`; then per endpoint: method, path, role, request fields with validation rules, response fields, status codes, examples; the two **SSE contracts** (upload, chat) event by event; data models and enums; voice-dictation contract; UI rules that come from the backend (render answers as text, replace streamed text with `done.answer`, Spanish messages ready to show, limits to check before sending) |
| `docs/context/bc/overview.md` | Rewritten: what the backend does today, in one page |
| `docs/context/bc/architecture.md` | Checked against the code; settings table (F5); links to `api-reference.md` and `security.md` |
| `docs/context/bc/workflow.md` | How to add a use case / endpoint today (controller method, rate limit if it uses the GPU, interface only for GPU-backed services, tests) |
| `docs/context/frontend/*` | Point to `api-reference.md` as the contract; remove outdated API notes |
| `AGENTS.md` / `CLAUDE.md` | Repo map and rules matching the code: `assistant.json`, `GpuLock`, interface exception, security checklist, status in one place, practical tips (Neon first connection may need a retry; on Windows send JSON with accents from a UTF-8 file in curl) |
| Code | F1, F4, F7 (+ F6 if approved); XML comments reviewed on controllers, use cases and public services |

## Tasks

- [x] 1. Code: F1, F4, F7 (and F6 if approved); comment pass; build + tests + API smoke run after each step.
- [x] 2. `api-reference.md` written from the code (controllers, inputs/outputs, use-case validations, error codes, SSE writers), every example checked against the running API.
- [x] 3. Context docs: F2, F3, F5, workflow, frontend links.
- [x] 4. `AGENTS.md` / `CLAUDE.md`.
- [x] 5. Close-out; spec → `Done` in `specs/bc/README.md` before the merge.

## Acceptance criteria

- [x] AC1 — `api-reference.md` covers every route in `/openapi/v1.json` and every error `code` in the code (checked by a search), with examples matching real responses.
- [x] AC2 — Scalar shows the summaries of the controllers' actions.
- [x] AC3 — Behaviour unchanged: build 0 warnings, all tests green, smoke run (login, upload, chat SSE, dictation, history) OK, no vulnerable packages.
- [x] AC4 — Status lives only in `specs/bc/README.md`; no doc references `progress.md` / `build-plan.md`; `overview.md` matches the code.
- [x] AC5 — `AGENTS.md` / `CLAUDE.md` describe the implemented project and its rules accurately.

## Follow-ups

- **BC-11:** in the final smoke run, "¿Cuántos días de vacaciones tengo?" found 1 fragment but the model answered with the no-answer message (the follow-up "¿Y se pueden acumular?" was answered correctly). With 4 documents loaded now, check retrieval and the prompt with real documents.
- **Neon cold start:** the API stopped at startup three times with "Host desconocido" until Neon woke up (documented in `workflow.md`). If it keeps happening, consider a connection retry (rejected for now in BC-02).
- **Frontend phase:** `context/frontend/progress.md` and `build-plan.md` repeat each other; decide when the frontend specs are written.

## Close-out

- **F1** — `WebApi/Shared/Security/ApiSecurity.cs` (`AddApiSecurity` / `UseApiSecurity`) holds every security setting in pipeline order, with its OWASP reference; `Program.cs` 148 → 95 lines.
- **F4** — XML documentation on for WebApi; every action has a one-line summary; `/openapi/v1.json` shows a summary for all 18 operations (AC2).
- **F6** — test project renamed `AskAI.Tests` (folder, csproj, namespaces, slnx, `InternalsVisibleTo`).
- **F7** — `DocumentIndex.DataSourceId` private; no code comment mentions a BC number; `UpdateUserUseCase` got its summary.
- **Found and fixed:** the `models/` rule in `.gitignore` also hid `Application/Shared/Models/` (Windows ignores case), so `SecuritySettings.cs` from BC-08 was never committed and a fresh clone did not build. Rule is now `/models/`; a fresh clone of this branch builds with 0 warnings.
- **Docs** — new `api-reference.md` (every example is a real response); `overview.md` rewritten; `architecture.md` checked against the code, with the settings table (F5) and GPU-lock table, endpoint list and SSE contract moved to `api-reference.md`; `workflow.md` (add a use case/endpoint today + practical tips); `security.md` points to `ApiSecurity`; frontend docs point to the API reference; `progress.md` and `build-plan.md` deleted (F2); `AGENTS.md` / `CLAUDE.md` updated.
- **AC1** — scripted check: every route in `/openapi/v1.json` and every error `code` in the code appears in `api-reference.md`.
- **AC3** — build 0 warnings; 59/59 tests; no vulnerable packages; smoke run after the code changes: headers, 401/403/404/409/413/429, login, users CRUD, upload (valid, invalid, duplicate), chat SSE (new, follow-up, no-answer), history (list, tag filter, rename, delete), dictation (2 phrases with context).
- **AC4** — no doc references `progress.md` / `build-plan.md`; no broken relative links in `AGENTS.md` and `docs/context`.
