# BC-02 — Domain model & database

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-02-domain-model-and-database` |
| Depends on | BC-01 |

## Goal

The v0.1 entities exist in `AskAI.Models`, are mapped in `AskAI.Database` (Identity included, snake_case), the first migration is applied to Neon, and the first admin is seeded at startup.

## Scope

**In:** entities and enums, `AppDbContext`, one configuration file per entity, migration `InitialSchema`, seed of roles `Admin`/`User` + first admin from `Seed:*`.

**Out:** use cases and endpoints (BC-03+).

## Entities (confirm when promoting to Ready)

| Entity | Fields |
| --- | --- |
| `User` (`IdentityUser<Guid>`) | Identity fields + `IsActive`, `CreatedAt` |
| `Document` | `Id`, `FileName`, `SizeBytes`, `PageCount?`, `Sha256` (unique), `Status`, `UsedOcr`, `ErrorMessage?`, `UploadedById`, `CreatedAt` |
| `Conversation` | `Id`, `UserId`, `CreatedAt` |
| `Message` | `Id`, `ConversationId`, `Role` (`User`/`Assistant`), `Content`, `DurationMs?`, `TopScore?`, `SourcesJson?`, `CreatedAt` |

Roles use Identity's `IdentityRole<Guid>` (no custom class).

## Decisions

| Decision | Reason |
| --- | --- |
| snake_case via `EFCore.NamingConventions` | Matches the column names in the KB |
| Enums stored as text | Readable in the database |
| Migrations applied by hand, seed at startup (idempotent) | Safe with a cloud database |

## Tasks

- [ ] 1. Entities + enums in `AskAI.Models/<Context>/`.
- [ ] 2. `AppDbContext` + configurations; register in `AddDatabase`.
- [ ] 3. Migration `InitialSchema`, review it, apply to Neon.
- [ ] 4. Admin seed.
- [ ] 5. Progress + Close-out.

## Acceptance criteria

- [ ] AC1 — Build + tests green.
- [ ] AC2 — Neon has the tables with snake_case columns; `sha256` is unique.
- [ ] AC3 — First run creates the admin; second run creates nothing.

## Follow-ups

## Close-out
