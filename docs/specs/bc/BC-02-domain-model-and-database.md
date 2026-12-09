# BC-02 — Domain model & database

| Field | Value |
| --- | --- |
| Status | In progress |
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
| `AppDbContext.SaveChangesAsync` sets `CreatedAt` / `UpdatedAt` on users; use cases set `CreatedById` / `UpdatedById` | Timestamps in one place; the use case knows who acts |
| `Conversation.Tags` as `jsonb` (`JsonDocument`) | Any object the client wants, queryable in Postgres |
| snake_case via `EFCore.NamingConventions`; enums stored as text | Matches the KB column names; readable data |
| Migrations applied by hand to Neon branch `dev`; seed at startup, only if the email does not exist | Safe and repeatable |

## Tasks

- [ ] 1. Entities + enums in `AskAI.Models/<Context>/`.
- [ ] 2. `AppDbContext`, configurations, audit timestamps, `PasswordHasher`; `AddDatabase` in `DependencyInjection.cs`.
- [ ] 3. Migration `InitialSchema`; review and apply to Neon `dev`.
- [ ] 4. `UserSeeder` for the demo admin and demo user (`Seed:Admin:*`, `Seed:User:*`); run it from `Program.cs`.
- [ ] 5. `PasswordHasher` unit tests.
- [ ] 6. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [ ] AC1 — Build + tests green.
- [ ] AC2 — Neon `dev` has `users`, `documents`, `conversations`, `messages` with snake_case columns; `users.email` and `documents.sha256` unique; `conversations.tags` is `jsonb`.
- [ ] AC3 — First run creates both demo users with hashed passwords; second run creates nothing.
- [ ] AC4 — `PasswordHasher` verifies the right password and rejects a wrong one.

## Follow-ups

## Close-out
