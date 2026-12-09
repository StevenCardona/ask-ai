# Specs

What to build, in order. **One spec = one branch = one merge into `dev`.** Process: [`../../AGENTS.md`](../../AGENTS.md) §5.

| Phase | Index | Context |
| --- | --- | --- |
| Backend core | [`bc/`](./bc/README.md) | [`../context/bc/`](../context/bc/overview.md) |
| Frontend | [`frontend/`](./frontend/README.md) | [`../context/frontend/`](../context/frontend/overview.md) |

New spec → copy [`_template.md`](./_template.md), name it `<PHASE>-<NN>-<slug>.md`, add it to the phase index.

## Sizing rule

A spec is the right size when:

- It delivers **one verifiable outcome** a human can check (run, call, see) in one sitting.
- It fits roughly **1–3 working sessions** and **one reviewable merge**.
- It does **not** mix a new technical risk (spike, new external system) with lots of feature work — risk first, features after.
- Too big? Split by outcome, not by layer. Too small (one endpoint, one class)? It is a task inside a spec.
