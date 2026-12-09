# BC-01 — Backend foundation

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/bc-01-backend-foundation` |
| Depends on | — |

## Goal

A .NET 10 solution with the five layered projects that builds clean, runs, and proves the Neon connection: `GET /health` is Healthy, Scalar opens, and Serilog writes to console and file. No entities and no business endpoints yet.

## Scope

**In:** solution and projects, references, shared build settings, packages, `appsettings.json` + `.env` loading, Neon health check, Serilog, OpenAPI + Scalar, `Result`/`Error`, test project.

**Out:** entities, DbContext, migrations (BC-02); auth (BC-03); any `/api/*` endpoint; LM-Kit (BC-05).

## Decisions

| Decision | Reason |
| --- | --- |
| Solution in `backend/`, file `AskAI.slnx` | Keeps root free for `web/`; `.slnx` is the .NET 10 default |
| `Directory.Build.props` with `net10.0`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors` | Same settings everywhere, set once |
| Minimal APIs, no controllers | Less code, one file per endpoint |
| `.env` loaded with `DotNetEnv` when the file exists (gitignored, so never in production) | One local secrets file; works for the app and `dotnet ef` |
| Health check with `AspNetCore.HealthChecks.NpgSql` | One line, proves Neon is reachable |

## Packages

| Project | Packages |
| --- | --- |
| WebApi | `Serilog.AspNetCore`, `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`, `AspNetCore.HealthChecks.NpgSql`, `DotNetEnv`, `Microsoft.EntityFrameworkCore.Design` |
| Database | `Npgsql.EntityFrameworkCore.PostgreSQL` |
| Tests | `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` |

Nothing else in this spec.

## Expected result

```text
backend/
  AskAI.slnx
  Directory.Build.props
  src/
    AskAI.Models/                 (empty project)
    AskAI.Database/
      DependencyInjection.cs      AddDatabase(config) — placeholder until BC-02
    AskAI.Infrastructure/         (empty project)
    AskAI.Application/
      Shared/Models/Result.cs
      Shared/Models/Error.cs
      DependencyInjection.cs      AddApplication()
    AskAI.WebApi/
      Program.cs                  .env, Serilog, OpenAPI/Scalar, ProblemDetails, /health
      appsettings.json
      appsettings.Development.json
  tests/
    AskAI.Application.Tests/
      Shared/ResultTests.cs
```

Context folders are not created yet — each one appears with its first real file.

## Tasks

- [ ] 1. Create solution, 5 projects and the test project; set references (see [architecture.md › References](../../context/bc/architecture.md)).
- [ ] 2. Add `Directory.Build.props`; install the packages above; remove template files (`Class1.cs`, weatherforecast).
- [ ] 3. `Program.cs`: load `.env` if present, Serilog (console + `logs/askai-.log`), OpenAPI + Scalar (Development), ProblemDetails, `/health` with the Neon check.
- [ ] 4. `Result`, `Error` (with error type: Validation, NotFound, Conflict, Unauthorized, Forbidden) + `ResultTests`.
- [ ] 5. Update `progress.md`, write Close-out.

## Acceptance criteria

- [ ] AC1 — `dotnet build backend/AskAI.slnx` → 0 errors, 0 warnings.
- [ ] AC2 — `dotnet test backend/AskAI.slnx` → green.
- [ ] AC3 — `dotnet run --project backend/src/AskAI.WebApi` starts and writes a log file under `logs/`.
- [ ] AC4 — `GET /health` → `200 Healthy` against Neon.
- [ ] AC5 — `/scalar/v1` opens in Development.
- [ ] AC6 — `git status` shows no `.env`, `bin/`, `obj/`, `logs/`.

## Follow-ups

## Close-out
