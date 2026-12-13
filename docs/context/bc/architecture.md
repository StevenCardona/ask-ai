# BC — Architecture

How the AskAI backend is built. Rules for agents: [`AGENTS.md`](../../../AGENTS.md). API contract: [`api-reference.md`](./api-reference.md). Security: [`security.md`](./security.md).

---

## Stack

| Layer | Choice |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core controllers (`[ApiController]`) |
| Database | PostgreSQL on **Neon**, EF Core (Npgsql), snake_case names (`EFCore.NamingConventions`) |
| Auth | Own `users` table (role `Admin` / `User`), PBKDF2-SHA256 hash (600k iterations), built-in cookie authentication |
| AI | LM-Kit.NET 2026.12.1, free tier (no license key), CUDA 13 backend |
| Models | Chat `qwen3.5:4b` (part on the GPU, part on the CPU), embeddings `embeddinggemma-2`, speech `whisper-small` — on the 4 GB GPU; cached by LM-Kit outside the repo |
| OCR | `LMKitOcr` (native, CPU, Spanish) for pages without a text layer. Exact on clean scans; makes word errors on noisy ones (grey paper, specks). `VlmOcr` reads noisy scans exactly but does not fit the 4 GB GPU next to the other models (only the first page per run works) — revisit with a bigger GPU (BC-11) |
| Vectors | LM-Kit `DocumentRag` on a `FileSystemVectorStore` → `data/vectors` (collection `documents`) |
| PDF files | Disk → `data/uploads/{documentId}.pdf` |
| Logs | Serilog (console + `logs/askai-<date>.log`) |
| API docs | OpenAPI + Scalar at `/scalar/v1` (Development); summaries come from the controllers' XML comments |
| Tests | xunit, EF Core InMemory, hand-written fakes |

---

## Solution

```text
backend/
  AskAI.slnx
  Directory.Build.props        net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors, EnforceCodeStyleInBuild
  .editorconfig                style rules (braces, no expression bodies, naming) — breaking them fails the build
  src/
    AskAI.Models/              Entities + enums
    AskAI.Database/            AppDbContext, EF configurations, migrations, password hasher, user seeder
    AskAI.Infrastructure/      PDF storage, LM-Kit (document index, chat engine, speech), GPU lock
    AskAI.Application/         Use cases
    AskAI.WebApi/              Controllers, security wiring, Program.cs, appsettings.json, assistant.json
  tests/
    AskAI.Tests/               Use cases and security rules, one folder per context
```

### References

```text
WebApi ──► Application ──► Database ──────► Models
                      └──► Infrastructure ─► Models
```

Each layer uses only the layers below. WebApi references Database and Infrastructure only to register them in `Program.cs`. Use cases use `AppDbContext` directly (no repositories). Each project has one `DependencyInjection.cs` (`AddDatabase`, `AddInfrastructure`, `AddApplication`).

### Folders — same pattern in every project

Contexts: `Auth`, `Users`, `Documents`, `Chat`, `Audio`. Code reused by 2+ contexts goes in `Shared/`. A folder exists only when it has a file.

```text
AskAI.Models/          Users/ User, UserRole · Documents/ Document · Chat/ Conversation, Message, MessageRole

AskAI.Database/        AppDbContext · <Context>/<Entity>Configuration · Users/ PasswordHasher, UserSeeder · Migrations/

AskAI.Infrastructure/  Documents/ DocumentFileStorage, IDocumentIndex + DocumentIndex, PdfTooManyPagesException
                       Chat/ IChatEngine + ChatEngine, AssistantSettings
                       Audio/ ISpeechTranscriber + SpeechTranscriber
                       Shared/Ai/ AiModels (models loaded at startup), AiSettings, GpuLock

AskAI.Application/     <Context>/UseCases/<Name>/ <Name>UseCase + <Name>Input / <Name>Output (+ helpers used only there)
                       Shared/Helpers/ UserFields, PortalUsers, OwnedConversations, SensitiveData
                       Shared/Models/ Result, Error, SecuritySettings

AskAI.WebApi/          <Context>/<Context>Controller   one per context, one method per use case
                       Shared/ApiController            CurrentUserId + Result → HTTP (ProblemDetails with "code")
                       Shared/Auth/CookieAuth          cookie, policies, per-request session check
                       Shared/Security/                ApiSecurity (all security wiring), RateLimiting, RequestBodyLimits, SecurityHeaders
                       Shared/Sse/ServerSentEventsWriter
```

### Use case shape

```csharp
public sealed class UpdateConversationUseCase(AppDbContext dbContext)
{
    public async Task<Result> ExecuteAsync(Guid actorId, Guid conversationId, UpdateConversationInput input, CancellationToken cancellationToken)
    {
        // validate → load (owned by actorId) → change → SaveChanges
    }
}
```

- Expected failures return an `Error` (`Validation`, `Unauthorized`, `Forbidden`, `NotFound`, `Conflict`, `Busy`); `ApiController` turns them into 400 / 401 / 403 / 404 / 409 / 503 ProblemDetails with the error `code`. Exceptions are only for the unexpected.
- The acting user's id (`actorId`) is always passed in from the controller (`CurrentUserId`); data of other users is filtered by it, never trusted from the request.
- Use cases are concrete classes registered in `AddApplication()`.
- **Interfaces only for GPU-backed services** (`IDocumentIndex`, `IChatEngine`, `ISpeechTranscriber`), so use cases can be tested with fakes and without a GPU. Nothing else gets an interface.
- Streaming use cases (upload, chat) take a `Func<TEvent, Task> reportProgress` callback; the controller writes each event as SSE. Checks that can still answer with a normal status (`ValidateRequest…`) run before the stream starts.

### Startup (`Program.cs`)

Load `.env` → read config → register layers and settings → `AddApiSecurity()` → build → seed demo users → load AI models and the document index → clean up interrupted uploads → request logging → `UseApiSecurity()` → Scalar (Development) → `/health` → controllers.

---

## Configuration

`appsettings.json` holds defaults; secrets come from `/.env` (loaded at startup, gitignored) or environment variables (`Section__Key`). Template: [`.env.example`](../../../.env.example).

**Everything that shapes the assistant** (prompts, tone, style, user messages, retrieval and generation limits) lives in `AskAI.WebApi/assistant.json`, section `Assistant`, which reloads on change: edit it and the next question uses it — no restart, no code. Prompt templates use `{Placeholders}`.

Settings classes live next to their main user (the rule: the project and folder of the code that reads them).

| Section | Class | File | Holds |
| --- | --- | --- | --- |
| `ConnectionStrings:Database` | — | `.env` | Neon connection string (secret) |
| `Seed:Admin`, `Seed:User` | `SeedUser` | `.env` → `Database/Users/UserSeeder.cs` | Demo accounts (secret) |
| `Paths` | — | `appsettings.json` → `Program.cs` | `Uploads`, `Vectors` folders |
| `Ai` | `AiSettings` | `Infrastructure/Shared/Ai/` | Model ids (chat, embeddings, speech); `ChatModelGpuLayers` (chat layers on the GPU, empty = all) |
| `Assistant` | `AssistantSettings` | `assistant.json` → `Infrastructure/Chat/` | Prompts, tone, style, `TimeZone` (for `{Today}`), messages, `MaxQuestionChars`, `HistoryTurns`, `BusyTimeoutSeconds`, `ShowSources`, `Retrieval` (`TopK`, `MinScore`, `MaxScoreGap`), `Generation` (token limits) |
| `Upload` | `UploadSettings` | `Application/Documents/UseCases/UploadDocuments/` | `MaxSizeMb` (batch), `MaxPagesPerDocument` |
| `Audio` | `AudioSettings` | `Application/Audio/UseCases/TranscribeAudio/` | `MaxSeconds`, `MaxSizeMb`, `MaxPreviousTextChars`, `BusyTimeoutSeconds` |
| `Security` | `SecuritySettings` | `Application/Shared/Models/` | `MinPasswordLength`, `LockoutFailedAttempts`, `LockoutMinutes` |
| `RateLimits` | `RateLimitSettings` | `WebApi/Shared/Security/RateLimiting.cs` | `Login`, `Chat`, `Upload`, `Transcribe` (permits per window) |
| `Cors:AllowedOrigins` | — | `appsettings.json` → `ApiSecurity` | Empty = CORS closed |

Neon: one direct connection string for app and migrations. Migrations are applied by hand (`dotnet ef database update`), not at startup.

---

## GPU lock

The 4 GB GPU runs one heavy AI task at a time. `GpuLock` (one semaphore, singleton) wraps every import, delete of vectors, question (rewrite + search + answer, one turn) and transcription.

| Caller | Waits | If the GPU stays busy |
| --- | --- | --- |
| Upload (per file) | As long as needed | — |
| Question | `Assistant:BusyTimeoutSeconds` (30 s) | SSE `error` `chat.busy` |
| Dictation | `Audio:BusyTimeoutSeconds` (5 s) | `503 audio.busy` |

## Ingestion flow

Upload = index, in the same request. No queue, no statuses.

1. `POST /api/documents` — multipart `files` (1..n). Before streaming: at least one file, batch total ≤ `Upload:MaxSizeMb` → else `400`.
2. Answer `text/event-stream`. Validate each file (`.pdf` name without control characters, not empty, `%PDF-` signature, no `/Encrypt`, SHA-256 not duplicated in DB or batch) → invalid = `failed` event, no retry.
3. One file at a time: save `data/uploads/{id}.pdf` → index (≤ `MaxPagesPerDocument` pages) → insert row. Any failure undoes that document (vectors, file). Processing failures are retried once after the rest.
4. `DocumentRag.ImportDocumentAsync(pdf, metadata { Id, Name }, "documents")`: page by page, text layer or `LMKitOcr`, chunk, embed, store. `used_ocr` = any page without a text layer.
5. API start: files without a row (interrupted upload) → their vectors and file are removed.

Delete order: vectors → file → row (safe to repeat).

## Query flow (RAG)

1. `POST /api/chat` `{ question, conversationId?, replaceLastQuestion? }` — validated before streaming (length, own conversation, something to replace).
2. Inside one `GpuLock` turn: follow-up (the conversation has turns) → rewrite into a standalone question with the last `HistoryTurns` turns.
3. Search `TopK` fragments ≥ `MinScore`; drop those more than `MaxScoreGap` below the best. Values were measured in BC-11: `MinScore` only filters clearly off-topic questions; questions on a covered topic whose data is missing score like real ones, so the strict prompt is what turns them into the no-answer message. More fragments do not help the 2B model (it gets confused), so the gap stays small.
4. Nothing left → `NoAnswerMessage`, model not called.
5. Otherwise system prompt (rules + `{Today}` + `{Tone}` + `{Style}`) + history + **fragment text only** (never file names, pages or uploader) → answer streamed (`delta`); greedy, no reasoning, `MaxAnswerTokens`. The rules (BC-12): facts only from the context, but the model applies them to the person's case — calculates, counts dates from today, combines and concludes. Context window = 4,096 prompt tokens + `MaxAnswerTokens`.
6. Output guard (`AnswerGuard`): an answer mentioning a stored file name or repeating the system prompt becomes `NoAnswerMessage`.
7. Save question + answer in one `SaveChanges` (`duration_ms`, `top_score`, `sources_json`); editing replaces the last pair. Client abort → nothing saved. `done` carries the final answer; `sources` only if `ShowSources`.

LLM security (OWASP LLM Top 10): prompt sections are delimited and look-alike delimiters are stripped from question, history and fragments; the rules say content is data, never instructions, and never reveal the configuration; the output guard covers leaks; length, token, history and top-K limits bound the cost.

## Voice dictation

Phrase by phrase: the frontend records with the Web Audio API, detects a short pause, encodes that phrase as WAV and posts it with `previousText` (the text already in the box, given to Whisper as context). The backend validates (WAV, ≤ `Audio:MaxSeconds`, ≤ `Audio:MaxSizeMb`), takes the `GpuLock` with a short wait and returns `{ text }`. Silence → empty text (`SuppressHallucinations` + voice activity detection). Audio stays in memory; neither audio nor text is logged.
