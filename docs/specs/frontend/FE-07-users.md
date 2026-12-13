# FE-07 — Users (Admin)

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/fe-07-users` |
| Depends on | FE-06 |

## Goal

At `/admin/users` the admin manages portal users (role `User`): list, create, edit, activate/deactivate and delete, with the backend's Spanish messages for every rule.

## Screen

```text
Usuarios                                                     [+ Nuevo usuario]
Crea y administra las cuentas de las personas que usan el chat.
┌ Nombre / correo                 Teléfono        Estado      Creado        ┐
│ Ana Pérez                       300 123 4567    ● Activo    11 dic 2026  ✎ ⏻ 🗑 │
│ ana@empresa.com                                                            │
└──────────────────────────────────────────────────────────────────────────────┘
"Nuevo usuario" / ✎ → dialog: Nombre, Correo, Teléfono, Contraseña (optional on edit).
```

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `usersApi` | `users/apis/` | `getUsers`, `createUser`, `updateUser`, `updateUserStatus`, `deleteUser` |
| Hooks | `users/hooks/` | One React Query hook per call (invalidate the list); `useUserManagement` (dialog and confirm state, toasts, field errors from the API) |
| Models | `users/models/` | `PortalUser`, `CreateUserInput`, `UpdateUserInput`, form values and errors |
| Utils | `users/utils/` | `validateUserForm` (required, lengths, email shape, password ≥ 10 — optional on edit), `fieldForErrorCode` (`user.invalid_name` → name, `user.invalid_email` / `user.email_taken` → email, …) (+ Vitest) |
| `UsersPage` | `users/` | Smart: `PageHeader` + "Nuevo usuario", table or loading / empty / error, dialogs |
| Components | `users/components/` | `UsersTable/` (`UsersTable`, `UserRow`: name + email, phone, status badge, created date, edit / activate-deactivate / delete icons), `UserFormDialog` (create and edit, on the shared `Dialog`, `TextField`, `PasswordField`) |
| Limits | `shared/constants/limits.ts` | Name 150, email 256, phone 30 (fixed in the API) |

Rules (api-reference §4.2):

- Deactivate asks first ("se cerrará su sesión y no podrá entrar"); activate does not.
- Delete asks first and says it also deletes the user's conversations.
- API field errors go under their field (`code` decides which); anything else in an `Alert` in the dialog.
- Admin accounts never appear (the API only returns portal users).

**Out:** managing admins (the API forbids it); roles other than `User`; password reset by email; search (not asked; the board's search field is a generic component).

## Endpoints

`GET/POST /api/users`, `PUT /api/users/{id}`, `PATCH /api/users/{id}/status`, `DELETE /api/users/{id}` ([api-reference §4.2](../../context/bc/api-reference.md#42-users-admin)).

## Decisions

| Decision | Reason |
| --- | --- |
| One dialog for create and edit | Same fields; on edit the password is optional ("déjala vacía para no cambiarla") |
| Client checks mirror the API rules, the API still decides | Fast feedback; `detail` is shown when the API disagrees (e.g. duplicate email) |
| Icon buttons per row (edit, activate/deactivate, delete) | Same pattern as documents and chats |
| Table scrolls sideways on phones | DESIGN: admin tables are desktop-first |

## Tasks

- [x] 1. Models, API, hooks; limits; `validateUserForm` + `fieldForErrorCode` + tests.
- [x] 2. `UsersTable`, `UserRow`, `UserFormDialog`, `useUserManagement`, `UsersPage`; route.
- [x] 3. Verify in the browser against the API (create, validation, duplicate email, edit, deactivate + login refused, activate, delete); docs; Close-out.

## Acceptance criteria

- [x] AC1 — Create a user and log in with it; edit its data; a duplicate email shows "Ya existe un usuario con ese correo." under the email field; client checks catch empty fields, bad email and short passwords before calling the API.
- [x] AC2 — Deactivate asks first, shows "Inactivo" and the user cannot log in (and an open session ends on its next request); activate again works.
- [x] AC3 — Delete asks first (mentions the conversations) and removes the row.
- [x] AC4 — build, lint, tests, audit green; copy only in `es.ts`; user data as plain text; same layers as the other modules.

## Follow-ups

## Close-out

2026-12-13 — Done.

Evidence (API on 5146 + Vite on 5173; Edge headless over DevTools as Admin; a test user created and deleted from the page; 18/18 PASS):

- AC1 — Empty form → four field errors and no `POST /api/users` sent; `prueba@fe07` and a 5-char password caught before sending; valid data → "Se creó el usuario Prueba FE-07." and an "Activo" row; the new user logged in (`200`). A second user with the same email → "Ya existe un usuario con ese correo." under the email field. Edit opened with the user's data; the new phone was saved ("Usuario actualizado.") and the empty password kept the old one (login `200`).
- AC2 — Deactivate asked "Prueba FE-07 no podrá entrar y su sesión abierta se cerrará…"; the row showed "Inactivo", login answered `401` and a session opened before answered `401` on its next request. Activate (no question) → "Activo" and login `200` again.
- AC3 — Delete asked "¿Eliminar a Prueba FE-07? También se borran todos sus chats…", the row disappeared ("Usuario eliminado.") and login answered `401`. Admin accounts are never listed.
- AC4 — `npm run build` 0 errors, lint 0 findings, `npm test` 59/59 (+ `userForm`), `npm audit` 0 vulnerabilities, Prettier clean; names, emails and phones rendered as text; `users/` has the same layers as the other modules.

Deviations:

- The first runs failed two checks with `429`: the check script logged in through the API more than 5 times a minute (login rate limit per IP). The script now waits for the window; the page was not involved.
- `PlaceholderPage` removed: every route now has its real screen (planned in FE-01).

Simplicity check: no new packages; the form dialog reuses `Dialog`, `TextField` and `PasswordField`; the same row-icons pattern as documents and chats.
