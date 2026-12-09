# BC-04 — Documents storage API

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-04-documents-storage-api` |
| Depends on | BC-03 |

## Goal

Admins upload, list and delete PDFs. Files are saved in `data/uploads`, metadata in Neon. Documents stay `Pending` until BC-06 adds processing.

## Scope

**In:**

| Use case | Endpoint | Rules (KB §4) |
| --- | --- | --- |
| `UploadDocument` | `POST /api/documents` | `.pdf` + `%PDF-`; ≤ 50 MB; SHA-256 duplicate → 409; save `data/uploads/{id}.pdf`; row `Pending`; `202` |
| `GetDocuments` | `GET /api/documents` | Newest first, with status, OCR flag and error |
| `DeleteDocument` | `DELETE /api/documents/{id}` | File → row; safe to repeat |

**Out:** processing, OCR, vectors (BC-05/06).

## Acceptance criteria

- [ ] AC1 — Valid PDF → 202, row `Pending`, file in `data/uploads`.
- [ ] AC2 — Duplicate → 409; fake PDF → 400; > 50 MB rejected.
- [ ] AC3 — `User` role → 403 on all three.
- [ ] AC4 — Deleting twice works; file and row are gone.

## Follow-ups

## Close-out
