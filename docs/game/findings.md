# The game's findings log

Section 5 of the [game implementation plan](implementation-plan.md), in its own file since 2026-11-09 so that the plan stays short enough to
read at the start of a session. One entry per milestone or finding; a new entry goes at the end. A reference elsewhere to
"the game plan, section 5" means this file. What is still open is collected in [open-items](../open-items.md).

Facts that shape the plan. Each one names its source; the core's own findings stay in the core's plan.

> **Archive:** Earlier findings (October–November 2026) were moved to [docs/archive/game/findings-2026-10-to-11.md](../archive/game/findings-2026-10-to-11.md).

- **CI failed on PR #82 (2026-11-30, run 46323099889).** `BlockShapesTests.Given_ManyCalls_When_ShapesAreRead_Then_NothingIsAllocated`
  counted 3,096 bytes on the runner although K08 warms it with 50 passes; the gate on this machine passed it. The warm-up is not enough on
  a runner four times slower (tiering, OSR or call-counting work during the counted loop is the likely cost). K10 fixes the counting.
- **QA, world, on the building work (2026-11-30, [report](../qa-reports/2026-11-30-world.md)).** A blocker: a save holding any block
  the player placed (a plank, an oak piece, the K08 hut) hangs on load after the scene line, before the first frame (reproduced by the
  orchestrator; an unedited save loads). The state byte is not the trigger, as a plain plank hangs too; K11 finds out whether `main` has
  it. A minor bug: the walk planner reads the whole cell of an open door as solid (K12). Verified: the hut, slab steps at feet y 37.5, the
  village land rule, building in the procedural area, the double slab taken back as two slabs, the table as a station. QA also noted that
  its brief's wording "building only on owned land in the valley" is wrong: the Y09 rule refuses only protected columns, and unowned
  meadow stays open, as D-game-36 says.
- **K10, the zero-allocation tests on the CI runner (2026-11-30).** `AllocationProbe.SmallestRound` (Game.Core.Tests `TestSupport`,
  linked into Game.Tests) measures up to six rounds and the tests assert that the smallest is 0, so a one-off JIT or tiering cost on a slow
  runner no longer fails them while a per-call allocation still does (`AllocationProbeTests` shows both). Used by `BlockShapesTests` and
  `ResidencyInFlightTests`; 20 of 20 repeats each, also pinned to two cores. The source of the stray bytes was not isolated. Stopped by the
  owner before its gate on 2026-11-30 and gated on resuming (merge `29cdecd4`): 14,886 passed, 9 skipped; timing 24; no flaky; suite time
  822 s against 961 s. CI on PR #82 is to confirm it.
- **K12, the walk planner and open doors (2026-11-30, QA-2026-11-30-world-2).** `WalkPlanner` asked `BlocksBody`, true for a whole cell
  whenever its shape has a box, so an open door's thin panel blocked the cell and the planner routed round it. The fix is one rule shared
  with the body collision: `IVoxelReader.BlocksBodyAlong(x, y, z, dx, dz)` (`BodyCollision.BlocksBodyAlong`), which lets a body entering
  the cell along a thin panel pass and answers `BlocksBody` otherwise; the planner passes the step that enters each cell.
  `WalkPlannerPanelTests` covers open and closed doors, gates and trapdoors and a fence. The agent was stopped by the owner after its
  targeted checks; the gate ran its suite (merge `a6689301`): 14,892 passed, 9 skipped; timing 24; no flaky; format clean. Spot-check
  (the QA command, `--own-plot 262,162`, a door at 263,37,164): opened, `walk-to 263,166` arrived straight in 56 ticks; closed, "a route
  of 3 turns" as before. No report (the record comes from the diff).
- **K11, the load hang with a placed block (2026-11-30, QA-2026-11-30-world-1; agent report `.claude/briefs/k11-report.md`, not tracked).** Not the
  restore and not the K series: a far-view bug on `main` too (origin/main `37bfe84d` times out on the same save). Restoring any chunk edit
  makes `LodEdits` mark the far tile over it dirty; when that tile was a stand-in (level 4, not a leaf) being built at the time, `Collect`
  dropped it from `_wanted` on completion, `Request` re-asks only leaves and `Invalidate` runs only on new store events, so the dirty mark
  was never served and the scripted load settle in `StreamedWorldHost` spun on `Far.Stale == 1` to its 300 s bound (workers idle). Live
  runs left that stand-in unrebuilt after an edit. Fix: `FarView.ForgetUnwantedDirty` at the start of `Invalidate` drops a dirty tile
  that is neither wanted nor in build and disposes its cached tile; a leaf that needs it rebuilds it. Regression test
  `FarViewChangedSectionTests` (fails without the fix, bounded). The stopped agent's WIP edit of `ChunkResidency` was debug output and
  was reverted. Gate (merge `6cb25286`): 14,893 passed, 9 skipped; timing 24; no flaky. Spot-check: a save holding a placed, opened oak
  door loaded in 17 s, digest equal, the door drawn open. The agent checked the K08 hut with a double slab, an open trapdoor and an open
  gate across two loads (chunk sections byte-identical). `main` keeps the hang until PR #82 merges; the fix touches `FarView.cs`, which
  `feature/lod-lifecycle` also edits.
- **QA, ui, on the building work (2026-11-30, [report](../qa-reports/2026-11-30-ui.md)).** One major bug and two minor ones, confirmed
  by the orchestrator. Major (K13): a placement refused for any reason but the land rule, and every refused toggle, says nothing on
  screen; `BuildRefused` and `ToggleRefused` are raised by the simulation and read only by `VoxelScript`'s console log, and
  `VoxelSession` maps only `PlaceRefused` and `TakeBackRefused` to the hint line (K08 made the reasons precise for the log only). Minor
  (K14): at 800 x 600 and 150 percent the bag cuts the oak names to three letters (`tro...`, `tra...`, `por...`), the class of
  QA-2026-11-19-ui-4 back for the new words, and the inventory drops the doll's row labels, shortens two headers to `arm` and `apa` and
  leaves the sort and trash buttons without key text. Observations not filed: there is no placement ghost or allowed/refused colour (out
  of scope in the building plan section 5); opening a piece gives no on-screen text; the book shows the oak words as `¿?` while the bag
  names them, since no lesson or NPC line uses them yet; the crafting panel has no scripted scroll, so its oak rows below the fold were
  checked only at 1920 x 1080. Not covered: the K08 hut tour (the machine was at load 16 to 30 from other sessions and two runs queued
  past their timeouts).
- **The third main merge into `feature/building` (2026-11-30).** The owner: "pull from main and fix any conflicts". Merged `main`
  (`7c5edf69`, PR #85, D-game-39: the readable interface font, settings sections, new defaults) at `5899aab8`; three conflicts
  (`LaunchOptions.cs`: both sides' flags, building's `--toggle` and `--showcase` with main's `--font`; `decisions.md`: D-game-36 and
  D-game-39 both kept in id order, D-game-38 being on `feature/lessons`; `content/locale/manifest.json`: re-hashed). Save version stays 13
  (main is at 12). Gated (merge `1e9197fb`): 14,929 passed, 9 skipped; timing 24; no flaky; suite 957 s against 836 s, on a machine at
  load 20 to 25 from other sessions. Spot-check: an oak door placed and opened, the inventory drawn in the new font. K13 and K14, cut
  before the merge, take it in before their gates (K14 retunes its fit for the new font).
- **K13, refusals on screen (2026-12-01, QA-2026-11-30-ui-1).** `VoxelSession.BuildHints.cs` maps `BuildRefused` and `ToggleRefused` to
  hint toasts with seven locale keys: "Too far away. Move closer." (place and toggle), "Something is already there.", "Place it next to
  another block.", "A door needs a block under it and room above.", "You are standing in the way.", "That would shut you in." (first
  worded "Opening it would ...", but it fires on closing, the usual case). The same hint stays quiet for 240 ticks, one toast, since the
  toast queue shows every line for 4 s; a different reason shows at once; the land hints are unchanged. `NoteRefusal` was not used (it
  feeds the inventory panel). NoBlock and NoItem get no hint: live input sends a place only for a held placeable item on a block hit,
  and nothing for air. Tests `BuildRefusalHintTests` (10). Gate (merge `ddaa8f45`, after the main merge): 14,939 passed, 9 skipped;
  timing 24; no flaky. Spot-check: the out-of-reach door shows "Too far away. Move closer." in the new font. Scripted-run notes: `--give`
  gives one item per flag; `--walk-to` takes whole numbers; `--teleport` cannot put the player inside a door's cell (`--walk-to` can).
- **K14, the inventory at 800 x 600 and 150 percent (2026-12-01, QA-2026-11-30-ui-2 and ui-3).** Causes: I10b's `BagLabelFitter`
  accepted the three letters that tell the bag's names apart, so at 36 px slots it never tried a smaller font; the tight layout
  (533 x 400 canvas) had no label column, cut headings to three letters and fell back to hints without the button keys. Fixes:
  `BagLabelFitter` wants five letters and takes the smaller step that shows the most; the tight layout gets a 34 px label column (doll
  cell 28 px, pitch 30; none when a shape does not fit); `HeadingText.Fit` returns the whole noun at the smallest step that holds it, else
  a prefix ending in `…`; `HintsText` keeps `bars: sort   bin: trash` from the long hint line (no locale edit). The first round drew
  bare prefixes (`cabez`, `armad`); the orchestrator sent it back, since a learner could take a cut prefix for a Spanish word: every cut
  now ends in the mark, and a `HeadingTextTests` theory holds the rule. Still needed with D-game-39's font (Lexend), checked after the
  main merge. Gate (merge `93e20cbe`): 14,951 passed, 9 skipped; timing 24; no flaky. Spot-check at 800 x 600 and 150 percent: `trampi…`,
  `portón`, `escal…`, `madera`, `puerta`; row labels `cabez…`, `cuerpo`, `pierna`, `pie`; headings `arma…`, `apari…`; the footer with
  both button keys. Not ideal: at the compact sizes `madera` draws a step smaller than its neighbours.
- **J01, craft anything (2026-12-01, on `feature/craft-anything`; D-game-40).** The Craft anything cheat (Gameplay, Cheats) and its screen on G: a search box, a grid of every catalogue item, a JEI-style pane with the item's labels and recipes; click gives one, Shift+click a stack, through `VoxelCommand.Give`, refused while the cheat is off. Gate (merge `0da6c286`): 14,587 passed, 23 timing tests, no flaky test. Spot-check: `--craft-anything-open gorro` at 1280 x 720 and 125 percent finds 1 of 37 items; the agent's pictures at 1920 x 1080 and 800 x 600 (100 and 150 percent, three fonts) show no overlap. Found in verification: the give first raised `ItemPickedUp`, whose session handler teaches the word on a first pickup (a word card, the word heard and read), against D-game-40 item 4; fixed with a distinct `ItemGiven` event the session logs as a pickup but never learns from (test in `CraftAnythingGiveTests`). The agent's choice, accepted: G closes only while the box is empty and Shift+G types a g, so queries starting with g (`gorro`) work. Gives still advance objectives that count pickups or held goods (accepted for a cheat). The key is on the menu's Controls page, not in the in-game controls help (`game/controls.json`, left alone). Lesson: a cheat that reuses a gameplay event inherits that event's learning side effects; check the session's handler of any event a test aid raises.
- **The fourth main merge into `feature/building` (2026-12-01).** The owner: "merge from main again and fix any issues". Main `5cf51fc8`
  (PR #86, J01 craft anything, D-game-40). Both sides had added enum values at the same numbers: main's `ItemGiven = 25` and `Give = 12`
  were kept and building's `PieceToggled`, `ToggleRefused`, `BuildRefused` and `Toggle` moved to 26, 27, 28 and 13 (no save or replay
  stores them as numbers). A bug in the merge: the Haiku agent's resolution left `docs/game/findings.md` (3,467 lines) and
  `docs/handovers/README.md` EMPTY and its report did not say so; the orchestrator saw 3,598 deletions against main's 22, re-merged both
  files from base, ours and theirs with `git merge-file`, kept both sides, and committed `68bd38f4` before the gate. Lesson: before gating
  a merge, compare its deletions file by file with the merged branch's own. Gated (merge `2c4dcb91`): 15,072 passed, 9 skipped; timing
  24; no flaky. Spot-check: a door placed and opened, an out-of-reach door refused with its hint on screen.
- **K15, wood places as a log and planks are crafted (2026-12-01, D-game-36 item 7).** `madera` (item `wood`, id 0) places
  `BlockId.OakLog` with the aimed face's axis and comes back as `madera`; a new item `planks` (id 131, noun `tabla`, a UI-only icon cell)
  places `BlockId.Planks` and comes back as planks; 4 `tabla` from 1 `madera` by hand; the stairs, slab, fence, gate, door, trapdoor and
  `mesa` cost `tabla` at the old counts; torch, shield and axe repair keep `madera`. Removed: the `oak-log` item (id 123 left unused), the
  `tronco` recipe; the `tronco` noun stays to name the log block in the book and the target line; the `IconOakLog` atlas cell stays (an
  atlas test wants every world cell painted; retiring it is an atlas reorder). `tabla` joined the A1 list, the grammar strings and the
  word cards (rendered `card.tabla`). Gate (merge `d01d46bd`): 15,070 passed, 9 skipped; timing 24; no flaky. Spot-check: two `madera`
  given, one placed (`oak-log`, state 1), `--craft tabla` gave four, a plank placed, `--craft tronco` refused ("no item called
  'tronco'"); the agent built the K08 hut with the new mapping (39 pieces) and stairs from `tabla` at a placed table. Not shot: J01's
  craft-anything screen with the new item (its tests pass).
- **The main merge into `feature/lessons` (2026-12-01).** The owner: "pull from main and fix any conflicts". Merged `main` (`c8f24f09`:
  PRs #82 building, #85 the readable font, #86 craft anything) at `de8fcef9`; sixteen conflicts. Both branches had taken save version 13
  (Z02 the player's name, K01 the per-cell state byte), so the merged format is **14** (`SaveGame.CurrentVersion` and
  `OldestReadableVersion`; the fixture `save-v14.json` is lessons' fixture at version 14; the version tests follow, and the name test now
  refuses a version 13 save); `LaunchOptions.cs` keeps `--name`, `--title-player` and `--craft-anything-hover`; `GameDataTests` 73 nouns,
  205 phrases, 100 checks, 13 lessons; `cefr/a1.txt` and the grammar cache take both sides' entries (the cache merged three ways by key);
  the manifests from `scripts/content.sh refresh`; the docs keep both sides (D-game-38 to 40, plan 4.18 and 4.19, `saves.md` for
  version 14, the speech checklist's 1,816 files). Gated: 15,609 passed, 9 skipped; timing 24; no flaky; suite 779 s against 928 s.
- **Z06d, one small-talk set for every NPC (2026-12-02, the owner's asks of 2026-12-01).** All eight NPCs answer «¿Qué tal?» with
  «Bien, gracias. ¿Y tú?», and «¿Qué haces?», «¿Cómo te llamas?», «¿Dónde está…?», «otra vez» and «más despacio» in every free-talk
  state; Luna says «Hay agua en el pueblo.» in lesson 1's controls step and the arrow points at the village well while the camp's water is
  open (`pointPlace`/`pointWhile`). Gated (merge `a29a37e8`): 15,797 passed, 9 skipped; timing 24; no flaky; suite 780 s against 950 s.
  Spot-check (CLI): «qué tal» at `inn-meet` → «Bien, gracias. ¿Y tú?»; «dónde está el río» at `stall-offer` → «Mira, está allí.»; «qué
  haces» at `baker-open`, «cómo te llamas» at `fisher-open` graded right; «me llamo Sam» at `baker-open` is read `ask_name` and answered
  «Me llamo Luz.» (a core gap the owner keeps until a lesson needs it). Known, not fixed: on Luna's panel the English under her heard line
  is the step text, not the line's gloss; `scripts/content-loop.sh`'s fast tier tests Release `--no-build` while the loop builds Debug.
- **Z07, lesson 4 «En la tienda» (2026-12-02).** Pablo's lesson, 16 steps (curriculum plan 3.7, "Lesson 4 as built"); the book's new
  order with `en-la-tienda` fourth. The orchestrator's echo review sent one change: the player said «No tengo monedas.» and at once
  «… pero no tengo monedas.»; `s3-coins` and its row went, and «¿Tienes agua?» (lesson 3) joined to keep the spine budget. The merge
  with Z06d left silent duplicates the auto-merge did not flag (a doubled `ask_name` transition in four shopkeeper states, doubled
  `shop_name` pools and English line): after a content merge, look for doubled keys, not only conflict markers. Gated (merge
  `551836ac`): 15,864 passed, 9 skipped; timing 24; no flaky; suite 789 s. Spot-check (CLI, Z07's build): «quiero comprar pan, pero
  no tengo monedas» `request_item {pan}`, «cuánto cuesta el pan» at `lesson-price` → «El pan cuesta dos monedas.», «hola, qué tal» at
  `stall-need` → «Bien, gracias. ¿Y tú?». Not run: the route from the title through lessons 1 to 3 (the agent used `--skip-to-session 2`);
  no with-models run (the shared models folder is empty on this machine).
  - **Core gap: the person in a two-clause line.** «quieres comprar pan, pero no tengo monedas» and «quiero comprar pan, pero no tienes
    monedas» are credited at `s3-buy` with no person retry (the core checks the person of one clause); `s3-buy.personRetry` stays in the
    locale, unreachable. Kept under the owner's rule (fix when a lesson needs it).
  - **Pre-existing, found at the spot-check (also on `feature/lessons` before Z07):** «no quiero comprar pan» at `stall-need` and
    `villager-open` reads `state_action {pan}` and the NPC answers «¡Qué bien!» (the reply ignores the negation); «no quiero pan» at
    `stall-need` is `unknown`; «no, gracias» there reads `thank` («De nada.»). Candidates for a small milestone (a negated `state_action`
    reply pool, or `Verdict.Negated` read by the agent).
- **Z08, lesson 5 «El pueblo» (2026-12-02).** Mar's lesson, 12 steps at the bridge (curriculum plan 3.7, "Lesson 5 as built"); the fruit
  order given inside the lesson and skipped when already known (`OrderOfStepKnown`). The first gate left the branch out on a
  `manifest.json` conflict (M106 had landed); the agent merged again (`2fe7b92e`, baseline unmoved). Gated (merge `c243dda2`): 16,010
  passed, 9 skipped; timing 24; no flaky; the suite took 1,269 s against 769 s, with other work loading the machine (load 13 at the start).
  Spot-check (CLI): «voy al pueblo» and «voy a la panadería del pueblo» at `lesson-going` read `state_action`; «necesitas monedas, pero no
  tengo» at `lesson-need` carries `conj.person` (M105); «no quiero fruta» at `fisher-open` gets «¡Eso es!» (Z07b's case). The new Spanish
  read by the orchestrator: natural. Known, not fixed: the dead rows `esta-lejos`, `hay-un-pozo`, `esta-cerca`, `hay-tres-casas`,
  `fuiste-a-la-panaderia`, `el-letrero`, `fui-a-la-panaderia`, the pools fisher.{near,hay,went} and villager.sign, the answer sets and
  prompts `lesson-far`, `lesson-hay`, `lesson-went-there` and the prompt `lesson-sign` (a cleanup milestone); «delivered before» still plays
  r5's thanks.
- **Z08m, main merged into `feature/lessons` again (2026-12-02).** The owner: "we also need to merge from main at some point and fix any
  conflicts". Merged `origin/main` (PRs #87 and #88: G01 plants, G02 grass and placement requirements, G03 speech models found by default,
  G04 springs and rivers with a new generator version, settings and dialogue fixes) at `013397ca`. Main had added `LeafDecay` and
  `GeneratorVersion` to the save at version 13; the merged save is version 14 with both sides' fields, main's generator check and
  `ComputeSaveDigest`; `save-v13-generator5.json` became `save-v14-generator5.json`; `save-v14.json`'s stateDigest follows the merged world
  (G04). `GameDataTests` 76 nouns; `cefr/a1.txt` a union; lesson 1's camp step names main's workbench key (C). Gated (merge `4bddf5e3`):
  16,251 passed, 9 skipped; timing 24; no flaky; suite 999 s. Spot-check (the agent's runs, two screenshots looked at): no lesson place
  moved under G04 (the valley is authored); lesson 1 from the title, Pablo's and Mar's classes to their ends, a strict save and load with
  the name; r09, r20, r30 differ by the scene digest (G04) and the merged speech count only. The agent's first full run had one
  `OutOfMemoryException` in `GuideTurnTests.TheCursorTileIsNamedWhenTheGuideIsAskedWhatThisIs` (passed alone, under the memory cap while
  other work ran): watch for it.
- **Z07b, NPCs answer «no» (2026-12-02, the owner: "yes fix the gaps").** With core M106's `negated` condition, every NPC has a refusal
  pool and a negated twin before each want, plan or have transition (no host event); `deny` is back on `stall-need`; a two-clause person
  error (M105) shows the step's `personRetry` (`LessonRunner.WrongPerson` had returned null on any core `conj.*`). Gated (merge
  `add2d821`): 16,263 passed, 9 skipped; timing 24; no flaky; suite 1,391 s with other sessions loading the machine (load 25 at the
  start). Spot-check (CLI): «no quiero pan» at `baker-open` → «Bueno. ¿Qué necesitas?» (no bread; before: «Toma tu pan. ¡Gracias!»),
  «quiero pan, por favor» → «Toma tu pan. ¡Gracias!»; «no, gracias» at `stall-need` → `deny` «Está bien.»; «no quiero fruta» at
  `fisher-open` → «Está bien.»; «no» at `lesson-yesno` unchanged. Not run: the route in the game and the scripted runs (the session
  tests cover the baker). Known, not fixed: «no estoy bien» still gets «¡Qué bien!»; «no» alone and «no, gracias» at the NPCs' open
  prompts read `unknown` / `thank` (no `deny` there); «no tengo monedas» at `villager-open` is `unknown`; the new Spanish has no Opus pass
  yet (`llm-opus (provisional)` pending).
- **CI on PR #89 failed in the fuzz suite (2026-12-02, run 46935331030).** No `pull_request` run started for #89, so the orchestrator ran
  the workflow by hand. `languagetool` passed; `build-and-test` failed 6 of 142 fuzz tests (every other assembly passed): M105's
  clause-person rule flags correct Spanish with an unstated «tú» (4 tests), the decision fuzz's reference rules do not know M106's
  `negated` (1), and `$.negated` differs between the pipeline and the stages by hand for «no sabe por favor» (1). The merge gate leaves the
  fuzz suite to CI (D-game-34 item 58), so the core milestones' gates did not see it. Planned with the owner: Z07c (the lesson checks the
  person itself) then core M107; core briefs now run the fuzz suite before reporting.
- **Z07c, the lesson checks the person of every verb (2026-12-02).** `LessonRunner.WrongPerson` judges every finite verb at a step with
  `person`, independent of the core's `conj.person` (`PersonRuleTests`: 16 cases, each with and without the core's flag; a sweep of 188
  phrase and variant lines over every 1sg step). Gated (merge `ab5aafd6`): 16,279 passed, 9 skipped; timing 24; no flaky. Found:
  `gente-del-pueblo` `g6-works`' variant «trabaja en la herrería» reads as a 2sg imperative (a content or core-reading issue, older than
  Z07c; for Z10, which re-cuts that lesson).
- **CI on PR #89 green (2026-12-02, run 46965826329)** after Z07c, M107 and M108: `build-and-test` (with the fuzz suite) and
  `languagetool` passed. The run before (46955961356) had one fuzz failure left, fixed by M108.
- **CL01, one content locator (2026-12-02, D-game-41).** The game finds its bundle through `GameContentPaths`
  (`Vocaterra.Game.Core/Content`: `VOCATERRA_CONTENT_DIR` first, then the folders above the executable and the current directory, as
  `GameBundle.Locate` did) and names its host files once, in `GameFiles` (33 entries; the 23 loaders' own `RelativePath` constants are
  gone). The core's tests' `tests/Shared/GameBundleLocator.cs` now reads `VOCATERRA_CONTENT_DIR` first too (it ignored it). About 35 test
  files and six scripts stopped spelling the path; the scripts source `scripts/lib/content-paths.sh`. The merge gate uses its
  repository-relative names, so an environment variable never changes what the gate checks. Guards: `ContentPathGuardTests` (the bundle path
  in a string literal only in the two locators, the guard itself and the core CLI's usage text) and `GameFilesTests` (every entry exists,
  every JSON file under `game/` is listed). Still spelling the path, on purpose: `.github/workflows/ci.yml` and some docs (CL12 updates them).
  The agent's full run failed one rule test (`ArchitectureRulesTests`' Environment allow-list named the old file), fixed and re-run alone.
  Before and after identical: `prerender-speech.sh --check` (1,758 unchanged) and two host demos byte for byte; no file under `content/`.
  Gated (merge `8baac6ec`): 15,318 passed, 9 skipped; timing 24; no flaky.
- **CL02 (core M120), the agent shorthand (2026-12-02).** The core's finding is in `docs/nlp/findings.md`. For the game: its every-state
  rules read the loaded `AgentDefinition` (no raw agent JSON in the game), so they see the expanded agents. The first gate was killed at the
  shared 16 GB memory cap (exit 143) while another session's full test run was going; it was re-run once that run ended, as the
  machine rules say. Gated (merge `60aa1a10`): 15,385 passed, 9 skipped; timing 24; no flaky. The gate warned that the suite took 20
  percent longer (1,027 s to 1,230 s). The growth was in classes the milestone did not touch (`ProceduralCurrentsTests` 253 s to 345 s,
  `OpenFallbackMeasurementTests` 231 s to 340 s), under a load average near 30, so it is load, not the change.
- **CL05, the authoring library and read-only CLI (2026-12-02, D-game-41).** `tools/Vocaterra.Authoring` (the library: `Workspace`,
  `IdIndex`, `NpcGraph`, `LessonScript`, `TalkSession`; references Vocaterra.Game.Core only, no package) and `tools/Vocaterra.Authoring.Cli`
  (`check [--watch]`, `refs <id>`, `graph <npc>` in Mermaid or text, `talk <npc> [--script]` on `NpcService` with the `--transcript` seed
  and time, `lesson <id>`), run by `scripts/content.sh author <command>`; `content/README.md` has a "Tools" section. One line outside the
  tools: `InternalsVisibleTo Vocaterra.Authoring` in Vocaterra.Game.Core, so `Workspace` lists every validator problem rather than the
  load's first throw. Known limits: `refs` matches exact ids, keys and locale-key segments, not prose; `manifest.json`, `provenance.json`,
  `speech/` and the imported lexicon are not indexed; `talk` runs in an empty world (a purchase answers "you need more coins"). The
  expected outputs (`tests/Vocaterra.Authoring.Tests/Expected/`, re-recorded with `VOCATERRA_RECORD_GOLDEN=1`) move with CL07, CL09 and
  CL12. The gate's licence scan does not cover the new projects (no packages beyond the test ones). Gated (merge `8a9283a2`): 15,404
  passed, 9 skipped; timing 24; no flaky.
- **CL03 (core M121), the catalog defaults (2026-12-02).** The core's finding is in `docs/nlp/findings.md`. For CL08: four tests read the
  dialogue, prompt or answer-set files directly and will break when CL08 shortens or splits them (`FontTests` lines 70 and 81,
  `FourthNpcTests` 132 to 137, `WeatherAnswerBundleTests` 92, `GrammarStringsExtractorTests` 156); its brief must name them. Gated (merge
  `eb66df64`): 15,471 passed, 9 skipped; timing 24; one FLAKY: `GuideTurnTests.TheCursorTileIsNamedWhenTheGuideIsAskedWhatThisIs` threw
  `OutOfMemoryException` and passed alone. It is the test that threw the same exception under memory pressure in T9's run (above); the
  machine was shared with other sessions' builds then (load 13 to 17). Not caused by CL03.
- **CL06, housekeeping, with core M122 (2026-12-02, D-game-41).** Stopped by the owner before its first report, then finished on the owner's word
  ("cl06 finish it"), paused and resumed once more. 29 `about` fields over 160 characters (35,742 characters) moved, word for word, into
  `content/notes/game/` (listed in `content/notes/README.md`), by the re-runnable `scripts/migrations/cl06-prose-out.py` (a second run moves
  nothing); the 20 `about` fields left are one line each. Guard `ProseLengthTests`: an `about`, `notes` or `description` with a line break
  or over 160 characters fails, naming the file and path. M122: the core reads `effects/effects.json` through the source when present,
  else an empty table; the file and its provenance item are deleted; no fuzz tolerance was needed. One key style: `generatedBy` in the
  game's 14 files and schemas; camelCase keys in `content/speech-index.json` (SpeechRender, `GrammarStringsExtractor`); the core's lexicon
  `generated_by` and `provenance.json` left as they are. The content hash is now `9ad3d227…` (was `b1cbcda4…`); the goldens did not
  move; the save fixture's `stateDigest` moved once, since it hashes the raw bytes of `world.json`, `biomes.json` and `underground.json`.
  `prerender-speech.sh --check`: 1,758 unchanged. *First gate FAILED* (one test, not flaky): CL10's
  `BundleSourceProofTests.AProblemWithALayeredFileNamesThePhysicalFile` damaged `effects/effects.json`, which CL06 deleted: each branch
  passed alone, the merge did not. The failed merge was dropped from the local feature branch (never pushed); the test now damages
  `game/items.json`; no other test assumed the effects file. Once, a solution-wide run rejected `Vocaterra.Authoring.Tests.dll` as an
  invalid argument; it passed alone and in the next runs (watch for it). Gated (merge `97b999ed`): 15,842 passed, 9 skipped; timing 24;
  no flaky.
- **CL04, JSON schemas for the core's formats (2026-12-02, D-game-41).** 14 draft-07 schemas in `content/schema/core/` (agent, behaviour,
  intents, prompts, dialogue, answer set, shared answers, feedback policy, evaluation config, effects, lexicon, lexicon source sidecar,
  provenance, manifest), each accepting the long form and the CL02 and CL03 shorthand, strict where the loader refuses unknown keys and open
  where it ignores them, every property described. `mappings.json` maps globs to schemas (first match wins; no `$schema` key in the hashed
  core files); `content/schema/README.md` gives the VS Code and JetBrains snippets (`.vscode/` is ignored by git). Guard `CoreSchemaTests`
  (Game.Core.Tests, NJsonSchema): all 88 core JSON files of the bundle, the 4.7 MB Wiktionary lexicon included, validate in about 4 s,
  plus valid and invalid fixtures for every shorthand form and loader refusal. *Found:* `AgentShorthand.cs`'s class summary names an `npc`
  key on an include, which the loader refuses (`npc` goes in `with`): the comment is wrong; the prompts' `mode` and `difficulty` are
  optional in the loader (the enum's first value), which the core's docs do not say; the lexicon's `case`, `verbForm`, `declension`,
  `particle` and `register` are always null for Spanish. The evaluation config's schema requires every number, stricter than the loader
  (a missing number reads as 0), on purpose. Gated (merge `1e8dbd38`): 15,588 passed, 9 skipped; timing 24; no flaky; the test-time warning
  (975 s to 1,134 s) under a load of 10 to 17 from other sessions, the new tests taking about 4 s.
- **CL10 (core M123), the bundle source and layout (2026-12-02).** The core's finding is in `docs/nlp/findings.md`. For the game: the
  seam stops at the core; the game still finds files through `GameContentPaths` (CL11 makes it read through a source). CL10's prompt
  overlay reached CL04's prompts schema in a follow-up on the same branch (the overlay form, nine invalid fixtures). Gated (merge
  `028955aa`): 15,685 passed, 9 skipped; timing 24; no flaky.
- **CL11, the game reads through the bundle source (2026-12-02, D-game-41).** `GameContentPaths.Open(path?)` is the one place that opens
  the content: it returns a `GameContentRoot` (the root, the bundle source, the locale source, `Physical` and `PhysicalFolder` for tools
  that write, the grammar, schema, phrases and speech-index paths). A root with `layout.json` opens as a `LayoutSource`; any other folder
  is a bundle folder (`DirectorySource`) whose parent is the root. `VOCATERRA_CONTENT_DIR` now names the content root, and a bundle folder
  still works. The host files were already read from the loaded bundle's verified bytes, so they follow the layout by virtual path. The
  locale is a bundle of its own (its own manifest and hash), so it has its own optional `locale-layout.json` at the root, else
  `content/locale`. `GameLanguages`, `LocaleBundle`, the host, `GameSetup`, `SceneLocator`, SpeechRender, the authoring tools and the world
  preview take the source. The Spanish pack's seed is one MSBuild property, `VocaterraLexiconSeed`. The scripts pass `--layout` when a
  layout exists; `merge-gate.sh` uses two fixed, repository-relative values (`CONTENT_GATE_BUNDLE_ARG`, `CONTENT_GATE_LAYOUT_ARGS`) that equal
  the old arguments while no layout is committed. Guards: `GameContentSourceTests` (the real content, an identity layout and a layered copy
  load the same hashes, core catalogs, host-file bytes and about 20 `GameData` catalogs) and `OnlyTheLocatorDecidesBetweenALayoutAndAFolder`.
  Before and after identical: the host demos (two stall-need and one villager-open transcript, `--validate-content`, `--help`, the
  3,920-line `--grammar-strings` output) and `prerender-speech.sh --check` (1,758 unchanged). **For CL12:** the content tool's `grammar`
  takes no `--layout` (a core change before the move); `NpcVoice` and `SpeechStore` read WAVs from a folder, so a layout must map `speech/`
  whole; `tests/Shared/GameBundleLocator.cs`, `Repo.cs` and `TempBundle` read files from disk and must follow; the `--content` help texts
  still say "bundle folder". Gated (merge `81d2cd91`): 15,695 passed, 9 skipped; timing 24; no flaky.
- **A recurring test-time warning (2026-12-02).** Three gates of the CL series warned that the suite grew 16 to 29 percent, each time in
  classes the milestone did not touch, above all `OpenFallbackMeasurementTests` (231 s to 373 s) and `ProceduralCurrentsTests`, and each
  time while another full suite shared the machine (load 10 to 17). The gate compares against the previous gate whatever the load; read the
  warning with the load beside it.
- **CLm1, the series renumbered and `main` merged in (2026-12-04, D-game-41).** The series' core milestones are M109 to M112 now (M120 to M123 since the second renumber, CLm2)
  (were M105 to M108, which `main` gave the Z series): 41 files, every hit a CL one; commits before 2026-12-04 keep the old numbers.
  Then `origin/main` at `46570ab2` (PRs #87 to #89: Z01 to Z08 with core M102 to M108, G01 to G04) merged, 13 files in conflict. What
  the text merge missed: `AgentShorthand.Convert` dropped main's new `negated` condition (fixed); the agent and behaviour schemas lacked
  `negated` and the intents schema main's `inherentNegation` (added); main's new code used `LessonBook`'s removed `RelativePath`
  constant, which broke the build (now `GameFiles.Lessons` and `GameFiles.Phrases`). CL06's prose move ran on main's new `about` lines,
  and main's `speech-index.json` took CL06's camelCase keys (`prerender-speech.sh --check`: 993 lines, nothing to render). Main renamed
  the save fixture to `save-v14.json`; its `stateDigest` moved by CL06's key style, as v13's did. Four of CL05's authoring expected
  outputs moved by main's content and were re-recorded; the goldens did not move. The content hash is `dd996bc1…`. Gated (merge
  `371b74fd`): 16,830 passed, 9 skipped; timing 24; no flaky; the suite took 1,024 s against 932 s (more tests, no warning).
- **CLm1b, CI's fuzz suite after CLm1 (2026-12-04).** PR #91's first CI run (47340229366) failed 2 of 145 fuzz tests
  (`PipelineFuzzTests`, seeds `66FnNCjuBkt5` and `fI9t_HQUAFt5`): the fuzz bundle did not load ("state 'idle' uses undefined variant
  pool 'fuzz_plain'" in every agent). A CL03 regression, not the merge's: since M121 an action's `variantPoolId` defaults to its
  `dialogueIntent` when the dialogue has a pool of that name, and the harness's `{"dialogueIntent":"fuzz_plain"}`, meant to have no
  pool, got one the agent does not list. The loader behaves as documented; the harness now writes `"variantPoolId": null`. The gates
  never run the fuzz suite (D-game-34 item 58), so CL03's gate could not see it; this is the first CI run of the series. Gated (merge
  `392543d5`): 16,830 passed; timing 24; fuzz suite 145/145 in the agent's run; the test-time warning (16 percent) came from CL21's
  suite sharing the machine.
- **CL21 (core M124), `grammar --layout` (2026-12-04).** Closes CL11's finding that `grammar` took no layout. The core's finding is in
  `docs/nlp/findings.md`. Gated (merge `dcd371a0`): 16,833 passed; timing 24; no flaky.
- **Z09, lesson 6 «Números y pan» (2026-12-04).** Resumed from its 2026-12-02 WIP; the resumed branch had 3 failing fast tests (missing
  intent examples, the v14 save fixture's phrase records, a count), fixed by the agent. Gated (merge `4d8c3dc8`): 16,351 passed, 9
  skipped; timing 24; no flaky; without models 16,300 passed. CLI: 39 said phrases and variants correct at their prompts, no core gap.
  Found: the `poder buscar` grammar's `[ART]?` made «puedo buscar el río» read as `state_action` (removed; aliases «puedo buscar la madera»
  dropped). Open (small): at `b4-two` with fewer than four coins Luz answers «Necesitas más monedas.» (the shop's `baker_cant_pay`) before
  `b5-coins` asks «¿Tienes cuatro monedas?», which says the answer before the question; Luz's bake offer shows before the class's first
  line (older).
- **Z10, lesson 7 «Gente del pueblo», lesson 6's `b4-two`, the bake offer, sessions 3 to 5 (2026-12-04).** Gated (merge `ff6154d9`):
  16,415 passed, 9 skipped; timing 24; no flaky. Causes found: at an `answer` step whose prompt is the NPC's own, `request_item` raised a
  Sell whose miss answer played (fixed by the opt-in `holdShop`); `BakeOfferOf` in `OpenNow` made the bake offer before the class offer.
  The first build widened the bundle's `request_item` grammar with `(domingo)?` so «Domingo quiere madera» read in free talk; the
  orchestrator had it reverted before the gate, since it read the line as the player asking the villager for wood and made «Domingo quiero
  pan» an order while «Luz quiero pan» stays unknown. **Core gap (open):** a named third-person subject at an open prompt («Domingo quiere
  madera» at `villager-open`) reads `unknown`; pinned in `TaughtInFreeTalkTests.CoreGaps`. Also open: the core does not flag a named
  subject with a 2sg verb («Domingo quieres madera»; the lesson's person rule does); «es herrero» without the article reads `unknown` (the
  step hints); the Lessons page still says to meet León first for `como-es` (Z11); stale session text in `como-es` and
  `ayer-en-el-pueblo` (Z14).
- **Z10b, the review of PR #90 (2026-12-04).** The owner's review found four faults in Z09 and Z10, all confirmed and fixed (merge
  `565e0ef7`: 16,442 passed, timing 24, no flaky): `holdShop` silenced the shop's miss answer but still made the sale (a learner with two
  coins bought a loaf at `b4-two` and lost the axe's coins); four of lesson 7's build steps printed the answer in the English cue (now
  caught for every lesson by a test); the bake offer was made, and the day's offer spent, on a replay of lesson 6; checks graded
  «Tengo cuatro monedas» right for «No tengo cuatro monedas» and «voy a» for «puedo» (negation and `lemma` now graded). Found on the way:
  lesson 5's and 6's tests had run a session late, which hid that lesson 6's review `b1-how` is not due when the class is taken on time
  (the owner, 2026-12-04: give it a phrase that is due). Open: person and tense in checks.
- **Z11, lessons 8 and 9 (2026-12-04).** Built before PR #90 merged and held until then (the owner); gated after it (`b6dc38bd`:
  16,557 passed, timing 24, no flaky). Core gaps pinned in `TaughtInFreeTalkTests.CoreGaps`: at open prompts a wrong person scores 1
  («Quiero pan y agua», «Tienes que comprar pan», «Vas a buscar agua»; the lesson step checks the person itself), a negated line reads as
  the positive intent, and «Me gusta mucha» and «Me gustan mucho» score 1. Open: c5-thanks says «¡Gracias! Toma tres manzanas.» twice;
  `--skip-to-session 7` gives a full bottle, so the river fill is not exercised there; c1-name cannot be reached with `--skip-to-session`
  (tests only). The Lessons page's «meet León first» note for `como-es` (from Z10) should be checked against the `meeting` flag.

- **Z11b, small fixes (2026-12-07).** Merge `84bb93f8` (16,558 passed, timing 24, fuzz 147, no flaky). Lesson 9's thanks is said once: the step `c5-thanks` repeated the delivery's own reply (`farmer.delivered`) and is gone (14 steps). Z10b's finding that lesson 6's review `b1-how` is skipped on time did not reproduce: El pueblo (session 3) credits `voy-a-comprar-pan` at `r10-plan`, so at session 4 it is due and `b1-how` asks it; now pinned by `NumerosYPanLessonTests.TakenOnTimeAtSessionFourTheClassAsksElPueblosPlanAsItsFirstReview`, with no content change. The Lessons page's «meet {npc} first» (`ui.bookLessonMeet`) is true for `como-es` (the class opens on the first talk with León, which marks him met) and is kept; a test pins it. Not checked in a real play.
- **CLm2, the series renumbered again and PR #90 merged in (2026-12-04 and 05, D-game-41).** `main` took M109 and M110 for the Z series'
  fuzz fixes, so the series' core milestones moved to M120 to M124 and keep the block M120 to M139 (41 files, every hit a CL one). Then
  `origin/main` at `11fc67d2` (PR #90: Z09 to Z11's lessons, core M109 and M110) merged, 11 files in conflict: three objectives took
  main's text and sessions and CL06's prose script moved 3 fields to `content/notes/`; `speech-index.json` main's entries in camelCase
  keys (989 lines, nothing to render); the save fixture kept this branch's `stateDigest`; `ContentSchemaFuzzTests` and
  `KnownTolerances` kept both sides. Main added nothing to the core formats beyond what CLm1 carried. Five authoring expected outputs
  moved by main's content and were re-recorded; the goldens did not move. Content hash `9fedc105…`. Fuzz suite 149/149 in the agent's
  run. Paused by the owner before its last full run; the first gate on 2026-12-05 stopped on a conflict between the pause record and
  CLm2's renumber in two documents (resolved on the branch), so it tested the feature branch alone. Gated (merge `ce5aeafc`): 16,990
  passed, 9 skipped; timing 24; no flaky. The test-time warning (951 s to 1,191 s) compares with that branch-alone run, which had
  158 fewer tests; `OpenFallbackMeasurementTests` took 301 s, over the 5-minute line, as it has hovered near it (253 to 312 s) all series.
- **FLAKY again: `GuideTurnTests.TheCursorTileIsNamedWhenTheGuideIsAskedWhatThisIs` (2026-12-05).** In the first CLm2 gate (the
  feature branch alone) it threw `OutOfMemoryException` in `VoxelGrid.BlocksOfKind` (`List.AddWithResize`) and passed alone. The third
  time (T9, CL03, now); always under a shared machine. Worth a look: `BlocksOfKind` builds an unbounded list of a whole grid's blocks.
- **CLm3, PRs #93 to #95 merged in (2026-12-07, D-game-41).** `origin/main` at `d574523d` (Z11 and Z11b; dev-velocity phases 1 to 5)
  merged, 14 files in conflict. Main's structure kept and the series' changes carried into it: CL01's locator in `LaunchOptions.Usage.cs`
  (main's partial split), the locator, layout handling and `author` in main's `content.sh`, `merge-gate.sh` and `prerender-speech.sh`.
  Main's single-process `gate-check` reads the bundle through the bundle source and takes `--layout` like `validate`, `hash` and
  `grammar` (`RunOfflineOnBundle` takes the layout source; test `GateCheckTakesTheLayout_AndGivesTheVerdictOfTheFolder`); no new core id.
  `ci.yml`: the authoring tests join the "Game, WorldPreview and Authoring" job, and the gate's `game` scope runs them too; CI's
  `gate-check` step still names `content/game-v1` (CI is not layout-mapped). `water-for-plants.json` took main's text, CL06's prose
  script moved 1 field. The path guard flagged nothing in main's new code. Two authoring expected outputs moved (`lesson-list`,
  `refs-en-la-panaderia`) and were re-recorded; the goldens and the save digest did not move. Content hash `7cccc40b…`. Speech: 989
  lines, nothing to render. Merged first (`a81da2a9`, the merge replaces the gate), then gated with main's gate `--pr`: 17,119 passed,
  9 skipped; timing 23 and 1 flaky; fuzz 149/149; licence scans passed. All assemblies 976 s (1,191 s at the last gate).
- **FLAKY: `ChunkIndexTests.ADigestOfALargeWorldIsCachedUntilTheNextEdit` (2026-12-07).** Failed in CLm3's timing step and passed
  alone; another session's build ran beside the gate.
- **CL08, the defaults migration (2026-12-07).** `content migrate defaults [--check]` (authoring CLI, `scripts/content.sh migrate defaults`)
  rewrites `dialogue/`, `answer-sets/` and `prompts/` to CL03's defaults and writes the shared answer lists it needs. Measured on
  `content/game-v1` (before, then after): dialogue 2,993 to 2,513 lines; answer sets 80 files and 3,340 lines to 80 files, 9 shared lists
  (`answer-sets/shared/`, 96 includes) and 1,914 lines; prompts 982 to 699 lines and 98 prompts (50 of them lost `ask_help, dont_know`,
  the rest keep their lists as written). Left out: 482 `poolId`, 579 `lineId`, 411 answer dialect lists. The file's defaults are
  `mode` Constrained, `difficulty` Beginner, `allowedIntentIds` `ask_help, dont_know`, `slotGrammarIds` []. A run needs five sets to repeat it
  before it becomes a shared list (a list costs a file). The proof (`DefaultsMigrationTests`): the committed bundle written back in the long form,
  migrated, gives the same catalogs, the same bytes for dialogue, answer sets and prompts, and a second run plans nothing. The content hash changed
  once. Four tests read or edited the raw files and needed the loader or the object shape of `prompts.json`; the core tests that edited the prompt
  array now go through `CatalogLoaderTests.PromptArray`. The bundle has 98 prompts, not the 86 the CL03 finding counted.
  Outside its brief: it edited the core's tests (`tests/Vocaterra.Nlp.Tests`: the `PromptArray` helper, `TestSupport.AddPrompt` writing
  `"defaults": false`, one assertion in `CatalogLoaderTests` narrowed to the included list's own answer); test-only and mechanical, so
  accepted by the orchestrator rather than split into a core milestone. Found in the spot-check: the authoring `IdIndex` read ids from raw
  JSON, so `refs farmer_sun.1` said "defined: nowhere" once the `lineId` was implied; fixed on the branch (implied line, pool, shared-answer
  and prompt-default ids; `IdIndexImpliedTests`, which also checks that every loaded line and prompt id has a definition). Hash
  `a9260f57…`. Gated (merge `ffd28d69`): 17,151 passed, 9 skipped; timing 24; no flaky. The gate's 21 percent test-time warning (976 s to
  1,178 s) is in world and voxel classes CL08 did not touch, with M125 and another session building beside it: load.
- **CL07, the agents in behaviour modules (2026-12-07, D-game-41), with core M125.** `content migrate agents [--check]` (authoring CLI,
  `AgentMigration.cs`; `scripts/content.sh migrate agents`) writes each agent with the core's `AgentShorthand.Convert`; 11 modules in
  `content/game-v1/behaviours/` (with a README and provenance). The 8 agent files went from 1,574 to 983 lines, mostly from dropping
  `variantPools` and writing bare action ids. The proof (`AgentMigrationTests`, today's long-form agents kept as `Fixtures/agents-before/`):
  every migrated agent loads to the same definition; a rerun and `--check` are clean. Limits: the converter writes no `anyState`, and an
  include covers only a contiguous run (transition order must stay); the shopkeeper's pools take `npc: shop` but its host events are
  `shopkeeper.*`, so modules with `{npc}.event` cannot match it. Two modules differ only in order (`thanks-farewell-wellbeing`,
  `wellbeing-thanks-farewell`): CL09's naming pass. With the agents in shorthand, 23 core tests and 2 fuzz tests that edited agents as
  long-form JSON failed: core M125 (tests only) reaches them through `TempBundle.ExpandAgents`. The first gate (`--pr`) then failed 2 slow
  game tests (`WeatherAnswerBundleTests`, the same long-form edit), which no agent's `fast` run included; fixed (`?.`, the loader derives
  the pool) and re-gated. Lesson: a content-shape milestone runs the whole test projects that read content, not `fast`.
- **CL08 broke the content fuzz on the feature branch (2026-12-07).** `ContentSchemaFuzzTests` (slow; not in `fast`, `fuzz-core` or the
  gate's default scope) failed 3 cases once `prompts.json` became an object; CI runs 47828301913 and 47832410094 on PR #91 failed. Fixed in
  M125 (fuzz paths through `prompts/`; tolerance `("answer-sets/", "dialects", Optional)`, documented). Gate content-shape milestones with
  `--pr` so the whole fuzz suite runs.
- **CL07 and M125 gated (merge `f525ce88`):** 17,178 passed, 9 skipped; timing 24; no flaky. Content hash `622177d1…`. The `--pr` run
  before the fix had fuzz 149/149 and the licence scans passed.
- **CL09, the names, shared small talk and the mayor (2026-12-07, D-game-41).** `content migrate names [--check]` (rules, plus the
  exceptions table `content/notes/game/names.json`): every pool, line, gloss, recording, prompt and host event is `<owner>.<name>`
  (owner, 2026-12-07); a lesson pool's speaker in the lesson's `speakers` table (game data, no core change); a pool no lesson uses is
  `<npc>.lesson_<name>`, the guide's `guide.<name>`. 441 pools renamed; 13 families identical in at least 4 NPCs merged into
  `small_talk.*` (89 old pools; 482 pools became 406), referenced explicitly (no fallback); near families (again, bye, hello, point,
  slower, thank) stay per NPC; CL07's two order-only modules stay (merging them would reorder transitions). 543 glosses renamed, 146
  merged away; 1,402 WAVs renamed, bytes unchanged (0 of 1,978 to render). 98 prompts renamed (`villager-open` → `mayor.open`); 4 host
  events. `villager` → `mayor` in 47 source and 229 test files; no `src/Vocaterra.Nlp*` change; the save version unchanged. New:
  the key parsing rule and its test, `CheckPoolOwners`, `scripts/lib/host-pools.sh` (the lint's host pools, used by `content.sh`,
  `merge-gate.sh` and CI). **A declared draw change:** the core seeds each draw with the agent id, so four of the mayor's replies pick
  another variant of the same pool (verdicts identical across 11 inputs; the shopkeeper's unchanged); the mayor golden and four tests
  re-pinned; accepted by the orchestrator (a core change only to keep which equivalent line plays was not worth it). The golden
  corpus's `pipeline` stage hash moved only because the prompt id is inside it. Not done: `docs/nlp/` examples still name old prompt ids
  (`--prompt lesson-hello` in `cli-examples.md`, `replay.md`). The gate (`--pr`, merge `d16bb83d`): 17,191 passed, 9 skipped; timing 24;
  fuzz 149/149; licence scans passed; it reported FAIL only because it ran its pre-merge copy of `merge-gate.sh` with the old
  `--host-pools 'guide.*'` (145 lint warnings); the merged gate's `gate-check` re-run is clean (0 warnings). Test time 718 s to 868 s
  (21 percent; `LintTests` 61 s to 78 s, the rest load). Content hash `6f052bb6…`.
- **Z12, lesson 10 `ayer` (2026-12-07).** Merge `8fe3f2ec` (16,638 passed, timing 24, fuzz 147, no flaky). The first agent stopped half way; its work was kept and a second finished it. Z12's Opus review found the draft's preterites of states unnatural («Ayer no tuve monedas», «Ayer quise pan», «Ayer necesité agua»); the owner chose natural lines (D-game-38). Found: with a time word a wrong tense is only the core's `conj.tense` slip, so the lesson's tense retry fires only without one; the tense check reads the first verb only («Ayer fui a la panadería y compro pan» passes); the strict lint needs `lint.allowRuleOnly` for an example no slot grammar matches. Core gap pinned in `TaughtInFreeTalkTests.CoreGaps`: «Ayer tuve que ir a la panadería» reads `state_action` at `villager-open` (as `personas`' «tengo que»). `ayer` and `ayer-y-manana` share session 8 until Z14.
- **CLm4, PRs #92 and #96 merged in (2026-12-07, D-game-41).** `origin/main` at `0ecd58ac` (Z12's lesson 10 `ayer`, Z11b, core M111;
  the NLP review report). Main's new content taken in main's old form, then the three migrations run: `agents` changed nothing;
  `defaults` 7 files; `names` 9 pools (`ayer.*`, speaker the mayor), 9 lines, 14 glosses, 5 prompts (`ayer.ayer_bought`, ...), 28 recordings,
  9 lesson speakers. Two gaps the migration showed: (1) main's 5 new prompts named `agentId: villager`, which the loader refuses, so
  `migrate defaults` could not load until they were changed to `mayor` by hand (own commit); `migrate names` should rename a retired
  NPC id in every field before the others run; (2) `migrate names` read `guide.lesson.villager.*` as pools of `villager`: fixed in the
  authoring library (retired NPC ids count as pool prefixes; `names.json` rows for names no longer in the bundle become aliases), with 7
  exceptions rows added and **no unit test for the alias rule**. Future merges of old-name content may need more rows. The save fixture
  took main's phrase records (`save-v14`'s digest moved); the end-to-end goldens did not move; two authoring expected outputs re-recorded.
  Speech: 1,008 lines, 2,016 files, 0 to render. Content hash `b655f730…`. One findings conflict resolved by the orchestrator (both
  entries kept). Gated `--pr` (merge `32ba368c`): 17,282 passed, 9 skipped; timing 24; fuzz 150/150; licence scans passed; no flaky.
  Test time 868 s to 1,002 s (main's 91 new tests and load).
- **CL23, the trim (2026-12-07, owner, D-game-41 last paragraph).** The authoring library, CLI and tests (CL05), the three `migrate`
  commands with their 700 KB of fixtures, `scripts/migrations/` and the names exceptions table removed: 97 files, 15,850 lines (code
  4,313, tests and fixtures 10,121). Fixed: `grammar --layout` put its default cache and waivers beside the content root, not in
  `content/grammar/<bundle id>-cache.json` (test `ALayoutKeepsTheDefaultCacheInTheContentRootsGrammarFolder`); `content.sh` did not pass
  `--layout` to `grammar` or `refresh`'s grammar step; `host-pools.sh` read `CONTENT_BUNDLE_REL` though it documents
  `VOCATERRA_CONTENT_DIR` (now `CONTENT_BUNDLE_DIR`); one comment the `villager` → `mayor` rename garbled (`VoxelSession.Land.cs`; the
  other two were in the removed CLI); a duplicated comment. The 14 briefs this branch had committed are untracked. No content change
  (hash `b655f730…` unchanged). Gated `--pr` (merge `da6f7eca`): 17,234 passed, 9 skipped; timing 24; fuzz 150/150; no flaky. Lesson
  content written in the old forms still loads (the shorthand and defaults are optional); only the old names need converting, by hand.
- **Z13, lessons 11 and 12 (2026-12-07).** Merge `2351f3c1` (gated `--pr` with M112: 16,728 passed, timing 23 and one flaky, fuzz 148). Two agents, one branch. **Budget miss:** `LessonBudgetTests.RewrittenLessons` listed neither lesson 10 nor 11, so part A's first lesson 11 (new 10, reuse 59%, spine 0) passed and its report said "within budget"; the orchestrator's check of the printed table caught it, part A re-cut it to 5 new items, and lessons 11 and 12 are now listed. Lesson 10 counts 8 new items (allowed by the owner). Found: a lesson's phrase ids follow its text, so a rewritten line moves rows, checks, save fixtures and tests; an NPC's question should name only what that NPC can know; `scripts/test.sh fast` skips the Slow and model-gated lesson tests, so part A's fix left `YesterdayLessonTests` and `YesterdaySpokenTests` stale (part B fixed them) and a display test (`NamePlatesTests`, a hard-coded `--skip-to-session 10`) failed the first gate; Vosk hears «Fue a la panadería» as «fue al al» at lesson 11's prompts (Z14 part A looks at the hearing list); the core reads neither negation («no haré pan» `unknown`) nor «Luz y Mar comieron pan» (`luz` as the item). The second gate failed O15 on memory (M112). Timing FLAKY: `ChunkIndexTests.ADigestOfALargeWorldIsCachedUntilTheNextEdit` (passed alone; two agents building).
- **Z14, lesson 13 and the book's end (2026-12-07).** Merge `0005071d` (gated `--pr`: 16,630 passed, timing 24, fuzz 148, no flaky). Two agents, one branch. Found: (1) a learner line that changes must change in its prompt's answer set too: the answer set is Vosk's hearing list (`UtterancePipeline.BuildRequest`), and lesson 11's prompts kept the river after Z13 moved the lines to the bakery, so «panadería» was heard as «al» (fixed); (2) `world.json`'s `about` text is part of the state digest, so editing it moves `save-v14.json`'s `stateDigest`; (3) `scripts/test.sh fast` skips `PassLockTests` (World.Tests): a change of `requiredLessons` needs that project run; (4) deleting a lesson's prompts moves identity-baseline `pipeline` hashes (111 here); (5) an optional lesson's review steps must name phrases an earlier lesson teaches (`en-la-panaderia` named untaught ones; fixed); (6) declaring a verb form another lesson already owns fails `VerbLessonTests`; (7) scripted-run PNGs and `sounds.log` gains are not byte-stable on an unchanged binary: compare the text outputs; (8) part A read `free` instead of `available` and skipped its game runs; part B ran them for both. Core gaps found and left: «Buenas tardes, Luz» at `baker-open` is `unknown`, «Me llamo Mateo» at the open prompts reads `ask_name`, «Hola, quiero vender madera» reads `greet` (`docs/open-items.md` section 4). Orphaned pools, rows and prompts of the old lesson 13 are kept (free talk and tests still name them); deleting them is a clean-up.
- **Z15, the old lesson 13's unused content (2026-12-07).** Merge `4a3f0795`. Deleted 7 NPC pools, 6 heard rows and 3 prompts (`lesson-cheaper`, `lesson-will-sell`, `lesson-market`) with their answer sets and speech: pools 487 to 480, phrase rows 184 to 178, speech files 1998 to 1978, identity baseline 7 entries. Kept 7 said rows that free talk or a live answer set reaches (`vendo-madera`, `cuanto-es-todo`, `puedo-pagar-con-fruta` in the baker's and farmer's focus; `es-muy-caro`, `mas-barato-que`, `manana-vendere-fruta` in `people-farmer`; `compre-tres-manzanas` in `supplies`); their `prompt` field and 18 intent examples moved to `farmer-open` or `stall-need`. **Timing under load:** the gate's timing step failed `StreamedWorldTimeTests` (a column's band 2.8 to 4.4 ms against 2.6, a plan 0.8 against 0.8) with another agent building (load about 12); the pre-Z15 tree failed the same way at the same load, and the Z14 gate passed it at low load. A gate run beside a building agent can fail this budget; re-run the timing step when the machine is quiet. `ChunkIndexTests` digest cache FLAKY again.
- **Z16, the review of PR #100 (2026-12-08).** Merge `99608e97`. Lessons graded by intent alone accepted a swapped value (quince for veinte, caro for barato, the river for the bakery): a step or check item now declares `slot` (`qty=15`, read from the core's slots) or `word` (a lemma from the word readings) with a `valueRetry` line; a wrong value is a miss, not a use of the phrase, and the validator holds each to its own phrase. Declared on lesson 13's `k1-loaves`, `k1-more`, `k4-cheap`, `k5-dear`, `k3-sell`, lesson 5 `b4-two`, lesson 11 `a1-mar` and `a2-went`, lesson 12 `m2-go` and seven checks; not on `b5-coins` («No tengo monedas» is right there). Three tests had pinned «al río» as right at lesson 11 (the bug); moved to the bakery. Also: the last recap names the optional bakery class; `k2-wood`'s text matches its trigger; `lesson-dear` hears «la manzana es barata»; the one vosotros line («¿Adónde fuisteis?») is «¿Adónde fueron?» (re-rendered; a test now scans dialogue and phrase rows for vosotros forms); `TenseLessonTests`' general tests moved to lesson 10. Found: `scripts/test.sh fast` leaves out `SpanishIdentityTests.TheHashesMatchTheFrozenBaseline`, so an agent that edits content must run `tests/Vocaterra.Nlp.Golden.Tests` whole (Z16's first `--pr` gate failed on it). A changed dialogue line also leaves its old entry in `content/grammar/game-v1-cache.json`, which only CI's `languagetool` job prunes; the agent's content loop does not (CI run 47954055317, fixed from its artifact).
- **CLm5, PR #99 merged in (2026-12-07).** `origin/main` at `a7665ff9` (Z13's lessons 11 `ayer-en-el-pueblo` and 12
  `manana-en-el-pueblo`, core M112). The first merge without the migration tools: main's content converted by hand to `<owner>.<name>`
  (4 pools new, 4 gone, 9 changed; 3 prompts and 3 answer sets new; lessons' `speakers` tables; 14 recordings moved, 24 changed in place, 12
  removed, none re-rendered; main's speech-index entries said speaker `villager`, which would have re-rendered 14 files, now `mayor`).
  The CLI answers at each new prompt match `main`'s under the old ids (verdicts and lines; only `mayor.open`'s variant differs, CL09's
  draw shift). Save `save-v14`'s digest moved; the end-to-end goldens did not. Two fuzz fixes: the fuzz catalog's lengths follow the expanded
  agent files (M112 with M125), and five `KnownTolerances` rows for prompts without their own `allowedIntentIds` or `slotGrammarIds`
  (CL08's defaults supply them; it had failed once on seed `fce9K_0fXa58`, latent since CL08). Content hash `9e8cb938…`. Gated `--pr`
  (merge `7cddb447`): 17,294 passed, 9 skipped; timing 24; fuzz 150/150; licence scans passed; no flaky. Seen in the spot-check, also on
  `main`: `el domingo compré pan` at `ayer-en-el-pueblo.domingo_bought` fills the item slot with `domingo` (accepted, correctness 1).
- **CLm6, CL24 and M127, gated together (2026-12-08; PR #91's second review).** CLm6 merged `origin/main` at `94a4e77d` (PR #98, NLP
  tightening): only the identity baseline conflicted; re-recorded, its 2,743 moved stage hashes are exactly the (id, stage) pairs #98 moved
  on `main` (the `pipeline` stage differs from main's on every entry only because the prompt id is inside it, CL09); one #98 test named an
  old prompt id (`lesson-name-it` → `first-class.name_it`). CL24: `behaviours/README.md` (hashed, so the bundle hash moved to
  `6e36e67c…`), `content/notes/README.md` and two schema examples no longer name removed tools or `villager`. Batched gate `--pr` (merges
  `52a7407a`, `90faa081`, `4399bb68`): 17,364 passed, 9 skipped; timing 24; fuzz 150/150; licence scans passed; no flaky. Test time 882 s to
  1,078 s (+22 %: #98's new tests and a machine load of about 15 from other sessions).
- **CL25, PR #91's third review (2026-12-08).** An outside review found five bugs, all from this branch. (2) `SpeechLines.BaseSpeaker`
  called `First` on roster NPCs while `IsSharedByNpcs` counted agents, so two agents without an NPC entry naming one pool (normal while
  authoring) crashed `GameData.Load` uncaught in every program. Now a pool is shared only when two of its users are the guide or roster
  NPCs, and `BaseSpeaker` falls back to the guide; the validator already reports "the agent '…' has no NPC file" (3 tests,
  `SpeechNpcLessAgentsTests`). Speech unchanged (0 to render). (3) The gate, `content.sh` and CI called `scripts/lib/host-pools.sh` without
  the bundle they lint, so it read whatever `VOCATERRA_CONTENT_DIR` named, and a missing file gave an empty list; each caller now passes
  its bundle, and a folder without `manifest.json` exits 1 (the two game files stay optional; layouts are not followed, noted in the
  script). Same host-pools list on `content/game-v1`. (1) went to core M129; (4) and (5), `LayoutSource` symlink loops and repeated trailing
  slashes, are unreachable without a layout file and are recorded in the series plan's status section. Gated with M129 (see
  `docs/nlp/findings.md`). Spot-check: the demo line, `hola, buenos días` at `mayor.open`, `quiero pan` at `shopkeeper.need`, `gracias` at
  `farmer.open` as before (`quiero pan` at the yes-no prompt `shopkeeper.offer` is unknown by design).
- **CLm7, `main` merged in after PRs #100 and #101 (2026-12-08).** `origin/main` at `b33dd3a3` (Z14 to Z16 with core M113 to M117; the
  fuzz soak workflow), all in the old names, merged with 117 conflicting files and converted to the CL09 names by hand (the rule: `main`
  decides what exists and what it says, the branch how it is written). `ayer-y-manana` is deleted with its pools, prompts, answer sets and
  64 recordings; lesson 13 `el-mercado` gained `el-mercado.{more,need,price,pay,coat,coat_price,coat_bye}`, lesson 10 `ayer.ayer_more`; the
  pass lock ends at `el-mercado`. Two names chosen: `shopkeeper.lesson_need` (main's `guide.lesson.shop.need`, still used by
  `el-mercado`'s shopkeeper) and `ayer.ayer_more`. Identity: all 6,457 corpus inputs kept (108 new from `main`); against main's baseline
  every input keeps every stage hash but `pipeline` (it holds the prompt id), and main's 577 render lines map onto the branch's 501
  (the `small_talk` merges) with no render hash moved. The `save-v14` digest differs from main's because the branch's `world.json` bytes
  do. One code fix: main's new check message literal `"game/checks.json"` now reads `GameFiles.Checks` (`ContentPathGuardTests`). As in
  CLm4 to CLm6, two NPC replies pick a different variant of the same pool (the draw is seeded by the pool id). **Lesson:** the merge
  silently dropped one of main's commits, `a6bcebc2` (the `languagetool` CI job renamed `grammar-check`; 8 files left at the branch's
  side, no conflict marker), found by the orchestrator's check that every non-speech file `main` changed since the merge base differs from
  the pre-merge branch; re-applied (`b74b1f4d`) and `CLAUDE.md`'s CI line fixed in the record. Run that check after every hand-resolved
  merge. Gated `--pr` (merge `749af8da`): 17,410 passed, 9 skipped; timing 24; fuzz 151; no flaky; content hash `bc481e46…`. Spot-check:
  the demo, `buenas tardes, Luz` (greet), `tienes quince panes` at `el-mercado.loaves` (state_have pan/15), `el pan es barato`
  (describe), `compré madera también` at `ayer.ayer_more`, `quiero pan` at `shopkeeper.need`.
- **Flaky timing test in the core's M140 `--pr` gate (2026-12-08, `feature/nlp-testing`, merge `068dae98`).**
  `Voxel.ChunkIndexTests.ADigestOfALargeWorldIsCachedUntilTheNextEdit` failed in the serial timing step and passed alone (FLAKY); the change
  under gate touched only core tests, and the same test passed in the previous `--pr` gate an hour earlier. Load on the machine was about 10
  (another session's tests). Watch it: a second FLAKY makes it a milestone (CPU time instead of wall time, or a wider budget).

- **The worktree pool's marker file was committed by an agent (2026-12-12, `feature/diary`, DY01).** `.worktree-pool-owner` sits at
  the root of each pooled worktree, but `.gitignore` covered it only under `.claude/worktrees/`, which does not apply inside the worktree. A
  `git add -A` committed it. The orchestrator untracked it on the branch, and `.gitignore` now names the file.
- **`scripts/content.sh` ran a stale prebuilt Host DLL in a pooled worktree (2026-12-12, DY01),** which gave 99 bogus validation errors.
  `VOCATERRA_CONTENT_BUILD=1` builds from source. The pool keeps `bin/` warm on purpose, so the script should notice a DLL older than its
  sources. Not yet a milestone.
- **M141 moved one identity-baseline input (2026-12-12, DY02).** «dónde habo dibujo»: `dibujo` is now read as the noun, because a finite
  verb after `haber` is now an error. Tags, verdict and recast are unchanged. The first gate failed on it, and the baseline was re-recorded
  in its own commit (`19fd4b28`).

- **First journey (ON01–ON07, 2026-12-16).** The seed 42 [scripted walk](scripted-runs.md) uncovered a gap between
  speech and visible history. The console reported Luna's thanks and her voice received the line, but an earlier
  conversation suppressed the new text. A delivery now adds a line even on a returning visit, and replay uses that line.
  Letting the handover event complete the checklist before consuming supplies also preserves the completion tick
  and clears the pin. The run reached the inn and woke on day two. Live learner pace and listening comfort still need observation.
- **First journey save fixtures (2026-12-16).** Adding the two lines heard on the walk brought the journal to
  180 phrases. The host order test and the atmosphere, generator and needs save tests still expected 178.
  The gate reported the three save checks as flaky because it retried after the fixture update. Both full
  suites passed with the ordered list and the two format 16 fixtures updated in `82d4b9de`.
- **Lesson conversations (2026-12-17, [QA report](../qa-reports/2026-12-17-language.md)).** Repeating a question could lose an
  invitation or play the wrong line on return. Tests now cover all seven teachers. Shop exercises check the item, quantity and
  direction of a trade before changing the inventory. The speech sweep caught two incomplete transcripts despite successful
  grades. A lone “Sí” can still sound like “sé” to Vosk, so Luna offers “Sí, es agua” for the water question.
