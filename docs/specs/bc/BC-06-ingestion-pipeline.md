# BC-06 — Ingestion pipeline

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-06-ingestion-pipeline` |
| Depends on | BC-05 |

## Goal

An uploaded PDF goes from `Pending` to `Ready` (searchable, with page count and OCR flag) or `Failed` (with a Spanish `error_message`) on its own, in the background. Deleting a document also removes its vectors.

## Flow

```text
POST /api/documents ──► UploadDocument ──► row Pending + file on disk ──► queue.Enqueue(documentId)
                                                                              │
DocumentIngestionWorker (one, background) ◄───────────────────────────────────┘
   └─► ProcessDocument(documentId)
         Processing ─► delete old vectors (safe re-run) ─► DocumentIndex.IndexAsync ─► Ready (PageCount, UsedOcr)
                                                                     └─ error ─► Failed + error_message
API start ─► RequeuePendingDocuments ─► every Pending / Processing id back into the queue
DELETE /api/documents/{id} ─► vectors ─► file ─► row
```

## Scope

**In:**

| Piece | Where | What |
| --- | --- | --- |
| `DocumentIndex` | `Infrastructure/Documents` | The LM-Kit part: one `DocumentRag` on a `FileSystemVectorStore` (`Paths:Vectors`, collection `documents`), `LMKitOcr` in Spanish. `IndexAsync(documentId, fileName, pdfPath)` returns page count + `UsedOcr` (`HasTextOnPageAsync`); `DeleteAsync(documentId)`. Loads the existing collection at startup. |
| `DocumentIngestionQueue` | `Infrastructure/Documents` | `Channel<Guid>`: `Enqueue`, `ReadAllAsync`. |
| `ProcessDocument` | `Application/Documents/UseCases` | Status transitions and error handling (see Flow). |
| `RequeuePendingDocuments` | `Application/Documents/UseCases` | Puts every `Pending` / `Processing` document back in the queue. |
| `UploadDocument` | existing | Enqueues the new document. |
| `DeleteDocument` | existing | Deletes vectors first. |
| `DocumentIngestionWorker` | `WebApi/Documents` | `BackgroundService`: requeue at start, then process one document at a time, each in its own DI scope. |

**Out:** chat and retrieval (BC-07); inference concurrency limit between chat and ingestion (BC-07, when the second caller of the GPU appears); `VlmOcr` and calibration (BC-09).

## Decisions

| Decision | Reason |
| --- | --- |
| `DocumentRag` + `LMKitOcr` + `HasTextOnPageAsync` exactly as validated in BC-05 | No custom page extraction, chunking or OCR routing |
| **`IDocumentIndex` interface** (only exception to "concrete classes") | Real testing need: `ProcessDocument`, `UploadDocument` and `DeleteDocument` are unit-tested with a fake index; the real one needs the GPU models |
| Worker lives in WebApi | It hosts the app and calls Application use cases; Infrastructure cannot reference Application |
| Re-processing deletes the document's old vectors first | A document interrupted mid-import is re-run cleanly, no duplicates |
| If the document was deleted while it was being processed, its vectors are removed at the end | No orphan vectors |
| `error_message` in Spanish for the user ("No se pudo leer el PDF…"); technical details only in the logs | KB: honest statuses, Spanish user text |
| OCR language fixed to Spanish (`spa`) in `DocumentIndex` | KB: documents and users are Spanish-speaking |

## Tasks

- [ ] 1. `DocumentIndex` + `IDocumentIndex`, `DocumentIngestionQueue`, `Paths:Vectors`; registration and startup load.
- [ ] 2. `ProcessDocument`, `RequeuePendingDocuments`; enqueue in `UploadDocument`; vectors-first in `DeleteDocument`.
- [ ] 3. `DocumentIngestionWorker`.
- [ ] 4. Unit tests with a fake index: transitions, failure message, re-run, deleted-while-processing, requeue, upload enqueues, delete removes vectors.
- [ ] 5. Manual check against Neon `dev` with real PDFs (text, scanned, broken, multi-page interrupted).
- [ ] 6. Update `architecture.md` if needed; progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [ ] AC1 — Text PDF → `Ready`, `page_count` set, `used_ocr = false`.
- [ ] AC2 — Scanned PDF → `Ready`, `used_ocr = true`.
- [ ] AC3 — Broken PDF (valid `%PDF-` header, corrupt body) → `Failed` with a Spanish message; the worker keeps processing the next document.
- [ ] AC4 — Stopping the API while a long document is `Processing` → on restart it is processed again and ends `Ready`, without duplicate vectors.
- [ ] AC5 — After deleting a `Ready` document, no vectors remain for it.
- [ ] AC6 — Build (style rules) + tests green.

## Follow-ups

## Close-out
