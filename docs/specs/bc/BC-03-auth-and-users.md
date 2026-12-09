# BC-03 — Auth & users

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-03-auth-and-users` |
| Depends on | BC-02 |

## Goal

Cookie login and admin user management. These are the first use cases, so they set the pattern the rest of the project copies: use case folder → endpoint file → `Result` → HTTP.

## Scope

**In:**

| Context | Use case | Endpoint |
| --- | --- | --- |
| Auth | `Login` | `POST /api/auth/login` |
| Auth | `Logout` | `POST /api/auth/logout` |
| Auth | `GetCurrentUser` | `GET /api/auth/me` |
| Users | `GetUsers` | `GET /api/users` (Admin) |
| Users | `CreateUser` | `POST /api/users` (Admin) |
| Users | `UpdateUserStatus` | `PATCH /api/users/{id}` (Admin) |

Cookie HttpOnly + SameSite=Lax; 401/403 as ProblemDetails (no redirects); inactive users cannot log in.

**Out:** password reset, self-registration, rate limiting (BC-09).

## Decisions

| Decision | Reason |
| --- | --- |
| Built-in cookie authentication (`AddAuthentication().AddCookie()`), no Identity | Two roles only; portfolio project — keep it simple |
| Validation inside the use case | No extra library for a handful of rules |
| User-facing error messages in Spanish | KB language rules |

## Acceptance criteria

- [ ] AC1 — Seeded admin logs in via Scalar; `me` returns email + role.
- [ ] AC2 — Anonymous → 401; `User` on `/api/users` → 403.
- [ ] AC3 — Admin creates a user who can log in; after deactivation login fails.
- [ ] AC4 — Build + tests green.

## Follow-ups

## Close-out
