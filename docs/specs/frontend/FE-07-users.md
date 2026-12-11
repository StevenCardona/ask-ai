# FE-07 — Users (Admin)

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/fe-07-users` |
| Depends on | FE-06 |

## Goal

At `/admin/users` the admin manages portal users (role `User`): list, create, edit, activate/deactivate and delete, with the backend's Spanish messages for every rule.

## Scope

**In:** table (name, email, phone, active, created); create/edit form (full name, email, phone, password — optional on edit) with client checks from `limits.ts` and field errors from `code`/`detail`; activate/deactivate toggle; delete with confirmation (says it also deletes the user's conversations); toasts.

**Out:** managing admins (the API forbids it); roles other than `User`; password reset by email.

## Endpoints

`GET/POST /api/users`, `PUT /api/users/{id}`, `PATCH /api/users/{id}/status`, `DELETE /api/users/{id}` ([api-reference §4.2](../../context/bc/api-reference.md#42-users-admin)).

## Acceptance criteria (draft)

- [ ] AC1 — Create a user, log in with it in another browser; edit its data; duplicate email shows "Ya existe un usuario con ese correo.".
- [ ] AC2 — Deactivate → that user is sent to `/login` on its next request and cannot log in; activate again works.
- [ ] AC3 — Delete asks first and removes the row.

## Follow-ups

## Close-out
