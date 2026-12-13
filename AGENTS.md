# AGENTS.md — AskAI (rag-portal)

Operating manual for **any** coding agent (Claude Code, Codex, Cursor…) and for humans working in this repo. If something here conflicts with a spec, **stop and ask** — do not guess.

---

## 1. Golden rule — simple and professional

This project must stay maintainable for years. Every change is judged by this rule **before** anything else:

- **Professional, clean code, good architecture and patterns — without over-engineering.**
- **Build only what was asked or discussed.** No extra features, layers, abstractions, packages, endpoints or config "just in case". If you think something is needed, propose it and wait for the user's OK.
- **Prefer the obvious solution.** Concrete classes over interfaces unless there is a real second implementation or a real testing need. No generic repositories, no mediators, no wrappers around framework APIs.
- **Few, readable files.** Not tiny one-line files, not 500-line monsters. A new reader should follow a use case from endpoint to database in a few minutes.
- **Simple docs too.** Short, direct, no repetition between files. Update the one place that owns the information.

Before opening a spec and before merging it, ask: *"Is there anything here nobody asked for? Could this be simpler and still correct?"* If yes, simplify.

---

## 2. What this repo is

**AskAI**: a web app where an admin uploads PDFs and users ask questions that an AI answers **only** from those PDFs. AI runs locally with LM-Kit.NET. Backend: ASP.NET Core (.NET 10) + PostgreSQL on Neon. Frontend: React + Vite + TypeScript in `web/`.

Phases: **BC** (backend core, done), then **frontend** (FE-01…FE-08 done). What the backend does today: [`docs/context/bc/overview.md`](docs/context/bc/overview.md). Status of every spec: [`docs/specs/bc/README.md`](docs/specs/bc/README.md) and [`docs/specs/frontend/README.md`](docs/specs/frontend/README.md) — the only places status is tracked.

---

## 3. Read order — before any change

1. This file.
2. [`docs/context/knowledge-base/askai.md`](docs/context/knowledge-base/askai.md) — domain truth. Unknown fact → `[por confirmar]` and ask.
3. [`docs/context/bc/architecture.md`](docs/context/bc/architecture.md), [`workflow.md`](docs/context/bc/workflow.md) and [`security.md`](docs/context/bc/security.md) (OWASP: never weaken a protection listed there without the user's OK).
4. The active spec and the status table in [`docs/specs/bc/README.md`](docs/specs/bc/README.md).

Frontend work: same order with `docs/context/frontend/` (overview, architecture, workflow) + [`docs/design/DESIGN.md`](docs/design/DESIGN.md) + [`docs/specs/frontend/README.md`](docs/specs/frontend/README.md). The API contract (endpoints, errors, SSE events, limits, UI rules) is [`docs/context/bc/api-reference.md`](docs/context/bc/api-reference.md): never call an endpoint or read a field that is not there.

---

## 4. Repo map

```text
README.md                 Project overview (backend/ and web/ have their own README)
AGENTS.md  CLAUDE.md      Agent instructions (CLAUDE.md imports this file)
.env.example              Config template (real .env is gitignored)
backend/                  .NET solution (AskAI.slnx, Directory.Build.props, .editorconfig)
  src/AskAI.Models          Entities + enums
  src/AskAI.Database        DbContext, EF configurations, migrations, password hasher, user seeder
  src/AskAI.Infrastructure  External things: PDF storage, LM-Kit (document index, chat, speech), GpuLock
  src/AskAI.Application     Use cases
  src/AskAI.WebApi          Controllers, Shared/Security (all security wiring), Program.cs,
                            appsettings.json, assistant.json (prompts, tone, assistant limits)
  tests/AskAI.Tests         Use cases + security rules (InMemory EF, fakes for the GPU services)
web/                      React app: src/<module>/ (auth, documents, chat, audio, users) + src/shared/ + src/app/,
                            i18n/es.ts (all visible texts), index.css (DESIGN tokens)
docs/context/             Why & how: knowledge base, bc/ (overview, architecture, api-reference,
                          security, workflow), frontend/, future/ (ideas not planned yet)
docs/specs/               What to build — one spec = one branch; README = status
docs/design/              Visual system
data/  logs/  /models/    Runtime only — never committed
```

---

## 5. Workflow — spec → branch → dev

Branches: `main` (stable) ← `dev` (integration) ← `spec/<phase>-NN-<slug>` (one per spec).

1. `git checkout dev` → `git checkout -b spec/<phase>-NN-<slug>`
2. Spec status → `In progress`; present a short plan to the user.
3. Implement the tasks in order; small commits (Conventional Commits, English).
4. Verify the acceptance criteria; write a short *Close-out* in the spec.
5. Spec → `Done` in the spec file and in the phase README (`docs/specs/<phase>/README.md`); commit — all on the spec branch, so nothing is committed on `dev` after the merge.
6. **Ask the user**, then `git checkout dev` → `git merge --no-ff spec/<phase>-NN-<slug>`.
7. Next spec starts again from `dev`.

Rules:

- One spec at a time. Only what the spec says; extra ideas go to the spec's *Follow-ups*, and those worth keeping for later to [`docs/context/future/`](docs/context/future/README.md).
- Spec wrong or unclear → stop, agree the change with the user, update the spec, continue.
- Merge, push, merge to `main` or rewrite history → only with explicit user approval.
- Commits: `feat(users): add get users use case`, `chore(backend): scaffold solution`, `docs(specs): close BC-01`.

Spec statuses: `Draft` → `Ready` (approved) → `In progress` → `Done`.

---

## 6. Backend architecture (summary)

Details: [`docs/context/bc/architecture.md`](docs/context/bc/architecture.md).

```text
WebApi ──► Application ──► Database ──────► Models
                      └──► Infrastructure ─► Models
```

Classic layers, each one only uses the layers below it. WebApi also references Database and Infrastructure only to register them in `Program.cs`.

**Same folder pattern in every project:** `<Context>/…` + `Shared/…`. Contexts: `Auth`, `Users`, `Documents`, `Chat`, `Audio`.

```text
AskAI.Application/
  Users/
    UseCases/
      GetUsers/
        GetUsersUseCase.cs    # class = folder name + UseCase
        GetUsersInput.cs
        GetUsersOutput.cs
        (helper used only here)
  Shared/
    Helpers/                  # helpers used by 2+ use cases
    Models/                   # Result, Error, SecuritySettings
```

- Controllers only: bind request → call use case → return result. No business rules.
- One controller per context: `AskAI.WebApi/<Context>/<Context>Controller.cs` (route on the class, one method per use case with its verb, route, authorization and a one-line `/// <summary>` that Scalar shows). Controllers inherit `Shared/ApiController` (current user id + `Result` → ProblemDetails with an error `code`).
- Every route needs a session unless marked `[AllowAnonymous]`; admin routes use the `Admin` policy. Use cases receive the acting user's id and filter other users' data by it.
- Interfaces exist only for the GPU-backed services (`IDocumentIndex`, `IChatEngine`, `ISpeechTranscriber`) so use cases are testable without a GPU. Do not add others.
- The 4 GB GPU runs one AI task at a time: every LM-Kit call goes through `GpuLock`.
- Prompts, tone, style, assistant messages and retrieval/generation limits live in `assistant.json` (hot reload). Never hard-code them.
- Adding an endpoint, step by step: [`docs/context/bc/workflow.md`](docs/context/bc/workflow.md). Every API change also updates [`api-reference.md`](docs/context/bc/api-reference.md).

### Frontend (summary)

Details: [`docs/context/frontend/architecture.md`](docs/context/frontend/architecture.md).

- Same pattern as the backend: `web/src/<module>/` (`auth`, `documents`, `chat`, `audio`, `users`) + `web/src/shared/` + `web/src/app/` (routes, query client, layout).
- **Every module has the same layers:** `<Module>Page.tsx` (route, smart) · `apis/` (only endpoints) · `hooks/` (one React Query hook per file + page logic hooks) · `models/` (types) · `components/` (dumb; a folder per component with subcomponents) · `utils/` (pure) · `tests/`.
- **Smart/Dumb + composition:** pages call hooks and compose dumb components (props in, events out, `children` for rows and slots). Flow: page → hooks → apis → `shared/api/httpClient`.
- HTTP only through `httpClient` (axios: `get/post/put/patch/delete<T>` return the data, `stream()` for SSE); every error is an `ApiError`. No state library, no component library.
- Session = HttpOnly cookie + `GET /api/auth/me`; any `401` → `/login`. Nothing stored in `localStorage`.
- SSE streams (`POST`) come from `httpClient.stream` and are read with `shared/api/readServerSentEvents`; never `EventSource`.
- Styles: Tailwind v4 with the DESIGN tokens in `index.css` `@theme`; no hex colours in components.

---

## 7. Conventions

- English for identifiers, files, tables, routes, config keys, logs, comments, commits. Spanish only for text the end user sees.
- **Braces always.** Every class, method, constructor, property accessor and every `if` / `else` / `for` / `foreach` / `while` / `using` has a block with `{ }`. No expression-bodied members (`=>`). Only exception: lambdas, because EF Core / LINQ queries need them (`user => user.Email == email`).
- **Names are never ambiguous.** Full, descriptive names for classes, methods, variables and parameters: `dbContext`, `cancellationToken`, `normalizedEmail`, `userResult` — never `db`, `ct`, `x`, `u`, `tmp`. Lambda parameters name the thing (`user => …`, `document => …`).
- Correct indentation: 4 spaces in C#, 2 in JSON / csproj.
- These style rules are enforced by `backend/.editorconfig` + `EnforceCodeStyleInBuild`: breaking them fails the build.
- Nullable on, warnings as errors, file-scoped namespaces, async with `CancellationToken`.
- Namespaces follow folders. Tables/columns snake_case.
- No external AI APIs — LM-Kit only.
- Secrets only in `.env` (gitignored) or environment variables. Never in code, docs, logs or commits.
- No paid or cloud services for AI or speech (no Web Speech API in the browser either).
- **Frontend (TypeScript):** strict, no `any`; function components with named exports; braces always (oxlint `curly: all`) and the same naming rule as above; 2-space indentation, Prettier format; visible Spanish only in `web/src/i18n/es.ts`; never `dangerouslySetInnerHTML` — user and AI text is plain text; API limits only in `shared/constants/limits.ts`; `@/` imports across modules, relative inside a module. Lint warnings fail the build check.
- Never commit `.env`, `data/`, `logs/`, `/models/`, `node_modules/`, `dist/`. Before committing, `git status` must show every new source file (a too-broad `.gitignore` rule once hid one).

---

## 8. Definition of Done

- [ ] Spec tasks done; acceptance criteria verified
- [ ] Golden rule (§1) respected — nothing unrequested, nothing over-built
- [ ] `dotnet build` with 0 warnings; `dotnet test` green; app runs
- [ ] `dotnet list backend/AskAI.slnx package --vulnerable --include-transitive` reports no vulnerable packages
- [ ] New endpoints follow [`security.md`](docs/context/bc/security.md) (authorization, rate limit if it uses the GPU, no user text unsanitized in logs)
- [ ] Frontend: `npm run build`, `npm run lint` (0 warnings) and `npm test` green; `npm audit` with no high/critical; checked in the browser against the running API; only endpoints and fields from `api-reference.md`; copy in `es.ts`; DESIGN tokens
- [ ] Docs updated only where behavior changed (`api-reference.md` for any API change); spec status in the phase README
- [ ] User approved the merge to `dev`

---

## 9. Commands

```bash
dotnet build backend/AskAI.slnx
dotnet test  backend/AskAI.slnx
dotnet run --project backend/src/AskAI.WebApi        # opens Scalar (API docs) at /scalar/v1 · health: /health
dotnet ef migrations add <Name> -p backend/src/AskAI.Database -s backend/src/AskAI.WebApi
dotnet ef database update      -p backend/src/AskAI.Database -s backend/src/AskAI.WebApi
dotnet list backend/AskAI.slnx package --vulnerable --include-transitive

# frontend (inside web/)
npm install
npm run dev        # http://localhost:5173 · proxies /api and /health to http://localhost:5146
npm run build      # tsc -b && vite build
npm run lint
npm test
npm audit
```

Practical tips (Neon cold start, curl on Windows, running the API from scripts): [`docs/context/bc/workflow.md`](docs/context/bc/workflow.md#practical-tips).
