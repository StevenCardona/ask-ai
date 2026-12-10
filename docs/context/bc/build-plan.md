# BC — Build plan

One spec = one branch = one merge into `dev`. Next spec starts only after the previous one is merged. Specs: [`specs/bc/`](../../specs/bc/README.md).

| # | Spec | Outcome |
| --- | --- | --- |
| 1 | BC-01 Backend foundation | Solution with 5 projects runs; Neon connected; Serilog, Scalar, `/health` |
| 2 | BC-02 Domain model & database | Entities, EF mappings, first migration on Neon, admin seed |
| 3 | BC-03 Auth & users | Cookie login, `me`, users admin — sets the use case pattern |
| 4 | BC-04 Documents storage API | Upload / list / delete PDFs (disk + DB), no AI yet |
| 5 | BC-05 LM-Kit foundation & spikes | Models load; vector delete + OCR questions answered |
| 6 | BC-06 Upload and index | Upload = index in one step, one by one, all or nothing, SSE progress |
| 7 | BC-07 Chat RAG & SSE | Grounded answers over SSE; history |
| 8 | BC-08 Security baseline (OWASP) | Rate limits, lockout, security headers, upload hardening, access-control tests |
| 9 | BC-09 Audio transcription | Audio → text |
| 10 | BC-10 Hardening & calibration | Calibrated `MinScore`, model choice, trap questions |

Specs 1–4 have no AI; 5–7, 9 and 10 are the LM-Kit track; 8 is security.

After BC: hand off the API to [`../frontend/build-plan.md`](../frontend/build-plan.md). If answers are weak, fix RAG in BC first.
