You are doing CLm2 for the Vocaterra repository (C#, .NET 10): renumber the content-layers series' core milestones a second time,
then merge `origin/main` into the series' branch again. CLm1 did the same this morning: its brief, `.claude/briefs/clm1-main-merge.md`,
and its entry in `docs/game/findings.md` show how; follow the same method. The language core is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the
Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and tools/Vocaterra.SpeechRender.
Read `CLAUDE.md` first, then `docs/game/content-layers-plan.md` (sections 4 and 6) and the CL entries of `docs/game/findings.md` (CL01 to
CL21) so you know what this branch changed.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/clm2, already on your branch `CLm2-main-merge` (cut from
`feature/content-layers`). Commit often with the prefix `CLm2: `. Do not push your branch; it stays local and the orchestrator's gate
merges it. Never push or merge `feature/content-layers` or `main`. Leave the worktree on your branch, clean, when you finish.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call, through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4`; tests with
`-m:2`). scripts/test.sh, scripts/content-loop.sh and scripts/rehash-bundle.sh call it themselves: run them directly. Never start two
heavy commands at once (no `&`, no background builds, no parallel test runs). Waiting: run a long command with the Bash tool's
`run_in_background: true`, end your turn and wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`.
Prefix dotnet with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`. The sandbox refuses command lines holding
the words `eval` or `hash`: put such a command in a wrapper script under /tmp/claude-1000/ and run the wrapper. Another session works on
`feature/lessons` in other worktrees; leave every other worktree alone.

## Part 1: renumber (one commit, before the merge)

`main` has now taken M109 and M110 (PR #90, the Z series' fuzz fixes). The owner decided (D-game-41, last paragraph) that the series'
core milestones move to a block of their own: M109 → M120 (agent shorthand, CL02), M110 → M121 (defaults, CL03), M111 → M122 (optional
effects file, CL06), M112 → M123 (bundle source, CL10), M113 → M124 (`grammar --layout`, CL21). M120 to M139 are reserved for the series.

1. `git grep -nE '\bM1(09|1[0-3])\b'` on your branch before merging: every hit names a CL milestone (main's M109 and M110 are not on this
   branch yet). Read each hit's context to confirm; report any that does not fit.
2. Replace them whole-word in `src/`, `tests/`, `tools/`, `scripts/`, `content/` (schemas and notes; nothing hashed should hold one),
   `docs/` and `README.md`; ranges such as "M109 to M112" become "M120 to M123". Phrases like "M102 to M108 are the Z series'" become
   "M102 to M119 are the other series'; M120 to M139 are this series'". **Leave alone:** `docs/game/decisions.md` (done by the
   orchestrator), everything under `docs/handovers/`, `.claude/`, any `.docx`, git history, and the CLm1 rows of
   `docs/game/content-layers-plan.md` and `docs/game/implementation-plan.md` (they record the first renumber, "M105 to M108 → M109 to
   M112"; append " (now M120 to M123)" to them instead), and the CLm2 row itself (it names both numberings).
3. Afterwards the grep lists only the excluded paths. Build (Release, warnings as errors), `scripts/test.sh fast`, the doc-link test,
   then commit (`CLm2: the series' core milestones renumbered M109 to M113 → M120 to M124`).

## Part 2: merge `origin/main`

`git fetch origin` and `git merge origin/main` (it was `11fc67d2`: PR #90, 71 commits: Z09, Z10 and Z11's lessons, core M109 and M110).
A trial merge conflicted in 11 files: `content/game-v1/game/objectives/axe-handle.json`, `fruit-for-mar.json`, `oven-wood.json`,
`content/game-v1/manifest.json`, `content/speech-index.json`, `docs/game/findings.md`, `docs/handovers/README.md`, `docs/nlp/findings.md`,
`docs/nlp/implementation-plan.md`, `tests/Vocaterra.Game.Core.Tests/Fixtures/save-v14.json`,
`tests/Vocaterra.Nlp.Fuzzing.Tests/ContentSchemaFuzzTests.cs`.

Resolve as CLm1 did (its brief's Part 2 rules hold: documents keep both sides, main's M109 and M110 rows and this branch's M120 to M124
rows all in number order; content keeps main's text in this branch's form; `manifest.json` either side then rehash; `speech-index.json`
main's entries in camelCase keys; the save fixture's `stateDigest` set to what the merged files give). Also:
- **`ContentSchemaFuzzTests.cs` and `KnownTolerances`:** main's M110 documents the removal of M106's optional `negated` as a tolerance
  (O15); this branch's CL02 to CL04 changed the same oracles. Keep both sides' meaning; never weaken an oracle. Run the whole fuzz suite
  once (`scripts/limited.sh dotnet test tests/Vocaterra.Nlp.Fuzzing.Tests -c Release -m:2`, about 10 minutes; the gate does not run
  it, CI does), and the seeds named in main's M109 and M110 rows.
- **The meaning checks of CLm1's brief** again: CL06's prose script on main's new content (`--check` clean after), no `generated_by` or
  `effects/effects.json` from main, anything main added to a core format carried by the shorthand (`AgentShorthand.Convert`) and the
  schemas (`content/schema/core/`, `CoreSchemaTests`), new code through the content locator, CL05's authoring expected outputs
  re-recorded only for main's content in a commit of their own.

Then rehash (`scripts/rehash-bundle.sh` from a wrapper script), `scripts/content-loop.sh --tier full` once, the goldens re-recorded only
if the merge moved them (own commit), `scripts/test.sh full`, format, the content gate (lint as in `CLAUDE.md`, and `validate`),
`scripts/prerender-speech.sh --check` (through limited.sh) and the doc-link test.

## Report (one page)

The renumber: how many hits and files, and any hit that did not fit. The merge: how each conflict was resolved; what the meaning checks
found and changed (the `negated` condition in the shorthand and schemas, the fuzz tolerances, the prose move, paths the guard flagged); the new content hash;
whether the goldens, the authoring expected files and the save digest moved; `prerender-speech.sh --check`'s counts; the fuzz suite's count; the last
`scripts/test.sh full` count (the branch's last gate had 16,833 passed); anything left for the
orchestrator. Notes for `README.md`, `docs/game/running.md` or `docs/game/architecture.md`, if any, go in the report, not in those files.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
