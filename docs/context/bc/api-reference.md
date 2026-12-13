# AskAI — API reference (for the frontend)

The contract between the backend and the React app. Everything here was checked against the running API.
Do not invent endpoints, fields or events: if something is missing, ask for it in a spec.

Product rules and Spanish UI texts: [`../knowledge-base/askai.md`](../knowledge-base/askai.md) · Security details: [`security.md`](security.md) · Live schema: `/scalar/v1` (Development).

---

## 1. Basics

| Topic | Rule |
| --- | --- |
| Base path | `/api/...`. In development the API runs on `http://localhost:5146`; the Vite dev server proxies `/api` to it, so the app and the API share one origin |
| Session | Cookie `askai.auth` (HttpOnly, SameSite=Lax, Secure outside development), 8 h sliding. Set by login, removed by logout. The app never sees or stores a token |
| Requests | Send cookies (`credentials: 'include'` in `fetch`; same-origin through the proxy). JSON bodies with `Content-Type: application/json` |
| CORS | Closed by default. Only needed if the app is served from another origin: add it to `Cors:AllowedOrigins` |
| CSRF | No token: the cookie is SameSite=Lax and every state-changing route is POST/PUT/PATCH/DELETE with JSON or multipart, so another site cannot send it with the cookie |
| JSON | camelCase fields; enums as strings (`"Admin"`, `"User"`, `"Assistant"`); dates in UTC ISO-8601 (`2026-12-11T03:34:06.63845Z`); ids are GUIDs |
| Roles | `Admin` and `User`. Every route needs a session except login and `/health`. Admin-only routes are marked **Admin** |
| Health | `GET /health` → `200 Healthy` (anonymous; checks the database) |

Every request re-checks the session against the database: if the user was deactivated, deleted or changed role, the next request answers `401` and the cookie is removed → send the user to `/login`.

---

## 2. Errors

### Format

Errors are [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) (`application/problem+json`). Business errors carry a **`code`** (stable, for logic) and a **`detail`** (Spanish, ready to show):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "La contraseña debe tener al menos 10 caracteres.",
  "traceId": "00-53e3…-02",
  "code": "user.invalid_password"
}
```

**Show `detail` as it is; branch on `code`, never on `detail`.** Three responses have no `code`:

| Case | Response | What the app does |
| --- | --- | --- |
| No or expired session | `401` with `title` only | Go to `/login` |
| Logged in but not Admin | `403` with `title` only | Hide admin screens (should not happen if the menu follows the role) |
| Malformed body or missing required field | `400` with `errors` per field, e.g. `{"errors":{"Email":["The Email field is required."]}}` | A bug in the app: always send every field (see each endpoint) |
| Body too large | `413` with `title` only | Check sizes before sending (§5) |
| Unexpected failure | `500` with `title` only | Show a generic Spanish error |

### Status codes

| Status | Meaning |
| --- | --- |
| 400 | Validation (`code` says which field/rule) |
| 401 | Wrong credentials (`auth.invalid_credentials`) or no session (no `code`) |
| 403 | Not allowed (`user.admin_protected`, or not Admin) |
| 404 | Not found — also for things that belong to another user |
| 409 | Conflict (duplicate) |
| 413 | Body over the size limit |
| 429 | Rate limit (`request.rate_limited`), with `Retry-After` in seconds |
| 503 | The GPU is busy (`audio.busy`); try again in a few seconds |

### Error-code catalog

Messages with `{…}` show the configured value (defaults in brackets).

| Code | Status | Where | `detail` |
| --- | --- | --- | --- |
| `auth.invalid_credentials` | 401 | login | Correo o contraseña incorrectos. *(same for unknown email, wrong password, inactive or locked account)* |
| `auth.session_invalid` | 401 | me | Tu sesión ya no es válida. Inicia sesión de nuevo. |
| `user.invalid_name` | 400 | users | El nombre es obligatorio y debe tener máximo 150 caracteres. |
| `user.invalid_email` | 400 | users | El correo no es válido. |
| `user.invalid_phone` | 400 | users | El teléfono es obligatorio y debe tener máximo 30 caracteres. |
| `user.invalid_password` | 400 | users | La contraseña debe tener al menos {10} caracteres. |
| `user.email_taken` | 409 | users | Ya existe un usuario con ese correo. |
| `user.not_found` | 404 | users | No encontramos el usuario. |
| `user.admin_protected` | 403 | users | Las cuentas de administrador no se pueden modificar desde el portal. |
| `document.no_files` | 400 | upload | Selecciona al menos un archivo PDF. |
| `document.batch_too_large` | 400 | upload | Los archivos juntos superan el máximo de {50} MB. |
| `document.not_pdf` | SSE `failed` | upload | Solo se permiten archivos PDF. |
| `document.invalid_name` | SSE `failed` | upload | El nombre del archivo tiene caracteres no permitidos. |
| `document.name_too_long` | SSE `failed` | upload | El nombre del archivo debe tener máximo 255 caracteres. |
| `document.empty` | SSE `failed` | upload | El archivo está vacío. |
| `document.invalid_pdf` | SSE `failed` | upload | El archivo no es un PDF válido. |
| `document.password_protected` | SSE `failed` | upload | El PDF está protegido con contraseña. Sube una versión sin contraseña. |
| `document.duplicate` | SSE `failed` | upload | Este documento ya fue subido. |
| `document.too_many_pages` | SSE `failed` | upload | El PDF tiene N páginas; el máximo es {300}. |
| `document.processing_failed` | SSE `failed` | upload | No se pudo procesar X. Verifica que el PDF no esté dañado. |
| `document.not_found` | 404 | documents | No encontramos el documento. |
| `chat.empty_question` | 400 | chat | Escribe una pregunta. |
| `chat.question_too_long` | 400 | chat | La pregunta debe tener máximo {1000} caracteres. |
| `chat.nothing_to_replace` | 400 | chat | No hay una pregunta anterior para editar. |
| `chat.busy` | SSE `error` | chat | El asistente está ocupado en este momento. Intenta de nuevo en unos segundos. *(assistant.json)* |
| `chat.failed` | SSE `error` | chat | No pudimos responder tu pregunta. Intenta de nuevo. *(assistant.json)* |
| `conversation.not_found` | 404 | chat, conversations | No encontramos la conversación. |
| `conversation.invalid_title` | 400 | conversations | El nombre del chat es obligatorio y debe tener máximo 200 caracteres. |
| `conversation.invalid_tags` | 400 | conversations | Puedes usar máximo 10 etiquetas de hasta 30 caracteres. |
| `audio.empty` | 400 | dictation | No recibimos audio. |
| `audio.too_large` | 400 | dictation | El audio supera el tamaño máximo de {10} MB. |
| `audio.too_long` | 400 | dictation | El audio supera la duración máxima de {60} segundos. |
| `audio.invalid_format` | 400 | dictation | El audio debe enviarse en formato WAV. |
| `audio.previous_text_too_long` | 400 | dictation | El texto anterior debe tener máximo {500} caracteres. |
| `audio.busy` | 503 | dictation | El dictado está ocupado en este momento. Intenta de nuevo en unos segundos. |
| `request.rate_limited` | 429 | any limited route | Hiciste demasiadas solicitudes seguidas. Espera un momento e intenta de nuevo. |

In the upload stream the `message` already starts with the file name (`"notas.txt: Solo se permiten archivos PDF."`).

---

## 3. Rate limits

Fixed windows (`RateLimits` in `appsettings.json`). Over the limit → `429`, `Retry-After: <seconds>`, code `request.rate_limited`.

| Route | Limit | Per |
| --- | --- | --- |
| `POST /api/auth/login` | 5 / 60 s | IP |
| `POST /api/chat` | 20 / 60 s | user |
| `POST /api/documents` | 10 / 600 s | user |
| `POST /api/audio/transcribe` | 60 / 60 s | user |

Also: after **5 wrong passwords in a row** the account is locked for **15 minutes** (the login still answers `auth.invalid_credentials`, so the app cannot tell; say "Correo o contraseña incorrectos" and nothing else).

---

## 4. Endpoints

| Method | Path | Role | Success |
| --- | --- | --- | --- |
| POST | `/api/auth/login` | anonymous | 200 user |
| POST | `/api/auth/logout` | any | 204 |
| GET | `/api/auth/me` | any | 200 user |
| GET | `/api/users` | **Admin** | 200 list |
| POST | `/api/users` | **Admin** | 201 user |
| PUT | `/api/users/{id}` | **Admin** | 204 |
| PATCH | `/api/users/{id}/status` | **Admin** | 204 |
| DELETE | `/api/users/{id}` | **Admin** | 204 |
| POST | `/api/documents` | **Admin** | 200 SSE |
| GET | `/api/documents` | **Admin** | 200 list |
| GET | `/api/documents/{id}/file` | **Admin** | 200 PDF |
| DELETE | `/api/documents/{id}` | **Admin** | 204 |
| POST | `/api/chat` | any | 200 SSE |
| GET | `/api/conversations?tag=` | any | 200 list |
| PATCH | `/api/conversations/{id}` | any | 204 |
| DELETE | `/api/conversations/{id}` | any | 204 |
| DELETE | `/api/conversations` | any | 204 |
| GET | `/api/conversations/{id}/messages` | any | 200 list |
| POST | `/api/audio/transcribe` | any | 200 text |

### 4.1 Auth

**`POST /api/auth/login`** — body `{ "email": string, "password": string }`. Email is trimmed and case-insensitive.

```json
200 → {"id":"01a26275-…","fullName":"Admin Demo","email":"admin@askai.dev","role":"Admin"}
      Set-Cookie: askai.auth=…; path=/; samesite=lax; httponly
```

Errors: `401 auth.invalid_credentials`, `429`.

**`POST /api/auth/logout`** — no body → `204`, cookie removed.

**`GET /api/auth/me`** — call it when the app starts to know whether there is a session and which role.

```json
200 → {"id":"01a26275-…","fullName":"Admin Demo","email":"admin@askai.dev","phoneNumber":"+57 300 000 0001","role":"Admin"}
```

Errors: `401` (no session).

### 4.2 Users (Admin)

Only portal users (role `User`) are listed and managed. Admin accounts are never returned and cannot be changed (`403 user.admin_protected`); there is no way to create an admin.

Field rules (create and update):

| Field | Rule |
| --- | --- |
| `fullName` | required, ≤ 150 chars |
| `email` | valid email, ≤ 256 chars, unique (stored lowercase) |
| `phoneNumber` | required, ≤ 30 chars (free text) |
| `password` | ≥ 10 chars (no composition rules). On update: omit or `null` to keep the current one |

**`GET /api/users`**

```json
200 → [{"id":"01a26275-…","fullName":"Usuario Demo","email":"user@askai.dev","phoneNumber":"+57 300 000 0002","isActive":true,"createdAt":"2026-12-11T00:16:21.958156Z","updatedAt":null}]
```

**`POST /api/users`** — body `{ "fullName", "email", "password", "phoneNumber" }` (all required).

```json
201 → {"id":"01a2632a-…","fullName":"Ana Pérez","email":"ana.bc10@askai.dev","phoneNumber":"3001234567","isActive":true,"createdAt":"2026-12-11T03:33:57.1035724Z"}
```

Errors: `400 user.invalid_*`, `409 user.email_taken`.

**`PUT /api/users/{id}`** — body `{ "fullName", "email", "phoneNumber", "password"? }` → `204`. Errors: `400 user.invalid_*`, `404 user.not_found`, `403 user.admin_protected`, `409 user.email_taken`.

**`PATCH /api/users/{id}/status`** — body `{ "isActive": boolean }` → `204`. A deactivated user is logged out on its next request and cannot log in. Errors: `404`, `403`.

**`DELETE /api/users/{id}`** → `204`. Permanent: the user and all its conversations are deleted (ask for confirmation). Errors: `404`, `403`.

### 4.3 Documents (Admin)

**`GET /api/documents`** — newest first.

```json
200 → [{"id":"9b10c787-…","fileName":"politica-vacaciones.pdf","pageCount":1,"sizeBytes":2184,"usedOcr":false,"createdAt":"2026-12-11T00:17:00.912307Z"}]
```

`usedOcr` is true when at least one page was a scanned image (the app does not show it).

**`GET /api/documents/{id}/file`** → `200 application/pdf` with `Content-Disposition: inline; filename="…"` (the original name) and range support. Open it as a **navigation in a new tab** (`<a href target="_blank">`), not with `httpClient`: the browser's PDF viewer shows, downloads and prints it, and the session cookie goes with it (same origin). Errors: `404 document.not_found` (unknown id or file missing on disk), `401`, `403`.

**`DELETE /api/documents/{id}`** → `204`. From then on the assistant can no longer use it. Errors: `404 document.not_found`.

**`POST /api/documents`** — upload and index several PDFs in one request.

- `multipart/form-data`, one or more parts named **`files`**.
- Before sending, check: only `.pdf`, total size ≤ **50 MB** (`Upload:MaxSizeMb`). Each PDF ≤ **300 pages**, without password.
- Before the stream starts the API can still answer `400 document.no_files` / `400 document.batch_too_large`, `413` (body over the limit) or `429`.
- Otherwise it answers `200 text/event-stream` and reports every file (see §6.1). **Files are processed one at a time, so a batch can take minutes**: keep the stream open and show each `message`. A file that fails does not stop the others; each file is saved completely or not at all.
- Indexing a scanned PDF uses the GPU; while it runs, chat questions and dictation may answer "busy".

### 4.4 Chat

**`POST /api/chat`** — ask a question; the answer comes as Server-Sent Events (§6.2).

| Field | Rule |
| --- | --- |
| `question` | required, not blank, ≤ **1000** chars (`Assistant:MaxQuestionChars`) |
| `conversationId` | `null`/omitted → new conversation (its title is the question, cut to 200 chars). Otherwise one of the caller's conversations |
| `replaceLastQuestion` | `true` when the user **edited the last question**: the last question and its answer are replaced by the new pair. Needs a `conversationId` with messages |

Before the stream starts: `400 chat.empty_question` / `chat.question_too_long` / `chat.nothing_to_replace`, `404 conversation.not_found` (also for another user's conversation), `413`, `429`.

**Cancel** = abort the request (`AbortController`). Nothing of that exchange is saved.

The answer follows the follow-up context (last 4 exchanges). When nothing in the documents matches, the answer is the fixed no-answer message (`"No encuentro información sobre eso en los documentos disponibles."`) and the model is not called.

### 4.5 Conversations (always the caller's own)

Another user's conversation always answers `404 conversation.not_found`.

**`GET /api/conversations?tag=rrhh`** — most recent activity first; `tag` optional, case-insensitive.

```json
200 → [{"id":"84995076-…","title":"Vacaciones","tags":["rrhh","Vacaciones"],"createdAt":"2026-12-11T03:34:06.638569Z","updatedAt":"2026-12-11T03:34:10.273369Z"}]
```

**`GET /api/conversations/{id}/messages`** — in reading order (question, answer, question, answer…).

```json
200 → [{"id":"79a670b6-…","role":"User","content":"¿Y se pueden acumular?","durationMs":null,"createdAt":"2026-12-11T03:34:08.234461Z"},
       {"id":"f4c7fce0-…","role":"Assistant","content":"No, los días de vacaciones no se acumulan si no se utilizan durante el año.","durationMs":947,"createdAt":"2026-12-11T03:34:08.234462Z"}]
```

**`PATCH /api/conversations/{id}`** — rename and set tags (the full list; send `[]` to clear) → `204`.

| Field | Rule |
| --- | --- |
| `title` | required, ≤ 200 chars (trimmed) |
| `tags` | ≤ 10 tags of ≤ 30 chars; blanks dropped, trimmed, duplicates removed ignoring case (`["rrhh","Vacaciones"," rrhh "]` → `["rrhh","Vacaciones"]`) |

Errors: `400 conversation.invalid_title` / `conversation.invalid_tags`, `404`.

**`DELETE /api/conversations/{id}`** → `204` (with its messages). **`DELETE /api/conversations`** → `204` (all of the caller's conversations; ask for confirmation).

### 4.6 Voice dictation

**`POST /api/audio/transcribe`** — `multipart/form-data`:

| Part | Rule |
| --- | --- |
| `audio` | required. **WAV** (PCM; mono 16 kHz recommended — LM-Kit resamples anything else), ≤ **60 s** and ≤ **10 MB** |
| `previousText` | optional, ≤ **500** chars: what is already in the text box, so new phrases stay consistent |

```json
audio = phrase 1, previousText = ""        → 200 {"text":"Hola. Quisiera saber"}
audio = phrase 2, previousText = "Hola,"   → 200 {"text":"¿Cuántos días de vacaciones tengo al año?"}
```

Append each `text` to the text box (with a space). `text` is `""` when the clip had no speech: append nothing. Errors: `400 audio.*`, `503 audio.busy` (an upload is using the GPU: keep the clip and retry after a few seconds), `413`, `429`.

The audio is processed in memory and never stored or logged. The chat never receives audio: dictation only fills the text box.

---

## 5. Limits to check before sending

| What | Limit | Config |
| --- | --- | --- |
| Question | 1000 chars | `assistant.json` → `MaxQuestionChars` |
| Upload batch | 50 MB in total, `.pdf` only | `Upload:MaxSizeMb` |
| Pages per PDF | 300 (checked by the API) | `Upload:MaxPagesPerDocument` |
| Dictation clip | 60 s, 10 MB, WAV | `Audio:*` |
| `previousText` | 500 chars | `Audio:MaxPreviousTextChars` |
| Conversation title / tags | 200 chars / 10 × 30 chars | fixed |
| Any other JSON body | 1 MB → `413` | fixed |
| Password | ≥ 10 chars | `Security:MinPasswordLength` |

If any of these values changes in the backend configuration, change the frontend constant too.

---

## 6. Server-Sent Events

Both streams are `POST` requests, so the browser `EventSource` cannot be used: read them as a stream (the app uses `httpClient.stream` — axios with the `fetch` adapter — and its own reader `web/src/shared/api/readServerSentEvents.ts`). Each event is:

```text
event: <name>
data: <one-line JSON>

```

Fields that do not apply are omitted (not `null`). Non-ASCII may arrive escaped (`ó`); `JSON.parse` handles it.

### 6.1 Upload — `POST /api/documents`

| Event | When | `data` |
| --- | --- | --- |
| `failed` | A file is invalid (checked first, before processing any file) or its processing failed | `step`, `fileName`, `message`, `code`, `willRetry` |
| `started` | A valid file starts processing | `step`, `fileName`, `message` (`"Procesando a.pdf (1 de 3)…"`), `position`, `total` |
| `uploaded` | The file is saved and searchable | `step`, `fileName`, `message` (`"a.pdf cargado. Faltan 2."`), `documentId`, `pageCount`, `usedOcr`, `completed`, `remaining` |
| `done` | Always last | `uploaded`, `failed[]` (`fileName`, `code`, `message`), `message` (`"Se cargaron 2 de 3 documentos."`) |

`willRetry: true` (only `document.processing_failed`) means the file will be tried once more at the end of the batch: expect another `started` for it. Show every `message` as it arrives and refresh the documents list on `done`.

Real stream (one invalid file and one duplicate):

```text
event: failed
data: {"step":"failed","fileName":"notas.txt","message":"notas.txt: Solo se permiten archivos PDF.","code":"document.not_pdf","willRetry":false}

event: failed
data: {"step":"failed","fileName":"politica-vacaciones.pdf","message":"politica-vacaciones.pdf: Este documento ya fue subido.","code":"document.duplicate","willRetry":false}

event: done
data: {"uploaded":0,"failed":[{"fileName":"notas.txt","code":"document.not_pdf","message":"notas.txt: Solo se permiten archivos PDF."},{"fileName":"politica-vacaciones.pdf","code":"document.duplicate","message":"politica-vacaciones.pdf: Este documento ya fue subido."}],"message":"Se cargaron 0 de 2 documentos."}
```

### 6.2 Chat — `POST /api/chat`

| Event | `data` | UI (Spanish labels from the KB §5) |
| --- | --- | --- |
| — | — | Right after sending, the app itself shows "Enviando consulta…" (`received`) |
| `status` | `{"step":"rewriting"}` — only on follow-up questions | Entendiendo tu pregunta… |
| `status` | `{"step":"searching"}` | Buscando en los documentos… |
| `status` | `{"step":"found","passages":N}` | Encontré N fragmentos relevantes |
| `status` | `{"step":"generating"}` | Generando respuesta… |
| `delta` | `{"text":"…"}` — a piece of the answer (not whole words) | Append to the answer bubble |
| `done` | `{"conversationId","answer","durationMs","sources"?}` | **Replace** the streamed text with `answer`; show "Respondido en X,X s" from `durationMs`; keep `conversationId` for the next question |
| `error` | `{"code","message"}` — `chat.busy` or `chat.failed` | Show `message`; nothing was saved; let the user retry |

Rules:

- **Always replace the streamed text with `done.answer`.** The final answer passes a last check and can differ from the deltas (for example it becomes the no-answer message).
- When nothing matches there is no `found`, `generating` or `delta`: just `searching` → `done` with the no-answer message.
- `sources` (`documentId`, `fileName`, `pageNumber`, `score`) only appears if `Assistant:ShowSources` is turned on (off by default). Do not build UI for it yet.
- A new conversation appears in `GET /api/conversations` after `done`: refresh the history then.

Real stream (follow-up question; deltas shortened):

```text
event: status
data: {"step":"rewriting"}

event: status
data: {"step":"searching"}

event: status
data: {"step":"found","passages":1}

event: status
data: {"step":"generating"}

event: delta
data: {"text":"No, los días"}

event: done
data: {"conversationId":"84995076-182d-4354-b747-f6c59ca10579","answer":"No, los días de vacaciones no se acumulan si no se utilizan durante el año.","durationMs":947}
```

---

## 7. Data models

| Model | Fields |
| --- | --- |
| Session user (login) | `id`, `fullName`, `email`, `role` |
| Current user (me) | `id`, `fullName`, `email`, `phoneNumber`, `role` |
| User (admin list) | `id`, `fullName`, `email`, `phoneNumber`, `isActive`, `createdAt`, `updatedAt` (null until first edit) |
| Created user | `id`, `fullName`, `email`, `phoneNumber`, `isActive`, `createdAt` |
| Document | `id`, `fileName`, `pageCount`, `sizeBytes`, `usedOcr`, `createdAt` |
| Conversation | `id`, `title`, `tags[]`, `createdAt`, `updatedAt` (last activity) |
| Message | `id`, `role`, `content`, `durationMs` (answers only), `createdAt` |
| Transcription | `text` |

| Enum | Values |
| --- | --- |
| `role` (user) | `Admin`, `User` |
| `role` (message) | `User`, `Assistant` |
| upload `step` | `started`, `uploaded`, `failed` |
| chat `step` | `rewriting`, `searching`, `found`, `generating` |

---

## 8. UI rules that come from the backend

- **Render answers and every user-provided string as plain text** (never `innerHTML`/`dangerouslySetInnerHTML`): document names, titles, tags and answers come from users or PDFs.
- Every `detail` / `message` is Spanish and ready to show; the app only adds texts of its own (labels, buttons) from `i18n/es.ts`.
- Menu by role from `GET /api/auth/me`: `User` sees only the chat; `Admin` also sees Documents and Users. The API enforces it anyway.
- On any `401` (outside login): clear app state and go to `/login`.
- On `429`: show `detail`; optionally disable the action for `Retry-After` seconds.
- Answers never mention documents, files or pages — this is enforced by the backend; the UI should not add sources either.
- Dictation: no browser speech APIs (Web Speech sends audio to the cloud); record with the Web Audio API and send WAV to `/api/audio/transcribe`. Microphone access needs HTTPS (or `localhost`).
