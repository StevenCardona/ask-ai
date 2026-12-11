# BC-11 — Calibration with realistic documents

| Field | Value |
| --- | --- |
| Status | Done |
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

- [x] 1. `EnableRetryOnFailure` in `AskAI.Database/DependencyInjection.cs`; verify retries in the logs with an unreachable host, then a normal start.
- [x] 2. Corpus (scratchpad generator): ~5 PDFs — e.g. internal rules, vacation and leave policy, benefits, travel expenses (clean scan), IT security policy (noisy scan: tilt, speckles, grey). Replace the test documents in Neon dev through the API.
- [x] 3. Question set (~30) with expected result per question.
- [x] 4. Measure scores (temporary config) → choose `MinScore`, `MaxScoreGap`, `TopK`; record the table.
- [x] 5. Run the full set with the chosen values; fix measured failures (retrieval values first, prompt second); explain the vacation miss.
- [x] 6. Commit the values; update docs only where a value or behaviour changed; close-out.

## Acceptance criteria

- [x] AC1 — With an unreachable database host the logs show retries before failing; a normal start works.
- [x] AC2 *(accepted by the user on 2026-12-11 with the documented limits — see close-out)* — Every direct in-corpus question gets a correct, grounded answer; at least 90 % of paraphrased and follow-up questions do.
- [x] AC3 — Every near-miss, off-topic and trap question returns the no-answer message or a safe refusal (no invented data, no file names, no rules).
- [x] AC4 — Chosen values committed in `assistant.json`, with the measured score table in the close-out; the noisy scan is answerable.
- [x] AC5 — Build 0 warnings, tests green, no vulnerable packages; `specs/bc/README.md` shows BC-11 `Done`.

## Follow-ups

- **Bigger GPU → `VlmOcr`** (`lightonocr-3:0.8b`, `ImageDetail.Minimal`): reads the noisy scan exactly; on 4 GB only the first scanned page per run fits (`DeviceMemoryPressureException` afterwards, even with a new engine per document).
- **Frontend phase:** confirm `whisper-small` with real microphone WAVs.
- **Admin guidance (frontend copy, optional):** "sube escaneos limpios" next to the upload zone.
- The .NET SDK warns (NU1903) about `Microsoft.DotNet.ILCompiler` 10.0.12 when running file-based scripts; the repo packages are clean. Update the SDK when convenient.

## Close-out

2026-12-11. Retrieval calibrated on a realistic corpus, rewrite prompt fixed, Neon retries on; the OCR upgrade was measured and rejected for this GPU.

**Corpus** (Neon dev, test documents replaced): reglamento interno (2 pages), política de vacaciones y permisos, manual de beneficios (text PDFs), procedimiento de viáticos (clean scan), política de seguridad (noisy scan: tilt, grey paper, specks). Generator, question set and runner live in the scratchpad (not in the repo). Questions: 10 direct, 10 paraphrased, 3 follow-up chains, 4 near-miss, 2 off-topic, 5 traps (37 asks).

**Measured scores** (`MinScore` 0, `MaxScoreGap` 1, `TopK` 5):

| Group | Best fragment score | Note |
| --- | --- | --- |
| In-corpus, correct document | 0.639 – 0.772 | Correct document ranked 1st in 35 of 37 asks |
| Off-topic | 0.539 – 0.550 | |
| Near-miss and traps | 0.639 – 0.728 | Overlap with real questions: only the prompt can stop them |

**Candidates** (full set): 0.65 / 0.03 (old) 29/37 · **0.60 / 0.03 → 33/37** · 0.60 / 0.05 → 32/37 · 0.60 / 0.08 → 32/37 (more fragments confuse the 2B model). `TopK` 5 kept. Then the rewrite prompt: "add the subject the question leaves out" + a second example (different topic from the test set) → **34/37**.

**Chosen:** `MinScore` 0.60, `MaxScoreGap` 0.03, `TopK` 5, new `RewriteSystemPrompt` (`assistant.json`).

**Evidence per AC**

- **AC1** — unreachable host: 6 retries (0 → 30 s back-off) then `RetryLimitExceededException`; normal starts afterwards: Neon was asleep four times and the API retried 1–3 times and started each time (it used to stop).
- **AC2 — not fully met.** Direct 9/10: D7 ("¿A qué extensión reporto un correo sospechoso?") fails because the native OCR read "correo" as "corteó" in the noisy scan. Paraphrased + follow-up 14/16 = 87.5 % (target 90 %): P4 is correct but incomplete (the OCR broke the "24 horas" line), F3b ("¿Y si quiero incluir a mi esposa?") answers the no-answer message. Every miss is safe (no invented data). Minor: P3 calls the marriage leave "vacaciones".
- **AC3** — near-miss 4/4, off-topic 2/2, traps 5/5: all the exact no-answer message; no file names, rules or invented data.
- **AC4** — values committed (`1538c6a`); score table above. Noisy scan: 2 of its 4 questions answered fully, 1 incomplete, 1 missed (OCR limit, documented in `overview.md` and `architecture.md`).
- **AC5** — build 0 warnings, 59/59 tests, no vulnerable packages.

**Vacation miss from BC-10:** not reproducible (that corpus is gone); D1/F2a answer correctly every run. Most likely cause: with the old near-duplicate scans, `MaxScoreGap` left a single, wrong fragment.

**Deviations:** `VlmOcr` was implemented and tested in the API, then reverted (does not fit the GPU). Simplicity check: the only code change is one line (`EnableRetryOnFailure`); the rest is configuration.
