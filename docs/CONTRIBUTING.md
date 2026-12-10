# Contributing

## One branch, one PR

- `main` is the only branch. Every change is a pull request to `main`.
- A PR must be green on CI: build + test + verify + smoke.
- A PR that changes gameplay must update `docs/PROTOCOL.md` (if the wire
  format changes) and `docs/DECISIONS.md` (if it changes a decision).
- A PR that adds a dependency must add an ADR to `docs/DECISIONS.md`
  explaining why the dependency is needed and what would replace it.

## Before you push

```bash
dotnet test ArenaStrike.sln -c Release
bash tools/verify-repo.sh
bash tools/smoke-test.sh
```

If any of these fail, the PR will fail. Fix it locally first.

## Code rules

- **Core** (`src/ArenaStrike.Core`): netstandard2.0, C# 9, zero
  dependencies, integers only, no wall clock, no RNG with hidden state.
  If you are unsure whether a construct is C# 9, do not use it.
  If you are unsure whether a type is in netstandard2.0, do not use it.
- **Server**: no gameplay logic outside Core. The server owns sockets,
  channels, and the tick loop. Nothing else.
- **Client**: no gameplay authority. The client predicts, interpolates,
  and renders. Nothing else.
- **No new dependencies** without an ADR. "I need a package for X" is
  a design discussion, not a `dotnet add package` command.
- **No secrets** in code, docs, tests, or commit messages. Ever.

## Security reports

Do not file security issues as public GitHub issues. Contact the
maintainer privately with: what you found, how to reproduce it (without
exploiting it), and what you think the impact is. Do not paste secrets
into the report. See `docs/SECURITY.md` for the threat model.
