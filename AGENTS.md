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

**AskAI**: a web app where an admin uploads PDFs and users ask questions that an AI answers **only** from those PDFs. AI runs locally with LM-Kit.NET. Backend: ASP.NET Core (.NET 10) + PostgreSQL on Neon. Frontend (later): React + Vite.

Phases: **BC** (backend core) first, then **frontend**.

---

## 3. Read order — before any change

1. This file.
2. [`docs/context/knowledge-base/askai.md`](docs/context/knowledge-base/askai.md) — domain truth. Unknown fact → `[por confirmar]` and ask.
3. [`docs/context/bc/architecture.md`](docs/context/bc/architecture.md), [`workflow.md`](docs/context/bc/workflow.md) and [`security.md`](docs/context/bc/security.md) (OWASP: never weaken a protection listed there without the user's OK).
4. The active spec in [`docs/specs/bc/`](docs/specs/bc/README.md) and [`progress.md`](docs/context/bc/progress.md).

Frontend work: same order with `docs/context/frontend/` + [`docs/design/DESIGN.md`](docs/design/DESIGN.md).

---

## 4. Repo map

```text
AGENTS.md  CLAUDE.md      Agent instructions (CLAUDE.md imports this file)
.env.example              Config template (real .env is gitignored)
backend/                  .NET solution (created in BC-01)
  src/AskAI.Models          Entities + enums
  src/AskAI.Database        DbContext, EF configurations, migrations
  src/AskAI.Infrastructure  External things: file storage, LM-Kit (documents, chat, speech)
  src/AskAI.Application     Use cases
  src/AskAI.WebApi          Endpoints + Program.cs
  tests/AskAI.Application.Tests
web/                      React app (frontend phase)
docs/context/             Why & how (knowledge base, architecture, workflow)
docs/specs/               What to build — one spec = one branch
docs/design/              Visual system
data/  models/            Runtime only — never committed
```

---

## 5. Workflow — spec → branch → dev

Branches: `main` (stable) ← `dev` (integration) ← `spec/bc-NN-<slug>` (one per spec).

1. `git checkout dev` → `git checkout -b spec/bc-NN-<slug>`
2. Spec status → `In progress`; present a short plan to the user.
3. Implement the tasks in order; small commits (Conventional Commits, English).
4. Verify the acceptance criteria; write a short *Close-out* in the spec.
5. Spec → `Done`; update `progress.md` (as done/merged); commit — all on the spec branch, so nothing is committed on `dev` after the merge.
6. **Ask the user**, then `git checkout dev` → `git merge --no-ff spec/bc-NN-<slug>`.
7. Next spec starts again from `dev`.

Rules:

- One spec at a time. Only what the spec says; extra ideas go to the spec's *Follow-ups*.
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
    Models/                   # Result, Error
```

- Controllers only: bind request → call use case → return result. No business rules.
- One controller per context: `AskAI.WebApi/<Context>/<Context>Controller.cs` (route on the class, one method per use case with its verb, route and authorization). Controllers inherit `Shared/ApiController` (current user id + `Result` → HTTP).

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
- Never commit `.env`, `data/`, `models/`, `logs/`.

---

## 8. Definition of Done

- [ ] Spec tasks done; acceptance criteria verified
- [ ] Golden rule (§1) respected — nothing unrequested, nothing over-built
- [ ] `dotnet build` with 0 warnings; `dotnet test` green; app runs
- [ ] `dotnet list backend/AskAI.slnx package --vulnerable --include-transitive` reports no vulnerable packages
- [ ] New endpoints follow [`security.md`](docs/context/bc/security.md) (authorization, rate limit if it uses the GPU, no user text unsanitized in logs)
- [ ] Docs updated only where behavior changed; `progress.md` updated
- [ ] User approved the merge to `dev`

---

## 9. Commands

```bash
dotnet build backend/AskAI.slnx
dotnet test  backend/AskAI.slnx
dotnet run --project backend/src/AskAI.WebApi        # opens Scalar (API docs) at /scalar/v1 · health: /health
dotnet ef migrations add <Name> -p backend/src/AskAI.Database -s backend/src/AskAI.WebApi
dotnet ef database update      -p backend/src/AskAI.Database -s backend/src/AskAI.WebApi
```
