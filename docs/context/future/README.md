# Future — ideas not planned yet

Ideas we may think through, plan and build later. Nothing here is approved: an idea becomes work only when the user agrees, and then it becomes a spec in [`../../specs/`](../../specs/README.md) (one spec = one branch).

How to use this folder:

- **New idea** → add a row to the table and a short section below (problem, proposal, size, origin). Keep it to a few lines.
- **Idea that grows** (options, measurements, a design) → move it to its own file here, `<slug>.md`, and link it from the table.
- **Idea approved** → write the spec, set the status here to `Spec <ID>`; when the spec is done, remove the idea from this file.
- **Idea rejected** → remove it, or keep one line with the reason if it will come back.

| # | Idea | Area | Size | Status |
| --- | --- | --- | --- | --- |
| 1 | [Exact calculations (dates and math in code)](#1-exact-calculations) | Assistant | M | Idea — recommended next |
| 2 | [Answers to broad questions](#2-answers-to-broad-questions) | Assistant | M | Idea |
| 3 | [Never name a document in an answer](#3-never-name-a-document-in-an-answer) | Assistant | S | Idea |
| 4 | [Faster answers with a bigger GPU](#4-faster-answers-with-a-bigger-gpu) | Infrastructure | S (config) | Waiting for hardware |
| 5 | [Vision OCR for noisy scans](#5-vision-ocr-for-noisy-scans) | Documents | S | Waiting for hardware |
| 6 | [Show the sources of an answer](#6-show-the-sources-of-an-answer) | Chat | M | Idea |
| 7 | [Confirm the dictation model with a real microphone](#7-confirm-the-dictation-model) | Audio | S | Open check |
| 8 | [Deployment](#8-deployment) | Infrastructure | L | Not planned |
| 9 | [Small maintenance](#9-small-maintenance) | Tooling | S | When convenient |

Sizes: **S** = part of a session · **M** = one spec of 1–3 sessions · **L** = several specs.

---

## 1. Exact calculations

**Problem.** Since BC-12 the assistant reasons with the documents, but the model gets dates and arithmetic with limits wrong (13 of 21 reasoning questions right): "si pido vacaciones hoy, ¿desde cuándo?" gave the wrong month; a birthday on a Sunday moved to the wrong Monday; 50 % of $8.000.000 with a $3.000.000 cap gave $4.000.000; 3 years of vacations gave 45 days although only two periods accumulate.

**Proposal.** Small calculation tools written in C# that the model calls through LM-Kit function calling (`ToolInvocation`): add calendar days or business days to a date (with Colombian holidays — they follow fixed rules by law, including the Monday moves), weekday of a date, days between dates, and basic math (percentage, cap, division into installments). The model decides what to calculate from the documents; the code guarantees the result. Measure again with the BC-12 question set (target: 80 %).

**Open points.** Spike first: how reliably `qwen3.5:4b` calls tools; extra time per answer; holidays in code vs a holiday calendar uploaded as a document.

**Origin.** BC-12 close-out.

## 2. Answers to broad questions

**Problem.** "¿Qué es lo más importante que debo saber como empleado nuevo?" or "resume la política X" only see the few fragments most similar to the question, so the answer covers one topic and misses the rest.

**Proposal.** Generate a short summary of each document when it is uploaded (stored with the document) and, for broad questions, answer from the summaries instead of the fragments. Needs a migration, one more step in the upload and a way to tell broad questions apart.

**Origin.** BC-12 (question B1).

## 3. Never name a document in an answer

**Problem.** Answers sometimes say "según el reglamento interno…", "el documento indica…" or "según el manual de beneficios de Andina Logística". The KB forbids naming documents; the output guard only catches stored file names.

**Proposal.** Tighten the prompt with an example, or extend `AnswerGuard` with the document titles (first line of each PDF) — measure which one works without false positives.

**Origin.** FE-08 follow-up, seen again in BC-12.

## 4. Faster answers with a bigger GPU

**Problem.** `qwen3.5:4b` does not fit in the 4 GB GPU next to the other models, so about 20 of its 32 layers run on the CPU: answers take 5–28 s, and a second question at the same time may get "busy" after 30 s.

**Proposal.** With 8 GB or more: `ChatModelGpuLayers` empty (all layers on the GPU) — config only. Until then, consider `BusyTimeoutSeconds` 60 if test users see "busy" often.

**Origin.** BC-12.

## 5. Vision OCR for noisy scans

**Problem.** The native OCR misreads photocopies and grey paper, so some answers from those scans are missed.

**Proposal.** `VlmOcr` with `lightonocr-3:0.8b` (`ImageDetail.Minimal`) reads them exactly, but on 4 GB only the first scanned page fits. Needs a bigger GPU. Meanwhile, optional copy next to the upload zone: "sube escaneos limpios".

**Origin.** BC-11.

## 6. Show the sources of an answer

**Problem.** Users cannot check where an answer comes from.

**Proposal.** The API already returns `sources` when `ShowSources` is on. Needs a product decision (the KB says answers never mention documents), then a small frontend piece (document name + page, link for admins).

**Origin.** KB §5, frontend overview (out of scope v0.1).

## 7. Confirm the dictation model

**Problem.** `whisper-small` was only tested with recorded and synthetic voices; the synthetic Windows voice came out garbled.

**Proposal.** Dictate 10–20 real phrases with a real microphone (noise, accents); if many are wrong, try `whisper-large-turbo3`.

**Origin.** BC-09, FE-06 (AC4 still open).

## 8. Deployment

**Proposal.** Hosting with a GPU, reverse proxy with TLS, `ForwardedHeaders` so rate limits see the real IP, `Cors:AllowedOrigins` if the frontend is served from another origin, a production Neon branch, backups of `data/`.

**Origin.** BC-08, overview "not planned yet".

## 9. Small maintenance

- Update the global `dotnet-ef` tool to the EF runtime version (`dotnet tool update -g dotnet-ef`) — BC-02.
- Update the .NET SDK (NU1903 warning on `Microsoft.DotNet.ILCompiler` when running file-based scripts) — BC-11.
- A question asked while a scan with the same content was being indexed got the no-answer message — check the read/write order of the document index — FE-08.
