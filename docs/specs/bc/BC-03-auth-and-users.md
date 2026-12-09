# BC-03 — Auth & users

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/bc-03-auth-and-users` |
| Depends on | BC-02 |

## Goal

Cookie login and management of portal users by the admin. Every request is authenticated and the backend always knows **which real user** sends it. These are the first use cases, so they set the pattern the rest of the project copies: use case folder → endpoint file → `Result` → HTTP.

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
| Endpoints mapped in groups that require auth by default (`/api/users` requires role `Admin`); only login is anonymous | No endpoint can be left unprotected by accident |
| Validation inside the use case; user-facing messages in Spanish | No extra library for a handful of rules; KB language rules |
| Use case tests with `Microsoft.EntityFrameworkCore.InMemory` (test project only) | Real rules tested fast, without touching Neon |

## Tasks

- [ ] 1. Cookie auth + per-request validation + `Admin` policy in `Program.cs` / `WebApi/Shared`; `Result` → HTTP mapping.
- [ ] 2. Auth use cases + endpoints (`Login`, `Logout`, `GetCurrentUser`).
- [ ] 3. Users use cases + endpoints (`GetUsers`, `CreateUser`, `UpdateUser`, `UpdateUserStatus`, `DeleteUser`).
- [ ] 4. Unit tests for the user rules (role always `User`, admins protected, duplicate email, audit ids).
- [ ] 5. Manual check in Scalar of every acceptance criterion.
- [ ] 6. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [ ] AC1 — Seeded admin logs in; `me` returns name, email and role.
- [ ] AC2 — Anonymous → `401` on every endpoint except login; `User` role on `/api/users` → `403`.
- [ ] AC3 — Admin creates a user (role `User`, `created_by_id` = admin); that user logs in.
- [ ] AC4 — Admin edits the user (`updated_by_id` = admin, `updated_at` set); deactivates it → its open session gets `401` on the next request and it cannot log in; reactivates it → login works.
- [ ] AC5 — Admin deletes the user → its session gets `401`; user gone from the list.
- [ ] AC6 — Editing / deactivating / deleting an admin → `403`.
- [ ] AC7 — Build + tests green.

## Follow-ups

## Close-out
