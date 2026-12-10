# BC-05 — LM-Kit foundation & spikes

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-05-lmkit-foundation` |
| Depends on | BC-04 |

## Goal

Retire the LM-Kit unknowns before building features on it: the chosen models download and load on this laptop, the app logs them at startup, and the open questions (delete one document's vectors, OCR of a scanned page, memory/speed on this hardware, license) have written answers that BC-06 and BC-07 can rely on.

## Machine (target hardware)

| Item | Value |
| --- | --- |
| RAM | 15 GB |
| GPU | NVIDIA GeForce RTX 3050 Laptop, **4 GB VRAM** (driver 591.74) + AMD Radeon 660M (integrated) |
| CPU | AMD Ryzen 5 6600H (6 cores / 12 threads) |
| Free disk | ~49 GB |

## What the package documents (LM-Kit.NET 2026.12.1, read from its XML docs)

| Need | API found |
| --- | --- |
| Load a model | `LM.LoadFromModelID("<id>", ...)`; download folder `LMKit.Global.Configuration.ModelStorageDirectory` |
| Model catalog | `ModelCard.GetPredefinedModelCards()`, `ModelCard.GetPredefinedModelCardByModelID(id)` |
| Vector store on disk | `FileSystemVectorStore(directoryPath)` implementing `IVectorStore` |
| Delete one document's vectors | `IVectorStore.DeleteFromMetadataAsync(collection, filter)` **or** `DataSource.RemoveSection(sectionId)` |
| RAG | `RagEngine(embedder model, IVectorStore)`, `DataSource`, `TextChunking` |
| OCR of a PDF page | `VlmOcr(model).RunAsync(attachment, pageIndex)` |
| Embeddings | `LMKit.Embeddings.Embedder` |
| Speech (BC-08) | `SpeechToText(model).TranscribeAsync(waveFile, language)` |
| License | `LicenseManager.SetLicenseKey(key)`; terms in the [EULA](https://lm-kit.com/legal/eula/) |

## Model candidates (to confirm in Spike C)

| Role | Model id (LM-Kit catalog) | Why |
| --- | --- | --- |
| Chat (answers in Spanish) | `qwen3.5:4b` | Small enough for 4 GB VRAM + RAM offload; multilingual |
| Embeddings | `embeddinggemma-300m` | Small, multilingual |
| OCR of scanned pages | `lightonocr-3:0.8b` | Dedicated OCR model, small |
| Speech | decided in BC-08 | Out of scope here |

Fallbacks if memory or speed is not acceptable: chat `qwen3:1.7b`; OCR `qwen3-vl:4b`.

## Scope

**In:**

- Packages `LM-Kit.NET` and `LM-Kit.NET.Backend.Cuda12.Windows` (GPU).
- `Ai` section in `appsettings.json`: `ModelsPath`, `ChatModel`, `EmbeddingModel`, `OcrModel`.
- `AiModels` (concrete singleton) in `AskAI.Infrastructure/Shared/Ai`: sets the model folder, loads the three models once at startup and exposes them. Startup logs, per model: id, load time and device (GPU / CPU).
- Spikes run as throw-away scripts **outside the repo**; only their findings and the key code snippet are written in this spec:
  - **Spike A — delete one document's vectors:** store chunks of two documents in one collection, delete document 1, search → only document 2 comes back. Choose metadata delete or section delete.
  - **Spike B — PDF text vs OCR:** text PDF page → text extracted without OCR; image-only page → no text → `VlmOcr` returns the text. Time per page.
  - **Spike C — this laptop:** load the three models together; note RAM / VRAM use, load time and one Spanish answer with its time. Confirm or replace the candidates.
  - **Spike D — license:** run without a license key and note what happens (works, warning, limits).

**Out:** ingestion worker and chunking settings (BC-06); retrieval, prompt, `MinScore`, concurrency limit (BC-07); Whisper (BC-08).

## Decisions

| Decision | Reason |
| --- | --- |
| Models load at startup, once | KB / architecture: singleton + warm-up; first run downloads them (several GB) |
| `AiModels` is a concrete class in Infrastructure; no interfaces | Only one implementation; Application will call Infrastructure directly (BC-06) |
| Model files in `models/` (gitignored at any level), path from `Ai:ModelsPath` | KB: models on disk, never in git |
| Inference concurrency limit is **not** built here | Nothing calls the models yet; it arrives with the first caller (BC-06 / BC-07) |
| Spike code stays out of the repo | Findings matter, not throw-away code |

## Tasks

- [ ] 1. Spike C first (it decides the models), then Spikes A, B, D; write results below.
- [ ] 2. Packages + `Ai` config with the confirmed models.
- [ ] 3. `AiModels` + `AddInfrastructure` registration + load at startup with logs.
- [ ] 4. Update `architecture.md` with the confirmed models and the delete strategy.
- [ ] 5. Progress + Close-out; spec → `Done` on the branch before the merge.

## Acceptance criteria

- [ ] AC1 — App starts, logs each model (id, load time, GPU/CPU); second start uses the cached files (no download).
- [ ] AC2 — Spike A: after deleting document 1, a search returns only document 2's chunks. Strategy written here.
- [ ] AC3 — Spike B: text page read without OCR; scanned page read with `VlmOcr`; time per page written here.
- [ ] AC4 — Spike C: memory and speed on this laptop written here; models confirmed in `appsettings.json`.
- [ ] AC5 — Spike D: behavior without a license key written here; **you** have read the EULA (link above) and agree it fits a portfolio project.
- [ ] AC6 — Build (style rules included) + tests green.

## Spike results

_Filled during the spec._

## Follow-ups

## Close-out
