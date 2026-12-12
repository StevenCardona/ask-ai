# FE-03 — Documents (Admin)

| Field | Value |
| --- | --- |
| Status | Done |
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

- [x] 1. `requestStream` + `readServerSentEvents` + tests.
- [x] 2. `documentsApi.ts`; `shared/format.ts` + tests.
- [x] 3. `DocumentsTable` + delete with confirmation.
- [x] 4. `UploadZone` + `UploadProgress` + `DocumentsPage`; route in `App.tsx`.
- [x] 5. Verify in the browser against the API (new PDF, `.txt`, duplicate, over 50 MB, delete); docs; Close-out.

## Acceptance criteria

- [x] AC1 — Uploading 2 new PDFs shows each `started` / `uploaded` message live and the progress bar; the table refreshes on `done` and a toast shows the summary.
- [x] AC2 — A `.txt` dropped is kept out with a message; a duplicate PDF shows the backend `failed` message; a selection over 50 MB cannot be sent.
- [x] AC3 — The table shows name, size, pages, OCR badge (scanned PDF) and date; delete asks first, removes the row and shows a toast.
- [x] AC4 — SSE reader tests green (event split across chunks, several events in one chunk, CRLF, escaped non-ASCII, last event without a trailing blank line).
- [x] AC5 — build, lint, tests, audit green; copy only in `es.ts`; user text rendered as plain text.

## Follow-ups

## Close-out

2026-12-11 — Done.

Evidence (API on 5146 + Vite on 5173; Edge headless over DevTools as Admin; test files generated in the scratchpad):

- AC1 — Batch of 3 (2 new text PDFs + 1 duplicate): "En proceso…" seen live with "Procesando prueba-fe03-cafeteria.pdf (1 de 3)…" and the bar at 1 de 3; finished in ~6 s with "… cargado. Faltan 1." / "… cargado."; toast "Se cargaron 2 de 3 documentos." (error tone, one failed); table refreshed with both new rows.
- AC2 — `notas.txt` kept out: "Solo se permiten archivos PDF. No se agregaron: notas.txt"; duplicate → backend `failed` "duplicado.pdf: Este documento ya fue subido."; a 51 MB "PDF" → over-limit message and the upload button disabled (nothing sent).
- AC3 — Table: name, size, pages, OCR badge (2 scanned documents), date. Delete asked "¿Eliminar «…» y sus vectores?…", removed both test PDFs and showed "Documento eliminado."; the API list afterwards has the 5 original documents and no test PDF.
- AC4 — `readServerSentEvents` tests: several events per chunk, event split inside a line, CRLF, escaped `\u00f3`, multi-byte character split between chunks, last event without blank line.
- AC5 — `npm run build` 0 errors, lint 0 findings, `npm test` 28/28, `npm audit` 0 vulnerabilities, Prettier clean; no Spanish literal in `.tsx`; file names, messages and toasts rendered as text.

Deviations:

- The automated check first marked "row removed" as failed because the finished upload panel still listed the deleted names; the API list confirmed the deletion. Added a close (×) button to the finished panel so it does not keep showing deleted files (trivial; not re-run in the browser).
- Logic file named `uploadRows.ts` (not `uploadProgress.ts`): Windows treats it as the same name as `UploadProgress.tsx`.
- `formatDate` builds "11 dic 2026" from `formatToParts`: browsers print different literals ("11 de dic de 2026").
- On phone width the table scrolls horizontally (DESIGN: admin tables are desktop-first).

Simplicity check: no new packages; one SSE reader (~50 lines) shared with the chat later; upload state is a pure function with tests.
