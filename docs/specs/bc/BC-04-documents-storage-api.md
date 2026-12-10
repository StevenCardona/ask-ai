# BC-04 — Documents storage API

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-04-documents-storage-api` |
| Depends on | BC-03 |

## Goal

The admin uploads, lists and deletes PDFs. Files are saved on disk (`data/uploads/{documentId}.pdf`), metadata in Neon. Documents stay `Pending` until BC-06 adds processing. No AI in this spec.

## Rules (KB §4)

- PDF only: extension `.pdf` **and** the file starts with `%PDF-`.
- Size: greater than 0 and at most `Upload:MaxSizeMb` (50 MB).
- Duplicates by SHA-256 of the content → `409`, even with a different file name.
- Every PDF is visible to every authenticated user later in the chat, so only the admin manages documents.
- Delete order: file → row (vectors are added first in BC-06). A missing file does not stop the delete, so a delete that failed halfway can be repeated. Deleting a document that no longer exists → `404` (same as users).
- The acting admin is recorded: `UploadedById` comes from the authenticated user.

## Scope

**In:**

| Use case | Endpoint | Who | Result |
| --- | --- | --- | --- |
| `UploadDocument` | `POST /api/documents` (multipart, field `file`) | Admin | `202 Accepted` with the new document (`Pending`) |
| `GetDocuments` | `GET /api/documents` | Admin | Newest first: id, file name, pages, size, status, OCR flag, error message, date |
| `DeleteDocument` | `DELETE /api/documents/{id}` | Admin | `204` |

**Out:** processing, page count, OCR, vectors (BC-05 / BC-06); downloading the PDF (not in the KB).

## Decisions

| Decision | Reason |
| --- | --- |
| `DocumentsController` with `[Authorize(Policy = Admin)]`, same pattern as `UsersController` | Consistency |
| The controller passes the file to the use case as a `Stream` + file name + size in `UploadDocumentInput`; no ASP.NET types in Application | Application stays framework-free |
| `DocumentFileStorage` (concrete class) in `AskAI.Infrastructure/Documents`: save, delete, path by document id. Uploads folder from `Paths:Uploads` | Disk access lives in Infrastructure; no interface, only one implementation |
| Signature check and SHA-256 inside `UploadDocument` (only used there) | Helper placement rule |
| If saving the row fails after the file was written, the file is deleted | No orphan files |
| Kestrel body limit set from `Upload:MaxSizeMb` + 1 MB in `Program.cs` | Kestrel's default (~28 MB) is lower than the KB limit; one source of truth (config) instead of a hard-coded attribute |
| `.gitignore`: `data/` and `models/` ignored at any level | `dotnet run` uses the project folder as working directory, so `data/` is created under `AskAI.WebApi/` |
| No ingestion queue yet: BC-06 adds the enqueue call to `UploadDocument` | Nothing built before it is needed |

## Tasks

- [x] 1. `DocumentFileStorage` + `AddInfrastructure(uploadsPath)`; `Paths:Uploads` and `Upload:MaxSizeMb` in `appsettings.json`; `.gitignore` fix.
- [x] 2. Use cases `UploadDocument`, `GetDocuments`, `DeleteDocument`.
- [x] 3. `DocumentsController`.
- [x] 4. Unit tests for the rules (signature, size, duplicate, delete with missing file, uploader recorded).
- [x] 5. Manual check against Neon `dev` with real PDFs.
- [x] 6. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [x] AC1 — Valid PDF → `202`, row `Pending` with `uploaded_by_id` = admin, file at `data/uploads/{id}.pdf`.
- [x] AC2 — Same PDF again (even renamed) → `409`; a `.txt` renamed to `.pdf` → `400`; a non-`.pdf` name → `400`; empty file → `400`; > 50 MB → rejected.
- [x] AC3 — List returns the documents newest first with status.
- [x] AC4 — Delete → `204`, file and row gone; deleting again → `404`.
- [x] AC5 — Anonymous → `401`; `User` role → `403` on the three endpoints.
- [x] AC6 — Build (style rules included) + tests green.

## Follow-ups

- Frontend: check the file size (50 MB) before uploading. Files bigger than the limit + 1 MB are cut by the server with a technical English 400 (see Close-out).

## Close-out

2026-12-09 — Done.

Evidence (manual run against Neon `dev` with curl and generated PDFs):

- AC1 — `manual-vacaciones.pdf` and `reglamento.pdf` → `202` with `status: Pending`; files at `data/uploads/{id}.pdf`; in Neon both rows have `uploaded_by` = `admin@askai.dev`. Log: `User {adminId} uploaded document {id} ({name})`.
- AC2 — Same content renamed → `409` "Este documento ya fue subido."; text renamed to `.pdf` → `400` "El archivo no es un PDF válido."; `.txt` → `400` "Solo se permiten archivos PDF."; empty → `400` "El archivo está vacío."; 50.3 MB → `400` "El archivo supera el tamaño máximo de 50 MB."; 51 MB → `400` from the server (body limit) before reaching the use case; no `file` field → `400`.
- AC3 — List returns `reglamento.pdf` then `manual-vacaciones.pdf` (newest first), both `Pending`.
- AC4 — Delete → `204` (file and row gone); again → `404` "No encontramos el documento."; Neon `documents` empty at the end.
- AC5 — Anonymous → `401`, `User` → `403` on list, upload and delete.
- AC6 — Build with style rules: 0 warnings, 0 errors. Tests: 23/23.
- Extra — `dotnet run` now opens Scalar (`/scalar/v1`) automatically; the OpenAPI document lists the 8 endpoints and the upload as `multipart/form-data`.

Deviations:

- Body limit set globally from configuration (`Upload:MaxSizeMb` + 1 MB) instead of attributes on the action, so the limit lives only in `appsettings.json`.
- Uploads bigger than the limit + 1 MB get ASP.NET's own English 400 ("Request body too large"); everything up to that gets the Spanish message. Accepted: the frontend validates the size first.
- The API needed 4 start attempts because of the known DNS issue (deferred to BC-09).

Simplicity check: one new package (`Microsoft.Extensions.DependencyInjection.Abstractions` for `AddInfrastructure`); `DocumentFileStorage` is a concrete class; no ingestion queue until BC-06.
