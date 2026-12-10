# BC-03 — Auth & users

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-03-auth-and-users` |
| Depends on | BC-02 |

## Goal

Cookie login and management of portal users by the admin. Every request is authenticated and the backend always knows **which real user** sends it. These are the first use cases, so they set the pattern the rest of the project copies: use case folder → controller method → `Result` → HTTP.

## Rules

- **Admins are never created through the API.** The admin comes from the seed (or directly from the database). The API only creates, edits, deactivates and deletes users with role `User`.
- **Admin accounts cannot be edited, deactivated or deleted through the API** → `403`.
- **Every request is authenticated against the database, not only the cookie.** On each request the cookie's user id is loaded from `users`; if the user no longer exists, is inactive, or its role changed, the session is rejected (`401`). So an admin added by hand in the database works, and a removed or deactivated user is out immediately.
- **The acting user is always recorded:** `CreatedById` / `UpdatedById` come from the authenticated user, never from the request body.

## Scope

**In:**

| Context | Use case | Endpoint | Who |
| --- | --- | --- | --- |
| Auth | `Login` | `POST /api/auth/login` | Public |
| Auth | `Logout` | `POST /api/auth/logout` | Authenticated |
| Auth | `GetCurrentUser` | `GET /api/auth/me` | Authenticated |
| Users | `GetUsers` | `GET /api/users` | Admin |
| Users | `CreateUser` | `POST /api/users` | Admin |
| Users | `UpdateUser` | `PUT /api/users/{id}` | Admin |
| Users | `UpdateUserStatus` | `PATCH /api/users/{id}/status` | Admin |
| Users | `DeleteUser` | `DELETE /api/users/{id}` | Admin |

- `GetUsers` lists portal users (role `User`): name, email, phone, active, created/updated dates.
- `CreateUser`: name, email (unique), password, phone. Role is always `User`.
- `UpdateUser`: name, email, phone, and optionally a new password.
- `UpdateUserStatus`: activate / deactivate.
- `DeleteUser`: permanent delete; the user's conversations and messages are deleted too (cascade from BC-02).
- Cookie HttpOnly + SameSite=Lax; `401` / `403` as ProblemDetails (no redirects). Inactive users cannot log in.

**Out:** password reset by email, self-registration, creating admins, rate limiting (BC-09).

## Decisions

| Decision | Reason |
| --- | --- |
| Built-in cookie authentication (`AddAuthentication().AddCookie()`), no Identity | Two roles only; portfolio project — keep it simple |
| Per-request check in the cookie's `OnValidatePrincipal` event: one query by user id | Simplest way to keep sessions consistent with the `users` table |
| Use cases receive the acting user id as a parameter: `ExecuteAsync(Guid actorId, CreateUserInput input, CancellationToken ct)` | Explicit, no "current user" service; the endpoint reads it from the authenticated cookie |
| One controller per context (`AuthController`, `UsersController`) on a base `ApiController`; authentication required by default (fallback policy), `UsersController` requires role `Admin`; only login is `[AllowAnonymous]` | Readable, one file per context; no endpoint can be left unprotected by accident |
| Validation inside the use case; user-facing messages in Spanish | No extra library for a handful of rules; KB language rules |
| Use case tests with `Microsoft.EntityFrameworkCore.InMemory` (test project only) | Real rules tested fast, without touching Neon |

## Tasks

- [x] 1. Cookie auth + per-request validation + `Admin` policy in `Program.cs` / `WebApi/Shared`; `Result` → HTTP mapping.
- [x] 2. Auth use cases + endpoints (`Login`, `Logout`, `GetCurrentUser`).
- [x] 3. Users use cases + endpoints (`GetUsers`, `CreateUser`, `UpdateUser`, `UpdateUserStatus`, `DeleteUser`).
- [x] 4. Unit tests for the user rules (role always `User`, admins protected, duplicate email, audit ids).
- [x] 5. Manual check in Scalar of every acceptance criterion.
- [x] 6. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [x] AC1 — Seeded admin logs in; `me` returns name, email and role.
- [x] AC2 — Anonymous → `401` on every endpoint except login; `User` role on `/api/users` → `403`.
- [x] AC3 — Admin creates a user (role `User`, `created_by_id` = admin); that user logs in.
- [x] AC4 — Admin edits the user (`updated_by_id` = admin, `updated_at` set); deactivates it → its open session gets `401` on the next request and it cannot log in; reactivates it → login works.
- [x] AC5 — Admin deletes the user → its session gets `401`; user gone from the list.
- [x] AC6 — Editing / deactivating / deleting an admin → `403`.
- [x] AC7 — Build + tests green.

## Follow-ups

- **Neon connection retries.** The first connection to Neon sometimes fails with "unknown host" (local DNS) and, since the seed runs at startup, the app stops. Proposal: `EnableRetryOnFailure()` on the Npgsql options (one line; also covers Neon cold starts). It failed twice in a row during the controller re-test. Needs user approval.
- Update the global `dotnet-ef` tool to 10.0.16 (carried over from BC-02).

## Close-out

2026-12-09 — Done.

Evidence (manual run against Neon `dev` with curl, one cookie jar per user):

- AC1 — Admin login → 200 (`role: Admin`); `me` → 200 with name, email, phone, role. Wrong password → 401 "Correo o contraseña incorrectos."
- AC2 — Anonymous `GET /api/auth/me`, `GET /api/users`, `DELETE /api/users/{id}` → 401. Demo `User` on `GET /api/users` → 403.
- AC3 — Admin creates `prueba.bc03@askai.dev` → 201 (email normalized to lower case); duplicate → 409; new user logs in → 200. In Neon: `created_by_id` = admin.
- AC4 — Update → 204; in Neon `updated_by_id` = admin and `updated_at` set. Deactivate → 204; the user's open session → 401 on the next request; login → 401. Reactivate → login 200.
- AC5 — Delete → 204; the user's open session → 401; not listed anymore; deleting again → 404. Log: `User {adminId} deleted user {id} (prueba.bc03@askai.dev)`.
- AC6 — PUT / PATCH status / DELETE on the admin account → 403 "Las cuentas de administrador no se pueden modificar desde el portal."; admin still active.
- AC7 — `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 18/18 passed.
- Extra — Logout → 204, then `me` → 401. Invalid email → 400 "El correo no es válido."

Deviations:

- `Conversation.Tags` changed from `JsonDocument` to `string` (JSON text). The in-memory test provider does not support `JsonDocument`; the column is still `jsonb`, so no migration was needed (model snapshot updated). Same approach as `Message.SourcesJson`.
- WebApi moved from one Minimal API file per endpoint to one controller per context, at the user's request (10 endpoint files + mapping helpers → `AuthController`, `UsersController`, `Shared/ApiController`). Full manual scenario re-run with the same results; `[ApiController]` also returns 400 for incomplete bodies.
- Code style rules added at the user's request (braces always, no expression-bodied members, unambiguous names) and enforced in the build with `backend/.editorconfig` + `EnforceCodeStyleInBuild`. All existing code rewritten to comply; 18/18 tests and a login / roles smoke test still pass.
- Logout has no use case: it only removes the cookie.
- All endpoints require authentication by default (fallback policy); only login, `/health`, OpenAPI and Scalar opt out.
- Minimum password length set to 8 characters (not defined in the KB).

Simplicity check: one new package (InMemory, tests only); no Identity, no "current user" service; one controller per context; Input/Output files only when needed.
