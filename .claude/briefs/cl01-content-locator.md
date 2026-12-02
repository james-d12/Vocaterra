You are implementing CL01, one content locator, for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp,
the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core (the engine-free
logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in the game projects, the
shared test sources under tests/ and the scripts. It moves no file and changes no behaviour.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl01, already on your branch `CL01-content-locator` (cut from
`feature/content-layers` at `ae05186a`). Commit after each item that builds and passes its tests, with the prefix `CL01: `. Do not push
your branch: it stays local and the gate merges it from there. Never push or merge `feature/content-layers` or `main`. When you finish,
leave the worktree on your branch, clean.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call, through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh and scripts/content-loop.sh call it themselves: run them directly. Never start two heavy commands at once (no `&`, no
background builds, no parallel test runs). Waiting: run a long command with the Bash tool's `run_in_background: true`, end your turn and
wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`. While iterating run `scripts/test.sh fast` plus
the test classes you touch (`scripts/test.sh project <test project> --filter ...`); merge `feature/content-layers` into your branch before
your one full run, then run `scripts/test.sh full` once and report only after it has finished. Exit 137 means the cap killed it: lower the
parallelism, do not work around the cap. Another session's agent may be building at the same time; limited.sh queues you.

Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may reject
a bare `export`, and it refuses a command line containing the words `eval` or `hash`: for `scripts/content.sh hash` use a wrapper script
outside the repository; you should not need it, since no content changes). Model-gated tests need
VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models.

Read first: CLAUDE.md; docs/game/content-layers-plan.md sections 2, 3 and 4 (the rows CL01, CL11 and CL12, and section 4.2's CL01
guard); docs/game/architecture.md (what may depend on what); scripts/README.md; then the files below. Read sections, never whole long
files.

Why: `content/game-v1` will move into layers (CL12: `content/game/`, `content/languages/es/`, `content/locales/en/`). Before that, every
place that spells the bundle's path, or a path beside it, must ask one locator, so that the move changes one table and not a hundred files.
Where the path is spelled today:
- The game: `src/Vocaterra.Game.Core/Session/GameBundle.cs` (`RelativeDirectory`, `DirectoryVariable` = `VOCATERRA_CONTENT_DIR`,
  `Locate`); `src/Vocaterra.Host/HostOptions.cs:16` (`DefaultContentDirectory`) and `src/Vocaterra.Host/Program.cs:48`;
  `LocaleBundle.DirectoryBeside` (`src/Vocaterra.Game.Core/Content/LocaleBundle.cs:59`); about 23 loaders in Vocaterra.Game.Core, each
  with its own path constant (`grep -rn 'RelativePath\s*=' src/Vocaterra.Game.Core`); tools/Vocaterra.SpeechRender's default paths
  (`Program.cs`, around line 47); `src/Vocaterra.Host/GrammarStringsExtractor.cs` (PHRASES.md, speech-index.json, grammar/).
- The core's tests: `tests/Shared/GameBundleLocator.cs`, linked into four core test projects. It walks up to `content/game-v1` and ignores
  `VOCATERRA_CONTENT_DIR`.
- The game's tests: `tests/Vocaterra.Game.Core.Tests/TestSupport/Repo.cs`, `tests/Vocaterra.Host.Tests/GameContent.cs`, private
  `RepositoryRoot()` helpers in several test files, and 44 test files that spell the path themselves
  (`grep -rln '"content/game-v1"\|"game-v1"\|"content", "game-v1"' tests --include=*.cs`).
- The scripts: content-loop.sh, compare-runs.py, content.sh, rehash-bundle.sh, merge-gate.sh, playtest-build.sh, prerender-speech.sh
  (`grep -n game-v1 scripts/*`).

Rules: the game projects must not be referenced by the core, and the core's tests cannot reference Vocaterra.Game.Core: keep one locator
for the game (in Vocaterra.Game.Core) and the shared source tests/Shared/GameBundleLocator.cs for the core's tests, with the same search
rule. Do not edit any Vocaterra.Nlp project under src/, content/ (no content change at all), docs/nlp/, either implementation-plan.md,
either decisions.md, or the shared notes README.md, docs/game/running.md and docs/game/architecture.md (give their text in your report).
Never create or edit anything under .github/workflows/ (if ci.yml spells the path, say so in the report). Keep `VOCATERRA_CONTENT_DIR`
and its meaning (it names the bundle folder); add no new environment variable. A regression check is a C# test, never a script with text
baselines. No behaviour change: every path must resolve exactly as before.

Deliverables:
1. **The game's content paths in one place.** In Vocaterra.Game.Core, one class (name it; for example `GameContentPaths` next to
   `GameBundle`) that gives the bundle folder (as `GameBundle.Locate` finds it today), the content root (the bundle folder's parent, for
   now) and the paths beside the bundle that code reads: the locale folder, `grammar/`, `speech-index.json`, `PHRASES.md`, `schema/`.
   `GameBundle`, `HostOptions`/`Program.cs`, `LocaleBundle`, SpeechRender's defaults and the grammar strings extractor use it.
2. **The host files in one table.** One static table (for example `GameFiles` in `Vocaterra.Game.Core/Content`) of every bundle-relative
   path the game's loaders read (`game/items.json`, `game/npcs/`, ...). Each loader uses the table instead of its own constant; keep a
   loader's public `RelativePath` member only where other code or tests use it, pointing at the table. A test checks that every path in the
   table exists in the bundle and that every host file the game loads goes through the table.
3. **The core's tests.** `tests/Shared/GameBundleLocator.cs` follows the game's rule (`VOCATERRA_CONTENT_DIR` first, then the walk up) and
   exposes the content root; the core's test files that spell the path use it.
4. **The game's tests.** One helper per test assembly at most (reuse `Repo.cs` and `GameContent.cs` if they fit), built on the class of
   item 1; every test that spells the path uses it. A guard test (a C# test; put it where the other repository-rule tests live) scans the
   string literals of `src/**/*.cs`, `tools/**/*.cs` and `tests/**/*.cs` (not bin/obj) for the path forms `content/game-v1`,
   `"content", "game-v1"` and `game-v1/`, and allows only the locator files plus a short explicit allow-list, each entry with its reason
   (for example the bundle id `game-v1` used as an id, not a path). Comments may keep naming the bundle.
5. **The scripts.** `scripts/lib/content-paths.sh`, sourced by the scripts, sets the bundle folder (honouring `VOCATERRA_CONTENT_DIR`) and
   the content root; the scripts above use it; `compare-runs.py` takes the same default in one place. `merge-gate.sh` may source it for its
   paths and must otherwise stay unchanged; list exactly what changed there. Update scripts/README.md.

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (about 14,600 passed at the last gate; report your count and the new tests); `scripts/limited.sh dotnet format
Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes; `scripts/prerender-speech.sh --check`
reports the same before and after; one host demo from docs/game/implementation-plan.md section 6 gives identical output before and after.
`git status` shows nothing under content/. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; what was built (the class names, the table, the helpers, the script library); the
number of files that no longer spell the path, and the allow-list with reasons; test counts; the before and after checks; files touched
outside the milestone's area; anything still spelling the path (ci.yml, docs) and why; the text for docs/game/architecture.md if it needs
it; anything left undone and why.
