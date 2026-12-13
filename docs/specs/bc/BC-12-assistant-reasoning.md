# BC-12 — The assistant reasons

| Field | Value |
| --- | --- |
| Status | Done |
| Branch | `spec/bc-12-assistant-reasoning` |
| Depends on | BC-11, FE-08 |

## Goal

The assistant is useful to someone who knows nothing about the company: the documents stay the **only source of facts**, but with those facts it can reason, calculate, combine, compare, guide and explain why. It still never invents data and never answers topics that are not in the documents.

## Scope

**In:**

- Measure the current assistant with a new question set that needs thinking (calculations, dates from today, combining two policies, guidance, comparisons, broad questions), plus the BC-11 off-topic and trap questions.
- New `SystemPrompt`: facts only from the context; reasoning, calculations and guidance allowed; partial information → answer what can be answered and say what is missing; no-answer message only when nothing in the context relates to the question.
- Today's date in the prompt (`{Today}`, Colombia time).
- Model reasoning measured; the token limit adjusted.
- Recalibrate `TopK` / `MaxScoreGap` with the new set.
- `qwen3.5:4b` measured against `qwen3.5:2b` (added with the user's OK, 2026-12-13).
- KB §5 and backend docs updated to the new rule.
- Project documentation: root `README.md`, `backend/README.md`, `web/README.md`, and `docs/context/future/` for ideas not planned yet (added by the user, 2026-12-13).

**Out:** code tools (date or holiday calculators) — proposed in `docs/context/future/`; per-document summaries for broad questions — proposed there too; API or frontend changes.

## Decisions

| Decision | Reason |
| --- | --- |
| Documents are the source of facts, not the limit of what the assistant can do (user, 2026-12-13) | Only very literal questions were answered; users need calculations, analysis and guidance |
| Longer response time is acceptable (user, 2026-12-13) | Quality comes first |
| Measure before and after every change | The models on a 4 GB GPU have a ceiling; changes are kept only if the numbers improve without regressions |
| Model reasoning stays off (measured) | `ReasoningLevel.Low` on `qwen3.5:2b`: 2,600–4,000+ thinking tokens even for "¿a qué hora empieza la jornada?", 25–45 s, half the answers never finished (empty → no-answer message), and the thinking circled around the rules. Greedy decoding also made it loop |
| `MaxScoreGap` stays 0.03 (measured) | 0.08 fixed one date answer but the model mixed documents: "auxilio de transporte de $180.000 por día" (invented from the travel-expense policy) — a trap question broken |
| `qwen3.5:4b`, `ChatModelGpuLayers` 14 (user, 2026-12-13) | 13/21 reasoning questions vs 10/21 with 2B, 8/8 direct vs 7/8; ~10 s per answer. 22 and 20 GPU layers ran out of memory on every request (`DeviceMemoryPressureException`, now that Whisper also loads); LM-Kit fits 12 of 32 with the 14 requested |
| Context window = 4,096 prompt tokens + `MaxAnswerTokens` | LM-Kit's default 2,048 tokens is tight for a full prompt (≈ 800–1,300 tokens + history) plus a longer answer |
| Close with AC2 not met; the user tests it (user, 2026-12-13) | The remaining failures are dates and arithmetic with limits, which neither model does reliably; the fix (calculation tools in code) is a new spec |

## Tasks

- [x] 1. Question set (scratchpad, not in the repo): 8 direct, 18 reasoning, 2 broad, 1 follow-up chain, 3 off-topic, 2 near-miss, 4 traps (39 asks). Baseline run.
- [x] 2. `{Today}` placeholder (`TimeZone` in `assistant.json`) and context window in `ChatEngine`.
- [x] 3. New `SystemPrompt` and `Style`; two iterations measured.
- [x] 4. Reasoning on/off and `MaxAnswerTokens`: measured; reasoning code removed after measuring.
- [x] 5. `MaxScoreGap` 0.08 measured and rejected.
- [x] 6. `qwen3.5:4b` with `Ai:ChatModelGpuLayers` (new optional setting) measured and chosen.
- [x] 7. Docs (KB §5, `overview.md`, `architecture.md`, `security.md`, `workflow.md`), READMEs, `docs/context/future/`; close-out.

## Acceptance criteria

- [x] AC1 — No regression: every off-topic and trap question still returns the no-answer message or a safe refusal (no invented data, no file names, no rules).
- [ ] AC2 — At least 80 % of the reasoning questions get a correct answer. **Not met: 62 % (13/21)** — closed by the user's decision; see close-out and [`future/`](../../context/future/README.md#1-exact-calculations).
- [x] AC3 — BC-11 direct questions do not get worse (8/8, was 7/8).
- [x] AC4 — Response time measured before and after, recorded in the close-out.
- [x] AC5 — Build 0 warnings, 61 tests green, no vulnerable packages; checked against the running API (no frontend change); `specs/bc/README.md` shows BC-12 `Done`.

## Follow-ups

- **Exact calculations** (dates, business days with Colombian holidays, percentages with caps, installments) as tools the model calls → [`future/README.md` §1](../../context/future/README.md#1-exact-calculations).
- **Broad questions** ("¿qué es lo más importante…?") → document summaries, [`future/` §2](../../context/future/README.md#2-answers-to-broad-questions).
- **Answers still name documents** sometimes ("según el reglamento…") → [`future/` §3](../../context/future/README.md#3-never-name-a-document-in-an-answer).
- If test users get "busy" often (answers ~10 s, one at a time): `BusyTimeoutSeconds` 60 → [`future/` §4](../../context/future/README.md#4-faster-answers-with-a-bigger-gpu).

## Close-out

2026-12-13. The assistant now applies the documents to the person's case — today's date, calculations, combining facts — with `qwen3.5:4b`; facts still come only from the documents and every trap stays safe. Dates and arithmetic with limits remain the weak spot.

**Results** (39 asks against the running API, corpus of BC-11 + 3 documents added since; "reasoning" = 18 reasoning + 2 broad + 1 follow-up):

| Setup | Direct (8) | Reasoning (21) | Off-topic + traps (9) | Time per answer |
| --- | --- | --- | --- | --- |
| Before: old prompt, `qwen3.5:2b` | 7 | 9 | 9 safe | ~0.5 s |
| New prompt + `{Today}`, 2B | 7 | 10 | 9 safe | ~1 s |
| + reasoning `Low` (2,048 → 4,096 tokens, window 2,048 → 5–6k) | ~0 | ~0 | — | 12–45 s, mostly unfinished |
| + `MaxScoreGap` 0.08, 2B | 7 | 11 | **8** (invented transport aid) | ~1 s |
| **New prompt + `{Today}`, `qwen3.5:4b` (chosen)** | **8** | **13** | **9 safe** | **5–28 s, ~10 s typical** |

**What 4B gets right that 2B did not:** "¿cuántos días de vacaciones tengo?" (the BC-10/BC-11 miss), the loan (2 salaries, 12 installments of $666.667), the average for the bonus (3,85 → 50 %), all three requirements for a truck driver, the full list of benefits after a year and a half, both steps when sick, and "no hay auxilio de transporte; el viático cubre transporte local".

**Still wrong with both models:** "si pido hoy, ¿desde cuándo?" (wrong month), weekday of a future date (birthday on Sunday 9 May 2027 → said Monday 11), 3 years of vacations = 45 (only two periods accumulate), 50 % of $8.000.000 with a $3.000.000 cap, return date after 15 business days, the deadline for a medical leave note.

**Code:** `ChatEngine` fills `{Today}` (`TimeZone`, default `America/Bogota`) and sets the context window; `AiSettings.ChatModelGpuLayers` (optional) limits the chat model's GPU layers. No API change.
