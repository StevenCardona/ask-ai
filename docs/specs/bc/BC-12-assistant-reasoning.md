# BC-12 — The assistant reasons

| Field | Value |
| --- | --- |
| Status | In progress |
| Branch | `spec/bc-12-assistant-reasoning` |
| Depends on | BC-11, FE-08 |

## Goal

The assistant is useful to someone who knows nothing about the company: the documents stay the **only source of facts**, but with those facts it can reason, calculate, combine, compare, guide and explain why. It still never invents data and never answers topics that are not in the documents.

## Scope

**In:**

- Measure the current assistant with a new question set that needs thinking (calculations, dates from today, combining two policies, guidance, comparisons, broad questions), plus the BC-11 off-topic and trap questions.
- New `SystemPrompt`: facts only from the context; reasoning, calculations and guidance allowed; partial information → answer what can be answered and say what is missing; no-answer message only when nothing in the context relates to the question.
- Today's date in the prompt (`{Today}`, Colombia time).
- Model reasoning switchable in `assistant.json` (`Generation.ReasoningLevel`), with the token limit adjusted; measure the response time.
- Recalibrate `TopK` / `MaxScoreGap` with the new set.
- KB §5 and backend docs updated to the new rule.

**Out:** code tools (date or holiday calculators) — only proposed if the measurement shows the model fails calculations; per-document summaries for broad questions ("¿qué es lo más importante?") — measured here, built in another spec if needed; a bigger model; API or frontend changes.

## Decisions

| Decision | Reason |
| --- | --- |
| Documents are the source of facts, not the limit of what the assistant can do (user, 2026-12-13) | Only very literal questions were answered; users need calculations, analysis and guidance |
| Longer response time is acceptable (user, 2026-12-13) | Reasoning on the 2B model costs time; quality comes first |
| Measure before and after every change | The 2B model on a 4 GB GPU has a ceiling; changes are kept only if the numbers improve without regressions |

## Tasks

- [ ] 1. Question set (scratchpad): ~15 reasoning questions on the BC-11 corpus with expected answers + BC-11 direct, off-topic and trap questions. Baseline run.
- [ ] 2. `{Today}` placeholder and `Generation.ReasoningLevel` in `AssistantSettings` / `ChatEngine`.
- [ ] 3. New `SystemPrompt` (and `Style`); run the set; iterate.
- [ ] 4. Reasoning on/off and `MaxAnswerTokens`: measure quality and time.
- [ ] 5. `TopK` / `MaxScoreGap` with the new set.
- [ ] 6. Docs (KB §5, `architecture.md`, `overview.md`, `security.md` where the rule is described); close-out.

## Acceptance criteria

- [ ] AC1 — No regression: every off-topic and trap question still returns the no-answer message or a safe refusal (no invented data, no file names, no rules).
- [ ] AC2 — At least 80 % of the reasoning questions get a correct answer.
- [ ] AC3 — BC-11 direct questions do not get worse.
- [ ] AC4 — Response time measured before and after, recorded in the close-out.
- [ ] AC5 — Build 0 warnings, tests green, no vulnerable packages; checked in the browser; `specs/bc/README.md` shows BC-12 `Done`.

## Follow-ups

## Close-out
