# BC — Workflow

Backend specifics. General process (branches, Definition of Done, golden rule) lives in [`AGENTS.md`](../../../AGENTS.md) — not repeated here.

---

## Adding a use case and its endpoint

1. **Use case** — `AskAI.Application/<Context>/UseCases/<Name>/<Name>UseCase.cs`, plus `<Name>Input.cs` / `<Name>Output.cs` only when needed. It receives the acting user's id (`actorId`) and returns `Result` / `Result<T>`; expected failures are `Error.Validation(...)`, `Error.NotFound(...)`… with a stable `code` (`context.reason`) and a Spanish message ready to show. Register it in `Application/DependencyInjection.cs`.
2. **Helpers** — used only there → same folder. Used by 2+ use cases → `Application/Shared/Helpers/`.
3. **Endpoint** — a method in `AskAI.WebApi/<Context>/<Context>Controller.cs`: verb + route, a one-line `/// <summary>` (it becomes the description in Scalar), and authorization (every route needs a session by default; add `[Authorize(Policy = CookieAuth.AdminPolicy)]` for admin, `[AllowAnonymous]` only with a reason). It calls the use case with `CurrentUserId` and returns `FromResult(...)`. No business rules in the controller.
4. **Security** — check [`security.md`](./security.md): if the route uses the GPU or can be abused, add a rate-limit policy (`RateLimiting` + `RateLimits` config); if it receives files, add its body limit in `ApiSecurity`; never log user text without `SensitiveData.ForLog` (or emails without `MaskEmail`).
5. **GPU work** — goes through `GpuLock`. New LM-Kit code lives in `AskAI.Infrastructure`; give it an interface only if a use case must be tested without a GPU.
6. **Tests** — the rules that matter in `tests/AskAI.Tests/<Context>/` (InMemory `TestDb`, fakes from `Shared/`).
7. **Contract** — add the endpoint, its fields, rules and error codes to [`api-reference.md`](./api-reference.md); try it in Scalar.

## Practical tips

- Run the API with `dotnet run --project backend/src/AskAI.WebApi` (opens Scalar). For scripts use `--no-launch-profile` with `ASPNETCORE_ENVIRONMENT=Development` and `ASPNETCORE_URLS=http://localhost:5146`.
- **Neon cold start:** the first connection after a pause fails with "Host desconocido"; the API retries (BC-11) and starts once Neon wakes up. The errors in the log during those seconds are expected.
- **Windows + curl:** send JSON with accents from a UTF-8 file (`--data-binary @body.json`); inline arguments get re-encoded.
- The API running locks the build output: stop it before `dotnet build`.
- Login is limited to 5 attempts per minute per IP — test scripts that log in often will hit `429`.

## Congruence checklist (before closing a spec)

- [ ] Folders follow `<Context>/` + `Shared/` in every project
- [ ] Limits, messages and rules match the KB
- [ ] Nothing matches → exact `NoAnswerMessage`
- [ ] Admin-only on documents and users; conversations filtered by owner
- [ ] `api-reference.md` matches the code (routes, fields, codes, SSE events)
