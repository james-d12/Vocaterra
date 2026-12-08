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
- **Z12, lesson 10 `ayer` (2026-12-07).** Merge `8fe3f2ec` (16,638 passed, timing 24, fuzz 147, no flaky). The first agent stopped half way; its work was kept and a second finished it. Z12's Opus review found the draft's preterites of states unnatural («Ayer no tuve monedas», «Ayer quise pan», «Ayer necesité agua»); the owner chose natural lines (D-game-38). Found: with a time word a wrong tense is only the core's `conj.tense` slip, so the lesson's tense retry fires only without one; the tense check reads the first verb only («Ayer fui a la panadería y compro pan» passes); the strict lint needs `lint.allowRuleOnly` for an example no slot grammar matches. Core gap pinned in `TaughtInFreeTalkTests.CoreGaps`: «Ayer tuve que ir a la panadería» reads `state_action` at `villager-open` (as `personas`' «tengo que»). `ayer` and `ayer-y-manana` share session 8 until Z14.
- **Z13, lessons 11 and 12 (2026-12-07).** Merge `2351f3c1` (gated `--pr` with M112: 16,728 passed, timing 23 and one flaky, fuzz 148). Two agents, one branch. **Budget miss:** `LessonBudgetTests.RewrittenLessons` listed neither lesson 10 nor 11, so part A's first lesson 11 (new 10, reuse 59%, spine 0) passed and its report said "within budget"; the orchestrator's check of the printed table caught it, part A re-cut it to 5 new items, and lessons 11 and 12 are now listed. Lesson 10 counts 8 new items (allowed by the owner). Found: a lesson's phrase ids follow its text, so a rewritten line moves rows, checks, save fixtures and tests; an NPC's question should name only what that NPC can know; `scripts/test.sh fast` skips the Slow and model-gated lesson tests, so part A's fix left `YesterdayLessonTests` and `YesterdaySpokenTests` stale (part B fixed them) and a display test (`NamePlatesTests`, a hard-coded `--skip-to-session 10`) failed the first gate; Vosk hears «Fue a la panadería» as «fue al al» at lesson 11's prompts (Z14 part A looks at the hearing list); the core reads neither negation («no haré pan» `unknown`) nor «Luz y Mar comieron pan» (`luz` as the item). The second gate failed O15 on memory (M112). Timing FLAKY: `ChunkIndexTests.ADigestOfALargeWorldIsCachedUntilTheNextEdit` (passed alone; two agents building).
- **Z14, lesson 13 and the book's end (2026-12-07).** Merge `0005071d` (gated `--pr`: 16,630 passed, timing 24, fuzz 148, no flaky). Two agents, one branch. Found: (1) a learner line that changes must change in its prompt's answer set too: the answer set is Vosk's hearing list (`UtterancePipeline.BuildRequest`), and lesson 11's prompts kept the river after Z13 moved the lines to the bakery, so «panadería» was heard as «al» (fixed); (2) `world.json`'s `about` text is part of the state digest, so editing it moves `save-v14.json`'s `stateDigest`; (3) `scripts/test.sh fast` skips `PassLockTests` (World.Tests): a change of `requiredLessons` needs that project run; (4) deleting a lesson's prompts moves identity-baseline `pipeline` hashes (111 here); (5) an optional lesson's review steps must name phrases an earlier lesson teaches (`en-la-panaderia` named untaught ones; fixed); (6) declaring a verb form another lesson already owns fails `VerbLessonTests`; (7) scripted-run PNGs and `sounds.log` gains are not byte-stable on an unchanged binary: compare the text outputs; (8) part A read `free` instead of `available` and skipped its game runs; part B ran them for both. Core gaps found and left: «Buenas tardes, Luz» at `baker-open` is `unknown`, «Me llamo Mateo» at the open prompts reads `ask_name`, «Hola, quiero vender madera» reads `greet` (`docs/open-items.md` section 4). Orphaned pools, rows and prompts of the old lesson 13 are kept (free talk and tests still name them); deleting them is a clean-up.
- **Z15, the old lesson 13's unused content (2026-12-07).** Merge `4a3f0795`. Deleted 7 NPC pools, 6 heard rows and 3 prompts (`lesson-cheaper`, `lesson-will-sell`, `lesson-market`) with their answer sets and speech: pools 487 to 480, phrase rows 184 to 178, speech files 1998 to 1978, identity baseline 7 entries. Kept 7 said rows that free talk or a live answer set reaches (`vendo-madera`, `cuanto-es-todo`, `puedo-pagar-con-fruta` in the baker's and farmer's focus; `es-muy-caro`, `mas-barato-que`, `manana-vendere-fruta` in `people-farmer`; `compre-tres-manzanas` in `supplies`); their `prompt` field and 18 intent examples moved to `farmer-open` or `stall-need`. **Timing under load:** the gate's timing step failed `StreamedWorldTimeTests` (a column's band 2.8 to 4.4 ms against 2.6, a plan 0.8 against 0.8) with another agent building (load about 12); the pre-Z15 tree failed the same way at the same load, and the Z14 gate passed it at low load. A gate run beside a building agent can fail this budget; re-run the timing step when the machine is quiet. `ChunkIndexTests` digest cache FLAKY again.
- **Z16, the review of PR #100 (2026-12-08).** Merge `99608e97`. Lessons graded by intent alone accepted a swapped value (quince for veinte, caro for barato, the river for the bakery): a step or check item now declares `slot` (`qty=15`, read from the core's slots) or `word` (a lemma from the word readings) with a `valueRetry` line; a wrong value is a miss, not a use of the phrase, and the validator holds each to its own phrase. Declared on lesson 13's `k1-loaves`, `k1-more`, `k4-cheap`, `k5-dear`, `k3-sell`, lesson 5 `b4-two`, lesson 11 `a1-mar` and `a2-went`, lesson 12 `m2-go` and seven checks; not on `b5-coins` («No tengo monedas» is right there). Three tests had pinned «al río» as right at lesson 11 (the bug); moved to the bakery. Also: the last recap names the optional bakery class; `k2-wood`'s text matches its trigger; `lesson-dear` hears «la manzana es barata»; the one vosotros line («¿Adónde fuisteis?») is «¿Adónde fueron?» (re-rendered; a test now scans dialogue and phrase rows for vosotros forms); `TenseLessonTests`' general tests moved to lesson 10. Found: `scripts/test.sh fast` leaves out `SpanishIdentityTests.TheHashesMatchTheFrozenBaseline`, so an agent that edits content must run `tests/Vocaterra.Nlp.Golden.Tests` whole (Z16's first `--pr` gate failed on it). A changed dialogue line also leaves its old entry in `content/grammar/game-v1-cache.json`, which only CI's `languagetool` job prunes; the agent's content loop does not (CI run 47954055317, fixed from its artifact).
