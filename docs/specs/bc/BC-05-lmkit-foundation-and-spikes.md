# BC-05 — LM-Kit foundation & spikes

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/bc-05-lmkit-foundation` |
| Depends on | BC-04 |

## Goal

Retire the LM-Kit unknowns before building features on it: the chosen models download and load on this laptop, the app logs them at startup, and the questions BC-06 / BC-07 depend on (import a PDF page by page with OCR, delete one document's vectors, retrieval scores, memory and speed on this hardware) have written answers.

## Sources reviewed

- Product page (lm-kit.com/products/lm-kit-net) and docs home (docs.lm-kit.com/lm-kit-net).
- Official samples (`lm-kit-net-samples-main`, 119 console samples on LM-Kit.NET 2026.12.1): vector store on disk, document RAG, retrieval tuning, OCR, document-to-markdown, model catalog, backends.
- XML API docs inside the NuGet package (LM-Kit.NET 2026.12.1).

## Key findings

| Topic | Finding | Impact on AskAI |
| --- | --- | --- |
| **License** | Free tier: **no key, no expiry, nothing checks a license at runtime**. Free for personal, education, open source and small companies (< $1M revenue, ≤ 10 employees). | Portfolio project → free tier. No `SetLicenseKey`. Model weights keep their own licenses (shown by `ModelCard.License`). |
| **GPU** | Official samples use `LM-Kit.NET.Backend.Cuda13.Windows`. | Use CUDA 13 for the RTX 3050 (driver 591 supports it). |
| **Document RAG** | `DocumentRag` (extends `RagEngine`): `ImportDocumentAsync(pdf, DocumentMetadata{Id, Name}, dataSourceId)` imports **page by page** (each page = a section with page number + document name in metadata), uses an `OcrEngine` only on pages without text, and skips blank pages. `DeleteDocumentAsync(documentId, dataSourceId)` deletes that document's vectors directly in the store. | BC-06 needs no custom chunking or OCR routing, and delete-per-document is built in → the old "one collection per document" fallback is not needed. |
| **Retrieval** | `FindMatchingPartitions(query, topK, minScore)`; strategies Vector / BM25 / Hybrid; optional reranker and MMR. | `MinScore` gate in BC-07 is one parameter; tuning in BC-09. |
| **OCR** | Two engines: `LMKitOcr` (native, CPU, **no model**, `DefaultLanguage`, deskew, despeckle) and `VlmOcr` (vision model such as `lightonocr-3:0.8b`). | Try `LMKitOcr` first: no extra model in the 4 GB of VRAM. `VlmOcr` only if Spanish scans read badly. |
| **Hardware fit** | `DeviceConfiguration.GetPerformanceScore(modelCard)` rates each catalog model for this machine (≥ 0.8 good, ≥ 0.5 ok, < 0.3 does not fit). `Runtime.Backend`, `Runtime.HasGpuSupport`, `GpuDeviceInfo.Devices` report the backend and VRAM. | Model choice based on a measured score, not guesses. |
| **Vector store** | `FileSystemVectorStore(directory)`: one `.ds` file per collection, reused across runs. | Vectors persist in `data/vectors`. |

## Machine (target hardware)

| Item | Value |
| --- | --- |
| RAM | 15 GB |
| GPU | NVIDIA GeForce RTX 3050 Laptop, **4 GB VRAM** (driver 591.74) |
| CPU | AMD Ryzen 5 6600H (6 cores / 12 threads) |
| Free disk | ~49 GB |

## Model candidates (confirmed in Spike 1)

| Role | First choice | Alternative | Note |
| --- | --- | --- | --- |
| Chat (answers in Spanish) | `qwen3.5:4b` | `qwen3.5:2b` | Used with `DocumentRag` in the official samples |
| Embeddings | `embeddinggemma-2` | `qwen3-embedding:0.6b` | Both used in the official RAG samples; multilingual |
| OCR | `LMKitOcr` (no model, Spanish) | `VlmOcr` + `lightonocr-3:0.8b` | Decided in Spike 2 with a real scanned page |
| Speech | decided in BC-08 | | Out of scope |

## Scope

**In:**

- Packages `LM-Kit.NET` and `LM-Kit.NET.Backend.Cuda13.Windows`.
- `Ai` section in `appsettings.json`: `ModelsPath`, `ChatModel`, `EmbeddingModel`.
- `AiModels` (concrete singleton) in `AskAI.Infrastructure/Shared/Ai`: sets `Configuration.ModelStorageDirectory`, loads the chat and embedding models once at startup and exposes them. Startup logs: backend (CUDA / CPU), and per model its id, load time and GPU layers.
- Spikes run as throw-away scripts **outside the repo**; only findings and the key code snippet go into this spec:
  - **Spike 1 — this laptop:** backend and VRAM report; performance score of each candidate; load chat + embedding together; one Spanish answer with its time.
  - **Spike 2 — `DocumentRag` end to end:** import a text PDF and a scanned PDF into a `FileSystemVectorStore`; check page metadata (page number, document name), how to know a page used OCR (`UsedOcr`) and the page count; compare `LMKitOcr` vs `VlmOcr` on the scanned page; restart and reload from the store.
  - **Spike 3 — delete + scores:** `DeleteDocumentAsync` on one document → search returns only the other one; scores of `FindMatchingPartitions` for an in-corpus and an out-of-corpus Spanish question (first idea for `MinScore`).

**Out:** ingestion worker (BC-06); prompt, `MinScore` gate, concurrency limit, SSE (BC-07); Whisper (BC-08); retrieval tuning (BC-09).

## Decisions

| Decision | Reason |
| --- | --- |
| Free tier, no license key | Portfolio / personal use; the runtime checks nothing |
| `DocumentRag` + `FileSystemVectorStore` as the base for BC-06 / BC-07 | Built-in page-by-page import, OCR routing, metadata for sources and per-document delete; less code of our own |
| Models load once at startup, kept in a singleton | Samples load per run; a web API must not reload per request |
| Async APIs only (`ImportDocumentAsync`, …) | Samples often use `.Result`; the API must not block threads |
| `AiModels` concrete, in Infrastructure; no interfaces | One implementation; golden rule |
| Inference concurrency limit not built here | Nothing calls the models yet; it arrives with the first caller |
| Spike code stays out of the repo | Findings matter, not throw-away code |

## Tasks

- [ ] 1. Spike 1 (decides the models), then Spikes 2 and 3; write results below.
- [ ] 2. Packages + `Ai` config with the confirmed models.
- [ ] 3. `AiModels` + registration + load at startup with logs.
- [ ] 4. Update `architecture.md`: `DocumentRag`, OCR engine, confirmed models, delete strategy; KB only if a product fact changes (with your OK).
- [ ] 5. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [ ] AC1 — App starts and logs the backend and each model (id, load time, GPU layers); a second start uses the cached files.
- [ ] AC2 — Spike 1 results written; models confirmed in `appsettings.json`.
- [ ] AC3 — Spike 2: text page read without OCR, scanned page read with the chosen OCR engine; page number and document name present in metadata; vectors survive a restart.
- [ ] AC4 — Spike 3: after `DeleteDocumentAsync`, search returns only the other document; in/out-of-corpus scores written.
- [ ] AC5 — Build (style rules included) + tests green.

## Spike results

_Filled during the spec._

## Follow-ups

## Close-out
