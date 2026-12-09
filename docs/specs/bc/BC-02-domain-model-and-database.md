# BC-02 — Domain model & database

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/bc-02-domain-model-and-database` |
| Depends on | BC-01 |

## Goal

The v0.1 entities exist in `AskAI.Models`, are mapped in `AskAI.Database` (Identity included, snake_case), the first migration is applied to the Neon `dev` branch, and the first admin is seeded at startup.

## Scope

**In:** entities and enums, `AppDbContext`, one configuration file per entity, audit fields on users, migration `InitialSchema`, seed of roles `Admin`/`User` + first admin from `Seed:*`.

**Out:** use cases and endpoints (BC-03+).

## Entities

| Entity | Fields |
| --- | --- |
| `User` (`IdentityUser<Guid>`) | `FullName`, `Email`, `PasswordHash`, `PhoneNumber`, `IsActive`, `CreatedAt`, `CreatedById?`, `UpdatedAt?`, `UpdatedById?` |
| `Document` | `Id`, `FileName`, `SizeBytes`, `PageCount?`, `Sha256` (unique), `Status`, `UsedOcr`, `ErrorMessage?`, `UploadedById`, `CreatedAt` |
| `Conversation` | `Id`, `UserId`, `Title`, `Tags` (jsonb, free-form object), `CreatedAt` |
| `Message` | `Id`, `ConversationId`, `Role` (`User`/`Assistant`), `Content`, `DurationMs?`, `TopScore?`, `SourcesJson?`, `CreatedAt` |

`Email`, `PasswordHash` and `PhoneNumber` are Identity's own columns (no duplicates). Roles use `IdentityRole<Guid>`.
`CreatedById` is empty for the seeded admin (nobody created it).

## Decisions

| Decision | Reason |
| --- | --- |
| Passwords hashed with Identity's `PasswordHasher` (PBKDF2 + per-user salt). One-way: verify, never decrypt | Industry standard; a decryptable password is a security hole |
| User audit: `AppDbContext.SaveChangesAsync` sets `CreatedAt` / `UpdatedAt`; the use case sets `CreatedById` / `UpdatedById` (it knows who acts) | Timestamps in one place, no HTTP dependency in Database |
| `Conversation.Tags` as `jsonb` mapped to `JsonDocument` | Any object the client wants, queryable in Postgres |
| snake_case via `EFCore.NamingConventions` | Matches the column names in the KB |
| Enums stored as text | Readable in the database |
| Migrations applied by hand to Neon branch `dev`; seed at startup (idempotent) | Safe; test data never touches the main branch |

## Tasks

- [ ] 1. Entities + enums in `AskAI.Models/<Context>/`.
- [ ] 2. `AppDbContext` + configurations + audit timestamps; `AddDatabase` in `DependencyInjection.cs`.
- [ ] 3. Point `.env` to the Neon `dev` branch; migration `InitialSchema`; review and apply.
- [ ] 4. Admin seed (`FullName`, email, password, phone from `Seed:*`).
- [ ] 5. Progress + Close-out (spec → `Done` **before** the merge, so nothing is committed on `dev` afterwards).

## Acceptance criteria

- [ ] AC1 — Build + tests green.
- [ ] AC2 — Neon `dev` has the tables with snake_case columns; `sha256` unique; `conversations.tags` is `jsonb`.
- [ ] AC3 — First run creates the admin with a hashed password; second run creates nothing.
- [ ] AC4 — Updating a user sets `updated_at`.

## Follow-ups

## Close-out
