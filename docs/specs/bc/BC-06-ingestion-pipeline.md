# BC-06 — Upload and index documents in one step

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-06-ingestion-pipeline` |
| Depends on | BC-05 |

## Goal

The admin uploads one or several PDFs in one request and they are processed right away, one after another, while the API streams progress to the frontend. Each document is **all or nothing**: it ends fully searchable (file + vectors + row) or leaves no trace. A failed document does not stop the others and is retried once at the end. Deleting a document also removes its vectors.

## Rules (user decision, replaces the KB "Pending → background worker" flow)

- Upload = process. No queue, no `Pending` documents waiting for later.
- Several files per request; **the sum of all files ≤ `Upload:MaxSizeMb` (50 MB)**.
- One document at a time (the 4 GB GPU cannot run two indexings safely). A second upload running at the same time waits its turn.
- Per document, all or nothing: on any failure its vectors, file and row are removed.
- A failure in one file does not stop the batch. Processing failures are retried **once** after the rest; validation failures (not a PDF, empty, duplicate) are not retried.
- The frontend receives an event per step: started, uploaded (with how many remain), failed (with a Spanish message and whether it will be retried) and a final summary.
- If the API stops in the middle, the next start removes leftovers of the unfinished document (file without row, vectors without row).

## Flow

```text
POST /api/documents (multipart, field "files", 1..n PDFs)
  1. Validate the batch: total size; each file: .pdf, %PDF-, not empty, not duplicate (DB or same batch)
     invalid file ──► event "failed" (no retry)
  2. For each valid file, one at a time:
       event "started"
       save file ─► index (DocumentRag, OCR where needed) ─► insert row (page_count, used_ocr)
       ok    ──► event "uploaded" { completed, remaining }
       error ──► undo (vectors, file) ──► event "failed" { willRetry: true }
  3. Retry the processing failures once (same events)
  4. event "done" { uploaded, failed[] }
DELETE /api/documents/{id} ─► vectors ─► file ─► row
API start ─► remove leftovers of interrupted uploads
```

## Response: Server-Sent Events

The upload answers `200` with `text/event-stream`. Every event carries the file name and a Spanish `message` the UI can show directly.

```text
event: started   data: {"fileName":"politica.pdf","position":1,"total":4,"message":"Procesando politica.pdf (1 de 4)…"}
event: uploaded  data: {"fileName":"politica.pdf","documentId":"…","pageCount":3,"usedOcr":false,"completed":1,"remaining":3,"message":"politica.pdf cargado. Faltan 3."}
event: failed    data: {"fileName":"escaneo.pdf","code":"document.processing_failed","willRetry":true,"message":"No se pudo procesar escaneo.pdf. Se intentará de nuevo al final."}
event: done      data: {"uploaded":3,"failed":[{"fileName":"escaneo.pdf","message":"…"}],"message":"Se cargaron 3 de 4 documentos."}
```

Errors before streaming starts (not authenticated, not admin, no files, total size over the limit) are normal ProblemDetails (`401`, `403`, `400`).

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `DocumentIndex` (+ `IDocumentIndex`) | `Infrastructure/Documents` | `DocumentRag` on `FileSystemVectorStore` (`Paths:Vectors`, collection `documents`), `LMKitOcr` Spanish. `IndexAsync` → page count + `UsedOcr`; `DeleteAsync`; list indexed document ids (for the startup clean-up). One indexing at a time (`SemaphoreSlim`). |
| `UploadDocuments` | `Application/Documents/UseCases` | Replaces `UploadDocument`: batch validation, one-by-one processing with undo, one retry, progress reported through `IProgress<UploadProgressEvent>` (no ASP.NET types in Application). |
| `DeleteDocument` | existing | Vectors first. |
| `CleanUpIncompleteUploads` | `Application/Documents/UseCases` | At startup: delete files and vectors that have no row. |
| SSE writer | `WebApi/Shared/Sse` | Writes the events; reused by the chat in BC-07. |
| `DocumentsController.UploadDocuments` | WebApi | Validates the request, streams the events. |
| Schema | `AskAI.Models` + migration | See decision below about `Status` / `ErrorMessage`. |
| KB | `knowledge-base/askai.md` §4 | New flow (user decision). |

**Out:** chat and retrieval (BC-07); GPU sharing between chat and upload (BC-07); `VlmOcr` and calibration (BC-09).

## Decisions

| Decision | Reason |
| --- | --- |
| One document at a time, global lock around indexing | 4 GB GPU (BC-05: memory pressure with two heavy tasks); parallel is not faster on one GPU |
| SSE for progress | One request, live messages; the same mechanism the chat needs (BC-07) |
| **`IDocumentIndex` interface** (only exception to "concrete classes", confirmed by the user) | Real testing need: undo, retry and progress are unit-tested with a fake index; the real one needs the GPU |
| **Remove `Status` and `ErrorMessage` from `documents`** (confirmed by the user) | With all-or-nothing, every stored document is ready; failures live only in the upload response and the logs |
| One retry for processing failures | Covers transient errors without looping |
| Total batch size checked against `Upload:MaxSizeMb`; Kestrel limit unchanged (max + 1 MB) | One limit for the whole request, as the user asked |

## Tasks

- [x] 1. `DocumentIndex` + `IDocumentIndex`, `Paths:Vectors`, registration, startup load of the collection.
- [x] 2. `UploadDocuments` (replaces `UploadDocument`), `DeleteDocument` vectors first, `CleanUpIncompleteUploads` at startup.
- [x] 3. SSE writer + controller action; schema change + migration on Neon `dev`.
- [x] 4. Unit tests with a fake index: success, undo on failure, continue with the rest, one retry, no retry for validation errors, duplicates in the same batch, total size, delete removes vectors, clean-up.
- [x] 5. Manual check with real PDFs (4-file batch with one broken file, scanned PDF, stop the API mid-upload and restart).
- [x] 6. KB §4 + `architecture.md`; progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [x] AC1 — Batch of 4 (text, scanned, broken, text): events in order; 3 uploaded, the broken one fails, is retried once and reported in `done`.
- [x] AC2 — Uploaded documents are searchable right away; scanned one has `used_ocr = true`; `page_count` set.
- [x] AC3 — Failed document leaves nothing: no row, no file, no vectors.
- [x] AC4 — Invalid files (not PDF, empty, duplicate, duplicate inside the batch) → `failed` without retry; total over 50 MB → `400` before processing.
- [x] AC5 — Stopping the API mid-upload → after restart no leftovers; the documents finished before the stop stay.
- [x] AC6 — Delete removes vectors, file and row.
- [x] AC7 — Build (style rules) + tests green.

## Follow-ups

- BC-07: search through `DocumentIndex` (same store, same lock), so chat and upload never use the GPU at the same time. Use `new Embedder(model)` for any `RagEngine`: `RagEngine(LM, …)` is obsolete in LM-Kit 2026.12.1.
- BC-09: with the manual deleted, "¿Cuándo tengo un día libre por cumpleaños?" still matched the vacation policy with 0.681 (> `MinScore` 0.65) → calibrate with real documents.
- Batches over the limit + 1 MB are cut by Kestrel with an English 400 before the use case (same as BC-04); the frontend checks the total size first.
- SSE JSON escapes accents (`é`); valid JSON, the browser decodes it. Optional: relaxed encoder for readable raw output.

## Close-out

2026-12-10 — Done.

Evidence (API against Neon `dev`, real LM-Kit models on the RTX 3050, curl with `-N`):

- AC1 — Batch `politica-vacaciones`, `reglamento-escaneado`, `danado` (valid `%PDF-` header, corrupt body), `manual-beneficios`: `started`/`uploaded` "Faltan 3" (+5 s), scanned "Faltan 2" (+7 s), `danado` `failed` willRetry=true, `manual` "Faltan 1", retry of `danado` `failed` willRetry=false, `done` "Se cargaron 3 de 4 documentos." (~8 s total).
- AC2 — `reglamento-escaneado` `usedOcr: true`; 15-page scanned PDF indexed in ~37 s (`pageCount: 15`, OCR); search "¿Qué hay que revisar en la bodega número 7?" → `largo-escaneado.pdf` page 7 (0.827).
- AC3 — Vector store contains only the 3 live documents; no row, file or vectors of `danado.pdf`.
- AC4 — `.txt`, empty, same content renamed, duplicate inside the batch → `failed` without retry with Spanish messages; batch of ~50.6 MB → `400` "Los archivos juntos superan el máximo de 50 MB."; no files → `400` "Selecciona al menos un archivo PDF.". Client disconnect in the middle of an OCR import → that document undone.
- AC5 — API killed while indexing the 15-page scan: 4 files on disk; on restart `Removed incomplete upload … (file without database row)`, 3 files, the 3 complete documents kept.
- AC6 — Delete `manual-beneficios` → `204`; file gone; its vectors gone from the store.
- AC7 — Build with style rules: 0 warnings, 0 errors. Tests: 26/26 (fake index: progress, undo + retry, fail twice leaves no trace, invalid files, request validation, listing, delete, clean-up).

Deviations:

- KB §4/§6/§8, `architecture.md` and the frontend docs updated to the new flow (user decision); `documents.status` and `error_message` dropped (migration `SimplifyDocumentsForOneStepUpload`).
- Progress is reported with an awaited callback (`Func<UploadProgressEvent, Task>`), not `IProgress<T>`: `Progress<T>` runs callbacks on the thread pool, which could reorder events and write to the response concurrently.
- No `CleanUpIncompleteUploads` input/output files: it returns the removed count.

Simplicity check: one interface (testing need, approved); no queue, no worker, no statuses; one SSE writer reused by BC-07.
