# AskAI — Backend

ASP.NET Core API (.NET 10) on PostgreSQL (Neon). All AI — document search, answers, OCR and dictation — runs locally with LM-Kit.NET on one 4 GB NVIDIA GPU. General view of the product: [`../README.md`](../README.md).

| Read next | For |
| --- | --- |
| [`docs/context/bc/overview.md`](../docs/context/bc/overview.md) | What the backend does today and its known limits |
| [`docs/context/bc/architecture.md`](../docs/context/bc/architecture.md) | Layers, flows (upload, question, dictation), configuration |
| [`docs/context/bc/api-reference.md`](../docs/context/bc/api-reference.md) | Every endpoint, error code, SSE event and limit |
| [`docs/context/bc/security.md`](../docs/context/bc/security.md) | Each OWASP protection, where it is in the code and how it was verified |
| [`docs/context/bc/workflow.md`](../docs/context/bc/workflow.md) | How to add a use case + endpoint, practical tips |
| [`../AGENTS.md`](../AGENTS.md) | Code rules (style, naming, Definition of Done) |

---

## Projects

```text
WebApi ──► Application ──► Database ──────► Models
                      └──► Infrastructure ─► Models
```

| Project | Holds | Example |
| --- | --- | --- |
| `src/AskAI.Models` | Entities and enums, no logic | `User`, `Document`, `Conversation`, `Message` |
| `src/AskAI.Database` | `AppDbContext`, EF configurations (snake_case tables), migrations, password hasher, demo-user seeder | `Migrations/` |
| `src/AskAI.Infrastructure` | Everything external: PDF files on disk, LM-Kit (document index, chat engine, speech), `GpuLock`, model loading | `Chat/ChatEngine.cs`, `Shared/Ai/AiModels.cs` |
| `src/AskAI.Application` | Use cases — the business rules | `Chat/UseCases/AskQuestion/AskQuestionUseCase.cs` |
| `src/AskAI.WebApi` | Controllers, all security wiring, `Program.cs`, configuration files | `Chat/ChatController.cs`, `Shared/Security/` |
| `tests/AskAI.Tests` | Use cases and security rules with EF InMemory and fakes for the GPU services | `Chat/`, `Security/` |

Every project uses the same folders: one per context (`Auth`, `Users`, `Documents`, `Chat`, `Audio`) plus `Shared/`. A use case lives in `Application/<Context>/UseCases/<Name>/<Name>UseCase.cs`; its controller method in `WebApi/<Context>/<Context>Controller.cs` only binds the request, calls the use case and returns the result.

## How a question is answered

1. `POST /api/chat` → `ChatController` validates (length, own conversation) before the stream opens.
2. `AskQuestionUseCase` takes its turn on the GPU (`GpuLock`, one AI task at a time).
3. Follow-up question → the model rewrites it into a standalone question using the last turns.
4. `DocumentIndex` finds the most similar fragments (`TopK`, `MinScore`, `MaxScoreGap`). None → the fixed no-answer message, model not called.
5. `ChatEngine` sends rules + today's date + history + fragment text (never file names) and streams the answer as SSE `delta` events.
6. `AnswerGuard` replaces an answer that leaks a file name or a rule; question and answer are saved together.

## Configuration

| File | What | Reloads |
| --- | --- | --- |
| `/.env` (from `.env.example`) | Secrets: Neon connection string, demo accounts | Restart |
| `src/AskAI.WebApi/appsettings.json` | Paths, upload and audio limits, AI models (`Ai`), security, rate limits | Restart |
| `src/AskAI.WebApi/assistant.json` | **The assistant**: prompts, tone, style, time zone, messages, retrieval and answer limits | **Live** — the next question uses it |

To tune answers, edit `assistant.json` and ask again; no code, no restart. Measure changes with a question set (in-corpus, off-topic, traps) as BC-11 and BC-12 did — their close-outs record the measured values.

### AI models and the GPU

| Setting (`Ai`) | Value | Note |
| --- | --- | --- |
| `ChatModel` | `qwen3.5:4b` | Chosen in BC-12: more correct than `qwen3.5:2b` (13 vs 10 of 21 reasoning questions), ~10 s per answer instead of ~1 s |
| `ChatModelGpuLayers` | `14` | The 4B model does not fit in 4 GB next to the other models; LM-Kit loads about 12 of 32 layers on the GPU and the rest on the CPU. Empty = all layers (for a bigger GPU or `qwen3.5:2b`) |
| `EmbeddingModel` | `embeddinggemma-2` | Document search |
| `SpeechModel` | `whisper-small` | Dictation |

Models download on first start to LM-Kit's folder in `%LOCALAPPDATA%` and load once. To go back to the fast model: `ChatModel: "qwen3.5:2b"` and remove `ChatModelGpuLayers`.

## Commands

```bash
dotnet build backend/AskAI.slnx                      # 0 warnings required (warnings are errors, style enforced)
dotnet test  backend/AskAI.slnx
dotnet run --project backend/src/AskAI.WebApi        # http://localhost:5146 · Scalar at /scalar/v1 · /health
dotnet ef migrations add <Name> -p backend/src/AskAI.Database -s backend/src/AskAI.WebApi
dotnet ef database update      -p backend/src/AskAI.Database -s backend/src/AskAI.WebApi
dotnet list backend/AskAI.slnx package --vulnerable --include-transitive
```

- Stop the API before building: it locks the build output.
- Migrations are applied by hand, never at startup.
- Runtime folders `src/AskAI.WebApi/data/` (PDFs, vectors) and `logs/` are never committed.

## Code style in one minute

Braces always, no expression-bodied members, full descriptive names (`cancellationToken`, never `ct`), file-scoped namespaces, nullable on, async with `CancellationToken`. Interfaces only for the GPU services (`IDocumentIndex`, `IChatEngine`, `ISpeechTranscriber`) so use cases can be tested without a GPU. Full rules: [`../AGENTS.md`](../AGENTS.md) §6–7.
