# BC-04 — Documents storage API

| Field | Value |
| --- | --- |
| Status | In progress |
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
| Request size limit raised to 50 MB only on the upload action (`[RequestSizeLimit]`, `[RequestFormLimits]`) | Kestrel's default (~28 MB) is lower than the KB limit |
| `.gitignore`: `data/` and `models/` ignored at any level | `dotnet run` uses the project folder as working directory, so `data/` is created under `AskAI.WebApi/` |
| No ingestion queue yet: BC-06 adds the enqueue call to `UploadDocument` | Nothing built before it is needed |

## Tasks

- [ ] 1. `DocumentFileStorage` + `AddInfrastructure(uploadsPath)`; `Paths:Uploads` and `Upload:MaxSizeMb` in `appsettings.json`; `.gitignore` fix.
- [ ] 2. Use cases `UploadDocument`, `GetDocuments`, `DeleteDocument`.
- [ ] 3. `DocumentsController`.
- [ ] 4. Unit tests for the rules (signature, size, duplicate, delete with missing file, uploader recorded).
- [ ] 5. Manual check against Neon `dev` with real PDFs.
- [ ] 6. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [ ] AC1 — Valid PDF → `202`, row `Pending` with `uploaded_by_id` = admin, file at `data/uploads/{id}.pdf`.
- [ ] AC2 — Same PDF again (even renamed) → `409`; a `.txt` renamed to `.pdf` → `400`; a non-`.pdf` name → `400`; empty file → `400`; > 50 MB → rejected.
- [ ] AC3 — List returns the documents newest first with status.
- [ ] AC4 — Delete → `204`, file and row gone; deleting again → `404`.
- [ ] AC5 — Anonymous → `401`; `User` role → `403` on the three endpoints.
- [ ] AC6 — Build (style rules included) + tests green.

## Follow-ups

## Close-out
