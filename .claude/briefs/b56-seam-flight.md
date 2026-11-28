You are implementing B56, "The seam flight test on CI", for the Vocaterra repository (C#, .NET 10). The language core is the engine
Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core (the
engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in the game
(the far view's mesher, src/Vocaterra.Game/Graphics/Far/FarTileMesher.cs and FarGranules.cs, and B51's seam tests).

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/b56, already on your branch `B56-seam-flight`, cut from the
feature branch `feature/lod-lifecycle` after B49, B50 and B51 merged. Do not create another branch or worktree. Commit after each item that
builds and passes its tests, with the prefix `B56: `. Do not push your branch: it stays local and the gate merges it from there. Never push
or merge feature/lod-lifecycle or main. When you finish, leave the worktree on your branch, clean. Two agents work beside you: B52 (hysteresis in `FarTileSelector` and `NearFirstGate`) and B53 (test and allocation clean-up: `FarCoarseLevelsTests`, `FarScope` allocations, `ColumnGroup.CopyWindowTo`, a digest place) in other worktrees; avoid their files (B52 may add a case to `FarViewLifecycleTests`: keep your edits there to the window-edge flight). If you must edit `FarView.cs`, keep it small and say what.
Tests must not read the wall clock or `Stopwatch` (`WallClockRulesTests` fails the suite).
A test that uses threads waits with a bound (a step count, or a bounded `Wait`), so a hang fails instead of spinning: B50's first gate hung 16 hours on a livelock.
The machine is shared (the owner may be playing a game, and another session builds): if a heavy command is killed for memory, wait and run
it again once `free -g` shows 8 GB or more available; do not report with the full run missing unless it fails twice.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every screenshot or scripted
run through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh calls it itself: run it directly. Never start two heavy commands at once (no `&`, no background builds, no parallel test
runs). Waiting: run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for its notification; never poll
with `sleep`, `until grep ...; do sleep` or `pgrep -f` loops, and never start a run with `nohup ... &`. While iterating run
`scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project tests/Vocaterra.Game.Tests --filter ...`); merge
feature/lod-lifecycle into your branch before your one full run (`git merge feature/lod-lifecycle`; it is a local branch in the same
repository), then run `scripts/test.sh full` once and report only after it has finished; run `scripts/test.sh timing` as well. Exit 137 means the cap killed it: lower the parallelism, do not work around the cap.
Game runs (pictures, scripted runs, measurements): a Release build; `scripts/limited.sh timeout 900 <command>`; scripted runs need
`--workers 8 --no-settle --wait <s>` for live behaviour (the default 2 workers settle the whole 16 km view first, which takes minutes); a
fresh seed and `VOCATERRA_LOD_DIR=<a temp folder>` for any measurement (the far store under ~/.local/share/vocaterra/lod/ is shared);
one batch script for all runs rather than many small ones.
Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may
reject a bare `export`, and it refuses a command line containing the words `eval` or `hash`).

Read first (sections, never whole long files):
- CLAUDE.md.
- docs/game/implementation-plan.md section 4.14: the rows B47, B49, B51 and your row B56 (grep `^| B4[79]`, `^| B5[16]`).
- .claude/briefs/b51-report.md and b49-report.md in your worktree: the walls under cut edges, `FarBucket.Skirt`, the known residual (a fine
  leaf higher than a stand-in 3 or more levels coarser), and B49's flight harness.
- The CI failure: `gh run view 46160473057 --log-failed` (read with `grep -A20 'Failed Vocaterra'`, never the whole log). Message:
  "1278 of 4147378 blocks of window edge are open; first: frame 323: stand-in FarTileKey { Level = 2, Tx = 12, Tz = -1 } window FarWindow
  { MinX = 1536, MinZ = -128, MaxX = 1664, MaxZ = 0 } edge z=-128 at 1606: wall stops 12 blocks above the ground beside it". The same code
  passed in run 46053988474 and in the local gates: the test uses real workers, so the frames it samples depend on the machine's speed
  (the GitHub runner is about four times slower than this machine).
- The code: `FarViewLifecycleTests`' window-edge flight (`Given_AFlightOverAFillingView_When_EveryFrameIsAssembled_Then_NoStandInWindowEdge...`),
  `SeamProbe`, `FarSeamTests`, and `FarTileMesher`'s cut-edge walls.

Rules: a game milestone edits only the game projects, their tests and docs/game/ (no content/game-v1 edit is expected; none of the core).
A regression check is a C# test, never a script with text baselines. Never create or edit anything under .github/workflows/; do not edit
either implementation-plan.md or either decisions.md, or README.md, docs/game/running.md and docs/game/architecture.md (give the text for
them in your report). Engine code only in src/Vocaterra.Game (D-game-1). No System.Random and no clock in logic that must be
deterministic; the far digests must not change.

Deliverables:
1. Reproduce the CI case on this machine without depending on speed: from the failure's stand-in, window and edge (seed and settings as
   the flight test uses), find which leaf stands beside the edge (its level and ground) and why the stand-in's wall stops 12 blocks above
   it. Say whether it is B51's known residual (a fine leaf 3 or more levels finer standing higher; here the stand-in is level 2, so at
   most 2 levels apart) or a different case (for example a wall depth taken from the stand-in's own coarse columns rather than the finer
   ground, or a window edge at a tile border).
2. A deterministic test that fails on the current code: a mesh-level case in `FarSeamTests` (or the probe) built from that situation, not
   a timing-dependent flight; then the fix in the mesher so the wall reaches the ground beside it. If closing it fully costs too much
   (quads per tile), close the cases at most 2 levels apart and report the cost and what is left.
3. Make the flight test independent of machine speed: it should sample the same frames, in the same order, on a slow machine (for example by
   waiting on job completions rather than on time, as B49's harness does for other checks; state how). It must still fail on an open
   edge. Run it at least 3 times locally, once with the workers limited (for example 1 or 2 workers) to imitate a slow runner, and report
   each run's open-block count.
4. Do not weaken the oracle: the flight test's assertion stays 0 open edge blocks for stand-ins up to 2 levels coarser than the leaf beside.

Gate (from the worktree root): scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4 (0 warnings); scripts/test.sh
full (report the count; B50's gate: 14,027 passed, 0 failed); scripts/test.sh timing; scripts/limited.sh dotnet format Vocaterra.sln
--verify-no-changes clean; scripts/limited.sh scripts/content.sh validate passes. Do not commit bin/, obj/ or artifacts/. If you change
anything after the full run, rerun at least the classes you touched and say so.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; what was built; failing-first evidence; test counts; measurements; bugs found and
fixed (where, symptom, fix, test); known-not-fixed with reasoning; files touched outside your area; the text for docs/game/architecture.md's
far-view section if it needs it; anything left undone and why. Leave out a recap of this brief.
