# FE-02 — Login & session

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/fe-02-login-and-session` |
| Depends on | FE-01 |

## Goal

A person logs in at `/login` with email and password and lands on `/chat` (or on the page they tried to open). The app knows who is logged in from `GET /api/auth/me`, shows the header for that role, protects routes, logs out, and sends the person back to `/login` whenever the session ends (any `401`).

## User decisions

- **Login = split screen:** left the robot + "Tu asistente inteligente, siempre disponible" (hidden on small screens); right the form: logo, "Iniciar sesión", email, password with show/hide, primary submit, error box.
- **Header:** left logo with name, then the navigation **only for Admin** (Chat · Documentos · Usuarios); right the user block: avatar with initials, name, small role below (Administrador / Usuario) and a logout button. A User sees no navigation (only the chat exists for them).

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `authApi.ts` | `auth/` | Types; `useCurrentUser` (`me` query: `401` → `null`, not an error); `useLogin` (puts the returned user in the `me` cache, no extra call); `useLogout` (clears the cache); `clearSessionOnUnauthorized` |
| Global `401` | `main.tsx` | Query and mutation caches call `clearSessionOnUnauthorized`: `me` → `null`, other cached data removed; guards then redirect to `/login` |
| Guards | `auth/RouteGuards.tsx` | `RequireSession` (loading → spinner; no session → `/login`, remembering the requested path) and `RequireAdmin` (User → `/chat`) |
| `LoginPage` | `auth/` | Above; already logged in → `/chat`; blank fields checked in the app; shows the API `detail` (`auth.invalid_credentials`, `429`, network) |
| `Header` + `UserMenu` | `shared/layout/` | Above; nav icons only on small screens |
| `TextField` | `shared/ui/` | Optional trailing action (password show/hide button) |
| Tests | Vitest | `clearSessionOnUnauthorized`, initials |

**Out:** the screens behind the routes (FE-03…FE-07); password recovery, registration, profile editing (not in the API).

## Endpoints

`POST /api/auth/login`, `GET /api/auth/me`, `POST /api/auth/logout` ([api-reference §4.1](../../context/bc/api-reference.md#41-auth)).

## Decisions

| Decision | Reason |
| --- | --- |
| Session = React Query `me` query; no extra state library or context | The cookie is the session; `me` answers who and which role |
| `401` handled once in the query/mutation caches, not in every call | api-reference §8: on any `401` clear app state and go to `/login` |
| One message for every login failure (the API `detail`) | The API hides lockout and unknown email on purpose |
| Own blank-field check (`noValidate`), not the browser's | Browser messages would not come from `es.ts` |
| Robot on the login = `logo-mark.png` (256 px) | No new asset |

## Tasks

- [ ] 1. `authApi.ts` + global `401` in `main.tsx` + tests.
- [ ] 2. `RouteGuards.tsx`; routes in `App.tsx` (session for everything but `/login`; admin for `/admin/*`).
- [ ] 3. `LoginPage` (split screen) + `TextField` trailing action.
- [ ] 4. `Header` with Admin navigation + `UserMenu`.
- [ ] 5. Verify in the browser against the API; docs; Close-out.

## Acceptance criteria

- [ ] AC1 — Admin and User log in and land on `/chat`; wrong password shows "Correo o contraseña incorrectos."; blank fields show the app's message without calling the API.
- [ ] AC2 — Reload keeps the session; anonymous visit to any route → `/login`, and after login the person lands on the route they asked for.
- [ ] AC3 — Admin sees Chat · Documentos · Usuarios; User sees no navigation and `/admin/*` sends them to `/chat`.
- [ ] AC4 — Logout → `/login` and `/api/auth/me` answers `401`; deactivating the user from the API sends it to `/login` on its next request.
- [ ] AC5 — build, lint, tests, audit green; copy only in `es.ts`.

## Follow-ups

## Close-out
