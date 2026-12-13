# BC-02 — Domain model & database

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-02-domain-model-and-database` |
| Depends on | BC-01 |

## Goal

The v0.1 entities exist in `AskAI.Models`, are mapped in `AskAI.Database` (snake_case), the first migration is applied to the Neon `dev` branch, and two demo users (one `Admin`, one `User`) are seeded at startup.

## Scope

**In:** entities and enums, `AppDbContext`, one configuration file per entity, password hashing, audit fields on users, migration `InitialSchema`, seed of the two demo users from `Seed:*`.

**Out:** login, cookies, use cases and endpoints (BC-03+).

## Entities

| Entity | Fields |
| --- | --- |
| `User` | `Id`, `FullName`, `Email` (unique), `PasswordHash`, `PhoneNumber`, `Role` (`Admin` / `User`), `IsActive`, `CreatedAt`, `CreatedById?`, `UpdatedAt?`, `UpdatedById?` |
| `Document` | `Id`, `FileName`, `SizeBytes`, `PageCount?`, `Sha256` (unique), `Status`, `UsedOcr`, `ErrorMessage?`, `UploadedById`, `CreatedAt` |
| `Conversation` | `Id`, `UserId`, `Title`, `Tags` (jsonb, free-form object), `CreatedAt` |
| `Message` | `Id`, `ConversationId`, `Role` (`User` / `Assistant`), `Content`, `DurationMs?`, `TopScore?`, `SourcesJson?`, `CreatedAt` |

`CreatedById` is empty for seeded users (nobody created them).

## Decisions

| Decision | Reason |
| --- | --- |
| No ASP.NET Identity: own `users` table with a `Role` column | Only two roles; portfolio project — keep it simple |
| `PasswordHasher` (static, ~30 lines) in `AskAI.Database/Users`: PBKDF2-SHA256 from .NET (`Rfc2898DeriveBytes.Pbkdf2`), random salt, fixed-time compare. One-way: hash + verify, never decrypt | Secure without extra packages; used by the seeder now and by login / create-user use cases in BC-03 |
| `CreatedAt` defaults to `DateTime.UtcNow` in each entity; `AppDbContext.SaveChangesAsync` sets `UpdatedAt` on modified users; use cases set `CreatedById` / `UpdatedById` | No hidden magic for creation time; the use case knows who acts |
| `Conversation.Tags` as `jsonb` (`JsonDocument`) | Any object the client wants, queryable in Postgres |
| snake_case via `EFCore.NamingConventions`; enums stored as text | Matches the KB column names; readable data |
| Migrations applied by hand to Neon branch `dev`; seed at startup, only if the email does not exist | Safe and repeatable |

## Tasks

- [x] 1. Entities + enums in `AskAI.Models/<Context>/`.
- [x] 2. `AppDbContext`, configurations, audit timestamps, `PasswordHasher`; `AddDatabase` in `DependencyInjection.cs`.
- [x] 3. Migration `InitialSchema`; review and apply to Neon `dev`.
- [x] 4. `UserSeeder` for the demo admin and demo user (`Seed:Admin:*`, `Seed:User:*`); run it from `Program.cs`.
- [x] 5. `PasswordHasher` unit tests.
- [x] 6. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [x] AC1 — Build + tests green.
- [x] AC2 — Neon `dev` has `users`, `documents`, `conversations`, `messages` with snake_case columns; `users.email` and `documents.sha256` unique; `conversations.tags` is `jsonb`.
- [x] AC3 — First run creates both demo users with hashed passwords; second run creates nothing.
- [x] AC4 — `PasswordHasher` verifies the right password and rejects a wrong one.

## Follow-ups

- Update the global `dotnet-ef` tool (10.0.11) to match the EF runtime (10.0.16): `dotnet tool update -g dotnet-ef`. Only a warning today.

## Close-out

2026-12-09 — Done.

Evidence:

- AC1 — `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 6/6 passed.
- AC2 — Migration `InitialSchema` applied to Neon branch `dev`. Tables `users`, `documents`, `conversations`, `messages` (+ `__EFMigrationsHistory`); snake_case columns; unique indexes `ix_users_email`, `ix_documents_sha256`; `conversations.tags` and `messages.sources_json` are `jsonb` (checked with an information_schema query).
- AC3 — Run 1 logged `Seeded Admin user admin@askai.dev` and `Seeded User user user@askai.dev`; run 2 seeded nothing. Stored hashes have the format `600000.{salt}.{hash}`, no plain text.
- AC4 — `PasswordHasherTests`: right password accepted, wrong and malformed rejected, new salt per hash.

Deviations:

- `CreatedAt` is set by an initializer in each entity instead of in `SaveChangesAsync` (simpler, same result). `UpdatedAt` stays in `SaveChangesAsync`.
- First connection to a new Neon host failed once with "unknown host" (local DNS, same as BC-01); the retry worked.

Simplicity check: one new package (`EFCore.NamingConventions`); no Identity; no navigation properties yet (added when a use case needs them).
