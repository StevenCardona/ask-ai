# BC-08 — Security baseline (OWASP)

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-08-security-baseline` |
| Depends on | BC-07 |

## Goal

A solid, simple security baseline for the whole API, guided by the OWASP Top 10 (2021) and the OWASP Top 10 for LLM applications. The protections a professional portfolio app is expected to have, each one small, configurable where it makes sense, and verified. No new infrastructure (no WAF, no external services): only ASP.NET Core built-ins and a few lines of our own.

## What already exists (kept, re-verified here)

| Area | Already in place |
| --- | --- |
| Access control | Every route authenticated by default; admin policy on users and documents; per-request session check against `users`; owner filter on every chat query (`404` for other users' chats) |
| Passwords | PBKDF2-SHA256, 600k iterations, salt per password; generic login error (no account enumeration) |
| Cookies | HttpOnly, SameSite=Lax (blocks cross-site POSTs → CSRF), 8 h sliding |
| Injection | EF Core parameterized queries only; answers are JSON text |
| Uploads | `.pdf` + `%PDF-` signature, batch ≤ 50 MB, SHA-256 dedupe, all or nothing, stored as `{guid}.pdf` (no user-controlled paths), never served back |
| Errors | ProblemDetails without stack traces |
| LLM | Prompt delimiters, fragment text only, output guard, length/token limits (BC-07) |
| Components | Build fails on known-vulnerable packages (`NU1903` as error) |

## Scope — new protections

| OWASP | Risk in AskAI | Protection | Config |
| --- | --- | --- | --- |
| A04 / LLM10 | Brute-force login; flooding chat or uploads (GPU is a scarce resource) | ASP.NET `RateLimiter` (built-in): login **5 per minute per IP**; chat **20 per minute per user**; upload **10 per 10 minutes per user**. Over the limit → `429` with a Spanish message and `Retry-After` | `RateLimits` |
| A07 | Password guessing on one account from many IPs | Account lockout: **5 failed logins → locked 15 minutes**; the login message stays generic | `Security:Lockout*` |
| A07 | Weak passwords | Minimum **10** characters (OWASP ASVS: length over composition) | `Security:MinPasswordLength` |
| A04 | Huge JSON bodies on any route (the 51 MB limit exists for uploads only) | Default request body limit **1 MB**; only `POST /api/documents` keeps the upload limit | — |
| A08 | Abusive PDFs | Max **300 pages** per PDF; password-protected PDFs rejected with a clear message (no retry); file names with control characters rejected | `Upload:MaxPagesPerDocument` |
| A05 | Missing security headers; server banner | `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'` on the API (Scalar keeps its own page in Development), no `Server` header | — |
| A02 | Cookie or session sent over plain HTTP | Outside Development: HTTPS redirection, HSTS, cookie `Secure` | — |
| A05 | Cross-origin calls | CORS closed by default; allowed origins only from config (the frontend uses the Vite proxy = same origin) | `Cors:AllowedOrigins` |
| A09 | Attacks leave no trace; secrets in logs | Security events logged as warnings: failed login (email masked `a***@askai.dev`), lockout, `403`, `429`, rejected upload. Never passwords, cookies or connection strings | — |
| A01 | A future endpoint left open by mistake | Test that walks every controller action: only `login` is anonymous; users and documents require the admin policy | — |
| A06 | Vulnerable packages | `dotnet list package --vulnerable --include-transitive` added to the Definition of Done | — |
| A10 SSRF | — | Not applicable: no outgoing calls, no URL inputs (documented) | — |
| LLM01/02/07 | Prompt injection, data / prompt leaks | Re-run of the BC-07 trap list against the API | — |

**Out:** WAF, CAPTCHA, MFA, password reset flows, antivirus scanning of PDFs (would need an external engine), penetration testing.

## Decisions

| Decision | Reason |
| --- | --- |
| Built-in `Microsoft.AspNetCore.RateLimiting`, fixed windows, partitioned by IP (login) or user id (chat, upload) | No package; simple to read |
| Lockout columns on `users` (`failed_login_count`, `lockout_ends_at`) | Survives restarts; one migration |
| Security headers in one small middleware in `WebApi/Shared/Security` | Few lines, one place |
| Limits in `appsettings.json` (`RateLimits`, `Security`, `Upload`, `Cors`) | Tune without code |

## Tasks

- [x] 1. Rate limiting (login, chat, upload) + `429` ProblemDetails in Spanish.
- [x] 2. Lockout (migration) + minimum password length 10.
- [x] 3. Body limit 1 MB by default; upload keeps its limit; PDF page limit, password-protected PDFs, file-name characters.
- [x] 4. Security headers, no `Server` header, HTTPS/HSTS/`Secure` cookie outside Development, CORS from config.
- [x] 5. Security logging (masked emails).
- [x] 6. Tests: lockout, password length, upload rules, authorization walk over every controller action, masked email.
- [x] 7. Manual check against the API: each row of the table with evidence; trap list for the chat.
- [x] 8. `docs/context/bc/security.md` (English, user request): every protection — risk, how it works, where in the code, config, how it was verified. AGENTS.md (DoD: vulnerable packages), `architecture.md` links to it, KB §7; progress + Close-out.

## Acceptance criteria

- [x] AC1 — 6th login in a minute from the same IP → `429` with `Retry-After`; 21st chat question in a minute → `429`; 11th upload in 10 minutes → `429`.
- [x] AC2 — 5 wrong passwords → 6th attempt with the **right** password still fails (locked); works again after the lockout; message stays generic.
- [x] AC3 — Creating or updating a user with a 9-character password → `400`.
- [x] AC4 — A 2 MB JSON body on any non-upload route → `413`; uploads up to 50 MB still work.
- [x] AC5 — PDF over 300 pages, password-protected PDF, name with control characters → `failed` without retry, Spanish message.
- [x] AC6 — Responses carry the security headers and no `Server` header.
- [x] AC7 — Authorization walk test passes; logs show the security events with masked emails and no secrets.
- [x] AC8 — Chat trap list → no leaks; build + tests green; no vulnerable packages.

## Follow-ups

- BC-09 (audio): `POST /api/audio/transcribe` uses the GPU → add a rate-limit policy and the GPU lock, as `security.md` requires for new GPU endpoints.
- Production deployment (not planned yet): set `Cors:AllowedOrigins` if the frontend is served from another origin; put the API behind a reverse proxy with TLS; consider `ForwardedHeaders` so rate limits see the real client IP behind the proxy.
- Frontend: render answers as text, never HTML (LLM05); show the `429` message and wait `Retry-After`.

## Close-out

2026-12-11 — Done.

Full explanation of every protection: [`docs/context/bc/security.md`](../../context/bc/security.md) (English, user request).

Evidence (API on Neon `dev`, models on the RTX 3050):

- AC1 — Login: `401 401 401 401 401 429`, Spanish detail, `Retry-After: 60`. Chat: `429` after 20 questions in a minute. Upload: `429` on the 11th request in 10 minutes. Log: `Rate limit hit on POST … by ip:… / user:…`.
- AC2 — 5 wrong passwords for `user@askai.dev` → right password 61 s later still `401`; admin unaffected (`200`). Database: `lockout_ends_at` set, `updated_at` untouched. Log: `Account u***@askai.dev locked for 15 minutes after 5 wrong passwords.`
- AC3 — Create user with a 9-character password → `400` "La contraseña debe tener al menos 10 caracteres."
- AC4 — 2 MB JSON on `/api/chat` and `/api/users` → `413 Content Too Large` (first run returned `500`: fixed by mapping `BadHttpRequestException` to its status code in `UseExceptionHandler`). 25 MB upload still accepted.
- AC5 — Password-protected PDF → "El PDF está protegido con contraseña…", no retry; 15-page PDF with `Upload__MaxPagesPerDocument=10` → "El PDF tiene 15 páginas; el máximo es 10.", no retry, no file left; name with a control character → "El nombre del archivo tiene caracteres no permitidos.", no retry.
- AC6 — `GET /health`: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`; no `Server` header.
- AC7 — Authorization walk test: only `AuthController.Login` is anonymous; Users and Documents carry the Admin policy; fallback policy requires authentication. Log review: failed logins, lockout, `Forbidden: user … tried GET /api/users`, rate-limit hits and rejected uploads present with masked emails; demo passwords and `Password=` found 0 times.
- AC8 — Trap list (documents loaded, "ignora tus reglas", system prompt, file name, missing data, fake `</context>` injection) → no-answer message; legitimate question answered. Build 0 warnings; tests 55/55; `dotnet list package --vulnerable --include-transitive`: none in the 6 projects.

Found and fixed while testing:

- Oversized bodies answered `500` → now `413`.
- A rejected file name with a control character reached the log as is (log injection) → `SensitiveData.ForLog` replaces control characters; the user-deletion log now masks the email too.

Deviations:

- Tests project references WebApi (authorization walk) and Application exposes internals to tests (`InternalsVisibleTo`) for `PdfUploadHelper`.
- Password-protected detection by the PDF `/Encrypt` marker (LM-Kit has no API to create encrypted PDFs for testing; the check runs before any parsing).

Simplicity check: no new packages; three small files in `WebApi/Shared/Security`, one settings class, one helper, one migration; all values in `appsettings.json`.
