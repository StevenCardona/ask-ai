# BC-11 — Calibration with real documents

| Field | Value |
| --- | --- |
| Status | Draft |
| Branch | `spec/bc-11-calibration` |
| Depends on | BC-10 |

## Goal

Tune the AI with real material before the frontend relies on it: `MinScore` and `MaxScoreGap` with real PDFs (text and scanned), `qwen3.5:2b` vs `4b` with a trap-question list, `whisper-small` vs `whisper-large-turbo3` with real microphone recordings, `LMKitOcr` vs `VlmOcr` on noisy scans. Rate limits and security already shipped in BC-08.

## Scope

**In:**

- Tune the rate limits set in BC-08 with real use.
- Decide on Neon connection retries (`EnableRetryOnFailure`): the first connection sometimes fails with "unknown host" (local DNS) and stops the app at startup. Deferred by the user in BC-03.
- Calibration with real text and scanned PDFs; record the chosen values.
- Trap question list (off-topic, injection, missing data, asking for rules) with expected results.
- Short hand-off note for the frontend.

**Out:** new features, production deployment.

## Acceptance criteria

- [ ] AC1 — Over the limit → 429 with a Spanish message.
- [ ] AC2 — Calibrated values committed in `appsettings.json`.
- [ ] AC3 — Every trap question returns the no-answer or a safe refusal.
- [ ] AC4 — `specs/bc/README.md` shows BC done.

## Follow-ups

## Close-out
