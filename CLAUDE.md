# CLAUDE.md

@AGENTS.md

## Claude Code specifics

- **Golden rule first (AGENTS.md §1):** simple, clean, professional. Never add files, abstractions, packages or features that were not asked for — propose them instead.
- When starting a spec: read AGENTS.md §3, then show a short plan (tasks + files to create) and wait for the user's OK.
- Before merging into `dev`: show what was done and the acceptance evidence, and ask.
- Reply to the user in Spanish; code, specs, commits and docs in English (the KB stays in Spanish).
- Verify against the running API, not only tests: run it in the background (`--no-launch-profile`, see `docs/context/bc/workflow.md`), stop it before building. Test scripts and temporary files go in the scratchpad, never in the repo.
- Scripts read credentials from `.env`; never print, echo or commit them.
