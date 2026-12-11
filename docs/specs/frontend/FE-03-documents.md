# FE-03 — Documents (Admin)

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/fe-03-documents` |
| Depends on | FE-02 |

## Goal

At `/admin/documents` ("Gestión de Documentos") the admin drops or picks several PDFs, sees each file being processed live (spinner + progress bar and every backend message, including failures), gets a summary toast, and manages the documents table (name, size, pages, OCR, date, delete with confirmation).

## Scope

**In:** page header with "Subir PDF" button; drag & drop zone (PDF only; total ≤ 50 MB checked before sending; caption from the KB, not the board's 10 MB); upload with `fetch` + own SSE reader (`shared/api/readServerSentEvents.ts` + Vitest); live progress list (`started` → processing badge + spinner, `uploaded` → Procesado, `failed` → error with `message`, `willRetry` shown); overall progress bar from `position`/`total`; `done` → toast with `message` + refetch the list; table with OCR badge; delete → `ConfirmDialog` → `DELETE`; `429`/`400`/`413` before the stream show `detail`. Leaving the page during an upload asks for confirmation.

**Out:** document statuses or polling (the API has none: upload = index); search/filter of the table (not in the KB); sources in chat.

## Endpoints

`POST /api/documents` (SSE), `GET /api/documents`, `DELETE /api/documents/{id}` ([api-reference §4.3, §6.1](../../context/bc/api-reference.md#43-documents-admin)).

## Decisions

| Decision | Reason |
| --- | --- |
| SSE reader written here, not in FE-01 | First real use; same reader is reused by the chat |

## Acceptance criteria (draft)

- [ ] AC1 — Upload of 3 PDFs shows each `started`/`uploaded` message live and the progress bar; list refreshes on `done`.
- [ ] AC2 — A `.txt` and a duplicate show their backend messages; a 60 MB selection is blocked before sending.
- [ ] AC3 — A scanned PDF shows the OCR badge; delete asks, removes the row, and the chat can no longer use it.
- [ ] AC4 — SSE reader tests green (events split across chunks, escaped non-ASCII, last event without trailing blank line).

## Follow-ups

## Close-out
