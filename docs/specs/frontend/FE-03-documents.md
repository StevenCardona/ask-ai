# FE-03 — Documents (Admin)

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/fe-03-documents` |
| Depends on | FE-02 |

## Goal

At `/admin/documents` ("Gestión de Documentos") the admin drops or picks several PDFs, reviews the selection, uploads it and sees each file being processed live (spinner + progress bar and every backend message, including failures), gets a summary toast, and manages the documents table (name, size, pages, OCR, date, delete with confirmation).

## Screen (board + KB)

```text
Gestión de Documentos                                   [+ Subir PDF]
Sube y administra los PDFs que alimentan a tu IA.
┌ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ┐
            ☁  Arrastra tus PDFs aquí · o haz clic para seleccionar
              Solo PDF · varios archivos · máx. 50 MB en total
└ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ┘
Selected: [a.pdf ×] [b.pdf ×]   12,4 MB de 50 MB        [Subir 2 archivos]
Live:     a.pdf  ● Procesado   "a.pdf cargado. Faltan 1."
          b.pdf  ◌ En proceso… "Procesando b.pdf (2 de 2)…"
          ███████████░░░░░░  1 de 2
Tus documentos
  PDF  Guía de Usuario.pdf   2,4 MB   12 págs.   [OCR]   10 dic 2026   🗑
```

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `requestStream` | `shared/api/apiClient.ts` | Same `fetch` + error handling as `request`, returns the `Response` for streams (`request` builds on it) |
| `readServerSentEvents` | `shared/api/` | Reads `event:` / `data:` blocks from a `fetch` body and calls back with `{ name, data }` (+ Vitest) |
| `documentsApi.ts` | `documents/` | Types; `useDocuments`; `useDeleteDocument`; `useUploadDocuments` (mutation that streams and reports each event) |
| `DocumentsPage` | `documents/` | Header with "Subir PDF" (opens the picker), `UploadZone`, `UploadProgress`, `DocumentsTable` |
| `UploadZone` | `documents/` | Drag & drop + click; keeps PDFs only (others → inline message); selection chips with ×; total vs 50 MB; upload button disabled over the limit |
| `UploadProgress` | `documents/` | One row per file: En espera → En proceso… (spinner) → Procesado / Error / Se reintentará, with the backend `message`; progress bar = settled files / selected files |
| `DocumentsTable` | `documents/` | Name (PDF tile), size, pages, OCR badge, date, delete (trash button → `ConfirmDialog`); loading, empty and error states |
| `shared/format.ts` | `shared/` | `formatFileSize`, `formatDate` (es-CO) + Vitest |

**Out:** document statuses or polling (upload = index); table search / filter (the board's "Todos" filter has nothing to filter); row "⋮" menu (one action → a trash button); sources in chat.

## Endpoints

`POST /api/documents` (SSE), `GET /api/documents`, `DELETE /api/documents/{id}` ([api-reference §4.3, §6.1](../../context/bc/api-reference.md#43-documents-admin)).

## Decisions

| Decision | Reason |
| --- | --- |
| Select first, then "Subir N archivos" | Lets the admin check the batch and the 50 MB total before sending (board shows the file chip with ×) |
| Upload runs as a React Query mutation | A `401`/`429` before the stream goes through the same global handling as every call |
| Leaving the page does **not** abort the upload; closing/reloading the tab asks first (`beforeunload`) | The API keeps processing; aborting halfway would leave the admin unsure what was saved. The list refreshes on `done` or when coming back |
| `done` toast: success if nothing failed, error otherwise; text = backend `message` | Honest summary; the per-file rows keep the details |
| Trash button instead of a "⋮" menu | Only one row action exists |
| Own SSE reader written here | First real use; the chat reuses it |

## Tasks

- [ ] 1. `requestStream` + `readServerSentEvents` + tests.
- [ ] 2. `documentsApi.ts`; `shared/format.ts` + tests.
- [ ] 3. `DocumentsTable` + delete with confirmation.
- [ ] 4. `UploadZone` + `UploadProgress` + `DocumentsPage`; route in `App.tsx`.
- [ ] 5. Verify in the browser against the API (new PDF, `.txt`, duplicate, over 50 MB, delete); docs; Close-out.

## Acceptance criteria

- [ ] AC1 — Uploading 2 new PDFs shows each `started` / `uploaded` message live and the progress bar; the table refreshes on `done` and a toast shows the summary.
- [ ] AC2 — A `.txt` dropped is kept out with a message; a duplicate PDF shows the backend `failed` message; a selection over 50 MB cannot be sent.
- [ ] AC3 — The table shows name, size, pages, OCR badge (scanned PDF) and date; delete asks first, removes the row and shows a toast.
- [ ] AC4 — SSE reader tests green (event split across chunks, several events in one chunk, CRLF, escaped non-ASCII, last event without a trailing blank line).
- [ ] AC5 — build, lint, tests, audit green; copy only in `es.ts`; user text rendered as plain text.

## Follow-ups

## Close-out
