You are implementing CL11, "the game reads through the bundle source", for the Vocaterra repository (C#, .NET 10). The language core is
the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is
Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's
work is in the game, its tools and the scripts, with one MSBuild line in the Spanish pack. It moves no file and changes no behaviour.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl11, already on your branch `CL11-game-reads-source` (cut from
`feature/content-layers` at `7fe0294b`). Commit after each item that builds and passes its tests, with the prefix `CL11: `. Do not push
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
One other agent works on another CL milestone in its own worktree at the same time (CL06 finishing housekeeping, CL11 the game
reading through the bundle source); stay inside your own milestone.

Read first: CLAUDE.md; docs/game/content-layers-plan.md sections 2, 3, 4 (rows CL01, CL10, CL11, CL12 and CL20), 4.2 (CL11's guard) and
4.3 ("CL12, mixed files"); docs/nlp/adr/0013-bundle-source-and-layout.md (all of it: the seam you build on) and docs/nlp/api.md's section
on `IBundleSource`, `DirectorySource`, `LayoutSource` and `SpanishContent.Load(IBundleSource, ...)`; docs/game/architecture.md (what may
depend on what); docs/game/findings.md, the CL01 entry; then src/Vocaterra.Game.Core/Content/GameContentPaths.cs and GameFiles.cs (CL01's
locator and host-file table), src/Vocaterra.Game.Core/Session/GameBundle.cs and GameLanguages.cs (line ~21, `ContentLoader.Load`),
`GameData` and how it reads the host files, LocaleBundle, src/Vocaterra.Host/HostOptions.cs and Program.cs, tools/Vocaterra.SpeechRender,
tools/Vocaterra.Authoring (CL05's library: `Workspace.Open`), scripts/lib/content-paths.sh, and src/Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj
(line ~30, the embedded `seed.json`). Read sections, never whole long files; never read `manifest.json` whole.

Why: CL12 will move content/game-v1's files into layers (`content/game/`, `content/languages/es/`, `content/locales/en/`) and write a
`layout.json` at the content root. The core already reads through a bundle source (CL10). Before the move, the game must too: it must
find the content root rather than "the bundle directory", read the core's bundle and its own host files through one source, and find the
locale through the root, so that the move is a layout file plus a byte-identical file move, with no code change.

Deliverables:
1. **The content root.** `GameContentPaths` resolves the content root (`VOCATERRA_CONTENT_DIR` keeps its meaning: it names the bundle
   folder today; decide, and say in the report, whether it now names the content root, with the old meaning still working when it points
   at a folder with a `manifest.json`), and opens the source for it: a `LayoutSource` when the root holds `layout.json`, otherwise a
   `DirectorySource` on today's bundle folder. One place decides; nothing else checks for `layout.json`.
2. **The game reads through the source.** The core's bundle load (`GameLanguages`, the host, SpeechRender, the authoring library, the
   world preview) takes the source; the game's host files (`GameFiles`) are read through the same source by their virtual paths, so a
   moved `game/items.json` is found by the layout like the core's files. The locale (outside the bundle and its hash today) is found
   through the content root: give it a virtual name the layout can map (for example the layout's own entry, or a second source for the
   locale), and say which in the report. Keep each public API that tests use; where a path string was passed around, pass the source or
   the root.
3. **The Spanish pack's seed:** the embedded `seed.json` path becomes one MSBuild property (for example `VocaterraLexiconSeed` in
   `Directory.Build.props` or the pack's csproj), used by the `EmbeddedResource`, so CL12 changes one property. This is the one core file
   you may edit, and only this line and its property.
4. **The scripts:** `scripts/lib/content-paths.sh` gives the content root and passes `--layout <root>/layout.json` to the content tool when
   the file exists (CL10 added `--layout` to `validate`, `hash`, `pack`, `lint` and `cefr-check`); `scripts/content.sh`,
   `scripts/content-loop.sh`, `scripts/rehash-bundle.sh` and `scripts/prerender-speech.sh` follow. `merge-gate.sh` keeps its
   repository-relative paths; change it only to pass the layout option the same way, and list the exact lines in the report.
5. **The proof** (the milestone's guard, C# tests over the real bundle, read-only): the game's `GameData` and the core's bundle loaded
   through `GameContentPaths` equal those loaded today (the same content hash, the same catalogs as canonical JSON, the same host files);
   with an identity `layout.json` in a temporary copy of the content root the game loads the same; with a temporary layered copy (a few
   host files and core files moved, the layout mapping them) the game loads the same `GameData` and hash. Before and after the change, the
   host demos in docs/game/implementation-plan.md section 6 give byte-identical output (record them on the base commit first), and a
   `--transcript` run of the game's host gives the same transcript.

Rules: a game milestone edits only the game projects and tools, their tests, scripts, docs/game/ and the one Spanish pack line above; it
takes the core as it is (a missing core call stops that part: report it; do not copy core source or edit other Vocaterra.Nlp files or
docs/nlp/). No file under content/ changes and no `layout.json` is committed (CL12 writes it). Engine code only in src/Vocaterra.Game.
`ContentPathGuardTests` (CL01) still holds: no literal bundle path outside the locators. No behaviour change.

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (15,685 passed at the last gate; report your count and the new tests); `scripts/limited.sh dotnet format
Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes; `scripts/prerender-speech.sh --check`
unchanged (1,758 unchanged, 0 to render); the host demos byte-identical before and after. `git status` shows nothing under content/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; how the root and the source are resolved (and what `VOCATERRA_CONTENT_DIR` means
now); how the host files and the locale are read; the seed property; the script changes, with merge-gate.sh's lines; the proof's results
and the before/after demos; test counts; core gaps found; bugs found and fixed; known-not-fixed with reasoning; files touched outside the
milestone's area; the text for README.md, docs/game/running.md or docs/game/architecture.md if they need it; anything left undone and why.
