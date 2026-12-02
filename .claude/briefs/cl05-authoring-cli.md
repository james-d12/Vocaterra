You are implementing CL05, the authoring library and its read-only CLI, for the Vocaterra repository (C#, .NET 10). The language core is
the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is
Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's
work is in the game: a new tool project and its tests, plus scripts/content.sh.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl05, already on your branch `CL05-authoring-cli` (cut from
`feature/content-layers` at `6261d7a1`). Commit after each item that builds and passes its tests, with the prefix `CL05: `. Do not push
your branch: it stays local and the gate merges it from there. Never push or merge `feature/content-layers` or `main`. When you finish,
leave the worktree on your branch, clean.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call, through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh and scripts/content-loop.sh call it themselves: run them directly. Never start two heavy commands at once (no `&`, no
background builds, no parallel test runs). Waiting: run a long command with the Bash tool's `run_in_background: true`, end your turn and
wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &` (a hook refuses them). While iterating run
`scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project <test project> --filter ...`); merge
`feature/content-layers` into your branch before your one full run, then run `scripts/test.sh full` once and report only after it has
finished. Exit 137 or 143 means a memory cap killed it (other agents and sessions build at the same time; limited.sh queues you): run it
again when the machine is quieter, lower the parallelism, never work around the cap.

Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may reject
a bare `export`, and it refuses a command line containing the words `eval` or `hash`: for `scripts/content.sh hash`,
`scripts/rehash-bundle.sh` or a CLI `eval` run, write a small wrapper script outside the repository, for example in /tmp, and run that).
Model-gated tests need VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models.

General rules: never create or edit anything under .github/workflows/; do not edit either implementation-plan.md, either decisions.md, or
the shared notes README.md, docs/game/running.md and docs/game/architecture.md (give their text in your report); no System.Random and no
clock in the evaluation path; a regression check is a C# test, never a script with text baselines. Do not commit bin/, obj/ or artifacts/.
Two other agents work on other CL milestones in their own worktrees at the same time (CL03 the core's dialogue and answer defaults, CL05
the authoring CLI, CL06 housekeeping); stay inside your own milestone.

Read first: CLAUDE.md; docs/game/content-layers-plan.md sections 1, 3, 4 (rows CL05, CL17 and CL18), 4.2 (CL05's guard) and 4.3
("CL05, one entry point"); docs/game/content-plan.md section 3.8 ("The authoring CLI (C10)": its specification, which CL05 and CL17 take
over; CL05 builds only the read-only part); docs/research/2026-11-04-vocaterra-studio-plan.md section 4 (the Studio's ideas: the
library CL05 starts is the one the Studio, CL18, will use); docs/game/architecture.md (what may depend on what); docs/nlp/api.md (the
loaded bundle; `AgentShorthand` for the agents' modules); scripts/README.md and scripts/content.sh; then
src/Vocaterra.Game.Core/Content/GameContentPaths.cs and GameFiles.cs (CL01's locator and host-file table: use them, never spell a path;
the guard test `ContentPathGuardTests` refuses a literal bundle path), GameData and GameDataValidator, src/Vocaterra.Game.Core/Npc/NpcService.cs
(its constructor at line ~240), and how the host's `--transcript` run sets its fixed time and seed (src/Vocaterra.Host). Read sections,
never whole long files.

Why: adding or changing an NPC or a lesson touches about a dozen places in nine or more files, and there is no tool to see what an id
touches, what an NPC's state machine looks like, or what a lesson reads like as a script. This milestone builds the library and five
read-only commands; CL17 (later) adds the writing commands on the same library, and CL18 the Studio.

Deliverables:
1. **The library**, a class library `tools/Vocaterra.Authoring` (or `Vocaterra.Authoring` plus `Vocaterra.Authoring.Cli` if that keeps
   the library free of console code: decide, and say why), referencing Vocaterra.Game.Core and the Spanish pack, no engine package. It
   loads a workspace (the bundle through `GameContentPaths`, `GameData`, the locale) and gives: the validator's problems, an id index (every
   id of every kind and where it is defined and used: file, JSON path), an NPC's state graph, and a lesson's script. Everything it returns
   is plain data, so the CLI and later the Studio render it.
2. **The CLI**, with the commands, all read-only:
   - `check [--watch]`: the core's load and the game's validator, problems as `file: message`; `--watch` re-runs on a change under the
     content folder (a file watcher; this is a tool, not the evaluation path), exiting on Ctrl+C.
   - `refs <id>`: where the id is defined and every use, grouped by kind, with file and JSON path; an unknown id lists close matches.
   - `graph <npc> [--format mermaid|text]`: the agent's states and transitions (label: the intent or host event, and the pools said),
     Mermaid by default, so it renders on GitHub.
   - `talk <npc> [--script <file>]`: a REPL on `NpcService` with the fixed time and world seed a `--transcript` run uses; each line typed
     prints the verdict, the NPC's reply, its English gloss and the state change; `/event <name>` fires a host event, `/state` prints the
     state, `/quit` leaves. `--script` reads the lines from a file and is what the tests use.
   - `lesson <id>`: the lesson as a script a person can review: each step, its prompt, the accepted answers, the lines spoken and the
     English text.
3. **One entry point:** `scripts/content.sh author <command> ...` runs the CLI (through limited.sh, like the other verbs); the core's
   verbs keep going to ContentBuilder as today. Update scripts/README.md and add a short section to content/README.md ("Tools") naming
   the commands (content/README.md is a document; it is outside the bundle and its hash).
4. **Tests**, a new project `tests/Vocaterra.Authoring.Tests` added to Vocaterra.sln: each command's output on the real bundle checked by
   C# tests (expected-output files kept in the test project are fine; give them a way to be re-recorded like the core's goldens,
   `VOCATERRA_RECORD_GOLDEN=1`), `talk --script` replaying a fixed transcript (a greeting, a purchase, a host event), `refs` on an id used
   in several kinds of file, `graph` for one NPC, `lesson` for one lesson, and `check` finding a problem in a damaged temporary copy (the
   test support has helpers for temporary bundle copies). Mark any test that starts a process or takes more than a few seconds alone with
   `[Trait(TestSpeed.Trait, TestSpeed.Slow)]`.
5. Say in your report whether the merge gate's licence scan should cover the new project (the gate scans named projects; you may not edit
   scripts/merge-gate.sh: give the line), and whether CI picks up the new test project with no change (it builds the solution).

Rules: a game milestone edits only the game projects and tools, their tests, content/README.md, scripts and docs/game/ and takes the core
as it is (a missing core call stops that part: report it; do not copy core source or edit a Vocaterra.Nlp project or docs/nlp/). No
file under content/game-v1 changes: the CLI is read-only. Engine code only in src/Vocaterra.Game (the tool references no MonoGame
package). Packages only from nuget.org and with a licence the licence scan accepts; prefer none.

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (15,385 passed at the last gate; report your count and the new tests); `scripts/limited.sh dotnet format
Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes; and each command run once through
`scripts/content.sh author ...` with its output in the report (shortened: at most 15 lines each). `git status` shows nothing under
content/game-v1.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; the projects and their public API in a few lines; each command's sample output; test
counts; core gaps found (what call, why); bugs found and fixed; known-not-fixed with reasoning; files touched outside the milestone's
area; the licence-scan line for the gate; the text for README.md or docs/game/architecture.md if they need it; anything left undone and
why.
