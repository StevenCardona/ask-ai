# BC-05 — LM-Kit foundation & spikes

| Field | Value |
| --- | --- |
| Status | Done |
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

- [x] 1. Spike 1 (decides the models), then Spikes 2 and 3; write results below.
- [x] 2. Packages + `Ai` config with the confirmed models.
- [x] 3. `AiModels` + registration + load at startup with logs.
- [x] 4. Update `architecture.md`: `DocumentRag`, OCR engine, confirmed models, delete strategy; KB only if a product fact changes (with your OK).
- [x] 5. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [x] AC1 — App starts and logs the backend and each model (id, load time, GPU layers); a second start uses the cached files.
- [x] AC2 — Spike 1 results written; models confirmed in `appsettings.json`.
- [x] AC3 — Spike 2: text page read without OCR, scanned page read with the chosen OCR engine; page number and document name present in metadata; vectors survive a restart.
- [x] AC4 — Spike 3: after `DeleteDocumentAsync`, search returns only the other document; in/out-of-corpus scores written.
- [x] AC5 — Build (style rules included) + tests green.

## Spike results


### Spike 1 — this laptop (2026-12-09)

- Backend `Cuda13`, GPU support true; RTX 3050: 4095 MB total, ~3.9 GB free before loading.
- Catalog (all `apache-2.0`, all performance score 1.00 alone): `qwen3.5:4b` 2.9 GB, `qwen3.5:2b` 1.4 GB, `embeddinggemma-2` 0.5 GB, `qwen3-embedding:0.6b` 0.6 GB, `lightonocr-3:0.8b` 0.6 GB.
- `qwen3.5:4b` fully on GPU + embeddings: loads, but **every answer fails** with `DeviceMemoryPressureException` (no room left for the decode pass), even with embeddings on CPU and KV-cache quantization.
- `qwen3.5:4b` with 22/32 layers on GPU works. With its default reasoning on, it writes a long English "Thinking Process" (25–40 s); `ReasoningLevel = None` is required.
- With `ReasoningLevel = None`, greedy decoding:

| Setup | Short prompt | Realistic RAG prompt (~1,130 tokens, 5 fragments) | Free VRAM after |
| --- | --- | --- | --- |
| `qwen3.5:4b` 22/32 GPU + embeddings CPU | 2.5–3.4 s | 7.0–10.2 s, correct and grounded | 1.2 GB |
| **`qwen3.5:2b` full GPU + embeddings full GPU** | **0.4–0.9 s** | **1.1–1.8 s, correct and grounded** | **1.8 GB** |

- Embeddings once warm: ~50 ms (GPU) / ~100 ms (CPU) per question; first call ~3 s (warm-up).
- **Decision:** `qwen3.5:2b` + `embeddinggemma-2`, both fully on GPU. Same answer quality on the test, 5× faster, no layer tuning, room left for an OCR model. Switching to `qwen3.5:4b` is a config change if BC-09 trap questions show weak answers (then it needs fewer GPU layers).
- Notes for BC-07: always set `ReasoningLevel = None` and greedy / low-temperature sampling; `MaximumCompletionTokens` from config.

### Spike 2 — DocumentRag end to end

- Text PDF (generated with `MarkdownToPdf`) and image-only PDF (generated with `ImageToPdf`) imported with `DocumentRag(embeddingModel, FileSystemVectorStore)`, `ProcessingMode = TextExtraction`, `OcrEngine = new LMKitOcr { DefaultLanguage = "spa" }`, into data source `documents`.
- Import: text PDF 4.8 s (includes warm-up), scanned PDF 2.8 s.
- **`LMKitOcr` read the scanned page perfectly** (every line, accents, times). `VlmOcr` comparison skipped: not needed on this result; kept as fallback for real noisy scans (BC-09).
- Each chunk's metadata has the document id, file name and page number (`DocumentRag.DocumentMetadata.DocumentIdKey`, `DocumentNameKey`, `PageNumberKey`) → sources for BC-07.
- The progress event reports `PageStrategy = TextExtraction` for both pages, so it cannot tell OCR use. **`Attachment.HasTextOnPageAsync(pageIndex)`** does: text PDF → true, scanned → false → `used_ocr`. `Attachment.PageCount` gives `page_count`.
- After disposing the store and reopening it (`DataSource.LoadFromStoreAsync(store, "documents")`), search returns the same results: vectors persist in one file, `documents.ds`.

Key snippet:

```csharp
var documentRag = new DocumentRag(aiModels.EmbeddingModel, new FileSystemVectorStore(vectorsDirectory))
{
    ProcessingMode = PageProcessingMode.TextExtraction,
    OcrEngine = new LMKitOcr { DefaultLanguage = "spa" }
};
var metadata = new DocumentRag.DocumentMetadata(fileName, documentId.ToString(), null, null);
await documentRag.ImportDocumentAsync(new Attachment(pdfPath), metadata, "documents", null, cancellationToken);
```

### Spike 3 — delete + scores

- `DeleteDocumentAsync(textDocumentId, "documents")` → the same question then returns only the other document.
- `FindMatchingPartitionsAsync` similarity with `embeddinggemma-2` (one chunk per short page):

| Question | Kind | Best score |
| --- | --- | --- |
| ¿Cuántos días de vacaciones tengo por año? | in corpus | 0.787 |
| ¿Cuál es el horario de trabajo? | in corpus (scanned) | 0.764 |
| ¿En cuánto tiempo debo reportar una incapacidad? | in corpus (scanned) | 0.727 |
| ¿Cuál es la capital de Francia? | out of corpus | 0.509 |
| ¿Cómo configuro una impresora en red? | out of corpus | 0.543 |

- The KB/architecture default `MinScore = 0.55` is too close to out-of-corpus scores. **Starting value 0.65** (in `architecture.md`); calibrated with real PDFs in BC-09.
## Follow-ups

- Update the KB (with the user's OK): section 7 says models live in `/models` (they live in LM-Kit's cache folder outside the repo); section 9 "spike pendiente: borrado de vectores" is resolved; license note → free tier.
- BC-06 spec: rewrite ingestion around `DocumentRag` + `LMKitOcr` + `HasTextOnPageAsync`.
- BC-09: real noisy scans → compare `LMKitOcr` vs `VlmOcr`; calibrate `MinScore`; decide `qwen3.5:2b` vs `qwen3.5:4b` with trap questions.
- Global `dotnet-ef` tool update (carried over).

## Close-out

2026-12-09 — Done.

- AC1 — Startup logs `LM-Kit 2026.12.1 backend Cuda13 (GPU support: True)`, `Loaded model embeddinggemma-2 in 2.1s (24/24 layers on GPU)`, `Loaded model qwen3.5:2b in 3.2–4.2s (24/24 layers on GPU)`; API ready in ~7 s; `/health` Healthy. Both runs loaded from LM-Kit's cache (the spikes had downloaded the files).
- AC2 — Spike 1 above; `appsettings.json` → `Ai: { ChatModel: "qwen3.5:2b", EmbeddingModel: "embeddinggemma-2" }`.
- AC3 — Spike 2 above.
- AC4 — Spike 3 above.
- AC5 — Build: 0 warnings, 0 errors. Tests: 23/23.

Deviations:

- No `Ai:ModelsPath`: LM-Kit's default cache folder is outside the repo and outside OneDrive (several GB must not sync); `LMKIT_MODELS_DIR` can move it without code.
- No `ProcessingMode`/OCR code yet in the app: it belongs to the ingestion worker (BC-06); the spike snippet shows the exact setup.
- The `VlmOcr` comparison was not run (native OCR was exact on the test scan).
- Packages: `LM-Kit.NET` + `LM-Kit.NET.Backend.Cuda13.Windows` 2026.12.1 and `Microsoft.Extensions.Logging.Abstractions` (for `AiModels` logs) in Infrastructure.

Simplicity check: one class (`AiModels`) + one settings class; two models instead of three; no interfaces; spike code kept out of the repo.
