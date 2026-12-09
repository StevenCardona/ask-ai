# BC-01 — Backend foundation

| Field | Value |
| --- | --- |
| Status | Done |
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
    AskAI.Database/               (Npgsql package only)
    AskAI.Infrastructure/         (empty project)
    AskAI.Application/
      Shared/Models/Result.cs
      Shared/Models/Error.cs
    AskAI.WebApi/
      Program.cs                  .env, Serilog, OpenAPI/Scalar, ProblemDetails, /health
      appsettings.json
  tests/
    AskAI.Application.Tests/
      Shared/ResultTests.cs
```

Context folders are not created yet — each one appears with its first real file.

## Tasks

- [x] 1. Create solution, 5 projects and the test project; set references (see [architecture.md › References](../../context/bc/architecture.md)).
- [x] 2. Add `Directory.Build.props`; install the packages above; remove template files (`Class1.cs`, weatherforecast).
- [x] 3. `Program.cs`: load `.env` if present, Serilog (console + `logs/askai-.log`), OpenAPI + Scalar (Development), ProblemDetails, `/health` with the Neon check.
- [x] 4. `Result`, `Error` (with error type: Validation, NotFound, Conflict, Unauthorized, Forbidden) + `ResultTests`.
- [x] 5. Update `progress.md`, write Close-out.

## Acceptance criteria

- [x] AC1 — `dotnet build backend/AskAI.slnx` → 0 errors, 0 warnings.
- [x] AC2 — `dotnet test backend/AskAI.slnx` → green.
- [x] AC3 — `dotnet run --project backend/src/AskAI.WebApi` starts and writes a log file under `logs/`.
- [x] AC4 — `GET /health` → `200 Healthy` against Neon.
- [x] AC5 — `/scalar/v1` opens in Development.
- [x] AC6 — `git status` shows no `.env`, `bin/`, `obj/`, `logs/`.

## Follow-ups

## Close-out

2026-12-09 — Done.

Evidence:

- AC1 — `dotnet build`: 0 warnings, 0 errors.
- AC2 — `dotnet test`: 3/3 passed (`ResultTests`).
- AC3 — App starts on `http://localhost:5146` (Development); log file written to `backend/src/AskAI.WebApi/logs/askai-YYYYMMDD.log` (path is relative to the working directory `dotnet run` uses).
- AC4 — `GET /health` → `200 Healthy` against Neon. The very first call failed with "unknown host" (transient local DNS); next calls were Healthy.
- AC5 — `/scalar/v1` → 200; `/openapi/v1.json` → 200. Unknown routes return ProblemDetails.
- AC6 — `git status` shows only source files; `.env`, `bin/`, `obj/`, `.vs/`, `logs/` are ignored.

Deviations:

- No empty `DependencyInjection.cs` placeholders and no `appsettings.Development.json`: they would have no content yet. They appear with their first real registration (BC-02/BC-03).
- `Npgsql.EntityFrameworkCore.PostgreSQL` pinned to **10.0.4** (latest 11.x targets .NET 11). `AspNetCore.HealthChecks.NpgSql` 9.0.0 works on .NET 10.
- `UseHttpsRedirection` removed from the template: HTTPS is handled by the reverse proxy outside development (architecture.md › Security).

Simplicity check: only the listed packages; one `Program.cs`; two model files and one test file in Application.
