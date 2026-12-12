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
| `httpClient` + `ApiError` (user request, replaces FE-01's own `fetch` client) | `shared/api/` | axios instance (`/api`, cookie); `get/post/put/patch/delete<T>` return the data; `stream()` for SSE (axios `fetch` adapter); every error → `ApiError` (+ Vitest) |
| `readServerSentEvents` | `shared/api/` | Reads `event:` / `data:` blocks from the `httpClient.stream` body and calls back with `{ name, data }` (+ Vitest) |
| Layered modules (user request) | `auth/`, `documents/`, `shared/`, `app/` | `apis/` (endpoints only), `hooks/` (one React Query hook per file + logic hooks), `models/`, `components/` (dumb, folder per component with subcomponents), `utils/`, `tests/`; page = smart; composition with `children`. `auth` moved to this structure too; layout moved to `app/layout/` |
| `documentsApi` | `documents/apis/` | `getDocuments`, `deleteDocument`, `uploadDocuments` (→ stream) |
| Hooks | `documents/hooks/` | `useDocuments`, `useDeleteDocument`, `useUploadDocuments` (stream → events), `useDocumentUpload` (selection, live rows, toasts, tab-close warning) |
| `DocumentsPage` | `documents/` | Smart: `PageHeader` with "Subir PDF", `UploadZone`, `SelectedFiles`, `UploadProgress`, `DocumentsTable`, confirm dialog |
| `UploadZone/` | `documents/components/` | `UploadZone` (drop + click), `SelectedFiles` (chips, total vs 50 MB, upload button), `SelectedFileChip` |
| `UploadProgress/` | `documents/components/` | Panel (bar = settled files / selected files, × when finished) + `UploadProgressRow` (En espera → En proceso… → Procesado / Error / Se reintentará, backend `message`) |
| `DocumentsTable/` | `documents/components/` | Table shell + `DocumentRow` (PDF tile, size, pages, OCR badge, date, trash button) |
| Utils | `documents/utils/`, `shared/utils/` | `uploadRows`, `fileSelection`; `format` (`formatFileSize`, `formatDate` es-CO), `initials` (+ Vitest) |
| Shared components | `shared/components/` | `PageHeader`, `Alert`, `PasswordField` (new, reused by later screens) |

**Out:** document statuses or polling (upload = index); table search / filter (the board's "Todos" filter has nothing to filter); row "⋮" menu (one action → a trash button); sources in chat; screen tests (logic only).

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
| axios through one `httpClient`, streams included (user decision) | One client with the same cookie and error handling for every call; `stream()` uses axios' `fetch` adapter so the body can be read while it arrives |
| Same layers in every module + Smart/Dumb + composition (user decision) | A module reads the same way everywhere; dumb components are easy to reuse and review |
| Modules stay at `src/<module>`; app shell in `src/app/` (user decision) | Like the backend contexts; `shared/` never imports a module, so the layout that needs the session lives in `app/layout/` |

## Tasks

- [x] 1. SSE reader + tests.
- [x] 2. Documents API, hooks, `format` + tests.
- [x] 3. Documents table + delete with confirmation.
- [x] 4. Upload zone, selection, live progress, `DocumentsPage`; route.
- [x] 5. Verify in the browser against the API (new PDF, `.txt`, duplicate, over 50 MB, delete).
- [x] 6. (User request) axios `httpClient` + `ApiError`; `auth`, `documents`, `shared` and `app` into the layered structure with Smart/Dumb and composition; tests moved to `tests/` folders.
- [x] 7. Docs (`frontend/architecture.md`, `workflow.md`, `AGENTS.md`, `api-reference.md` SSE note); browser checks again; Close-out.

## Acceptance criteria

- [x] AC1 — Uploading 2 new PDFs shows each `started` / `uploaded` message live and the progress bar; the table refreshes on `done` and a toast shows the summary.
- [x] AC2 — A `.txt` dropped is kept out with a message; a duplicate PDF shows the backend `failed` message; a selection over 50 MB cannot be sent.
- [x] AC3 — The table shows name, size, pages, OCR badge (scanned PDF) and date; delete asks first, removes the row and shows a toast.
- [x] AC4 — SSE reader tests green (event split across chunks, several events in one chunk, CRLF, escaped non-ASCII, last event without a trailing blank line).
- [x] AC5 — build, lint, tests, audit green; copy only in `es.ts`; user text rendered as plain text.
- [x] AC6 — (user request) every call goes through the axios `httpClient`; `auth` and `documents` follow the layered structure with Smart/Dumb components; the FE-02 and FE-03 browser checks still pass.

## Follow-ups

## Close-out

2026-12-11 — Done.

Evidence (API on 5146 + Vite on 5173; Edge headless over DevTools; test files generated in the scratchpad). Run again after the axios + layers refactor:

- AC1 — Batch of 3 (2 new text PDFs + 1 duplicate): "En proceso…" seen live ("Procesando prueba-fe03-cafeteria.pdf (1 de 3)…", bar at 1 de 3); finished in ~6–8 s with "… cargado. Faltan 1." / "… cargado."; toast "Se cargaron 2 de 3 documentos." (error tone, one failed); table refreshed with both new rows.
- AC2 — `notas.txt` kept out: "Solo se permiten archivos PDF. No se agregaron: notas.txt"; duplicate → backend `failed` "duplicado.pdf: Este documento ya fue subido."; a 51 MB "PDF" → over-limit message and the upload button disabled (nothing sent).
- AC3 — Table: name, size, pages, OCR badge (2 scanned documents), date. Delete asked "¿Eliminar «…» y sus vectores?…", removed both test PDFs from the table and showed "Documento eliminado."; the API list afterwards has the 5 original documents and no test PDF.
- AC4 — `readServerSentEvents` tests: several events per chunk, event split inside a line, CRLF, escaped `ó`, multi-byte character split between chunks, last event without blank line.
- AC5 — `npm run build` 0 errors, lint 0 findings, `npm test` 31/31, `npm audit` 0 vulnerabilities, Prettier clean; no Spanish literal in `.tsx`; file names, messages and toasts rendered as text.
- AC6 — No `fetch(` left in `src` (only axios via `httpClient`); `httpClient` tests: JSON + cookie under `/api`, FormData, 204, ProblemDetails with and without `code`, `Retry-After`, ProblemDetails read from a stream body, network failure. FE-02 browser check 14/14 and FE-03 check all PASS after the refactor.

Deviations:

- The first browser run marked "row removed" as failed because the finished upload panel still listed the deleted names; the API list confirmed the deletion. Fixed the check (table only) and added a close (×) button to the finished panel.
- After installing axios, the first page load in dev showed the session spinner for a moment: Vite re-optimised dependencies ("lockfile has changed") and reloaded. Dev only; the next run passed.
- TypeScript 7 needs `Uint8Array<ArrayBuffer>` for `TextDecoderStream`: stream bodies are typed `ByteStream` in `httpClient.ts`.
- Logic file named `uploadRows.ts` (not `uploadProgress.ts`): Windows treats it as the same name as `UploadProgress.tsx`.
- `formatDate` builds "11 dic 2026" from `formatToParts`: browsers print different literals ("11 de dic de 2026").
- On phone width the table scrolls horizontally (DESIGN: admin tables are desktop-first).
- axios is not more secure than `fetch` by itself (it has had CVEs): only relative URLs, latest 1.22.x, `npm audit` in the DoD.

Simplicity check: one new package (axios, user decision); one SSE reader shared with the chat later; logic in pure functions and hooks with tests; new shared components (`PageHeader`, `Alert`, `PasswordField`) are used now and by the next screens.
