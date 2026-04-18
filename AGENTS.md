# AGENTS.md

Guidance for AI coding agents working in this repository.

## Project Snapshot
- `gsprout` is a .NET 9 CLI for creating and removing Git worktrees.
- Entry point and command routing: `Program.cs`.
- Git process wrapper and repository helpers: `Git.cs`.
- Interactive create flow: `CreateCommand.cs`.
- Interactive remove flow: `RemoveCommand.cs`.

For end-user behavior and publish examples, see [README.md](README.md).

## Build, Run, and Publish
- Build: `dotnet build`
- Run locally: `dotnet run --` (no args) or `dotnet run -- remove <branch>`
- Main publish command used in this repo (Windows x64):
  - `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`

Linux and macOS publish variants are documented in [README.md](README.md).

## Implementation Conventions
- Keep command handlers returning exit codes (`int`) and writing failures to `Console.Error`.
- Reuse `Git.Run(...)` for git invocations; avoid ad-hoc process execution in command files.
- Preserve existing branch/worktree behavior:
  - Existing local branch -> checkout in new worktree.
  - Existing remote branch -> create tracking branch from `origin/<branch>`.
  - New branch -> derive from selected base branch.
- Keep changes small and focused; this is a compact CLI codebase.

## Validation Checklist
- Run `dotnet build` after edits.
- For command-flow changes, manually test:
  - `dotnet run --` and follow prompts.
  - `dotnet run -- remove <branch>` with and without uncommitted changes.
- If publish-related code/config changes are made, re-run the publish command above.

## Pitfalls
- Commands must run inside a git repository (`Git.RequireRepoRoot()` enforces this).
- `git` must be available in `PATH`.
- Worktree parsing depends on `git worktree list --porcelain` output format in `Git.ListWorktrees()`.
