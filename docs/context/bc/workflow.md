# BC — Workflow

Backend specifics. General process (branches, Definition of Done, golden rule) lives in [`AGENTS.md`](../../../AGENTS.md) — not repeated here.

---

## Adding a use case

1. `AskAI.Application/<Context>/UseCases/<Name>/` → `<Name>UseCase.cs`, plus `<Name>Input.cs` / `<Name>Output.cs` only when needed. Register it in `Application/DependencyInjection.cs`.
2. Helper used only there → same folder. Used by 2+ use cases → `Application/Shared/Helpers/`.
3. Add a method to `AskAI.WebApi/<Context>/<Context>Controller.cs` (verb + route + authorization attributes) that calls the use case and returns `FromResult(...)`. `app.MapControllers()` picks it up — nothing to register.
4. Test the rules that matter in `tests/AskAI.Application.Tests/<Context>/`.
5. Try it in Scalar.

## Backend practices

- Domain facts only from the [KB](../knowledge-base/askai.md); never invent limits, statuses or messages.
- LM-Kit code lives in `AskAI.Infrastructure`; use cases call it, controllers never do.
- One background worker for ingestion; re-queue unfinished documents on startup.
- Full chat answers, no token streaming.

## Congruence checklist (before closing a spec)

- [ ] Folders follow `<Context>/` + `Shared/` in every project
- [ ] Limits and statuses match the KB
- [ ] Below `MinScore` → exact `NoAnswerMessage`
- [ ] Admin-only on documents and users
- [ ] SSE steps match the contract in [`architecture.md`](./architecture.md)
