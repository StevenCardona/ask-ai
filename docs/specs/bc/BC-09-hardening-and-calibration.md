# BC-09 — Hardening & calibration

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-09-hardening` |
| Depends on | BC-08 |

## Goal

The backend is ready for the frontend: rate limits on chat and transcription, `MinScore` and chunking tuned with real PDFs, and trap questions proven to fail closed.

## Scope

**In:**

- ASP.NET `RateLimiter` on `/api/chat` and `/api/audio/transcribe` (limits `[por confirmar]`).
- Decide on Neon connection retries (`EnableRetryOnFailure`): the first connection sometimes fails with "unknown host" (local DNS) and stops the app at startup. Deferred by the user in BC-03.
- Calibration with real text and scanned PDFs; record the chosen values.
- Trap question list (off-topic, injection, missing data, asking for rules) with expected results.
- Short hand-off note for the frontend.

**Out:** new features, production deployment.

## Acceptance criteria

- [ ] AC1 — Over the limit → 429 with a Spanish message.
- [ ] AC2 — Calibrated values committed in `appsettings.json`.
- [ ] AC3 — Every trap question returns the no-answer or a safe refusal.
- [ ] AC4 — `progress.md` shows BC done.

## Follow-ups

## Close-out
