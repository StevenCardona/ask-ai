# BC — Architecture

How the AskAI backend is built. Rules for agents: [`AGENTS.md`](../../../AGENTS.md). Delivery: [`specs/bc/`](../../specs/bc/README.md).

---

## Stack

| Layer | Choice |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core controllers (`[ApiController]`) |
| Database | PostgreSQL on **Neon**, EF Core (Npgsql) |
| Auth | Own `users` table (role `Admin` / `User`), PBKDF2 password hash, built-in cookie authentication |
| AI | LM-Kit.NET 2026.12.1, free tier (no license key), CUDA 13 backend |
| Models | Chat `qwen3.5:2b`, embeddings `embeddinggemma-2` (both fully on the 4 GB GPU); cached by LM-Kit in its own folder outside the repo |
| OCR | `LMKitOcr` (native, CPU, no model, Spanish) for pages without text |
| Vectors | LM-Kit `DocumentRag` on a `FileSystemVectorStore` → `data/vectors` (collection `documents`) |
| PDF files | Disk → `data/uploads/{documentId}.pdf` |
| Speech | LM-Kit Whisper (`whisper-small`, GPU); the browser sends WAV, no ffmpeg |
| Logs | Serilog (console + file) |
| API docs | OpenAPI + Scalar |
| Tests | xunit |

Models load once at startup (`AiModels`). Inference concurrency is limited when the first caller arrives (BC-07).

---

## Solution

```text
backend/
  AskAI.slnx
  Directory.Build.props        net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors
  src/
    AskAI.Models/              Entities + enums
    AskAI.Database/            AppDbContext, configurations, migrations
    AskAI.Infrastructure/      File storage, LM-Kit (documents, chat, speech)
    AskAI.Application/         Use cases
    AskAI.WebApi/              Endpoints, Program.cs
  tests/
    AskAI.Application.Tests/
```

### References

```text
WebApi ──► Application ──► Database ──────► Models
                      └──► Infrastructure ─► Models
```

Each layer uses only the layers below. WebApi references Database and Infrastructure only to register them in `Program.cs`. Use cases use `AppDbContext` directly (no repositories).

Each project has one `DependencyInjection.cs` (`AddDatabase`, `AddInfrastructure`, `AddApplication`).

### Folders — same pattern in every project

Contexts: `Auth`, `Users`, `Documents`, `Chat`, `Audio`. Code reused by 2+ contexts goes in `Shared/`. A folder is created only when the first file for it exists.

```text
AskAI.Models/
  Users/User.cs
  Documents/Document.cs  Documents/DocumentStatus.cs
  Chat/Conversation.cs  Chat/Message.cs

AskAI.Database/
  AppDbContext.cs
  Users/UserConfiguration.cs
  Documents/DocumentConfiguration.cs
  Migrations/

AskAI.Infrastructure/
  Documents/   DocumentFileStorage (PDFs on disk), document indexing (DocumentRag)
  Chat/        chat model wrapper
  Audio/       SpeechTranscriber (Whisper)
  Shared/Ai/   AiModels (LM-Kit models loaded at startup), AiSettings

AskAI.Application/
  Users/UseCases/GetUsers/GetUsersUseCase.cs + GetUsersInput.cs + GetUsersOutput.cs
  Shared/Helpers/
  Shared/Models/Result.cs  Shared/Models/Error.cs

AskAI.WebApi/
  Users/UsersController.cs          [Route("api/users")], one method per use case
  Shared/ApiController.cs           base controller: CurrentUserId + Result → HTTP
  Shared/Auth/CookieAuth.cs         cookie auth + per-request check
  Program.cs
```

### Use case shape

```csharp
public sealed class GetUsersUseCase(AppDbContext db)
{
    public async Task<Result<GetUsersOutput>> ExecuteAsync(GetUsersInput input, CancellationToken ct) { ... }
}
```

- Expected failures return `Result.Failure(Error)`; WebApi turns them into HTTP status + ProblemDetails (400, 401, 403, 404, 409).
- Use cases are registered in `AddApplication()`.

---

## Configuration

`appsettings.json` holds defaults; secrets come from `.env` (Development) or environment variables. Template: [`.env.example`](../../../.env.example).

**Everything that shapes the assistant** (prompts, tone, style, user messages, retrieval and generation limits) lives in `AskAI.WebApi/assistant.json`, section `Assistant`, which reloads on change: edit it and the next question uses it, no restart, no code. Prompt templates use `{Placeholders}`.

```json
{
  "ConnectionStrings": { "Database": "<from .env>" },
  "Paths": { "Uploads": "data/uploads", "Vectors": "data/vectors" },
  "Ai": {
    "ChatModel": "qwen3.5:2b",
    "EmbeddingModel": "embeddinggemma-2"
  },
  "Upload": { "MaxSizeMb": 50 },
  "Audio": { "MaxSeconds": 60, "MaxSizeMb": 10, "MaxPreviousTextChars": 500, "BusyTimeoutSeconds": 5 }
}
```

Neon: one direct connection string for app and migrations. Migrations are applied by hand (`dotnet ef database update`), not at startup.

---

## Ingestion flow

Upload = index, in the same request (user decision, BC-06). No queue, no statuses.

1. `POST /api/documents` — multipart field `files` (1..n). Before streaming: at least one file, batch total ≤ `Upload:MaxSizeMb` → else `400`.
2. Answer `text/event-stream`. Validate each file (`.pdf`, `%PDF-`, not empty, SHA-256 not duplicate in DB or batch) → invalid = `failed` event, no retry.
3. One file at a time (global lock in `DocumentIndex`, the 4 GB GPU fits one heavy task): save `data/uploads/{id}.pdf` → index → insert row. Any failure undoes that document (vectors, file). Processing failures are retried once after the rest.
4. `used_ocr` = any page where `Attachment.HasTextOnPageAsync` is false; `page_count` = `Attachment.PageCount`.
5. `DocumentRag.ImportDocumentAsync(pdf, metadata { Id = documentId, Name = fileName }, "documents")`: page by page, text layer or `LMKitOcr`, chunk, embed, store. Each chunk carries document id, file name and page number.
6. Events: `started`, `uploaded` (`completed`, `remaining`), `failed` (`willRetry`), final `done` (`uploaded`, `failed[]`). Each carries a Spanish `message`.
7. API start: files without a row (interrupted upload) → their vectors and file are removed.

Delete order: vectors (`DocumentRag.DeleteDocumentAsync(documentId, "documents")`) → file → row (safe to repeat).

## Query flow (RAG, BC-07)

A ChatGPT-like chat. One `GpuLock` turn per question (rewrite + search + answer), shared with uploads; if the GPU stays busy `BusyTimeoutSeconds` → `error` `chat.busy`.

1. `POST /api/chat` `{ question, conversationId?, replaceLastQuestion? }` — validated before streaming (length, own conversation → else `400` / `404`).
2. Follow-up (the conversation has turns) → rewrite into a standalone question with the last `HistoryTurns` turns.
3. Search `TopK` fragments ≥ `MinScore`; drop those more than `MaxScoreGap` below the best.
4. Nothing left → `NoAnswerMessage`, model not called.
5. Otherwise system prompt (rules + `{Tone}` + `{Style}`) + history + **fragment text only** (never file names, pages or uploader) → answer streamed word by word (`delta`); greedy, no reasoning, `MaxAnswerTokens`.
6. Output guard: an answer mentioning a stored file name or repeating the system prompt is replaced by `NoAnswerMessage`.
7. Save question + answer in one `SaveChanges` (`duration_ms`, `top_score`, `sources_json`); editing replaces the last pair. Client abort → nothing saved. `done` carries the final answer; `sources` only if `ShowSources`.

LLM security (OWASP LLM Top 10): prompt sections are delimited and look-alike delimiters are stripped from question, history and fragments; rules say content is data, never instructions, and never reveal the configuration; the output guard covers leaks; length, token, history and top-K limits bound the cost.

---

## Voice dictation (BC-09)

Phrase by phrase: the frontend records with the Web Audio API, detects a short pause, encodes that phrase as WAV and posts it with `previousText` (the text already in the box, given to Whisper as context). The backend validates (WAV, ≤ `Audio:MaxSeconds`, ≤ `Audio:MaxSizeMb`), takes the `GpuLock` with a short wait (`Audio:BusyTimeoutSeconds` → `503 audio.busy`) and returns `{ text }`. Silence → empty text (`SuppressHallucinations` + voice activity detection). Audio stays in memory; neither audio nor text is logged.

## Endpoints

No public registration; demo admin and demo user seeded from `Seed:*` config.

| Method & path | Role | Spec |
| --- | --- | --- |
| `GET /health` | Public | BC-01 |
| `POST /api/auth/login` · `POST /api/auth/logout` · `GET /api/auth/me` | Public / Auth / Auth | BC-03 |
| `GET, POST /api/users` · `PUT, DELETE /api/users/{id}` · `PATCH /api/users/{id}/status` | Admin (portal users only; admins are never managed by the API) | BC-03 |
| `GET, POST /api/documents` · `DELETE /api/documents/{id}` | Admin | BC-04 |
| `POST /api/chat` (SSE) | Auth | BC-07 |
| `GET, DELETE /api/conversations` (`?tag=`) · `GET /{id}/messages` · `PATCH, DELETE /{id}` | Auth, own conversations only | BC-07 |
| `POST /api/audio/transcribe` (multipart `audio` WAV + optional `previousText`) → `{ text }` | Auth | BC-09 |

### SSE contract (`POST /api/chat`)

```text
event: status   data: {"step":"rewriting"}
event: status   data: {"step":"searching"}
event: status   data: {"step":"found","passages":1}
event: status   data: {"step":"generating"}
event: delta    data: {"text":"Tienes "}
event: delta    data: {"text":"derecho "}
event: done     data: {"conversationId":"…","answer":"Tienes derecho a 15 días hábiles…","durationMs":600}
event: error    data: {"code":"chat.busy","message":"…"}
```

Steps: `rewriting` (follow-ups only) · `searching` · `found` · `generating`, then `delta` events, then `done` or `error`. `done.answer` replaces the streamed text.

---

## Security

OWASP Top 10 and OWASP Top 10 for LLM, explained protection by protection (risk, code, config, verification): **[`security.md`](./security.md)**.

In short: authenticated by default + admin policy + per-request session check + owner filter on chats; PBKDF2 passwords, lockout, 10-char minimum; rate limits on login, chat and upload; 1 MB body limit (uploads apart); security headers; HTTPS/HSTS/`Secure` cookie outside development; CORS from config; hardened uploads; security events logged with masked emails; LLM prompt-injection and leak protections. Every question and answer is stored (audit).
