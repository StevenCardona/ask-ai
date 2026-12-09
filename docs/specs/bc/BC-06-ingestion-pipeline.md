# BC-06 — Ingestion pipeline

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-06-ingestion-pipeline` |
| Depends on | BC-05 |

## Goal

An uploaded PDF goes from `Pending` to `Ready` (searchable) or `Failed` (with `error_message`) on its own, and deleting a document also removes its vectors.

## Scope

**In:**

- One background worker with `Channel<Guid>`; upload enqueues the document; startup re-queues `Pending`/`Processing`.
- Use case `ProcessDocument`: extract text per page → OCR on empty pages → chunk → embed → store vectors → `Ready` / `Failed`; set `PageCount` and `UsedOcr`.
- `DeleteDocument` deletes vectors first (design from BC-05).

**Out:** chat (BC-07), calibration (BC-09).

## Acceptance criteria

- [ ] AC1 — Text PDF → `Ready`, `used_ocr = false`.
- [ ] AC2 — Scanned PDF → `Ready`, `used_ocr = true`.
- [ ] AC3 — Broken PDF → `Failed` with a clear message; the worker keeps running.
- [ ] AC4 — Stopping the app mid-processing → document is processed again on restart.
- [ ] AC5 — After delete, no vectors remain for that document.

## Follow-ups

## Close-out
