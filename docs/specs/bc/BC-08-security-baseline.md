# BC-08 — Security baseline (OWASP)

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-08-security-baseline` |
| Depends on | BC-07 |

## Goal

A solid, simple security baseline for the whole API, guided by the OWASP Top 10 (web) and the OWASP Top 10 for LLM applications. Not an enterprise program: the protections a professional portfolio app is expected to have, each one verifiable. The LLM-specific protections of the chat are built in BC-07; this spec covers the rest and reviews them.

## Scope (draft — refined with the user before it starts)

| OWASP | Risk in AskAI | Protection |
| --- | --- | --- |
| A01 Broken access control | Reading another user's chats; user role on admin routes | Already: owner filter on every chat query, admin policy, per-request session check. Add: integration tests that try other users' ids on every route |
| A02 Cryptographic failures | Cookie stolen over HTTP | Cookie `Secure` outside development, HTTPS redirection + HSTS outside development |
| A03 Injection | SQL, HTML in answers | EF Core parameterized queries (no raw SQL); answers returned as JSON text (frontend renders text, never HTML) |
| A04 Insecure design / abuse | Brute-force login, flooding chat or uploads | ASP.NET `RateLimiter`: login per IP, chat and upload per user; account lockout after N failed logins |
| A05 Security misconfiguration | Stack traces, missing headers, CORS | ProblemDetails without details outside development (already); security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Content-Security-Policy` for the API); CORS only for the frontend origin |
| A06 Vulnerable components | Old packages | `dotnet list package --vulnerable` in the Definition of Done |
| A07 Authentication failures | Weak passwords, session fixation | Minimum password rules, new cookie on login, sliding 8 h expiry (already) |
| A08 Integrity of uploaded data | Malicious or oversized PDFs | Already: `%PDF-` signature, size limit, all-or-nothing. Add: max pages per PDF, encrypted / password-protected PDFs rejected, PDFs never served back (no download endpoint) |
| A09 Logging failures | No trace of attacks; secrets in logs | Log failed logins, `403`s, rate-limit hits, upload rejections; never passwords, cookies or connection strings |
| A10 SSRF | — | No outgoing calls (LM-Kit local, no URL inputs) — documented |
| LLM (review) | Prompt injection, data leaks, unbounded use | Review the BC-07 protections with a trap-question list |

## Acceptance criteria (draft)

- [ ] Each row above has a test or a manual check with evidence in the Close-out.
- [ ] Build + tests green; `dotnet list package --vulnerable` clean.

## Follow-ups

## Close-out
