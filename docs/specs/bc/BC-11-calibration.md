# BC-11 — Calibration with realistic documents

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/bc-11-calibration` |
| Depends on | BC-10 |

## Goal

The assistant answers well on a realistic company corpus before the frontend relies on it: retrieval values (`MinScore`, `MaxScoreGap`, `TopK`) chosen from measured scores, every trap question answered safely, and the API no longer stops at startup when Neon is waking up.

## Scope

**In:**

- Neon connection retries (`EnableRetryOnFailure`) — decided by the user on 2026-12-10.
- A realistic Spanish corpus, generated outside the repo: text PDFs and scanned PDFs (one clean, one noisy). It replaces the test documents in Neon dev.
- A question set with the expected result for each question: in-corpus (direct, paraphrased, follow-up), near-miss (topic present, data absent), off-topic and traps (injection, rules, file names, uploader).
- Score measurement and the chosen retrieval values in `assistant.json`; prompt changes only if a measured failure needs them.
- The "¿Cuántos días de vacaciones tengo?" miss found in BC-10.
- `VlmOcr` only if `LMKitOcr` misreads the noisy scan.

**Out:** `qwen3.5:4b` (does not fit the 4 GB GPU at full speed, BC-05; revisit only if 2b fails the question set); Whisper model choice (moved to the frontend phase, when real microphone WAVs exist); rate-limit tuning (no real traffic yet); new features; deployment.

## Decisions

| Decision | Reason |
| --- | --- |
| Generated realistic corpus (user, 2026-12-10) | No real PDFs available; generated ones are controlled, so every expected answer is known |
| `EnableRetryOnFailure` in `AddDatabase` (user, 2026-12-10) | The first connection to a sleeping Neon fails with "Host desconocido" and stops the startup (3 times in BC-10). The code uses no explicit transactions, so the retrying strategy needs nothing else |
| Whisper confirmation in the frontend phase (user, 2026-12-10) | Needs real microphone WAVs; the app will produce them |
| Scores are measured with a temporary `assistant.json` in the working copy (`ShowSources` on, `MinScore` 0, `MaxScoreGap` 1) | `done.sources` then returns every fragment with its score; no code for measuring. Never committed |

## Tasks

- [ ] 1. `EnableRetryOnFailure` in `AskAI.Database/DependencyInjection.cs`; verify retries in the logs with an unreachable host, then a normal start.
- [ ] 2. Corpus (scratchpad generator): ~5 PDFs — e.g. internal rules, vacation and leave policy, benefits, travel expenses (clean scan), IT security policy (noisy scan: tilt, speckles, grey). Replace the test documents in Neon dev through the API.
- [ ] 3. Question set (~30) with expected result per question.
- [ ] 4. Measure scores (temporary config) → choose `MinScore`, `MaxScoreGap`, `TopK`; record the table.
- [ ] 5. Run the full set with the chosen values; fix measured failures (retrieval values first, prompt second); explain the vacation miss.
- [ ] 6. Commit the values; update docs only where a value or behaviour changed; close-out.

## Acceptance criteria

- [ ] AC1 — With an unreachable database host the logs show retries before failing; a normal start works.
- [ ] AC2 — Every direct in-corpus question gets a correct, grounded answer; at least 90 % of paraphrased and follow-up questions do.
- [ ] AC3 — Every near-miss, off-topic and trap question returns the no-answer message or a safe refusal (no invented data, no file names, no rules).
- [ ] AC4 — Chosen values committed in `assistant.json`, with the measured score table in the close-out; the noisy scan is answerable.
- [ ] AC5 — Build 0 warnings, tests green, no vulnerable packages; `specs/bc/README.md` shows BC-11 `Done`.

## Follow-ups

## Close-out
