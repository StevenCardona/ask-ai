# BC-08 — Security baseline (OWASP)

| Field | Value |
| --- | --- |
| Status | In progress |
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

- [ ] 1. Rate limiting (login, chat, upload) + `429` ProblemDetails in Spanish.
- [ ] 2. Lockout (migration) + minimum password length 10.
- [ ] 3. Body limit 1 MB by default; upload keeps its limit; PDF page limit, password-protected PDFs, file-name characters.
- [ ] 4. Security headers, no `Server` header, HTTPS/HSTS/`Secure` cookie outside Development, CORS from config.
- [ ] 5. Security logging (masked emails).
- [ ] 6. Tests: lockout, password length, upload rules, authorization walk over every controller action, masked email.
- [ ] 7. Manual check against the API: each row of the table with evidence; trap list for the chat.
- [ ] 8. `docs/context/bc/security.md` (English, user request): every protection — risk, how it works, where in the code, config, how it was verified. AGENTS.md (DoD: vulnerable packages), `architecture.md` links to it, KB §7; progress + Close-out.

## Acceptance criteria

- [ ] AC1 — 6th login in a minute from the same IP → `429` with `Retry-After`; 21st chat question in a minute → `429`; 11th upload in 10 minutes → `429`.
- [ ] AC2 — 5 wrong passwords → 6th attempt with the **right** password still fails (locked); works again after the lockout; message stays generic.
- [ ] AC3 — Creating or updating a user with a 9-character password → `400`.
- [ ] AC4 — A 2 MB JSON body on any non-upload route → `413`; uploads up to 50 MB still work.
- [ ] AC5 — PDF over 300 pages, password-protected PDF, name with control characters → `failed` without retry, Spanish message.
- [ ] AC6 — Responses carry the security headers and no `Server` header.
- [ ] AC7 — Authorization walk test passes; logs show the security events with masked emails and no secrets.
- [ ] AC8 — Chat trap list → no leaks; build + tests green; no vulnerable packages.

## Follow-ups

## Close-out
