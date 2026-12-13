# FE-07 — Users (Admin)

| Field | Value |
| --- | --- |
| Status | In progress |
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

- [ ] 1. Models, API, hooks; limits; `validateUserForm` + `fieldForErrorCode` + tests.
- [ ] 2. `UsersTable`, `UserRow`, `UserFormDialog`, `useUserManagement`, `UsersPage`; route.
- [ ] 3. Verify in the browser against the API (create, validation, duplicate email, edit, deactivate + login refused, activate, delete); docs; Close-out.

## Acceptance criteria

- [ ] AC1 — Create a user and log in with it; edit its data; a duplicate email shows "Ya existe un usuario con ese correo." under the email field; client checks catch empty fields, bad email and short passwords before calling the API.
- [ ] AC2 — Deactivate asks first, shows "Inactivo" and the user cannot log in (and an open session ends on its next request); activate again works.
- [ ] AC3 — Delete asks first (mentions the conversations) and removes the row.
- [ ] AC4 — build, lint, tests, audit green; copy only in `es.ts`; user data as plain text; same layers as the other modules.

## Follow-ups

## Close-out
