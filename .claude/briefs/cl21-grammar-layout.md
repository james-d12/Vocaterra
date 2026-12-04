You are doing CL21 (core milestone M113) for the Vocaterra repository (C#, .NET 10): the content tool's `grammar` command takes
`--layout`. Read `CLAUDE.md` first, then the M113 row of `docs/nlp/implementation-plan.md`, the CL21 row of
`docs/game/content-layers-plan.md`, ADR `docs/nlp/adr/0013-bundle-source-and-layout.md`, and the CL11 entry of `docs/game/findings.md`
(which found the gap).

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl21, on your branch `CL21-grammar-layout` (cut from
`feature/content-layers`). Commit with the prefix `CL21 (M113): `. Never push; never merge `feature/content-layers` or `main`. Leave the
worktree on your branch, clean. Another agent (CLm1b) fixes a fuzz-suite harness in another worktree at the same time; do not touch
`tests/Vocaterra.Nlp.Fuzzing.Tests`.

Resources: every dotnet restore, build, test, format and run, and scripts/content.sh, through scripts/limited.sh (builds `-m:4`, tests
`-m:2`); scripts/test.sh calls it itself. One heavy command at a time; for a long one use the Bash tool's `run_in_background: true` and
wait for its notification, never poll with sleep or pgrep loops. Prefix dotnet with `PATH="$HOME/.dotnet:$PATH"
DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`. The sandbox refuses command lines holding the words `eval` or `hash`: put such a command
in a wrapper script under /tmp/claude-1000/.

The work, in `tools/Vocaterra.Nlp.ContentBuilder` (`Program.cs`, `GrammarCommand`):
1. `grammar <bundleDir> ... [--layout <file>]`, read the way `validate` and `hash` already read it (find how they build a
   `LayoutSource`, ADR 0013, and reuse that path; do not copy it). Without `--layout`, behaviour is unchanged. Where `grammar` writes
   or reads files beside the bundle (`<bundle's folder>/grammar/<name>-cache.json`, the waivers), say in the help text which folder that
   is with a layout, and keep it the same folder the directory form uses for the same content.
2. The help text lists `--layout` for `grammar`.
3. Tests (beside the existing ContentBuilder `grammar` tests, offline, with the stub server they use): `grammar` on a small layout gives
   the same report as on the same files as a folder, and a problem names the physical file.
4. Fix `src/Vocaterra.Nlp/Content/AgentShorthand.cs`'s class summary: it names an `npc` key the loader refuses (handover note); make
   it describe what the loader accepts.
5. If `docs/nlp/api.md` or a ContentBuilder doc lists the commands' options, update it. Do not edit the plans, findings or registers.

Checks: Release build with `-warnaserror`, `scripts/test.sh full` (in the background), `dotnet format Vocaterra.sln
--verify-no-changes`, the offline grammar replay as the gate runs it (`scripts/merge-gate.sh` shows the command), and one manual run:
`grammar` with `--offline` on `content/game-v1` with and without a layout that maps it whole; the reports must match.

Report, one page: the change, the tests, the checks' counts, and notes for `README.md` or `docs/game/running.md` if any (in the report,
not in those files).

Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>
