# FE-02 — Login & session

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/fe-02-login-and-session` |
| Depends on | FE-01 |

## Goal

A person logs in at `/login` with email and password and lands on `/chat`. The app knows who is logged in from `GET /api/auth/me`, shows the header navigation for that role, protects routes, logs out, and sends the person back to `/login` whenever the session ends.

## Scope

**In:** `/login` page per the design (logo, email, password, primary submit, error from `detail`), `GET /api/auth/me` on boot (React Query), route guards (anonymous → `/login`; `User` away from `/admin/*`), header navigation by role (Admin: Chat, Documentos, Usuarios · User: Chat), user menu (name, role, Cerrar sesión), global `401` handling (clear cache → `/login`), `429` on login shows `detail`.

**Out:** the screens behind the routes (FE-03…FE-07); password recovery and registration (not in the product).

## Endpoints

`POST /api/auth/login`, `GET /api/auth/me`, `POST /api/auth/logout` ([api-reference §4.1](../../context/bc/api-reference.md#41-auth)).

## Decisions

| Decision | Reason |
| --- | --- |
| Session = React Query `me` query; no extra state library | The cookie is the session; `me` answers who and which role |
| One message for every login failure (`auth.invalid_credentials` `detail`) | The API hides lockout and unknown email on purpose |

## Acceptance criteria (draft)

- [ ] AC1 — Admin and User log in and land on `/chat`; wrong password shows "Correo o contraseña incorrectos.".
- [ ] AC2 — Reload keeps the session; anonymous visit to any route → `/login`.
- [ ] AC3 — User does not see Documentos/Usuarios and is redirected away from `/admin/*`.
- [ ] AC4 — Logout → `/login`; deactivating the user from the API sends it to `/login` on its next request.

## Follow-ups

## Close-out
