# The game's findings log

Section 5 of the [game implementation plan](implementation-plan.md), in its own file since 2026-11-09 so that the plan stays short enough to
read at the start of a session. One entry per milestone or finding; a new entry goes at the end. A reference elsewhere to
"the game plan, section 5" means this file. What is still open is collected in [open-items](../open-items.md).

Facts that shape the plan. Each one names its source; the core's own findings stay in the core's plan.

- **Origin of this repository.** The game design (`docs/game/specification.md`) moved here from the core on 2026-10-20 with its text unchanged
  (core M19c). The game-side text the core removed on 2026-10-21 (M19e) is kept here: the mechanics the core's design listed (spells, trade,
  quests, agent dialogue; sections 4.1 and 4.2 build on them), the engine and language questions (D-game-1 and the findings below), the
  open product questions (agent dialect, free conversation mode), the roadmap wording (the first target a host can use is the design's
  Phase 1), and the Terraria lineage note (XNA to MonoGame). The removed text was `docs/game/NOTES_FROM_CORE.md`, deleted at G0.
- **Engine.** The core's research report suggested Godot .NET; MonoGame, Bevy, macroquad and Ebitengine were the alternatives. The core is
  C# (ADR 0001). D-game-1 is open (`docs/game/decisions.md`).
- **Agent speech dialect.** The default dialect for agent speech is decided in the core (ADR 0005). Whether a player chooses another is the
  game's decision and is open. Recorded for the game's design, not yet decided.
- **Free conversation mode.** The design's Phase 3 (cache and advisory) and whether it ships at all is a product decision for the game and is
  open. The core calls it the optional conversation mode.
- **Core follow-ups for the game (M19c to M19e).** The repeat-count helper and prompt text arrived in core M19d (requests row CR-001, done).
  Remaining game-side items: G1 (adopt the helpers and show `PromptSpec.Text`), the submodule route in the README and ARCHITECTURE (G1),
  and the bundle re-sync (G2). The core's own follow-ups (the lexicon, the tool's natives, the README count) are not the game's.
- **The bundle.** `content/game-v1` has 19 files and hash `d45b8012dde06bdd54039c4857849709a88e96e11802b960f5c5b36795a26b3f`. The core's
  sample at `db39999` has 23 files and hash `cedb97c4d068221c58b86c4a69dc23fa081d6eda8ecb96dc068361bc5c3afad1`, so the game's copy predates
  core M17b-core and M19d. The sample's `ATTRIBUTION.md` says the game loads at run time and the licence is not chosen; the game's copy keeps
  that wording until G2 (a content edit, through the procedure in section 3).
- **`cefr-check`** scans dialogue templates only, not prompt text (core M19d finding).
- **The content tool** is 218 MB as a package, because `PackAsTool` bundles every native runtime (core D2 applies: local installation only).
  Installed under `.tools/` it takes about 0.8 GB. The script installs it once per version (`TOOL_VERSION` in `scripts/content.sh`).
- **Build and package size.** A full build writes about 3 GB into the submodule's `artifacts/` and `bin/`; a worktree needs its own pack
  (the submodule is not initialised in a fresh worktree). Plan disk use before launching several agents.
- **NuGet cache.** NuGet keeps every restored version under `~/.nuget/packages/vocaterra.nlp.*`, so a rebuilt 0.1.0 is ignored. A pin bump
  must delete those folders before restore (the role file's bump procedure does this).
- **The sandbox** refuses command lines containing the shell builtin words `eval` and `hash`, which the content tool's `hash` subcommand
  also uses. Run such a command from a wrapper script kept outside the repository.
- **The parked workflow** `.github/workflows-pending/ci.yml` is a copy of the core's CI, not the game's: it names core test projects and the
  core's feed. It is left as it is (D-game-3, deferred); rewrite it before anything is activated.
- **Setup (G0).** The old `scripts/content.sh` refused any option after the bundle directory, so `hash --bundle-id` could not run; the new
  script passes options through. The old `nuget.config` pointed at a folder named `SpanishLearningGame`, which no longer exists.

- **R1 (prototype research, 2026-10-21).** `docs/research/2026-10-21-prototype-research.md` and `prototype-plan.md` propose three new projects
  (`Vocaterra.Simulation` with no packages and no engine, `Vocaterra.Game` on the packages, `Vocaterra.MonoGame` for the only engine code),
  milestones P1 to P10 with P3 (the guide, typed) as the smallest slice that proves the language core in game, core requests CR-002 to CR-009 (only
  P8, the guide speaking, is blocked, on CR-006), and decisions D-game-5 (CC0-only assets) and D-game-6 (when a noun counts as known). None of
  it is adopted until the owner answers. Not verified by running: MonoGame 3.8.6 DesktopGL on SDK 10.0.402, MonoGame's `Microphone` on Linux,
  the Spanish glyphs in the candidate fonts, Kokoro's Spanish speaker ids. Greyscale is planned as a CPU-made grey atlas, because MonoGame
  shader compilation on Linux still needs Wine.

- **Prototype adopted (owner, 2026-10-21).** P1 to P10 and the three-project layout are in section 4; D-game-1 (MonoGame for the prototype),
  D-game-5 (CC0 only) and D-game-6 (three correct spoken uses in three turns; typed input full credit until P5, then half) are decided. Core
  requests CR-002 to CR-008 are open; CR-009 (`net8.0` target) is filed only if the P10 spike fails on `net10.0`. Voice in: Vosk small first,
  Parakeet after the core's M24 speech check. Nothing in the prototype is gated behind language (research recommendation, the orchestrator's
  default until the owner says otherwise).
- **Worktrees and the feed.** A worktree's submodule is empty, so agents restore from the main checkout's feed with
  `-p:RestoreSources="/home/user/Dev/Vocaterra/external/Vocaterra.NLP/artifacts/feed;https://api.nuget.org/v3/index.json"` instead of packing
  the core again (about 3 GB each).

- **G1 (2026-10-21).** The host's `NextRepeatCounts` is gone; `ConversationSession.Evaluate` carries the context with
  `ConversationContext.Next` (which calls `RepeatCounts.Next`). Bug fixed: a repeat count at `int.MaxValue` wrapped to `int.MinValue` under the
  old rule (test `RepeatCountsStopAtIntMaxValueInsteadOfWrapping`). The text loop prints `PromptSpec.Text` as an `agent:` line before each
  turn (`VerdictReport.WritePrompt`); `--transcript` output is unchanged. The bundle has no prompt text yet, so nothing shows until G2. The
  session keeps its per-agent state map, because `Next` carries only the utterance's agent. Tests: 10.

- **G2 (2026-10-21).** `content/game-v1` now carries the core sample's generic intents (`confirm`, `deny`, `farewell`, `thank`,
  `introduce_self`), four new answer sets, the blacksmith's `confirming` state (buy, then confirm or deny) and text on all 18 prompts; bundle
  hash `88c4edb5…`, 23 files. No merge conflicts: the game's copy was a strict subset of the sample. Recurring cost of tracking the sample:
  three of the sample's new templates fail the game's A1 check (reworded: `confirm_prompt`, `thank_reply.1`, `introduce_reply.1`), the sample's
  `ATTRIBUTION.md` must be rewritten for `game-v1` each time, and the bundle id reset. `cefr-check` only lists unlisted lemmas and never fails;
  27 A1 and 15 A2 lemmas in pre-G2 lines are unlisted (e.g. `herrería`, `moneda`, `oro`), left for a content pass. Core requests CR-010
  (`cefr-check` reads prompt text) and CR-011 (the sample's `ATTRIBUTION.md` is written for the game) added. Tests: 14.

- **D-game-4 decided (owner, 2026-10-21): diverge fully.** `README.md` (Content section) and `content/game-v1/ATTRIBUTION.md` still say the
  bundle tracks the sample; P3, the next content milestone, rewords both (the notice is bundle content, so it goes through the hash procedure).

- **P1 (2026-10-21).** `src/Vocaterra.Simulation` (`net8.0;net10.0`, no package or project references; only the net10.0 build is run here,
  since only the .NET 10 runtime is installed). Facts later briefs must carry:
  - The class is **`GameSimulation`**, not `Simulation`: a type named like its namespace breaks name lookup from `Vocaterra.Game`.
  - Position is integer units of 1/4096 tile, y grows down, `PlayerState.X/Y` is the box's top-left; the front-end converts to pixels.
  - Commands are held levels sent every tick (`PlayerCommand` kinds `MoveLeft`, `MoveRight`, `Jump`; two int arguments reserved for P6);
    jump has a rising edge, a 6-tick buffer and coyote time. `Tick / 60` is game time; the front-end owns the clock and the accumulator.
  - Out of the grid is solid; trunks and leaves are walk-through; 1-tile step-up.
  - Generation passes (`IGenerationPass`, `WorldGenerator.DefaultPasses`: terrain, layers, grass, forest, spawn) and `TileGrid.SetTile` are
    internal, so P6 and P7 add code inside the assembly. The grass pass scans the grid, so caves added before it get grass at their mouths.
    Any pass change bumps `WorldGenerator.Version` and the golden.
  - Seed 42 golden (1024 x 512, version 1): `0505865b…58a2`; spawn (512, 182). `Chunk.Dirty` is cleared after generation, for saves.
  - `ComputeStateDigest()` recomputes everything per call: cache it before it becomes a per-frame cost.
  - `DeterminismRulesTests` scans the source for banned tokens (`System.Random`, `DateTime`, `Math.Sin`, `Math.Sqrt`, `Math.Floor`,
    `Math.Round`, ...) and checks the project has no references.
  - Not done: the research's "a tree within 20 tiles of spawn" (P3 needs a tree for its demo; P3 or P7 adds it), caves and ores (P7).
  Tests: 82 (68 simulation).

- **P2 (2026-10-21).** `src/Vocaterra.MonoGame`: MonoGame.Framework.DesktopGL 3.8.6 and FontStashSharp.MonoGame 1.6.2 (both ship `net8.0`/
  `netstandard2.0` and run unchanged from `net10.0` on Linux: the research's open point is settled). Font: Pixel Operator (CC0, checked on
  three sources), `assets/fonts/pixel-operator/`, recorded in `assets/ATTRIBUTION.md`. Layout: `Frontend/` holds engine-free, tested classes
  (`TickAccumulator` with integer micro-ticks and a 5-step cap, `IFrameClock` real and fixed, `CommandMapper`, `ScriptedInput`, `Camera` with
  `ScreenToTile` for P6, `TileArt`); the root holds the MonoGame wiring (`VocaterraGame`, `WorldRenderer`, `TileAtlas`, `FontProvider`) and
  the plug-in point **`IFrameLayer`** reading a `FrameView` (the debug overlay is the first layer; P3's dialogue panel is the next). MonoGame
  calls `Update` once before the first `Draw`; the game skips it so tick counts match frames. Verification: `--screenshot <png> --frames <n>
  --walk-right <ticks>` needs a display (`DISPLAY=:0` here, or `xvfb-run -a`). Not built yet: text entry and input focus (P3), mouse
  commands (P6). Tests: 140 (58 front-end, including a hand-written TrueType cmap reader that checks the Spanish letters).

- **P3 (2026-10-21): the language core works in game.** Walk to the guide, T, type `¿dónde está el árbol?`: the packages evaluate it
  (`ask_directions`, 100 %, about 14 ms warm in the running game, 77 ms for a cold first turn, hence `GuideService.WarmUp()`), the guide's
  state machine moves to `pointing`, and she answers `El árbol está allí, a la derecha, a ocho bloques.` with an arrow and a marker on the
  nearest trunk. Facts later briefs must carry:
  - `src/Vocaterra.Game`: `GameSession` (owns the simulation, bundle, stored time = fixed start + `Tick/60`, conversation, guide, pointer),
    `GuideService.Say` → `GuideTurn` (plain values, no time), `WorldFacts` (nearest by squared distance, then row, then column; distance is
    the larger axis; Spanish number words), `GuideNpc` (lives in the game layer, placed 8–28 columns from spawn away from trees),
    `TypedUtteranceEvaluator` (the shared call sequence; **the console host now references `Vocaterra.Game`** and its demo is unchanged).
  - The namespace `Vocaterra.Game` hides `Microsoft.Xna.Framework.Game` inside `Vocaterra.*`: the front-end names the base class in full.
  - The guide's world line is rendered by the game from bundle pools outside the replay record (the CR-003 workaround).
  - Generator version 2 adds a `spawn-tree` pass (a tree within 20 columns of spawn); the seed-42 golden is unchanged, since seed 42 already
    had one.
  - Bundle `b293879d…`, 26 files: agent `guide` (`idle`, `talking`, `pointing`), intents `ask_directions`, `ask_what`, `ask_help`, prompt
    `guide-open`, host events `guide.point`, `guide.identify`, `guide.help`; `lexicon/world.json` (accepted by the 0.1.0 loader, which bears on
    CR-007). The agent added `árbol`, `piedra`, `flecha`, `guía` and `bloque` to the game's `cefr/a1.txt` so the guide's templates pass; the
    list is game-owned since D-game-4, but `flecha`, `guía` and `bloque` are not standard A1 words: review in a content pass.
  - Core gaps: **CR-012** (the pipeline reads repeat counts as including the current utterance, but `Next` carries them as before, so the
    second identical mistake still gets a first-time recast; the guide works around it by evaluating twice, which is pure, the console host
    keeps the old behaviour) and **CR-013** (accent-insensitive lookup is only a fallback, so `dónde esta el arbol` gave a false
    `gender.agree`; worked around with a lexicon entry for `esta` as a form of `estar`, and recasts keep the unaccented `esta`).
  - Text entry: Spanish characters through text events, plus Alt+vowel for á é í ó ú, Alt+N for ñ, Alt+/ for ¿, Alt+1 for ¡; input focus
    moves to the panel while it is open. `--say "<line>"` (repeatable) and `--content <dir>` script the demo for screenshots.
  - Not done: evaluation is synchronous (P5 moves it to a worker); only árbol, hoja, hierba, tierra, piedra and roca map to tiles; `¿qué es
    esto?` with the mouse is tested but not run live; a real Spanish keyboard layout was not tried. Tests: 290.

- **P4 (2026-10-21, merged `00c6c44`, Haiku 5.5).** Catalogue nouns gain colour as the player uses them. `game/nouns.json` (hand-authored,
  in the content hash: trunk and leaves `árbol`, dirt `tierra`, grass `hierba`, stone `piedra`, air colourless; items empty until P6, a test
  enforces it); `NounCatalog` (articles, gender, plural from the bundle; reads the file after `ContentLoader.Load`, the CR-007 workaround;
  `CatalogueNounsOf` is the CR-002 workaround); `WordProgress` (heard, read, spoken, correct, known; credit in units, 6 per use and 18 to
  know, input kind credit in `CreditRules`, one credit per lemma per turn); `name_object` intent graded in the game against the cursor's
  tile (core gap **CR-014**). Front-end: grey atlas made on the CPU (`Greyscale.ToLuma`, integer), drawn under colour at alpha =
  saturation; journal (J), "¡Nueva palabra!" toast; `--point`, `--point-nearest <noun>`, `--journal`. Bundle `b4c5c674…`, 27 files.
  Verified by the orchestrator: three `es un árbol` turns at a tree make trees fully coloured and `el árbol` known ("conocida", three
  pips); one turn gives a third. Facts later briefs must carry:
  - `WorldFacts.NounOfTile(Leaves)` is now `árbol` (was `hoja`), so colour and the guide's identify agree.
  - `GameSession` takes a `NounCatalog` (fourth argument); `GuideTurn` has `Slots`, `GuideError` has `Span`.
  - Any communicated turn credits the catalogue nouns it uses correctly, so the P3 demo line `¿dónde está el árbol?` also prints
    `word: el árbol, 1 de 3`. `es un arbol` (no accent) is `name_object` with no error and earns credit; `la árbol` is an unknown intent with
    `gender.agree` on `la` and earns nothing.
  - For P5: D-game-6 gives spoken input full credit (three turns to know) and typed input half credit from P5 (six turns); change
    `CreditRules.Default` for typed input only.
  - Deviations: "read" counts once per journal opening (no clock in the front-end); unseen nouns are listed as `¿?`; "heard" includes
    feedback lines; art is still the code-drawn placeholders (no Kenney files fetched).
  - Content pass item: the core sample's recast pool praises after a recast ("Ah, el árbol. ¡Perfecto!"), and a bare noun phrase (`la
    árbol`) gets that praise followed by "No te entiendo"; reword `feedback.recast` and consider an intent for a bare noun.
  - Environment bug (found by the agent): the shared `~/.nuget/packages` held a core worktree's 0.1.0 (source
    `Vocaterra.NLP/.claude/worktrees/agent-a70557e8…`), which turned three P3 recasts into hints. Fixed in the gate (game-only package
    folder, core packages cleared each run; the build log names the package source). Tests: 290 to 329.

- **P4b (2026-10-21, merged `b433647`, fix `9ce62ef`, Sonnet 5.5).** D-game-6 as amended by the owner: spaced colour. `CreditRules`
  holds the gaps (`DefaultGapSeconds = [600, 3600]`, the last repeats); `WordRecord` has `LastCreditedAt`, `LastCreditedSession`,
  `Lapses`; `WordProgress` takes a `Session` (1 for a new game; P9 bumps it on load) and returns a `CreditOutcome` per noun (`Credited`,
  `TooEarly` with seconds remaining, `Wrong`, `NamedWrong`, `NoTarget`); `DueWords` orders most overdue first, then ordinal lemma.
  `GameSession.SkipTime`, `BeginTalk` (the guide asks "¿Qué es esto?" about the first due word with an example in range, arrow and a `¿?`
  marker; prompt `guide-review`, pool `guide.review.ask`; the answer is graded against the pointed tile), `EndReview` (Esc ends a review).
  Front-end: "Bien. Repasa más tarde." toast and panel line; journal shows `otra vez en 8 min` / `lista para repasar`; launch options
  `--skip <minutes>` and `--talk` (ordered script steps). `cefr/a1.txt` gained `esto`. Bundle `6a3750bc…`. Tests 329 to 371.
  - Orchestrator spot-check found a loophole (fixed in `9ce62ef`): after a wrong review answer the guide says the word ("No, es un
    árbol.") and copying it earned the spaced credit; and naming with no target earned colour while the guide said "No sé qué es". Now a
    word the guide reveals has its gap restarted (a lapse, no credit lost; untouched if it has no credit or is known), and a name with no
    target earns nothing (`NoTarget`). Verified: the copy is `TooEarly`, the same answer 11 minutes later is `2 de 3`.
  - Orchestrator defaults the owner may overturn: a wrong name earns no colour and does not raise "bien"; uses after a word is known are not
    spaced (only counts change); Esc during a review ends it.
  - Core gap **CR-015**: the core has no host-initiated agent turn, so the review question is a host line outside the replay record.

- **P6 (2026-10-21, merged `57244dd`, Haiku 5.5).** Mining, placing, inventory and the wider world of things (section 4.3, P6 row).
  Simulation: tiles `Sand`, `Flower`, `Mushroom`, `Planks`, `Door`, `Table`, `Chair`, `Bed`, `Chest` (ids 6 to 14); `TileDefinition`
  mining ticks, tool and drop; `Items/` (`ItemId`, `ToolKind`, `ItemDefinition` with the stack limit 99, tools 1, `ItemStack`,
  `Inventory` 40 slots, hotbar 10); `SelectSlot`, `Mine` (held), `Place`, `GrantItems`, reach 5 tiles; the state digest includes the
  inventory. Generator version 3 (passes `sand`, `flora` after `spawn-tree`, kept clear of trees and spawn); seed-42 golden
  `6d148dca…` (the 65 tree bases and the spawn are unchanged). Game: `nouns.json` covers every tile and item (`mass`, `sources`),
  `lexicon/world.json` gained `seta`. Front-end: hotbar, inventory (I or E; label reads once per opening), mouse mine and place, number
  keys and wheel; script steps `--walk`, `--mine`, `--place <item>@<col,row>`, `--select`, `--inventory`. Bundle `9e2cd3be…`. Tests 371 to
  437. Orchestrator spot-check: trunk 90 ticks with the axe, stone 75 with the pickaxe, placed plank, inventory labels; the guide finds
  `arena` ("a once bloques") and `flor`. For later briefs:
  - Stone lies at depth 4 or more and reach is 5 tiles from the body's middle: the player digs down to reach it.
  - Cosmetic, for P6b: the `madera` count in the inventory draws nearly black; a tree mined at its base leaves the trunk above floating
    (Terraria fells the whole tree); "¿dónde está el hacha?" gets "Aquí no hay un hacha" while the axe is in the inventory (P6b's
    `ask_find` should say "Tienes un hacha.").
  - Inventory labels show the lemma without its article; no debug starting kit (`GrantItems` exists).
- **Core bump prepared (2026-10-21).** The core marked CR-002 to CR-008 done (M26c, M26d, M26e); its main `53c52b7` also holds M26a
  (CR-012) and M26b (CR-013). M26a changes the repeat counts' meaning, so the guide's double evaluation would count one turn ahead: the
  bump goes through G6, not a bare bump. Disk: the core pack and its build output took about 7 GB; the submodule's `bin`/`obj` (0.9 GB) and
  main's `bin`/`obj` (2 GB) were removed after it (free 13 GB).

- **G6 (2026-10-21, merged, Haiku 5.5): core bump `db39999` → `53c52b7` (M26a to M26e) and adoption.** The bump alone failed three
  `GuideTurnTests`: the CR-012 workaround now counted one turn ahead. Adopted: CR-012 (`EvaluateCountingThisUtterance` removed; the
  ladder for the same mistake is now recast, hint, hint, for the host and the guide), CR-013 (the `esta` entry left `supplement.json`;
  `dónde esta el arbol` is clean), CR-007 (`NounCatalog.Load(bundle)` through `TryReadHostFile`; a missing file throws), CR-002
  (`GuideTurn.Words` from `PipelineResult.Words`; `CatalogueNounsOf` removed), CR-005 (`word.<lemma>` through `extraSkills`, one learner
  update). Partly: CR-003 (the guide's facts are host slots in the replay record, but the line is still the game's render: the core
  cannot pick the found / here / none sentence from a host fact, **CR-016**). Not adopted: CR-004 (the right answer is the cursor's
  tile, which no static answer set expresses). The guide evaluates each line twice, because the facts depend on the noun the core reads
  and host slots are taken only before `Evaluate` (pure; only the second result kept): **CR-017**. Orchestrator review: the agent first
  overrode `HostStateHash` with the bare simulation digest, against the core's contract (api.md section 4: a host's own digest must cover
  the host slots and skills); fixed with `HostDigest.Of` (SHA-256 over the simulation digest, ordinal slots, distinct ordinal skills).
  Bundle `8e2913da…`. Tests 437 to 446. For P5 and P8 (from the CR-006 and CR-008 answers): one pipeline may evaluate on one thread while
  `Synthesize` runs on another; Vosk, wav2vec2 and the embedding model need one instance per thread; recognizers and ONNX sessions load in
  their constructors (preload behind a loading screen); Kokoro loads on the first `Synthesize`, 1.5 to 3.7 s a line, so wrap it in
  `CachedSynthesizer`; a build with both the ONNX embedding model and sherpa-onnx carries two clashing `libonnxruntime.so`. P5 must not run
  the recognizer twice for the double evaluation: evaluate the second time from the recognized transcript.
  - Content pass: the recast pool renders "Claro, dónde está el árbol. Muy bien." (no question marks, lower-case inside).
  - Agents in a worktree cannot run git against the core checkout (the worktree guard): briefs must paste the core API passages they need.

- **P6b (2026-10-21, merged, Sonnet 5.5).** Crafting and the guide's crafting answers (section 4.3). Simulation: `Crafting/Recipe.cs`
  (`Recipe`, `Ingredient`, plain values handed in with `GameSimulation.SetRecipes`, not in the digest), `CanCraft` (`Done`,
  `NoSuchRecipe`, `MissingIngredients`, `MissingStation`, `InventoryFull`), `Craft`, `PlayerCommand.Craft`, event `ItemCrafted`; a
  station counts within `CraftingRules.StationReachInTiles` (6); tiles `Furnace` 15, `Glass` 16, `Brick` 17, items `Sword` 13 to
  `Brick` 16; felling (mining a trunk removes the trunk above and the canopy, one `Wood` per trunk tile). Game: `RecipeBook` reads
  `game/recipes.json` through `TryReadHostFile`. Guide: `ask_craft` (ingredients with "bloques de" for mass nouns, station or "No
  necesitas nada más.", shortfall or "¡Ya lo tienes todo!", "Eso no se hace.") and `ask_find` (carried: "Tienes …"; else the source
  sentence and the nearest source with the arrow); `ask_directions` for a carried tool says "Tienes un hacha."; "dónde hay" moved from
  `ask_directions` to `ask_find`. Front-end: crafting panel (C), counts on dark badges (contrast at least 7, tested), `--craft`,
  `--crafting`, and an `arrow:` line in the turn output. Bundle `29931388…`, 28 files. Tests 446 to 518. Core gap **CR-018** (a template
  cannot render a variable-length list; the game joins the ingredient parts).
  - Orchestrator spot-check: three felled trees, `mesa` crafted and placed, then "Para una puerta necesitas seis bloques de madera. Usa la
    mesa. ¡Ya lo tienes todo!" and the door crafted; "¿dónde encuentro piedra?" gives "abajo, a la izquierda, a seis bloques"; the panel
    shows nine recipes with have/need, station and status.
  - Content pass items: "¿de dónde sale la madera?" while carrying wood answers only "Tienes cuatro bloques de madera." (it should say the
    source too); the panel reads "Usa mesa" (no article); `falta`, `faltar`, `nada` are A2, not in the A1 list (owner's call);
    `ask_directions` for `madera` points at placed planks, only `ask_find` goes to trees.

- **G7 (2026-10-21, merged, Haiku 5.5).** Native-asset trim and licence. `Directory.Build.props` sets `RuntimeIdentifier=linux-x64`,
  `SelfContained=false` and `AppendRuntimeIdentifierToOutputPath=false` on a Linux x64 host unless `-p:VocaterraAllRuntimes=true` (pass it
  to restore too; toggling needs a restore). Output paths are unchanged (`bin/Debug/net10.0/`), the linux-x64 natives land flat next to the
  executable. bin+obj of the solution: 2.0 GB to 217 MB; the MonoGame project's bin 405 MB to 42 MB. `LICENSE` (MIT), README licence
  section (MIT; Wiktionary lexicon CC BY-SA 4.0; core Apache-2.0; MonoGame Ms-PL; CC0 assets; no distributed build with sherpa-onnx
  natives while core D2 is open). Rejected: stripping `runtimes/*` from the copy-local items after `ResolvePackageAssets` (relies on NuGet
  internals).
  - **For P5:** Vosk 0.3.38 copies `libvosk.so` through `build/Vosk.targets` (`build/lib/linux-x64`), which NuGet imports only into a
    project that references `Vosk` directly (`build/` assets do not flow transitively). No game project does, so `libvosk.so` is not in any
    output (not a G7 regression: it was never there). P5 must make the speech project carry it (a direct `Vosk` package reference in
    `Directory.Packages.props`, or ask the core for `buildTransitive` in CR form) and test that the recognizer loads.

- **Speech models (2026-10-21, orchestrator).** `vosk-model-small-es-0.42` (58 MB) and `kokoro-multi-lang-v1_0` (387 MB) fetched with the
  core's `scripts/fetch-models.sh` into `~/.local/share/vocaterra/models` (all files verified against the core's manifest); the gate exports
  `VOCATERRA_MODELS_DIR` to that folder when it exists. Owner, the same day: the words added to the game's A1 list are fine (including
  `falta`, `faltar`, `nada`, which P5 adds).

- **P5 (2026-10-21, merged `96d4907`, Sonnet 5.5).** Spoken input. `TurnWorker` (Vocaterra.Game) is the one thread that owns the Vosk
  recognizer and the conversation; `GameSession.SubmitTyped/SubmitClip/SubmitWav/SubmitSpeak` fix every input at submission (stored time,
  digest, inventory copy, `WorldFacts.Snapshot` radius 96) and `Collect` applies turns in order on the game thread. A spoken guide line is
  `Trace` with Vosk, then `EvaluateRecognized` (the core's `ScriptedWordRecognizer` over the first `AsrResult`): Vosk decodes once (CR-017
  handled). `CreditRules.Default` typed half, spoken full (`--typed-credit full|half`); journal pips show a started word. Microphone:
  MonoGame `Microphone` works (44.1 kHz, `AudioClips.Prepare` to 16 kHz, trimmed, 8 s cap; it needs a `BufferReady` subscriber); hold Tab
  in the panel or V near the guide; "Escuchando…", "Pensando…", loading screen "Cargando la voz…". Script steps `--wav`, `--speak` (Kokoro
  speaker 28 through `CachedSynthesizer`, cache `~/.cache/vocaterra/tts`), `--listen`, `--no-speech`, `--status`. Packages: `Vosk` 0.3.38
  (Apache-2.0) referenced directly so `libvosk.so` is copied; `Microsoft.ML.OnnxRuntime` 1.31.0 (MIT) named with `ExcludeAssets="native"`
  so sherpa-onnx's `libonnxruntime.so` is the one in the output (Kokoro failed with "VERS_1.28.2 not found"). `cefr/a1.txt` gained
  `falta`, `faltar`, `nada`. Bundle `0bd4c8ce…`. Tests 518 to 566 (8 model tests; skipped with a reason without models).
  - Timings: Vosk load 0.25 to 0.39 s; recognition 0.16 to 0.37 s a clip; Kokoro 1.9 to 3.4 s a line cold, under 0.1 s cached; evaluation
    15 to 20 ms; frames keep running (median 2.2 ms, longest 30 ms) during a 2.9 s spoken turn.
  - Orchestrator spot-check: spoken "¿dónde hay arena?" → `ask_find` and the arrow; "¿cómo hago una puerta?" → the recipe (Vosk heard "y
    cómo hago una puerta"); six spaced typed uses make the tree known in half steps; `libvosk.so` in the output.
  - **Choices the owner may want to revisit:** Vosk is asked for one hypothesis, so `AsrResult.Confidence` is 1.0 and the core's ASR
    confidence gate is effectively off (with five n-best, clean Kokoro speech scored 0.34 to 0.66, under the 0.6 threshold; per-word
    confidences were 0.85 to 1.0): garbage is stopped only by the intent stage (**CR-022**). The models folder has no `manifest.json`
    (`fetch-models.sh` does not copy it), so `SpeechEngine` falls back to `VOCATERRA_MODELS_MANIFEST`, then the submodule's
    `models/manifest.json` (**CR-019**). Also **CR-020** (`WavCodec` internal; the game has a 60-line WAV reader), **CR-021** (the two
    `libonnxruntime.so` copies).
  - Not done: the bundle still loads before the window (the loading screen covers the pipeline and Vosk); live Tab/V and real speech were not
    tried (the microphone recorded room noise, heard as ""); a spoken line shows the raw Vosk transcript (no punctuation); content pass:
    an unknown intent at the guide ("quiero una espada") gets "Habla más despacio, por favor", which suggests a speed problem.
- **Core requests (2026-10-21):** the core delivered CR-010 and CR-011 (M26f, `27747ea`), not yet in the pin (content tool only; take in at
  the next bump), and accepted CR-014 to CR-018 into M28a to M28c.

- **P7 (2026-10-21, merged, Haiku 5.5).** Caves, ores, vegetation, lighting. Generator version 4 (caves and ores run last; tree bases
  and spawn unchanged), seed-42 golden `d96279bf…`. Caves: per chunk a worm (20 %) and a cellular-automata cavern (12 %), only at depth 7
  or more below the surface column. Ores by random walks in stone within bands: coal 8–60, copper 20–90, iron 40–150, gold 110–260 (seed
  42: 71, 124, 142, 120 tiles). Ore mining 60/75/90/105 ticks with the pickaxe. `Torch` (`antorcha` ← 1 madera + 1 carbón by hand, 4);
  `lámpara` ← hierro + cristal (mesa), `cubo` ← 3 hierro (horno), `anillo` ← 2 oro (horno), not placeable; tall grass (`hierba`). Nouns
  `deep` flag: "Está muy abajo." when none is within the search radius. `LightMap` (Simulation, integers, levels 0–16: sky columns, torch
  16 losing 2 a step, rock at least 6), incremental recompute of 19 columns (median 0.9 ms), full map 65 ms at load; frame medians 1.1 to
  2.3 ms. `--teleport`, `--grant`. `abajo` added to the A1 list (it is A2: owner review). Bundle `17ae6d14…`. Tests 566 to 625.
  - Orchestrator spot-check: "¿dónde hay hierro?" → "abajo, a la derecha, a cuarenta y cinco bloques" with the arrow; gold → "Está muy
    abajo."; a placed torch lights a warm disc in a dark cave. Cosmetic: a faint ghost label on the right of the cave screenshots.
  - Not done: caves have no surface entrances; lamp, bucket and ring have no use yet; no day and night; metal tool tiers (multi-word nouns).
- **Fresh-clone check (2026-10-21, Haiku 5.5, owner's request).** A clean clone with an empty package cache fails at the core's pack
  (`NU1301`: the core restores with the game's `nuget.config`, whose local feed does not exist yet); with an uncommitted
  `external/Vocaterra.NLP/nuget.config` (`<clear/>` + nuget.org) it packs, builds with 0 warnings and passes 558 tests (8 skipped
  without models). Core packs of the same commit are not byte-identical. **CR-024**; workaround in `CLAUDE.md`. Closed by the merge below.
- **One repository (2026-10-21, D-game-7, the owner with Claude).** The core's history was rewritten under `nlp/` (`git filter-repo`) and
  merged; the game moved under `game/`. One `Vocaterra.sln` at the root (35 projects), shared `Directory.Build.props` and
  `Directory.Packages.props`, `nuget.config` with nuget.org only; `Vocaterra.Game` and `Vocaterra.Host` reference the core's projects, so
  the feed, the pack step, the submodule bump, the package-cache isolation and CR-024 are gone. The game's rule tests find `game/` by
  `content/game-v1` instead of `Vocaterra.sln` and check for project references into `src`. `SpeechEngine` looks for
  `models/manifest.json`. One orchestrator role file, one gate (`scripts/merge-gate.sh`, now also the core's licence scan), one parked
  CI file. `docs/game/CORE_REQUESTS.md` closed: CR-014, CR-016, CR-018 were already M28b and M28c; CR-019 to CR-022 became M28d; CR-010, CR-011,
  CR-015 and CR-017 (done in the core after the last pin) are now available to the game without a bump. Licences stay per folder (MIT
  here, Apache-2.0 in `nlp/`). `content/game-v1/ATTRIBUTION.md` reworded (the manifest's path) and the bundle re-hashed to `fa8fb030…`;
  the core's sample attribution keeps its old repository links because its hash is pinned in the goldens. After the merge: build 0
  warnings, 3,585 tests pass (25 skipped, with the models folder set), format clean, licence scan 28 of 28, the sherpa
  `libonnxruntime.so` still wins next to the executable (CR-021 holds through project references), the host and the content tool run
  from the root. The host now falls back to the bundle found above the executable when `content/game-v1` is not in the current directory.

- **The prototype brief (2026-10-21, S0, orchestrator).** The owner's brief v1.2 replaces the Terraria design (D-game-8). Plan:
  `docs/game/scenario-plan.md`, folded into section 4 (table and 4.4); decisions D-game-8 to D-game-12 recorded, D-game-6 amended; core M29a and
  M29b proposed, conditional; the merge gate takes `GATE_TARGET` so the S series lands on `feature/prototype`. The
  docs part (Haiku 5.5): `docs/game/design/prototype-brief.md` extracted from the docx by a standard-library script (every paragraph and table
  cell present, headings set by hand; the docx has no heading styles), `specification.md` a pointer, Noun Town research moved, R1 notes,
  READMEs. Gate: 3,605 passed, 5 skipped (models set), lint 0 errors, licence scan passed. Agent worktrees branch from `main`: every
  S brief starts with a fast-forward to `feature/prototype`. The orchestrator's status
  line saves the plan's usage (`~/.claude/usage-snapshot.json`): 25 % of the session window and 57 % of the week at the start of the run.
- **S1, the voxel simulation (2026-10-21, Sonnet 5.5).** `Vocaterra.Simulation.Voxel`: `BlockId` 0 to 21 (the brief's list plus `FireRing`,
  `Sign`, `Bridge`), 16³ chunks with SHA-256 chunk and world digests (`Version` per chunk for re-meshing), a JSON layout (base-36 height rows,
  a feature legend, props, NPCs, points, tree limits) and a pure `SceneBuilder` (trees from `WorldRng.For(seed, "trees")`, 3 columns clear of
  the route), `PlayerBody3D` in 1/4096-block units (walk 4.3 blocks/s, one-block step-up, `SteppedUp` flag for the camera), `Angles` with
  4,096 steps per turn from an integer sine table (yaw 0 north, clockwise; no `Math.Sin`), `MoveRelative` for mouse look, exact-integer
  `BlockRay` (reach 4), `VoxelSimulation` (trunk 60 ticks gives `madera`, berry bush 45 ticks gives a berry and becomes a bush; a torch crafted
  at the `mesa` and placed in the fire ring). The draft route is `content/scenes/route-draft.json` (96 x 32 x 96, 72 chunks, 160 trees; spawn
  (17,11,17), guide (25,11,21), shopkeeper (62,9,58), villager (66,9,64), river z about 80 to 85 with a bridge at x 66); S3 moves it into the
  bundle. Seed-42 golden `dc14aa93…`; build 5.5 ms. Tests 3,678 passed (93 new; physics property over 24 seeded worlds x 2,500 ticks).
  Open for later rows: `ItemId.Berry` (25) sits in `ItemDefinition.VoxelOnly`, not in the noun catalogue (S3/S4 name it); water is wadable
  (no swimming, superseded by the water series, `docs/game/water-plan.md`; the bridge is not enforced); `Interact` checks reach but not line of sight (the front-end picks with `BlockRay`).
  Disk: each worktree build is about 4.4 GB; a leftover 3 GB P4 build copy in `/tmp/claude-1000/p4` was deleted.
- **S5, the phrase sheet and the stall (2026-10-22, Sonnet 5.5; review Opus 5.5).** `content/PHRASES.md`: 11 rows (the brief's phrases plus
  hola, gracias, adiós, no sé, ayuda), each with intent, prompt, accepted variants, a learner error with the code the pipeline gives, NPC and
  situation, card, audio line ids; a test (`PhraseSheetTests`) runs every row through the pipeline. Prompts `stall-need` and `stall-offer`
  (Constrained), `villager-open` (Open), `guide-offer` ("¿Quieres agua?"); agents `shopkeeper` (opening question on host event
  `shopkeeper.ask`; `stall.give_water`, `stall.give_bread`), `villager` (`villager.greet`, `villager.point`, `villager.give`), the guide's
  `offering` state; intents `request_item` and `dont_know` (with `no entiendo`); `ask_help` and `dont_know` on every prompt; the blacksmith and
  spells removed (effects now empty). M29a is not a gap: `(por favor)?` parses (and the matcher already adds a trailing "por favor").
  Provisional review (D-game-12 step 3, Opus, 2026-10-22): the Spanish correct and A1, tú consistent; applied: "Quiero agua, por favor" glossed
  "I want water, please" (the brief said "I would like"; the reviewer: *quiero* is "I want" and polite in Spanish), realistic learner
  errors (`no, mucho gracias`, `no sabo`), more variants (`un agua, por favor`, `sí, quiero`, `¿me ayudas?`), `de acuerdo` narrowed, seven NPC
  lines reworded (e.g. "No te entendí. ¿Me lo dices otra vez?"), the berry item is `la fruta` (HUD `frutas 3/3`; `baya` is not A1).
  Findings: a bare plural ("quiero aguas") is valid Spanish, so the demo is `quiero dos agua por favor` (`noun.number`, expected 'aguas'); a
  bare noun as a `request_item` example makes `ayuda` and `gracias` resolve to it (lint `confusion.prompt`); Wiktionary's `rio` (reír)
  shadows `río` typed without the accent (a hand noun reading in `lexicon/world.json`); recasts lose ¿ ? (the recast builder works on
  normalised text); a one-shot `--transcript` starts each agent in its initial state. **Core bug found:** on a quantifier or determiner
  number/gender error the core blames the noun: "no, mucho gracias" gives `noun.number` expected 'gracia' and the recast «no mucha gracia»
  ("buenos día" recasts «Bueno día») — wrong Spanish on screen; filed as core **M29c**. The gate now runs lint `--strict --level a1
  --host-pools 'guide.*'` and `cefr-check` at A1 and A2. Tests 3,701 passed.
- **S2, the first-person front-end (2026-10-22, Sonnet 5.5).** Spike passed: MonoGame 3.8.6 DesktopGL 3D on this machine (llvmpipe software
  GL, Depth24): depth, point-sampled atlas, alpha water and back-buffer read-back work. `--voxel` runs the 3D scene (the 2D slice stays the
  default until S4). `ChunkMesher` (culled faces, per-face shade, water in its own mesh), a code-drawn 31-cell atlas, `VoxelRenderer`
  (`BasicEffect`, fog 48 to 110 blocks, per-chunk frustum culling, re-mesh on chunk `Version` and touching neighbour layers),
  `FirstPersonCamera` (relative mouse through SDL; 3.8.6 lacks the API; live mouse untested), crosshair, gather bar, highlight, held item,
  cube-assembly NPC figures with labels, the beacon column and edge arrow; script steps `--look`, `--walk-to`, `--interact`, `--place
  item@x,y,z`, `--beacon`. Hotbar, inventory, toasts and journal draw over the scene; the guide's dialogue is not wired (S3). Scene 33,118
  faces, 132,472 vertices; 72 chunks meshed in about 0.1 s; scene draw median 3 to 6 ms on software GL. Screenshots checked by the
  orchestrator: the camp (guide, workbench, berry bush, fire ring, beacon "río 78 m") and the village (stall with awning, timber houses);
  the shopkeeper stood in front of the counter facing away and the debug overlay carried a stale 2D line (both passed to S3). The first S2
  gate failed on a fuzz coverage flake (core M29e), not on S2; the merge stayed unpushed until the M29e gate passed (3,849 tests).
- **S3, the world and the guide in 3D (2026-10-22, Haiku 5.5).** The route is `content/game-v1/game/scene.json` (hashed; seed-42 golden
  `d27347a6…`); the shopkeeper stands behind the counter facing north (62,59), the villager in the plaza (63,66), the signpost label
  "Tienda / Río". `IGuideFacts` with `WorldFacts` (2D) and `WorldFacts3D` (nearest block by horizontal distance, reading-order ties,
  relative direction from integer `Angles` math, distance in words); `GuideSession` base with `GameSession` (2D) and `VoxelSession` (3D).
  Nouns `agua`, `río` (share the water block; `agua` identifies it, either name is right), `camino`, `casa`, `tienda`, `puente`, `fruta` (the
  berry bush and item); ores stay until S4 (a 2D test needs a noun per 2D item). In `--voxel` the turn worker runs (typed and spoken), E/T/V
  on the guide opens the panel ("E: hablar"), the reply sets the beacon, "¿qué es esto?" uses the crosshair block. Demo checked by the
  orchestrator: "El río está allí, a la izquierda, a sesenta bloques." (the `--say` script walks the player to the guide, facing west; the
  river is due south, so left is right). Real key events are untested (no X automation here); the camera ends inside the guide's figure
  when `--say` walks up to it (S6: a stand-off distance). Tests 3,887.
- **S4, gather, craft, objective; the 2D slice retired (2026-10-22, Haiku 5.5).** `recipes.json` is one recipe (`antorcha` ← 2 `madera`
  at the `mesa`); the torch goes on the fire ring's rim (the centre hid it); `Objective` (engine-free) "Campamento" madera 5, frutas 3,
  antorcha 1, agua 1 (host event `objective.water`, raised from S6); HUD top right, completion toasts (pickups no longer toast); word cards
  on first pickup (`la madera`, `la fruta`, `la antorcha`; heard and read, never a quiz; audio slot for S9). The 2D slice is gone: 66 files
  (2D simulation, generator, lighting, `GameSession`, `WorldFacts`, the 2D renderer and layers, 19 test files); `--voxel` accepted and
  ignored; `WorldRng` moved to the simulation root; nouns are the 16 the scene reaches. Headless `CampObjectiveTests` (a BFS walker) reaches
  3/4; screenshot checked by the orchestrator (HUD 3/4, the flame, the card). Tests 3,887 → 3,562. Open: **`--greyscale` is a stub** (the
  grey A/B of D-game-6 needs per-block saturation in the mesher; due before the playtest, S12); the guide's `ask_craft` lines still name
  2D recipes (`mesa`, `puerta`, `espada`: "Eso no se puede hacer."; content pass with S6); "La piedra está aquí" for stone under the feet
  (horizontal distance); toast queue lags; crafting clicks and E at the mesa untested with real input; `JournalRows` lost its direct test.
- **S6, NPC exchanges, the bottle, the transfer (2026-10-22, Sonnet 5.5).** Design (orchestrator): the stall has no water; on
  `stall.give_water` the shopkeeper hands an empty bottle with "Toma la botella. El agua está en el río.", which sends the player to the
  villager and the river; the bottle filled at the river (Interact 30 ticks) raises `objective.water`; fail-forward: the bottle is handed
  over as a core host turn (`shopkeeper.give`) after the repair ladder gives up, after "no sé"/"ayuda" plus one more non-request, after four
  non-requests, or on a second visit, logged `fail_forward`. `NpcService` replaces `GuideService` (one `ConversationContext` per agent,
  openings through `Advance`, `Analyze` then `Complete`, `Records` of utterance and host-turn envelopes); `NpcHostEvents` is the one table
  from host events to the world; `GuideSession.Events` holds `PhraseUse` (supported, unaided, choice, dont_know, transfer, fail_forward),
  `VoiceEvent` and `WorldEvent` for S8 and S11; `NpcStandOff` keeps the camera about 2 blocks from an NPC; `--talk`, `--say`, `--leave`,
  `--shot` script steps. The end-to-end run reaches `Campamento ... agua 1/1` and logs the guide's transfer offer and the villager's bread.
  Provisional review (orchestrator, llm-opus, 2026-10-22): the two new shopkeeper lines and the hint "Necesitas una botella." are correct
  A1; `botella` was added by hand to the game's `cefr/a1.txt` (it was only in the A2 list): accepted as provisional (a concrete, everyday
  item word that A1 syllabuses commonly include, "una botella de agua"), to be re-checked with D-game-12. Open: transitions are chosen by
  intent only, so "quiero pan" at the stall also hands the bottle with the bottle line, and every request is logged as `pedir-agua` (core
  M28b, CR-016 host-fact replies, would allow item-dependent replies); the word card is drawn under the dialogue panel (S8); real input
  for E and push-to-talk at the stall untested. Tests 3,620.
- **S7, speech UX (2026-10-22, Sonnet 5.5).** `game/phrases.json` (the runtime copy of PHRASES.md, a sync test); the mic check (level
  meter, "Di: hola", Constrained then Open decode, pass/retry/skip, logged; `--mic-check`, `--no-mic-check`); Esc cancels newest-first and a
  cancelled turn is rolled back (`NpcService.Checkpoint`/`Rollback`); a 5 s front-end watchdog offers typing ("¿Escribes?"), as do two
  uncertain turns in a row; the persistent `Oí: «…» · Esperaba: «…»` line; buttons `Repetir`, `Más despacio` (through `ILinePlayer`, silent
  until S9), `Ayuda`, `No sé`, `Escribir` (Tab no longer holds push-to-talk: V or Space); `OfferChoices` as buttons logged `choice`
  (recognition only, no word credit); the uncertainty rule (`UncertaintyRule`: not communicated, or mean non-`[unk]` Vosk word confidence
  under 0.55; an understood-but-unsure line is not passed to phase 2 and gets "No te entendí bien. ¿Lo dices otra vez?"; a not-understood
  line restores the learner model; logged `uncertain`, never an error); `--speak` (Kokoro → Vosk) and `--wav` script steps. Constrained vs
  Open at the stall prompts gave the same intents for every scripted line (Constrained pads with `[unk]`). Core: CR-022 confirmed (the
  per-word confidences in `AsrResult.Words` suffice), M29b confirmed (low priority), **M29f** filed (poor offered choices). Screenshots
  checked by the orchestrator: the choices and the five buttons at the stall; after a garbled line the shopkeeper still says "Casi. Piensa
  otra vez." (a language-failure hint after a recognition failure, against D-game-9: content fix in S9). New UI strings reviewed
  (llm-opus, provisional): correct A1. Real keyboard and microphone untested here. Tests 3,677.
- **S9, the NPCs speak (2026-10-22, Haiku 5.5).** `scripts/prerender-speech.sh` with `tools/Vocaterra.SpeechRender` (the core's
  `KokoroSynthesizer`; re-runnable, an index outside the bundle) rendered 109 slot-free lines (88 dialogue variants, 6 prompt texts, 6
  word cards, 9 model answers) at speed 1.0 and 0.8: 218 WAVs, 16-bit mono 24 kHz, 16.8 MiB, in `content/game-v1/speech/`, provenance
  `model-output` (core M29g; model `kokoro-multi-lang-v1_0`, guide 28 `ef_dora`, shopkeeper 29 `em_alex`, villager 53 `em_santa`).
  `NpcVoice` (an `ILinePlayer` over `DynamicSoundEffectInstance`) plays each NPC line, `Repetir` and `Más despacio` (the slow file), and
  the word cards; silent without a device; `--mute`. Startup line `speech: 109 lines, 218 files, 0 missing` (checked by the orchestrator).
  Kokoro is constructed only for `--speak` (and the scripted mic check without a microphone). Content fix (D-game-9): not-communicated
  feedback is `SlowRepeat` with the help lines ("Di «ayuda» y te ayudo."), so "Casi. Piensa otra vez." no longer follows a recognition
  failure; the core plans that help line only when the verdict has an expected form, otherwise only "No te entendí. ¿Me lo dices otra
  vez?" (accepted). **Owner's step:** listen to every file and mark `docs/game/speech-checklist.md` (cut-offs, text-audio mismatches).
  Tests 3,719.
- **S8, phrase progress and fading scaffolds (2026-10-22, Sonnet 5.5).** `PhraseProgress` per sheet row: supported, unaided and transfer
  credit (spoken 1, typed 0.5 by default), slips (communicated with a mistake: no credit, no step), choice_only, dont_know (on the phrases in
  play), fail_forward, card shows, heard/answered for the two NPC phrases, last use. Classification (`GuideSession.Classify`): help/no sé,
  then choice, then the review answer, then transfer, then the scaffold rule: supported while a card or audio is offered or after Ayuda,
  unaided at level None (the orchestrator accepted that answering the shopkeeper at level None is unaided: otherwise fading would never
  show). Support levels `CardAndAudio` → `AudioOnly` → `None` for pedir-agua, si-por-favor, no-gracias, donde-esta-el-rio, stepped down by a
  full credited use once the D-game-6 gap has passed (or a new session), up by no sé, a choice or a fail-forward. Support card above the
  panel ("Puedes decir", the phrase, its English and glosses, audio); key words `el agua` and `el pan` before the shopkeeper's first question;
  `phrase.<id>` through extraSkills and `StepSkills` when a card shows (no core gap); the journal's phrases page (J, then Tab); the guide's
  review asks a due phrase first (placeholders from existing pools until `guide.review.phrase.*` pools exist); console `phrase:` lines and a
  summary; `--wait`, `--skip`. Cues play S9's files by text (`ILinePlayer.Append` queues them). Screenshot checked by the orchestrator (the
  support card and key words over the stall). The first S8 gate conflicted with S9 in `VoxelGame.cs` (resolved by the agent) and hit a
  second rare fuzz coverage flake (core M29h). Content wanted later: `guide.review.phrase.*` pools and a guide-review prompt accepting
  request_item, confirm and deny. S10 must save the 11 phrase records, the play session, the carded nouns and the key-words-taught flag.
  Tests 3,780.
- **S10, save and sessions (2026-10-22, Haiku 5.5).** `vocaterra-save` v1 in canonical JSON: seed, scene, bundle hash, stored time and
  skipped seconds, session, tick, state digest, player, inventory, objective, word and phrase progress, carded nouns, the key-words flag,
  per-NPC contexts (agent state, learner model with `phrase.*`, repeat counts) and bookkeeping, and only the edited chunks run-length
  encoded (the demo save: 4 of 72 chunks, 21.9 KB). `--save` (end of a scripted run, quit, F5) and `--load` (refuses another seed, bundle,
  version, digest or stored time); loading bumps the session, which lifts the D-game-6 gaps; stored time continues from the save (a
  next-day check uses `--skip` after the load). Byte-identical double writes and continuation determinism tested. Checked by the
  orchestrator: the loaded camp shows "Sesión 2", 4/4 and the same inventory; the console prints the digest equality. Not saved by
  design: an open panel, support cards, audio queue, the event log and replay records (S11's session log). F5 and window-close untested
  interactively. Tests 3,801.
- **S4b, the greyscale A/B switch (2026-10-22, Haiku 5.5).** The atlas holds a grey (Rec. 601 luma) copy of every cell; the mesher picks
  grey or colour per block by a 64-bit mask of block kinds whose noun is not known (`WordColours.GreyKinds` from `NounCatalog.ForBlock` and
  WordProgress); only chunks holding a kind whose state changed are re-meshed; figures, sky and UI stay in colour; "¡Nueva palabra: …!" toasts
  in greyscale mode; `--assume-known <nouns>` is a test-only option. Default mode is byte-identical to before. Checked by the orchestrator
  (`--assume-known árbol`: trees in colour, the rest grey). Open: water is named by `agua` and `río` and turns colour only when `agua` is
  known (orchestrator: either name should count, as in S3's naming rule; S12); the live transition is covered by tests only. Tests 3,816.
- **S11, checks, the session log and the report (2026-10-22, Haiku 5.5).** `--check pre|post|recall`: a battery outside the world from
  `game/checks.json` (6 comprehension items: hear a sheet line through S9's WAV, pick one of three English meanings, some with item icons;
  4 production items: an English situation, graded by the core at the row's prompt in a throwaway context; "no sé" and typing allowed),
  item and option order from `WorldRng` per check kind; a check never touches progress, the learner model or the world (tested). Pre is
  followed by the world; post and recall end the run. `SessionLog` (front-end; `WallClock.cs` is the one file allowed the clock, an
  `ArchitectureRulesTests` exemption the orchestrator confirmed): `--session-dir`, `session.jsonl` (session_start, check_*, turn, phrase,
  voice, world, session_end) and the core's `replay.jsonl`. `scripts/playtest-report.sh` (bash and Python standard library) prints
  completion, retries, support used, ASR latency, check scores by kind, transfer, found-without-Spanish, and one evidence line per decision
  gate (Enjoyable: observer notes needed). The S8 review pools exist (pedir-agua "¿Qué necesitas?", the river "¿Qué buscas?", the offers
  "¿Quieres agua?"; the agent's first "Pídeme agua." / "Pregúntame por el río." failed cefr-check as A2 clitic imperatives and were replaced
  by the orchestrator's A1 choice) and the guide accepts request_item, confirm and deny with `answer_accepted`. Speech: 113 lines, 226
  files, 0 missing. The check screen checked by the orchestrator. Open: a save refuses another bundle hash, so the bundle must be frozen
  before testers' next-day recall (S12); the first frame of a window can be drawn at 800 x 480 before the resize (a `--wait 2` before
  `--shot`); the two new review lines are not in PHRASES.md's reviewed set (they reuse reviewed texts). Tests 3,877.
- **S12, the playtest build (2026-10-22, Haiku 5.5).** `--playtest` (no debug overlay, mic check on, session log on, pre-check implied on a
  fresh start and recall on a load, the post-check once the camp is complete and the guide's transfer offer has been made, or on F10;
  `playtest.save` in the session folder; a thank-you screen held until Esc); the water rule (a block named by several nouns is in colour
  when any of them is known); a screenshot gate that waits for the final back-buffer size; `scripts/playtest-build.sh` (self-contained
  linux-x64 publish with `-p:VocaterraPlaytest=true`, which excludes the sherpa-onnx and ONNX Runtime natives; the Vosk model copied and
  checked against the manifest; 519 files, 193 MiB; every check passes); `docs/game/playtest.md` (recruitment of beginners, consent and
  what is logged, the provisional content-trust note, setup, the session, a 5-minute rule before helping, observer notes, recall, the A/B
  arm, the gates and their evidence, the owner's pre-flight, the bundle freeze). The orchestrator moved the playtest-only runtime pin into
  `Directory.Packages.props` (the agent had used a `VersionOverride`). Fresh clone: builds with 0 warnings and passes 3,889 tests; the README
  now says the speech models must be fetched. Checked by the orchestrator: the playtest world frame (no overlay, F10 label). Tests 3,889.

- **The owner's playtest of S12 (2026-10-22).** "It's ok", with changes asked for: English guidance for a player with no Spanish (D-game-13),
  a more gradual start with a 5 to 10 minute guide lesson and a start alone at the player's own cliff camp (D-game-15), and a much larger,
  more realistic world with high mountains, dense forest and vegetation, close to the brief's reference images (D-game-14). The gap against the
  references (`docs/game/scenario-plan.md` section 8): the S12 build has a dark grey sky, untextured dull blocks, a small flat map and cube figures.
  This machine renders through llvmpipe (a VM with a virtio GPU); the owner set a real GPU as the target, with presets. The launcher in
  `scripts/playtest/` is only meant to run from a built folder; its missing-binary message is unhelpful (S18 fixes it).

- **S16, the English guidance layer and the lesson runner (2026-10-22, Sonnet 5.5).**
  - **English text.** `game/english.json` (`EnglishText`) holds the UI words, the F1 controls, first-time tips, the bilingual objective
    (`Campamento (camp): madera (wood) 0/5 ...`; each English word goes when its noun is known), one explanation per phrase, the English
    under each NPC line (matched by the Spanish without case, accents or punctuation), and feedback keyed by outcome and by every core error
    code, with a fallback. An uncertain spoken line is blamed on the microphone.
  - **The ladder.** `SupportLevel` runs `EnglishAndCard`, `CardAndAudio`, `AudioOnly`, `None`.
    - One full-credit use at the English rung steps down at once. Without this, the D-game-6 gaps would keep the English up for a whole lesson.
    - The lower rungs keep the 10-minute and 1-hour gaps.
    - The help key shows card plus English at every rung.
  - **Lessons.** `game/lessons.json` (`LessonBook`, `LessonRunner`): steps `explain`, `model`, `listen`, `repeat`, `answer`, `do`, `recap`,
    validated at load against the phrase sheet, prompts, speech lines and world events.
    - Every step has skip (K) and help (H).
    - A failed turn moves on after `attempts` (default 2: one retry with help; 1 moves on at once), never counted as a language failure.
      Accepted by the orchestrator as the reading of fail-forward for lessons.
    - A lesson takes over the NPC's conversation only while engaged (`L` or `autoStart`).
    - Progress is saved (`LessonsSave`, `TipsSave`; older saves load), and every step is logged (`lesson` lines).
    - A new world event, `item_picked_up`, serves `do` steps.
    - A two-step sample lesson (hola, gracias) is on the guide.
  - **Front-end.** `LessonLayer`, `TipLayer`, `ControlsLayer` (F1); English drawn in orchid prefixed `English:`; tips hidden in scripted runs
    unless `--tips`. Script flags: `--lesson`, `--lesson-next`, `--lesson-skip`, `--lesson-help`, `--lesson-pick`.
  - **Tests:** 3,984 passed, 5 skipped. No core gaps.
  - **Checked by the orchestrator:** the gate; the demo `--talk guide --lesson sample --say hola --say gracias` completes both steps; a
    screenshot shows the English under each Spanish line and the bilingual HUD.
  - **Left for S17 and S18:**
    - the speech buttons are still Spanish only (`Repetir`, `Más despacio`, `Ayuda`, `No sé`, `Escribir`) and need English while the
      English rung is up;
    - the guide's world lines have no fixed English (a pointer feedback line stands in);
    - phrase reviews still cover only the four stall and river phrases;
    - the sample lesson's offer also shows in `--playtest` (S17 replaces it);
    - `playtest-report.sh` ignores `lesson` lines (S18).

- **S13, the large world and its terrain (2026-10-22, Sonnet 5.5).**
  - **The map.** 384 x 384 x 128 (4,608 chunks, 1,114 empty). `scene.json` schemaVersion 2 holds no block list: a 24 x 24 relief grid,
    named sites (`camp.player`, `camp.ledge`, `camp.guide`, `village`, `stall`, `river`, `bridge`, `lake`, `waterfall`, `trail`; `camp`
    aliases `camp.guide`), the river, lake, waterfall, two paths and stamps.
  - **The generator.** `TerrainGenerator`, `Polyline`, `IntMath` and `TerrainNoise` are integer-only.
    - Peaks reach 124, with stone above 85 and snow above 100 (new `BlockId.Snow` = 22).
    - The river never runs uphill. A graded switchback trail leads down, and a road follows the valley.
    - The forest is dense: 3,189 trees at seed 42.
    - Another seed never moves a site, NPC or spawn (tested block for block).
    - Generation takes 0.42 s and the first digest 0.09 s.
  - **Rendering.** `--quality low|medium|high` gives view distances of 224, 304 and 400 (default high; `--view-distance`
    overrides). Chunks are limited to the view distance, empty and buried ones skipped, frustum-culled and meshed to a per-frame budget;
    fog follows.
    - On this VM at low, from the camp: 1,250 chunks meshed, about 2.2 million vertices, 452 drawn.
    - Frame medians are 32 to 49 ms (about 20 to 30 fps).
  - **Walking times at 4.3 blocks/s.** Camp to guide by the trail 53 s, guide to village 36 s, village to river 12.8 s. Dropping down the
    hillside skips the trail in about 22 s, because falls are free (no-death rule).
  - **Script additions.** An A* `WalkPlanner` for `--walk-to` and `--talk`, plus `--teleport x,z` and `--beacon none`. A new game starts
    with the beacon on `camp.guide`. The cold fire ring `firering.player` and a tent stamp stand on `camp.ledge`.
  - **Tests.** Many front-end tests use a flat fixture (`Fixtures/clearing-route.json`). The pinned world line now rounds the Euclidean
    distance. Tests: 4,049 passed, 5 skipped. Seed-42 world digest `4a8ad02d…`.
  - **Bugs fixed:**
    - `IntMath` names matched the source scan's banned `Math.Sqrt`/`Math.Floor` substrings;
    - the waterfall pool cut the plateau;
    - a site's rim depended on the seed;
    - `KindMask` was 0 on never-edited chunks;
    - several planner arrival and canopy faults.
  - **Checked by the orchestrator:** the gate and two screenshots.
    - The valley view north reads well: terraced forested slopes, grey cliffs, snow, the waterfall.
    - **The camp view does not.** Trees on the ledge block the vista, the valley is a thin band, and a pale fog wall stands mid-picture.
      The village and lake are not visible.
    - Carried into S14: a clear sightline from `camp.player` to the valley, village, river and lake (reference A); the fog and haze; the
      boxy valley outline.
- **S14, the look (2026-10-22, Sonnet 5.5; merged `849fd52`).**
  - **History.** The first agent finished the work, but the desktop crashed twice from CPU and RAM overload (S14 and S17 built and tested at
    once). The orchestrator snapshotted the worktree as a WIP commit. A resumed agent, run alone under `scripts/limited.sh`, found every
    deliverable present, added nothing and took the screenshots. From now on there is one agent at a time and every heavy command is capped
    (orchestrator "Machine resources").
  - **Built.** A code-drawn 16 x 16 atlas (`BlockArt`, `BlockArtNature`, `BlockAtlasLayout`); oaks, spruces and birches; crossed-quad
    undergrowth from `WorldRng`, in the digests and thinned near paths and sites; per-face sun shading and per-vertex AO in `ChunkMesher`;
    `SkyModel`/`SkyRenderer` (gradient, square sun, flat clouds, bluish fog); translucent water and a waterfall face; `QualityPreset` low,
    medium and high (view 224, 304 and 400; plants 64, 112 and 192).
  - **Measured** (software GL, 1280 x 720, high): 1762 chunk meshes in about 2.0 s; draw median 47.5 ms at the camp; 47,168 plant quads
    drawn from the camp. Gate: 4,108 passed, 5 skipped.
  - **Checked by the orchestrator:** three screenshots. The camp view now has the sightline S13 lacked: the valley, village, river, lake
    and waterfall, with clouds and flowers. The valley view and the forest floor (trunks, ferns, a birch) read as reference A: textured,
    bright and dense. Host demo `quiero dos agua por favor` gives `noun.number`.
  - **Not checked:** dusk and the low and medium presets by eye; the valley standpoint is near, not identical to, S13's.
  - **Seen for S15 and S17b:** the beacon label reads `campamento 74 bloques` (the unit is the game's own text: S17b makes it `blocks`).
- **S17, the opening, the guide's lesson and the ending (2026-10-22, Sonnet 5.5; merged `b0ebf5f`, bundle `9582e14f…`).**
  - **History.** The first agent's work was snapshotted after the crashes. A resumed agent merged S14 in (only `manifest.json` conflicted:
    re-hashed) and found the WIP complete. Then the Opus pass (D-game-12 step 3) reviewed the eleven rows and the unrowed lines; the agent
    applied every item, and every "verify" variant and error passed `PhraseSheetTests` with the stated codes.
  - **Built.** The opening (tips, the note with `camino`, the objective `Go down the trail and find the guide`). The lesson `first-words`:
    six units, 34 steps, started within five blocks of the guide (Luna). `Otra vez` and `Más despacio` route to `ask_repeat` and
    `ask_slower` in content (no core gap). The ending: a spare torch, the beacon home, the fire ring lit, `Session complete`. Ten new rows
    plus `hola`, all `llm-opus (provisional)`; `cefr/a1.txt` gained `madera`, `antorcha`, `fuego` and `despacio`. The check battery has 20
    items (11 comprehension, 9 production). 72 WAVs (36 lines, normal and slow).
  - **The review's main changes:**
    - the owner chose `Necesitas madera y frutas.` (the list and the fire are the player's; row `necesitas-madera`);
    - `u5-quiz` no longer answers with the bottle Unit 3 taught: Luna points at a stone (`Esto es una piedra.`);
    - `Toma una fruta.`, `¡Muy bien! Tienes una fruta.` and `¡Muy bien! Ya tienes fuego.`;
    - the `sí`/`si` help text;
    - `más lento` and `¿puedes repetir?` accepted;
    - `qué son esto` removed (ungrammatical, was accepted);
    - a yes/no answer set apart from the offer set, so `no quiero` is no longer accepted at `¿Es agua?`.
  - **Measured.** Lesson about 4.8 minutes (quick) to 7.5 minutes (slow), with the real WAV lengths; plus about 1 minute of walking. Gate:
    4,149 passed, 5 skipped.
  - **Checked by the orchestrator:** the gate, and the scripted `--lesson-run first-words --journal --journal-phrases` after the review: the
    lesson reaches `Necesitas…` and opens the recap on the phrases page.
  - **Seen for S17b and S20:** the journal's own labels are Spanish (`Diario de frases`, `con ayuda`, `ayuda: inglés, tarjeta y audio`,
    `lista para repasar`, `J o Esc: cerrar el diario`). They are the game's own text, so they become English (D-game-13): the key hint
    in S17b, the rest when S20 rebuilds the journal as the book.
- **S17b, the talk key and the game's own text in English (2026-10-22, Haiku 5.5; merged `678e5a2`).**
  - **Built.**
    - The dialogue footer names the talk key: `Hold V or Space: speak   Esc: cancel or close` with the buttons, and
      `Tab or Esc: buttons, then hold V or Space: speak` while typing (V types a letter there). With speech off it reads
      `Speech off: type your answer`.
    - The microphone check is English (`Microphone check`, `Say "hola"`, `Got it, I can hear you.`, `I didn't catch that. Try again?`,
      `Continue / Try again / Skip`, `Esc: skip`).
    - Every model and microphone problem is plain English with what to do, for example `Speech models not found: set
      VOCATERRA_MODELS_DIR (see scripts/fetch-models.sh). You can still type.`
    - The journal, inventory, crafting, HUD, save, status and beacon text is English (`74 blocks`).
    - The heard line reads `Heard: «…» · Expected: «…»`.
  - **Left Spanish:** what is learnt or said: NPC names, taught nouns, the speech buttons with their English beside them, NPC lines, the
    guide's `Puedes decir` card tag.
  - **Fixed on review:** the first pass changed `VOCATERRA_MODELS_DIR` inside a test while other test classes run in parallel. `SpeechEngine`
    now takes the variable reader, and no test writes the environment. The orchestrator overruled keeping `Oí`/`Esperaba` in Spanish.
  - **Not done:** the content key `btnHold` in english.json is no longer drawn but is still required by `EnglishText.UiKeys`. It is
    harmless, and S20 can drop it with the journal rebuild.
  - **Checked by the orchestrator:** the gate (4,161 passed, 5 skipped) and the three screenshots: the V hint, the English model message
    with the speech-off hint, and the English microphone check. Host demo `quiero dos agua por favor` gives `noun.number`.
- **S15, the village, props, characters and the HUD (2026-10-22, Sonnet 5.5; merged `788f5a1`).**
  - **Built.**
    - 18 new block ids (34 to 51; the kind mask has 12 left).
    - Timber-framed houses with stepped roofs and chimneys, a stone tower, a fenced crop field, lamp posts.
    - A signpost (`Tienda`, `Río`, `Montaña`, a 3 x 5 pixel font with accents). It reads from the south and west only.
    - The stall: a red and white awning, with bread, apples and bottles in crates.
    - The guide's pergola over the workbench, with a post torch (a separate `PostTorch` id, so the torch noun ignores scenery).
    - The player's tent, chest and fire ring.
    - Lantern glow baked into vertex colours; `--dusk` is a static evening look (the world has no time of day).
    - Humanoid figures with faces and clothes, idle, talking and walking poses, turning to the player.
    - F5 shoulder view (`--third-person`). **Save moved from F5 to F6** (the spec gives F5 to the view); help, english.json and README
      follow.
    - The first-person arm in 3D, without its outline, lit by the scene, holding the item, with sway and swing.
    - The hotbar with icons and counts. The workbench recipe panel with icons and have/need, shown only within reach.
    - The rounded dialogue panel, and a speaker bubble over the head.
  - **Measured** (llvmpipe): village scene draw median 23 ms; four figures, arm and rig 0.29 ms CPU with no per-frame allocation. Gate:
    4,215 passed, 5 skipped. Scene digest `397e58bf…`.
  - **Checked by the orchestrator.**
    - The gate, and the README's full S17 route on the merged build: 34 lesson steps, then `fire_lit` and `session_complete`.
    - The screenshots against references B and C. The stall, the village entrance, the signpost, the F5 view and the workbench panel read
      as the references' ideas, simpler and coarser.
  - **Seen, not fixed, for later:**
    - In a conversation the support cards and new-word cards cover the speaker and the bubble; the screen is crowded.
    - The cards' tag `Puedes decir` is Spanish (S17b left it, as the guide's phrase hint; a candidate for `You can say`).
    - The dialogue log shows a debug line (`request_item, understood, 100 %, 2.2 ms`) in a scripted run; S18 checks whether `--playtest`
      hides it.
    - The pergola posts are full blocks and dominate the workbench view.
- **S19, the learner's record (2026-10-22, Haiku 5.5).**
  - **Built.**
    - `Learner/InputEntry`: every spoken, typed or button line in dialogues, lessons and checks, with source, place, verdict and the
      core's word readings.
    - `LearnerWords.Fold`: noun and verb rows with forms (person, number, tense, mood), times used and correct, first and last use.
    - `LearnerRecord` (`session.Learner`): `Nouns`, `Verbs`, `Rows`, `Recent(n)`, `History`.
    - `LessonRunner.Record`: per lesson, status, units, completed session, turns, help, "no sé" and repeats.
    - Save version 2 keeps the newest 500 lines and the whole word rows (stored, not rebuilt, so older uses survive the bound). Version 1
      loads (fixture `save-v1.json`). An exit summary prints `book: …`.
  - **Choices (accepted by the orchestrator):**
    - "correct" is communicated and no error span over the word;
    - check answers count;
    - button and held (unsure) lines stay in the history but are not folded.
  - **Bugs fixed:** the lesson's own "No sé" answer was not counted; the synchronous `Say` path skipped the history.
  - **Core gaps → M29j:** `está` read as an imperative in «¿dónde está el río?»; «gracias» as the noun `gracia`; `favor` as a noun in
    every «por favor». Numerals are digits, as documented.
  - **Checked by the orchestrator:** the gate (4,232 passed, 5 skipped). The agent's lesson run prints 3 nouns and 2 verbs with the core
    readings above; the full S17 route completes.
- **S20, the book (2026-10-22, Haiku 5.5; merged `ee2ec79`).**
  - **Built.**
    - The journal became the book, opened with J, with the book item (right-click on the hotbar), or with `--book` (`OpenBook`).
    - Five pages: Nouns (the catalogue plus any noun used, with its article, forms, counts and last sentence), Verbs, Phrases, Lessons and
      What I said.
    - Verbs: the infinitive with its gloss, from the new `glosses.json`, and each form with an English label (`VerbLabels`). A question is
      a form of its own (`FormRow.Question`), and each form has its own last use (`FormRow.Last`).
    - Lessons: state, units ticked, phrases, help, and an English summary from `lessons.json`.
    - What I said: `Recent(500)` with the English feedback.
    - Scrolling, and the page models engine-free in `Frontend/BookPages`, `Book` and `VerbLabels`.
  - **The book item is a taught noun:** `libro` (m), with its word card pre-rendered. The catalogue grew from 18 to 19, because every item
    needs a noun (NounCatalogTests). The owner may prefer the book not to count; that would change the NounCatalog rule instead.
  - **Bugs fixed:** an engine `Rectangle` in Frontend (ArchitectureRulesTests); a mid-enum atlas cell that shifted seeded noise; "1 times";
    an overlong summary.
  - **Checked by the orchestrator:** the gate (4,327 passed, 5 skipped); the Nouns, Verbs, Lessons and What I said screenshots
    (`saber — to know`, `sé — I know`, `¿es? — is he/she/it?`, the six ticked units and the summary; `por favor` and `gracias` absent
    from Nouns and Verbs, thanks to M29j); the full S17 route on the merged build; the host demo.
  - **Seen, not fixed:**
    - the inventory still says `Ocupadas: 1 de 40` (S17b missed it; S21 fixes it);
    - saves from before S20 have no book item;
    - `--greyscale` on the book was not checked by eye.
- **S21, F8 bug and feature reports (2026-10-22, Haiku 5.5; merged `917d2c4`).**
  - **Built.**
    - `Vocaterra.Game/Reports/` is engine-free: `ReportKind`, `ReportNaming` (`report-s<n>-t<tick>-<kind>`, a counter if taken, never
      the clock), `ReportSnapshot` (bounds of 10 turns and 200 log lines) and `ReportMarkdown`. The save time arrives as a preformatted
      string, so the game layer stays clock-free (ArchitectureRulesTests).
    - The panel (`ReportPanel`, `ReportEntry`, `ReportLayer`):
      - F8 works anywhere and pauses the game: no ticks, no turns, no watchdog, and the microphone dropped.
      - The F8 frame is held in memory and written only on save; Esc drops it.
      - The report and its PNG are saved to `<session>/reports/` or `--report-dir`.
      - Scripted flags `--report`, `--report-open`, `--report-kind` and `--report-dir`.
    - `scripts/playtest-report.sh` lists and copies the reports. playtest.md's consent text names what a report holds.
    - `Slots used`, `Recipes` and `a station` are English now.
  - **Bug fixed:** the Alt+vowel accents shown in the hints were never applied (`AccentShortcuts` was unused); now applied in the dialogue,
    check and report boxes.
  - **Checked by the orchestrator.**
    - The gate: 4,356 passed, 5 skipped.
    - The panel screenshot: English, Bug or Feature request, Cancel and Save report.
    - On the merged build, the full S17 route (34 steps, session complete) and a scripted F8 report at the guide (Markdown and PNG
      written, kind, tick and the open panel recorded).
  - **For S18:** the build commit reads `unknown`. The csproj stamps it from `VOCATERRA_BUILD_COMMIT`, which
    `scripts/playtest-build.sh` must set.
- **S18, the playtest refresh (2026-10-22, Haiku 5.5; merged `3c9a741`).** This closes the second pass (S13 to S21, with M29j).
  - **Changed.**
    - `--playtest` hides the verdict line (`greet, understood, 100 %, 2.2 ms`); it was showing.
    - F6 in a playtest writes the session folder's `playtest.save`, not the build folder.
    - `scripts/playtest-build.sh` stamps `VOCATERRA_BUILD_COMMIT` (F8 reports from the built binary name the commit) and publishes with
      `-m:4`. Its speech-WAV check compares against the bundle manifest; it had 226 hard-coded and failed on 300.
    - `playtest.sh` says to build first when the binary is missing.
    - playtest.md and the tester README describe the current game: the opening, the lesson, the 20-item checks, the book, F5, F6, F8, J,
      collecting reports with `--copy`, and the consent text naming the book and the reports.
  - **Build:** 602 files, 199.7 MiB (S12: 519, 193 MiB). Frozen bundle `393548666329…`, 300 speech files.
  - **Smoke run of the built folder** (scripted): pre-check 20 of 20, lesson 34 of 34, session complete, post-check 20 of 20, save
    written.
  - **Checked by the orchestrator:** the gate (4,358 passed, 5 skipped), the launcher message from an empty folder, and the full S17 route on
    the merged build.
  - **Not fixed:**
    - the facilitator's `F10: end the run` label overlaps the dialogue footer in a playtest;
    - the session length (15 to 25 minutes) is an estimate for the first real session to measure;
    - scripted runs do not exercise Vosk (the owner's pre-flight does).
- **S22, the second pass's known issues (2026-10-22, Sonnet 5.5; merged `8609183`).**
  - **Conversation screen.** `Frontend/ConversationLayout` (engine-free) keeps the speaker's head and the bubble clear. Cards stack in a
    column beside them, and older cards collapse to one line, then hide. The new-word card is a toast. `SupportLayer`, `DialogueBubbleLayer`
    and `WordCardLayer` draw from the model. Tested: no overlap at 1280 x 720 and 800 x 600, with 0 to 5 cards and 6 head positions.
  - **F10 label.** It moved top left, in a place the layout reserves.
  - **Beacon label.** `Frontend/BeaconLabel` keeps it inside the window and clear of the panel, the speaker and the cards. It was clipped:
    `campamento 111 bloc…`.
  - **Check card.** `Frontend/CheckCardLayout` wraps the text. All 20 items fit at both sizes; "Say no politely" overflowed before.
  - **Measured durations.** `scripts/playtest-report.sh` prints the whole session, the lesson, the walk and each check from the session
    log. A scripted route took 4 min 46 s; the first human session gives the real figure.
  - **Vosk end to end.** The README route says `hola` from the bundle's Kokoro WAV, and Vosk hears `hola` (96 %, `greet`). Two
    model-gated tests cover the WAV and push-to-talk paths.
  - **Other fixes.**
    - Pergola posts are now fence posts (scene digest `80486440…`).
    - The book's icons honour `--greyscale`; they ignored it, and block nouns were dark squares.
    - Saves from before S20 get the book once (`BookGranted`).
    - The README `--playtest` route matches the 20-item checks and now lights the fire, so the post-check runs; it hung before.
    - The legacy `SupportLayout` placement is removed.
  - **Checked by the orchestrator:**
    - the gate, 4,373 passed and 5 skipped;
    - the before and after conversation shots, the playtest dialogue, the beacon, the wrapped check card and the greyscale book;
    - the README route on the merged build, with the Vosk step.
- **S23, the LanguageTool check over the game's Spanish (2026-10-22, Haiku 5.5; merged `ddb834a`).**
  - **Extractor.** The Host's `--grammar-strings <file>` (`GrammarStringsExtractor`) writes 749 strings: 456 learner, 258 npc and 35
    template. The sources are dialogue, intents, english.json's Spanish sides, PHRASES.md, answer sets, prompts, checks and speech cards.
    lessons.json holds dialogue ids only. `scripts/content.sh grammar` runs the core's command. The cache, waivers (12, each with a reason)
    and strings file are in `content/grammar/`. A test keeps the committed strings file equal to the extractor's output.
  - **The run.** 0 errors.
  - **Waived.**
    - `si quiero` without the accent: answer matching strips accents on both sides, and the yes aliases come in accented and unaccented
      pairs on purpose.
    - The `de el` template: the guide always passes `many = 2`.
    - 13 lowercase fragments: a quoted `¿tiene?`, recipe parts joined into one sentence, and noun card labels.
  - **Fixed:** `traveller` became `traveler` in checks.json and english.json.
  - **Oracle:** 19 flagged and tagged, all agreeing on span and tag; 7 tagged but silent; 0 untagged but flagged.
  - **Checked by the orchestrator.**
    - The gate: 4,423 passed, 5 skipped.
    - The offline run with `--strict`: 0 errors, 0 warnings, 16 waived, 0 unchecked.
  - **The gate.** The game-v1 grammar step is **required** from now on, after its first waiver round (owner, D10). content/v1 stays
    advisory until M27a2 fixes or tags its three untagged examples.
  - **After a content change:** refresh the strings file and the cache with the local server (`scripts/languagetool.sh start`), as
    docs/game/README.md says. Otherwise the required step fails on a cache miss.
- **`main` caught up with the prototype (2026-10-22, owner: "yes pls merge prototype into main").** `main` had no commit of its own (it was
  156 behind), so the orchestrator fast-forwarded it to `feature/prototype` at `75bc5ea`. That is the tree the S23 gate passed, plus the
  gate-script change, which the orchestrator tested on its own. `main` was not merged through its own gate script, which predates the
  resource limits. Both branches now carry `scripts/limited.sh` and the limits; the S series keeps `feature/prototype` as its integration
  branch.
- **S24, the audio system, interaction and progress sounds (2026-10-22, Sonnet 5.5; merged to `main` `9291bab`, the first milestone merged
  straight to `main`).**
  - **The mixer.** It is engine-free in `Frontend/` (`SoundMixer`, `SoundCatalog`, `SoundSynth`, `SoundEventMapper`, `PresentationRng`);
    the output is `SoundEffectOutput`, or `NullSoundOutput` in scripted runs.
    - Volumes: voice 1.0, sfx 0.8, ui 0.8, ambient 0.6. sfx and ambient duck to 35 % under any voice line.
    - Microphone rule: from `Started` to `Stopped` sfx, ambient and ui are silent and in-flight sounds stop. The start beep is trimmed from
      the recording, so it never reaches Vosk.
    - A bed API for S25 (`SetBeds`, a 1.5 s cross-fade).
    - Each frame's cues are folded, so a step's chime replaces an answer's.
    - Flags `--sfx-volume`, `--ambient-volume`, `--no-sounds` and `--sound-log`; the volumes are kept in the save's settings.
  - **Assets.** 47 Kenney CC0 files (Impact, RPG and Interface packs) as 22.05 kHz mono WAV, 0.82 MB in all, plus synthesized chimes,
    beeps, sparkle and whoosh. The source of each file is in `assets/audio/SOURCES.md`. They are game assets, not in the content
    bundle.
  - **Checked by the orchestrator.**
    - The gate: 4,477 passed, 5 skipped; both grammar steps clean.
    - On merged `main`, the README route with `--sound-log`: session complete, 121 cues, and none inside the recording window.
  - **Not fixed:**
    - a scripted `--wav` answer's chime falls inside the fixed scripted recording window and is held back (real push-to-talk is fine);
    - in-flight one-shots are cut hard when recording starts;
    - the real audio device was not exercised headless;
    - the cue choices rest on file names, so the owner should listen once.
- **S19b, check answers out of the word record (2026-10-23, Haiku 5.5; merged to `main` `7fda074`).**
  - **The fold.** `LearnerWords` skips `InputPlace.Check` entries, which stay in the history and in What I said.
  - **Save version 3** (versions 1 to 3 load). A version 2 save is migrated on load:
    - if its history holds every entry, the rows are folded again, exactly;
    - otherwise the check uses the history still holds are subtracted, and first and last uses are repointed.
    The bump stops a re-saved version 2 save from being subtracted twice.
  - **Stale references to M50's removed files** fixed in `nuget.config`, `scripts/content.sh`, `scripts/README.md`, the root README,
    `.gitignore` comments and `docs/game/architecture.md`.
  - **Gate:** 4,481 passed, 5 skipped.
  - **Not fixed:**
    - a check that was trimmed out of a version 2 history stays counted;
    - `docs/research/2026-10-21-prototype-research.md` (a dated snapshot) still cites the removed files;
    - the parked `.github/workflows-pending/ci.yml` still calls `pack.sh` and `sample-host.sh`. CI is deferred (D1), so it is noted for
      when CI returns.
- **S20b, replay from the book (2026-10-23, Haiku 5.5; merged to `main` `b9c64de`, bundle `e244285b…`).**
  - **Built.** A speaker button on every seen catalogue noun, every phrase, and each phrase a lesson taught. Click or Enter plays the
    recording, Shift the slow one. Up and Down select rows. The logic is engine-free (`BookRecordings`, `BookSpeechControls`,
    `BookSpeaker`). Playback goes through the NPC voice and the mixer's ducking, and `--mute` keeps it silent.
  - **Recordings.** All 19 nouns and 21 phrases now resolve:
    - the 12 block nouns got cards (24 WAVs, `ef_dora`);
    - the 7 heard-only phrases play their NPC lines (`audioLineIds`);
    - `card.río` is stored as `card.rio`, because line ids are ASCII (`SpeechFiles.CardId`).
  - **Scripted flags:** `--book-play <noun|phrase:id>` and `--book-play-slow`.
  - **Grammar refresh:** 758 strings and 9 new card-label waivers. Offline strict is clean.
  - **Checked by the orchestrator:** the gate (4,493 passed, 5 skipped) and the Nouns screenshot (selected row and speaker buttons on seen
    nouns only).
  - **Note.** Every bundle change makes older saves refuse to load (the content-hash rule since S10). A candidate for the experiment
    branch.
- **S25, ambient sound and footsteps (2026-10-23, Haiku 5.5; merged to `main` `6c73d63`).**
  - **Beds.** Wind on the heights, the river and lake, the waterfall (6 to 40 blocks), the village murmur and dusk insects are synthesized
    10 s loops with equal-power seams. Birds and fire crackle are scheduled one-shots from the presentation RNG. All of them go through
    S24's `SetBeds` (1.5 s cross-fade), panned by bearing.
  - **Footsteps.** Kenney CC0 for grass, snow, wood, stone, jump and land; synthesized dirt, gravel, sand and water splash.
    `SurfaceOf` covers every block kind.
  - **Landing.** It plays only after a jump or a fall of more than 1.5 blocks. The orchestrator sent this back: the first version thumped
    40 times walking down the trail; now it is 4.
  - **Assets:** 57 WAVs, 1.0 MB in all (S25 adds 0.2 MB).
  - **Checked by the orchestrator:** the gate (4,557 passed, 5 skipped). The agent's route log: beds change from the heights' wind to the
    valley's birds and back, no cue plays in the recording window, and grass 216, gravel 47, wood 7, sand 1.
  - **Intermittent test found:** `VillageFrontendTests.DrawingTheFiguresTheArmAndTheShoulderCameraAllocatesNothingOnceWarm` failed once
    under a loaded parallel run. It measures per-thread allocations over 1,000 frames after a 200-frame warm-up; tiered-compilation
    promotion inside the window is the likely cause. The fix (measure up to three times and take the least, so a real per-frame
    allocation still fails) goes into the next brief, S26.
  - **Not fixed:** the pace is distance-based (no run pace); lamps stand in for torches; fades run on frame time.
- **S26, verbs in sessions 1 and 2 (2026-10-23, Sonnet 5.5; merged to `main` `7748348`, bundle `becd2669…`).**
  - **Session 1.** A 5-step verb unit (`u4v-*`): quiero, tengo and necesito, answered with the yo form. The pattern is named once,
    truthfully: -o for I and -as/-es for you, and "some verbs also change in the middle" (tengo against tienes).
  - **Session 2.** "Personas", 20 steps:
    - the villager: él/ella, nosotros and ellos, plus `es`, `somos`, `está` and `vamos` as chunks;
    - a walk to the stall;
    - the shopkeeper: usted and ustedes.
    The conjugation of ir and estamos/están move to session 3.
  - **Sessions, multi-NPC lessons and replay.**
    - Lessons unlock by session (`session`, `objective`, `verbs` in lessons.json; `--session <n>`). A step may name its NPC (`npc`, `at`).
    - Practise again from the book (a button or P; `--book-practise`).
    - Save version 4 (`EverCompleted`, a pending replay); versions 1 to 3 load.
  - **The person check** (added by the orchestrator, from the review). A verb step declares `person`. The runner reads the finite verb's
    person from the turn's words, and a mismatch with no `conj.*` from the core is a Miss whose retry names the ending. `quieres madera`
    at "¿Qué quieres?" was credited before.
  - **The Opus pass applied**, with these fallbacks:
    - `yo tieno` is `vocab.unknown` in the lexicon, so the error example stays `yo teno`;
    - `quiero pan, por favor` collided with the stall's repair choices and was dropped;
    - two variants rely on the keyword rule and are waived as `allowRuleOnly`.
  - **Content fixes from the review.** Session 1 asks "¿Tienes una fruta?", not wood the learner does not have. "Ella está en el
    campamento." replaces a false line. Six persons plus three irregular verbs was too much for one session, and is trimmed.
  - **Speech.** 62 WAVs (31 lines). The check bank has 27 items. 13 rows are `llm-opus (provisional)`.
  - **Measured from the real WAVs.** first-words is 37 steps: about 5.4 min quick, 8.7 min slow, about 9.7 min with the walk. Personas
    is about 5.3 to 7.5 min with walks. To get under 10 minutes, `u3-table`, `u3-torch` and `u4v-i-have` were cut.
  - **Checked by the orchestrator.** The gate: 4,595 passed, 5 skipped; both grammar steps clean. On merged `main`,
    `--session 2 --lesson-run personas` completes 20 of 20.
  - **For S27:**
    - a wrong-person Miss is still credited as a phrase use in phrase tracking (`AfterTurn` runs before the lesson decides);
    - the README's scripted `--playtest` answers are written for 20 check items, but there are now 27.
- **S27, "Ayer y mañana", session 3 (2026-10-23, Sonnet 5.5; merged to `main` `ca27650`, bundle `492cbe4b…`).**
  - **The lesson.** 19 steps, the villager then the shopkeeper:
    - ir's present (voy, vas, va, vamos, van) and ir a + infinitive for plans;
    - the preterite comí/comiste, bebí/bebiste and fui/fuiste;
    - ayer, hoy, mañana.
    About 5.2 to 7.6 minutes, measured from the real WAVs.
  - **The tense check.** A step may declare `tense` (pres, pret, ir-a), as S26's person check does; a wrong tense with no core error is a
    Miss. Present-for-plan is credited, as the orchestrator decided ("correct Spanish is never a Miss"): `mañana voy al río` at an ir-a
    step ends Done, with a gentle `presentNote` naming the practised form.
  - **Fixed along the way.**
    - A form Miss no longer counts as a phrase use. This was S26's leftover.
    - A form Miss no longer shows the core's praising recast (`¡Eso es! «Como pan».`), which also affected S26.
    - The newest session's lesson now has priority at a shared NPC; session 3 was blocked by Personas.
    - The README `--playtest` and `--check` answers now cover 31 items.
  - **The Opus pass applied.**
    - `tuve` became `bebí`: preterite possession is unnatural, and beber follows comer's -í/-iste. The plan's `tuve` was the orchestrator's
      wording.
    - estar left the lesson.
    - `al` is explained, and fui = ir/ser is said once.
    - Trailing time words are accepted (a trailing `(mañana|ayer|hoy)?` on every state_action grammar).
    - The `tomé` variants were dropped: no grammar for tomar.
  - **Taught forms for S28.** lessons.json declares `{lemma, person, number, tense}`, with `ir-a` periphrastic (ir's present + a +
    infinitive) and built by `TaughtVerbForm.Text(morphology)`.
  - **Speech.** 44 WAVs; 12 rows are `llm-opus (provisional)`; the check bank has 31 items.
  - **Checked by the orchestrator.** The gate: 4,676 passed, 5 skipped. On merged `main`, `--session 3 --lesson-run ayer-y-manana`
    completes.
  - **Core finding:** `voy comer pan` (ir with a bare infinitive, no `a`) passes the core clean. The lesson's tense check still catches it.
    Proposed as core M51.
  - **For S28:** docs/game/playtest.md and scripts/playtest/tester-readme.md still say 20 check items, but there are 31.
- **S28, the book as a book, with conjugation tables (2026-10-23, Sonnet 5.5; merged to `main` `f966590`). This closes the owner's queue
  for `main`.**
  - **The spread.** A leather cover, cream paper, page edges and a stitched spine, all drawn in code (`Frontend/BookGeometry`). Five ribbon
    bookmarks replace the tabs, with the same `TabRect`/`TabAt` API. A 0.3 s page-turn leaf plays S24's `book_page`. The left page lists;
    the right page shows the selected item in full.
  - **Conjugation tables** (`Frontend/ConjugationTable`, `ConjugationLayout`).
    - Rows yo, tú, él/ella/usted, nosotros, ustedes/ellos; columns present, past, future (ir a).
    - Used forms are highlighted with counts, taught forms are plain, and the rest are dashes. A column shows once that verb has a form in
      it that was taught or said (per verb, a little stricter than the spec, so querer's table has no empty columns).
    - Forms come from `Morphology` or `TaughtVerbForm.Text`. `vamos` is counted as ir present 1pl, which fixes S27's imperative-reading quirk.
  - **Flags:** `--book-verb`, `--size WxH`.
  - **The playtest docs now give the right counts:** 31 check items, 7 units and 37 steps.
  - **Checked by the orchestrator:**
    - the gate, 4,709 passed and 5 skipped;
    - the before and after spreads;
    - the ir table (voy ×2, fui ×1, voy a ir ×1, vamos ×1 highlighted; vas, va, van, fuiste plain);
    - the Lessons spread;
    - the comer table at 800 x 600.
  - **Not fixed:**
    - the right page does not scroll, so long blocks clip at 800 x 600;
    - narrow rows drop their right-hand note;
    - ir-a counts come from the bounded history;
    - the "What you said" list glosses `vamos` as "let's go";
    - ser and estar are both glossed "to be".
- **X01, saves survive content updates (2026-10-23, Sonnet 5.5; merged to `feature/experiment` `bf90201`, with X00's backlog).**
  - **Across bundles.** A save of another bundle now loads unless strict. These are kept wherever their ids still exist:
    - the learner record (kept whole), settings, the session, words, phrase records, the objective and NPC states with their skills;
    - tips and inventory;
    - lessons, mapped by step id: a completed lesson stays completed, and an in-progress lesson keeps its longest finished run from the
      first step.
    Gone ids are dropped and logged. New rows start as in a fresh game.
  - **World edits.** They are applied by position, and only where the player could have made them (a gathered block, or planks or a torch
    placed). Other differences belong to the new generation and are kept. A player standing inside a new block starts at the spawn.
  - **Reporting.** `SaveMigrationReport` (engine-free), `migrate:` console lines, a `save_migration` session-log line, and the toast "The
    game was updated. Your progress was kept; N old records no longer in the game were dropped."
  - **Strict mode** (`--strict-save`, implied by `--playtest`) keeps the refusal, which the frozen-bundle recall needs. A same-bundle load is
    byte-identical to before.
  - **Checked by the orchestrator.**
    - The gate: 4,727 passed, 5 skipped.
    - The agent's demo: a scratch bundle without `u6-recap` migrated 136 records and dropped 1; strict refused.
    - The README's full scripted `--playtest` run on the merged branch: pre 31/31, session complete, post 31/31, save written.
  - **Not fixed:**
    - placeable items are listed in `SaveMigration.IsPlaceable`, so a new placeable needs adding there;
    - edits are not remapped when a layout moves.
- **X04, the session summary card and a second try after "No sé" (2026-10-23, Haiku 5.5; merged to `feature/experiment` `6e14821`).**
  - **The card** (`SessionSummary`, engine-free). The closing card adds a "This session" block: the lessons done; new words (nouns only);
    the phrases said without help; the verb forms used; at most two to practise next time; how to replay. It has counts of things done,
    no scores, and a `session_summary` session-log line. The card stays up 45 s or until Esc.
  - **The second try** (`RetryQueue`). A "no sé" at a phrase or lesson step queues the phrase (at most 2), which is offered once at the next
    talk with the same NPC as a review, with "Let's try that one again: …". It is never offered inside a check or for service lines. The
    answer is logged as `second_try_answered recovered|not_yet`, a world event, not a new phrase-use kind, so D-game-10's measurement
    is unchanged.
  - **Checked by the orchestrator:** the gate (4,743 passed, 5 skipped) and the summary card screenshot.
  - **Not fixed:**
    - the card is not shown on F6, F10 or quit;
    - the retry waits for a talk with the same NPC, never between lesson steps;
    - the retry does not step one rung lower on the support ladder.
- **X05, autosave and a crash report (2026-10-23, Haiku 5.5; merged to `feature/experiment` `001d75a`).**
  - **Autosave** (`AutosavePolicy`, engine-free).
    - It saves when a lesson step, a lesson, an objective step or the session completes, and when a dialogue closes, plus every
      18,000 ticks (5 minutes of play, never the wall clock). It waits for a frame at rest: no turn, dialogue, recording, check or panel.
    - The file is `autosave.save` in the session folder (`playtest.save` in a playtest), written atomically: a temp file is flushed to disk,
      then renamed over the save. A "Saved" toast shows.
    - `--no-autosave` turns it off.
    - Determinism: session logs with autosave on and off are identical apart from timestamps.
  - **The crash handler** (`CrashHandler`, `CrashReport`).
    - It covers `game.Run()`, AppDomain and unobserved tasks.
    - It writes `reports/crash-s<n>-t<tick>.md` (the exception, the stack, the game state, 200 log lines, the build commit), then a
      last-chance `crash.save` that never overwrites the good save. Then it exits 1. It never throws.
    - The test-only hook is `--debug-crash-after <tick>`. `playtest-report.sh` lists crashes beside the F8 reports.
  - **Bugs fixed:**
    - a crash before the session folder existed lost `crash.save`;
    - every autosave rebuilt the scene (about 600 ms hitch; now 12 to 22 ms after the first);
    - a save was renamed without flushing to disk.
  - **Checked by the orchestrator:** the gate (4,781 passed, 5 skipped); a forced crash on the merged branch (exit 1, the report and
    `crash.save` written).
  - **Not fixed:**
    - the first autosave of a run costs about 0.7 s;
    - saves run on the game loop;
    - a crash inside a dialogue leaves no `crash.save` (the last autosave stands).
- **X03, book polish (2026-10-23, Haiku 5.5; merged to `feature/experiment` `08152fb`, bundle `2156744b…`).**
  - **Scrolling.** The right page scrolls: the wheel over it, Shift+Up/Down, Shift+PgUp/PgDn, a "more below" marker, and a reset on a new
    selection or page (`--book-detail <lines>` for screenshots). Long blocks are readable at 800 x 600.
  - **Glosses.** ser "to be: what", estar "to be: where or how" (glosses.json).
  - **Narrow rows** shorten their note with "..." instead of dropping it.
  - **One reading rule** (`VerbReading.Normalize`, engine-free, shared by the labels and the conjugation table, added after an orchestrator
    review). A used form the core read as an imperative, or with no tense, whose text is an indicative present of the same verb is read
    as that present: `está — he/she/it is`, `vamos — we go`, `come — he/she/it eats`. A form with no indicative twin keeps its command
    label (`ven — come!`). This replaces S28's vamos-only special case.
  - **Checked by the orchestrator:** the gate (4,816 passed, 5 skipped) and the scrolled lesson block at 800 x 600.
  - **Not fixed:**
    - `vamos a comer` is not labelled "we are going to"; the table's future column counts it;
    - a genuine command that has an indicative twin reads as the present.
- **X08, UI scale and readable text (2026-10-23, Sonnet 5.5; merged to `feature/experiment` `f3cf721`).**
  - **The scale.** 100, 125 or 150 % (`--text-scale`, F9, and the save's `SaveSettings.TextScale`). The 2D layers lay out on a window/scale
    canvas, so every engine-free layout model just gets a smaller canvas, down to 533 x 400. `UiScale.Effective` lowers the scale for a
    window too small. Atlas pictures are drawn in window pixels. The font floor is 16 px.
  - **Layouts degrade predictably.**
    - Dialogue: drops its hints, then the buttons' English, then collapses the log.
    - Lesson strip: pages long English (`[M] More`), wraps its buttons, and two rows of Spanish. The longest step is 431 characters, which
      were silently cut before.
    - Check card: compact metrics.
    - Book: narrow ribbons and stacked tenses.
    - Checklist and toast: wrap.
    - F1 help: scrolls.
    - Crafting: drops its station column.
    - F3 overlay: hidden on small canvases.
  - **Contrast.** `UiPalette` has 35 pairs, all at least 4.5 : 1 on their panel and over a bright sky (WCAG AA; tested). Raised: dialogue
    notes 5.69 to 7.35, the book's unseen ink 3.25 to 5.04, the support card's hint about 2.7 to 7.35, and the ribbons.
  - **Bugs fixed:**
    - the check card's option 3 overlapped the footer at 800 x 600 and 150 %;
    - a ribbon fell off the cover;
    - the strip ran over the checklist and the panel;
    - the beacon label crossed the strip;
    - the workbench panel overlapped the checklist;
    - F1 help overflowed even at 100 %;
    - the hotbar icons bled.
  - **Checked by the orchestrator:**
    - the gate (4,908 passed, 5 skipped; 92 new tests on six canvases);
    - the conversation at 800 x 600 and 150 %;
    - the README route on the merged branch (38 lesson steps, the Vosk step, session complete).
  - **Not fixed:**
    - colour-only signals are only partly addressed;
    - fractional magnification gives uneven pixel strokes;
    - the word card and the workbench panel may overlap on the smallest canvas;
    - `--report-open` does not end a scripted run, by S21's design.

- **R16, splitting `VoxelGame` (2026-10-26, Opus 5.5 with the owner; on `feature/organise`).**
  - **Done:** the camera, figures, arm, beacon and canvas; the saves, autosave and crash source; the report; the frame's input snapshot;
    push-to-talk; the check battery, mic check, dialogue, book, inventory, crafting, controls help and playtest flow; the screen stack; the
    keys as commands; the tick's observers and the turns' presenter; the scripted run's end; the sound's set-up, the session's start, the
    drawing, the world's input, the ending and the greeting. `VoxelGame.cs` went from 2,957 lines to about 850: the composition root and
    MonoGame's loop, which calls the components in the frame's order (a `FrameLoop` class was planned; it would only have taken every
    component to call them in the same order, so the order stays in `Update`). The checks are the three game test projects and the scripted
    runs of `scripted-runs.md`, compared with a baseline taken before the first step.
  - **Not done (phase 2, handed over in `docs/archive/game/r16-phase2.md`):** moving the engine-free components (the screens' flows, `ListenSession`'s logic, the report's state
    and the like) to `Vocaterra.Game.Core`; renaming the test projects to `*.Unit.Tests` and `*.Component.Tests`.
  - **Findings:**
    - Every scripted run with a turn for the worker lands its turns 1 to 8 ticks apart from one capture to the next, with the same binary
      (r02 to r06, r10, r11, r16, r17). A scripted run does not freeze the world exactly while a turn is out. Those runs compare only in
      the order of what they print.
    - The report's table names "check (pre)" while a playtest's mic check is on top and takes the keys: the report names screens in a
      different order from the one that takes the keys. Kept as it was (`ScreenStack`'s name order), to fix later.
    - F6 and `--save` rebuilt the fresh scene at every save (about 0.6 s); the autosave and the crash save used a cached one. All saves now
      use the cache, and they come out the same (r09).
    - The hotbar's and the panels' wheel baselines were two fields with the same value at every frame the panels can see; they are one.
- **R16 phase 2 and the game's folders (2026-10-28, Opus 5.5; on `feature/game_refactor`, `docs/archive/game/game-projects-layout.md`).**
  - **Done, batches 1 to 8:** the leaves, the screens' models, the flows and the scripts moved to `Vocaterra.Game.Core` (batches 1 to 4);
    `GameKey`, `IInputFrame` and Game's `KeyMap` (D-p2-1a), the screens, the key bindings, the push-to-talk, `WorldStepper`, `PlaytestFlow`
    and `CheckBattery` after it (batch 5); Game regrouped into `Startup/`, `Diagnostics/`, `Graphics/` and `UI/` by feature (batch 6); the
    tests mirroring the sources, with `Component/`, `TestSupport/` and `Architecture/` (batch 7); the docs and the stale project names
    (batch 8). One commit per step, each built with warnings as errors, format-checked and tested; `Utilities/`, `Screens/`, `Frame/`,
    `Persistence/`, `Reporting/` and `UI/English/` are gone from Game, `Utilities/` and the root-level file from Core.
  - **Seams (small code changes, each in its commit's body):** `AutosaveController` and `CheckBattery` take the clock as `Func<double>`;
    `CheckBattery` writes to the new Core interface `ICheckLog` (`SessionLog` implements it); `SoundSetup` takes a `SoundOptions` record
    (`LaunchOptions.Sound`); `LookControl` owns `RadiansPerStep` (`CameraBasis` reads it); the strip's key rules are `LessonActions`; the
    screens' click hit-tests are delegates from Game (the lesson strip, the speech buttons, the mic check's buttons, the crafting rows, the
    book's geometry). `BookGeometry` and `BookRect` went to Core with the book (integer arithmetic on the viewport, needed by the book's clicks).
  - **Checks:** the scripted runs of every batch against a baseline of `e932b20`: `compare-runs.py` exit 0 for batches 1 to 6 (batch 7 moved
    tests only, batch 8 docs only). Tests: Game.Core.Tests 863 -> 1208, Game.Tests 872 -> 529, Host.Tests 36 (with the models; two new tests,
    `KeyMapTests` and an `InputSnapshotTests` case, so the total went from 1735 to 1737). `core-move-scan.py`: 45 MOVABLE, 49 BLOCKED-self,
    7 BLOCKED-deps in Game (172 files at the start, 101 now); every MOVABLE file left is a layout, a mesher, graphics or the command line,
    which section 5.2 of `r16-phase2.md` and D-p2-3 keep in Game.
  - **Not done:** the live run by hand of `scripted-runs.md` (no scripted run presses a key, and batch 5 moved the keys): for the owner.
    The batch branches were not gated one by one into `feature/game_refactor` (the owner asked for all the work on that one branch); the
    gate's checks ran once at the end.
  - **Findings:**
    - `compare-runs.py` masks no path: a baseline taken from another checkout differs in the scene's path, and a capture taken while a build
      waits on `limited.sh` has its queue line in `stdout.txt`. Both were masked by hand here before the comparison.
    - The namespace `Vocaterra.Game.UI.Inventory` hides Core's `Inventory` type from code under `UI/`: `FrameView`, `HotbarLayer` and
      `InventoryLayer` write `Core.Items.Inventory`.
    - `scripts/playtest-build.sh` and `scripts/playtest/playtest.sh` still published `src/Vocaterra.MonoGame/Vocaterra.MonoGame.csproj` and ran
      `./Vocaterra.MonoGame`, which no longer existed (since the projects were renamed, before R16), so no playtest folder could be built.
      They now name `src/Vocaterra.Game` and `Vocaterra.Game` (and its `deps.json`). Checked 2026-10-28 at `bc6ee39`: the build's checks all
      pass (773 files, 210.7 MiB, 430 speech WAVs, no sherpa-onnx or ONNX Runtime native library), and `./playtest.sh` with a scripted
      screenshot opens the pre-check, writes the session log and the playtest save, and exits 0.
    - A worktree's `obj/` was left corrupt by an earlier session (a generated `AssemblyInfo.cs` and a reference assembly of binary garbage):
      the build failed with CS1056 and CS0009 until `bin/` and `obj/` were deleted.
- **G8 (2026-10-27, Haiku 5.5, merged to `feature/language-packs` `00ff1e5`): the spoken-mistake test.**
  - Gate with models: 5257 passed, 5 skipped, 0 failed (5262 in all, as at M52); build, format, content, grammar and licence scan clean.
    The two extra skips are the Parakeet tests: `sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8` is not in the shared models folder on this
    machine (only Kokoro and Vosk are); `scripts/fetch-models.sh` restores it.
  - **Cause: an acoustic onset, not the cache and not a phrase set.** The guide's prompt is open (`RecognitionRequest.Open`, no grammar),
    and `content/game-v1` has no `a dónde`. Some Kokoro renderings (speaker 28 at 0.9, speaker 53 at 1.0) start with about 80 ms of
    silence and then a weak «d» onset at 80 to 120 ms, which the 120 ms trim pad (`AudioClips.PaddingMilliseconds`) keeps and Vosk hears
    as «a» (0.38 to 0.42). The cached clip and speaker 28 at 1.0 are heard right (0.82 to 0.95).
  - Pad sweep: 105 and 75 ms clear the four clips tried, 90 ms does not, and 60 ms breaks `hola.wav` (0.42, intent unknown, 3 failures in
    `SpokenRouteTests`). The curve is not monotone, so the pad was not changed. Choosing it is a playtest question.
  - Fix: the test accepts an optional leading «a » (`^(a )?dónde está la árbol$`) and still asserts `gender.agree` and the feedback. Accepted
    by the owner on 2026-10-27, although the cause is acoustic and not the bundle's phrasing (the brief's condition for loosening the test).
  - **Core finding (no milestone planned):** `KokoroSynthesizer.Synthesize` (sherpa-onnx `OfflineTts`, CPU, one thread) gives the same
    audio within a process but different audio across processes (SHA-256 prefixes `736AD51E…` and `F93AD1C0…`, same code and model). So a
    `DirectorySynthesisCache` entry cannot be checked against a fresh render. The cached clip for this line matches no fresh rendering.
    Owner, 2026-10-27: keep it logged for later; no milestone now.
- **Test performance, the game's half (2026-10-29, Opus 5.5, `feature/test-performance`; plan `docs/process/test-performance-plan.md`, T1, T2, T4).**
  - **The route was rebuilt for almost every test.** A build of the 384×128×384 route takes about 0.6 s alone and up to 2.5 s beside the
    other tests. `VoxelGrid`, `VoxelChunk` and `Scene` get an internal `Clone` (blocks copied; version, edit count and cached digests kept);
    `RouteScene` builds each seed once per test process and hands out clones, and `TestGame.Route`, `VoxelTestSupport.BuildRoute` and seven
    direct builds go through it. The builder's own determinism test and the seed-42 golden still build for real; two new tests pin the clone.
  - **34 test classes loaded the bundle themselves** (since R16 most of them in Game.Core.Tests), plus five uncached calls: they use
    `TestGame.Bundle`, `Nouns` and `Phrases` (`TestGame` is linked into Game.Tests).
  - **Effect (with models):** Game.Core.Tests 146 s to 37 s, Game.Tests 39 s to 15 s, the whole run 186 s to 87 s with the core's half
    (153 s to 84 s without models); 5,449 passed (two new), 3 skipped, as before. Game.Core.Tests' peak memory fell from 3.6 to 2.8 GB.
  - **Fast tier:** `scripts/test.sh fast` (26 s) leaves out the tests marked `[Trait(TestSpeed.Trait, TestSpeed.Slow)]`: for the game the
    world-generation classes, the 14 model-gated facts, `PlaytestReportTests` and seven long single tests. `full`, the gate and CI run all.
  - **Finding:** xUnit runs a class's tests one after another, so Game.Core.Tests now ends with its largest classes (`VillageTests`,
    `SceneTests`, `SaveMigrationTests`, `GuideTurnTests`) while most of its cores are idle; splitting them by topic is the next lever (T6).
    `docs/game/README.md` said five model-gated tests are skipped without models; it is fourteen.
  - **The seed-42 timing test failed under the new load pattern** (two of fifteen runs, very likely a third whose log was not kept: the fastest
    of three builds 3.5 to 4.0 s against a 3 s budget, about 0.6 s alone), because a run now starts by building the route for every seed at once. It moved unchanged to
    `SceneBuildTimeTests` in a serial `TimingCollection` that runs after the rest of Game.Core.Tests, with `ChunkIndexTests` (a 100 ms
    budget); the budgets are unchanged.

- **The C series begins (2026-10-29, Opus 5.5; on `feature/content`, `docs/game/content-plan.md`, D-game-21).**
  - The plan was checked against `main` at `604903f`, and its paths were moved onto R16's layout (section 2 of the plan).
  - Baseline with the models at `604903f`: 5447 passed, 3 skipped, 0 failed. The per-project counts are Host 36, Game 529, Game.Core 1208,
    Nlp 2452 (3 skipped), Nlp.Es 1129, Fuzzing 76 and Golden 17. The build has 0 warnings.
  - Found while planning, and left for the series to fix:
    - the guide is "Luna" in code and content, but "Rosa" in two comments (`PhraseReview.cs:31`, `LessonRunner.cs:444`);
    - the scene is read twice: once hashed in the bundle, then again from disk by `SceneLayout.Load`, and `--scene` skips the check;
    - a non-guide NPC's beacon label is its raw agent id ("shopkeeper"), not its label (`VoxelSession.cs:189`).
  - The main checkout held 4.5 GB of stale `game/` and `nlp/` build output from before R01, and the merged worktree `game_refactor-work`
    held 3.5 GB of `bin/` and `obj/`. Both were deleted to make room for the series' worktree; the free disk had fallen to 9.8 GB.

- **C01 to C03: the content contract, one load and the locale bundle (2026-10-29, Opus 5.5; gated on `feature/content` at `9e7960d`).**
  - **Gate:** 5482 passed, 3 skipped, 0 failed, with the models; the build has 0 warnings; format, content, grammar and both licence scans are
    clean. That is 35 new tests: Game.Core 1208 to 1243, the rest unchanged.
  - **Scripted runs.** After C01 and C02 all 16 runs are the same as the baseline once the hash is masked (`compare-runs.py` now masks it).
    After C03 they differ only where expected: the new `locale:` line in `stdout.txt` and the `session_start` locale fields (all 16), and the
    report's Locale row (r12).
  - **Found:**
    - The core's identity guard pinned game-v1's bytes, because the verdicts stamp the bundle's hash. It is fixed as core milestone M54.
    - The core's manifest tests assumed game-v1 names no support language; fixed as M55.
    - NJsonSchema ignores draft-07 `if`/`then`, so the schemas write those rules as `anyOf` with `not`.
    - JsonSchema.Net 9.x has no licence expression, so the schema test uses NJsonSchema (MIT).
    - The old `english.json` held one orphan gloss, "Necesitas una botella.".
  - **Disk:** the stale `game/` and `nlp/` build output of the main checkout (4.5 GB from before R01) was deleted.

- **C05, C06 and C08: the game's words, one trigger model and the NPCs as data (2026-10-29, Opus 5.5; gated on `feature/content` at `19a328e`).**
  - **Gate:** 5520 passed, 3 skipped, 0 failed, with the models; the build has 0 warnings; format, content, grammar and both licence scans are
    clean. That is 38 new tests, all in Game.Core (1243 to 1281).
  - **Scripted runs.** After C05 all 16 runs are the same as after C03. After C06 they differ only by the new `torch_at_ring` lines in
    `session.jsonl` and `stdout.txt` (r01: one, at the camp's ring; r10: two, the camp's and the player's).
  - **Found:**
    - The beacon on a non-guide NPC showed the raw agent id (`shopkeeper`); it now shows the NPC's label (`Tendero`).
    - The four scaffolded phrases were wired into `PhraseProgress` itself; they now come from the NPCs' `focus`, so a test that builds a
      progress passes them in.
    - The NPCs' labels and names were not grammar-checked; they are now (4 strings, clean). C05's 26 words gave 5 capitalisation infos on
      fragments, none an error.

- **C07 and C04: the objectives as data, save v5, and the player's English in the locale (2026-10-29, Opus 5.5; gated on `feature/content` at `59b7f01`).**
  - **Gate:** 5554 passed, 3 skipped, 0 failed, with the models; the build has 0 warnings; format, content, grammar and both licence scans are
    clean. That is 34 new tests: Game.Core 1281 to 1314, Game 529 to 530.
  - **C07.** `game/session.json` and `game/objectives/<id>.json` replace `Objective.Camp()` and the `SessionStage` rules. The HUD's line is the
    first objective not done. Hooks name the code's behaviour (`guide-met`, `spare-torch`, `point-own-camp`; `lesson-begun`,
    `scan-fire-ring`). Save v5 keys the steps by objective, and an older save's keys are mapped before the migration. `Fixtures/save-v4.json`
    tests the out-of-order ending. The runs differ only by the saves' version and keys.
  - **C04.** About 150 player strings moved to `locale/en/ui.json`, with `{npc:…}`, `{key:…}` (`InputKeys`, which `KeyBindings` reads) and
    plurals. `NoLiteralTextTests` and the locale glyph test keep it that way.
  - **Found:**
    - The light-fire objective has to wait for `fire_lit`, not the torch at the ring, or the session-complete line would come before the
      fire's.
    - The tests made older saves by relabelling a new one, so the v4 key map leaves a key that has a dot.
    - Three comments, not literals, held Spanish (`"Hola."`, `"¿En qué te ayudo?"`, `"Otra vez, por favor"`); the scan skips comments.
    - The speech and microphone problem messages are made where no locale is at hand (the worker, the engine, the capture), and the English
      verb labels are grammar rules. Both are open points on the scan's allowlist.
    - The beacon now says "1 block", not "1 blocks".
    - The scripted runs caught a console line that interpolated a property turned method (`{heard.Text}` printed `System.Func…`); it compiled
      because a method group has a natural type. Fixed with `DialogueModel.HeardText`; the runs are then all the same as after C07.
- **V01: NPC behaviour from data (2026-10-30, Opus 5.5 xhigh; gated on `feature/village` at `0ad929d`).**
  - **Gate:** 5591 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean (16 new
    tests). Bundle `4b183de5…`; the goldens did not move; `prerender --check` renders nothing (430 files unchanged).
  - **Built.** `game/npcs/<id>.json` schema 2: `prompts` by state, `opening` (`event`, `when`), `voice` (`speaker`, `name`, `speed`), `keyWords`
    (out of `words.json`) and `poolPrefix` (default the id; the shopkeeper's pools are `shop_*`). `NpcService` takes prompts, the opening and
    the warm-up from the roster; the shopkeeper's fail-forward and the guide's review and transfer offer stay by id. `SpeechSpeakers` and the
    renderer's voices come from the NPC files; `--talk` is checked against the roster. The shopkeeper is "he" in the locale and the sheet.
  - **Found:**
    - The opening events are raised by the game into the agent and are not in `host-events.json`, so the validator checks them against the
      agent's `onHostEvent` transitions instead.
    - `PhraseSheet`'s guide-offer-as-stall-offer is now a rule: a prompt an NPC names that no row names takes the rows of the other NPC prompt
      with the same answer set and allowed intents (exactly `guide-offer` to `stall-offer` today).
    - The save keeps one `KeyWordsTaught` flag, so only the first NPC with key words shows the cards; a second needs a save field.
- **V02 and V03: host actions, the beacon by place, items and orders (2026-10-30, Opus 5.5 xhigh; gated on `feature/village` at `d53b957`).**
  - **Gate:** 5663 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean (72 new
    tests). Bundle `5b4adae6…`; the identity golden gained the villager's new line.
  - **V02.** `host-events.json` schema 2: `give_item` with `count` (a number or `"qty"`, 1 to 5), `point_at_place`, `point_at_slot`. A slot
    resolves to a scene label first (the nearest point of that label; when the word is also the catalogue noun of the block there, the
    nearest such block, so the river is pointed at exactly as before), then a catalogue noun, else `<npc>.unknown_place`. World events
    `beacon_reached` and `place_asked`; a `do` step's `pointPlace`. The villager points from the slot; new line `villager_unknown_place.1`
    "No sé dónde está." (provisional, em_santa).
  - **V03.** `Coin = 30`, `Apple = 31`, `Axe = 32` (placeholder art until V05); the axe fells a trunk in 15 ticks, not 60. `take_item` and
    `sell` (too few coins: nothing changes hands, `<npc>.cant_pay`). Objectives take `session` and `deliverTo` with `deliver` (one generated
    step, `delivered`), delivered when the talk opens; orders never hold back the first session's ending. No save change.
  - **Found:**
    - The session takes its own arrow down before `BeaconDirector.ClearIfReached` sees it, so the session logs those arrivals and the
      director its own beacons (the start, `--beacon`).
    - Section 6's S3 demo line was out of date: the game at seed 42 says "El río está allí, adelante, a la izquierda, a cincuenta y cuatro
      bloques." (a test now pins it; section 6 corrected).
    - The scripted runs are not in `dotnet test` and have no committed baselines; they gain `beacon_reached` and `place_asked` lines (V09).
- **V04 to V07: the village, the figures, the voice trial and the battery by lesson (2026-10-30, Opus 5.5 xhigh; gated on `feature/village`
  at `600b8d7`).**
  - **Gate:** 5687 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean. Bundle
    `f32a0284…`; world digest `6420e200…`, village digest `1a6c04b2…` (radius 24); seed-42 build about 0.6 s.
  - **V04.** Radius 24; the bakery with its oven, the smithy with a lit forge, anvil and crates, the well, the farmer's apple crate, the
    orchard (at x 19, not 17: a crown at 17 hung over the field's fence and failed the route test), the fisher's crates and lamp, paved
    strips; labels `panadería`, `herrería`, `pozo`, `torre`, `campo`; stand points `npc.baker`, `npc.smith`, `npc.farmer`, `npc.fisher` (no
    placements: the validator refuses an NPC that is not in the roster).
  - **V05.** Four figures and faces (the baker a woman); the coin, apple and axe icons and held sprites.
  - **V06.** `--trial <folder>` in the renderer; `docs/game/voice-trial/` (12 WAVs, 2.5 MB, `trial.json`, README); speaker indices ef_dora 28,
    em_alex 29, ff_siwis 30, if_sara 35, im_nicola 36, pf_dora 42, pm_alex 43, pm_santa 44, em_santa 53. **`if_sara` is about three times
    louder than the Spanish voices, with peaks near clipping** (for the owner's listening).
  - **V07.** `lesson` on every check item; the battery asks the lessons with `Session <= max(PlaySession, coreSessions)`, `coreSessions: 3` in
    `checks.json`, because the plain rule would have cut the pilot's pre- and post-check to 24 items and the recall to 27; a test pins the
    31. Eight items belong to no lesson (the session-1 free run at the stall and the villager).
  - **Found:**
    - The well's water became the nearest water to the villager, so "¿Dónde está el río?" would have pointed at the well: a labelled place
      made of its word's blocks now resolves only to blocks joined to its point (`NearestOfNounJoinedTo`).
    - The renderer never kept the owner's marks in the speech checklist (no row starts with `| speech/`); fixed.
    - The well's rim is two blocks high, so from eye height it reads as a stone cube and hides its water (the orchestrator's screenshot);
      V10 lowers it.
- **V10: session 4 "El pueblo" (2026-10-30, Opus 5.5 xhigh; gated on `feature/village` at `3f1ce84`).**
  - **Gate:** 5808 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean. Bundle
    `e9fcbe59…`; the identity golden and the fuzz suite's two stream digests (`FuzzLanguageStreamTests`, generators unchanged) re-recorded.
  - **Built.** The fisher Mar (`fisher-open`, `places-village`; `fisher.point` and `fisher.show` from the slot, `fisher.pay` 2 coins); the
    lesson `el-pueblo` (24 steps, session 4, after `ayer-y-manana`: bridge, bakery, smithy, the signpost, back to the bridge; two reviews);
    `ask_far` (no keyword rule and no subject-first grammar: the core's unrelated-sentence test would resolve "el cielo está muy lejos"),
    `ask_availability`; `state_action` gains `comprar`, `buscar`, `luego`, `después`; the order `fruit-for-mar`; the X06 review steps in
    `personas` and `ayer-y-manana`; 8 check items; the well's rim one block high, a bottle fills there. 16 world words in the marked block of
    `a1.txt`. Every said row heard word for word by the spoken round trip. Estimated 7 to 8 minutes.
  - **Rows.** Said: `donde-esta-la-panaderia`, `donde-esta-la-herreria`, `esta-lejos`, `hay-un-pozo`, `voy-a-la-panaderia`,
    `voy-a-comprar-pan`, `fui-a-la-panaderia`; the close is a `gracias` review and a repeat of `adiós` (no lesson had taught it). Heard: the
    plan's eight, with `hay-tres-casas` for `hay-dos-casas`. The Opus pass moved "a la izquierda de la torre" to "mira la torre. La panadería
    está a la izquierda." (from the bridge the bakery stands in line before the tower) and the lake to the mountain for "lejos".
  - **Found:**
    - Core gaps, filed as core M56: `es lejos` and `¿dónde es la herrería?` give no `ser_estar`; `¿dónde están la herrería?` gives no
      `conj.person`. The sheet's examples use `gender.agree` meanwhile.
    - The fuzz generator knows only `mañana` as a future marker, and `pasado mañana` after a plural noun reads as an adjective: the later
      markers stay out of `state_action` (core M57; phase B's V17 waits on it).
    - `ayer voy a la panadería` is the core's `conj.tense` slip at a `pret` step (S27's design), not a Miss; the Miss with `tenseRetry` is a
      tense the core cannot see (`voy a la panadería` at that step).
    - `LessonDriver` could not answer review steps; fixed. The fisher's stand point carries the label `pescador`, so the walk back points
      at him and the arrow clears on arrival.
- **V11: session 5 "Números y pan" (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `6097249`).**
  - **Gate:** 5900 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean. Bundle
    `c0a9377f…`; the identity golden (26 new lines; 153 entries at `stall-need` moved, its prompt now wider) and the fuzz suite's sentence
    digest (`FuzzLanguageStreamTests`, generators unchanged, the word digest unmoved) re-recorded.
  - **Built.** The baker Luz (`baker-open` and three lesson prompts; `baker.sell_bread` sells bread at 2 coins, `baker.cant_pay` "Necesitas
    más monedas."); `ask_price`; the stall answers `ask_price` ("El pan cuesta dos monedas.") and "¿Hay pan?", its session-1 exchange still
    free (tested); the lesson `numeros-y-pan` (23 steps, session 5, after `el-pueblo`: two reviews, four `do` steps for the wood, the
    delivery, the purchase and the walk to the stall); the order `oven-wood` (5 wood, 4 coins); an optional voice `gain` in the NPC file,
    applied by the renderer (the baker 0.32: voiced RMS −13.7 dBFS and peaks −0.6 in the trial, −23.9 and −9.9 after, against −23.8 for
    `ef_dora` and −23.2 for `em_alex`; no existing WAV re-rendered); 8 check items; `horno`, `luz` in `a1.txt`. Every said row heard word
    for word, `dos` and `cuatro` too. Estimated 6 to 9 minutes.
  - **Rows.** Said: `quiero-dos-panes`, `cuanto-cuesta`, `voy-a-buscar-madera`, `tengo-cuatro-monedas` (for the plan's `tengo-madera`: an
    order is delivered the moment the talk opens, so "Tengo madera" would be false wherever Luz can ask), `compre-dos-panes`, `hay-pan`
    (its home prompt `baker-open`, its step at `stall-need`). Heard: the plan's ten. The Opus pass made the oven line "Necesito cinco
    bloques de madera para el horno. Te pago cuatro monedas. ¿Qué vas a hacer?", `cant_pay` "Necesitas más monedas." (the plan's line was
    true only of two loaves and no coins), and added "¡Hola! ¿Qué vas a hacer hoy?" (a review of session 4's "Voy a comprar pan") and the
    stall's "Sí, hay pan. Es pan de Luz."
  - **Found:**
    - Core gaps: `cuánto costa` is read as the noun `costa` (`gender.agree`, no intent) and `hay pans` gives `vocab.unknown` and no intent
      (filed as core M58); `¿cuánto cuestan el pan?` and `cuánto cuesta los panes` give no `conj.person` (added to core M56). The sheet uses
      `cuánto costan los panes` (`conj.irregular`) and `hay dos pan` (`noun.number`) meanwhile.
    - `--lesson-run` looped forever on a `do` step with no arrow (it closed the panel, then tried to skip, which needs it open); fixed with a
      regression test. A delivery step waited forever if the goods came before the lesson asked: the runner now ends it at once
      (`OrderDelivered`).
    - The coin path leaves 2 coins after session 5 (2 from `fruit-for-mar`, 4 from `oven-wood`, 4 spent on two loaves), so the plan's axe
      order (3 coins) could not be finished: V12 makes it 2 wood and 2 coins. A learner with 4 coins before the oven order buys at the first
      ask and never hears "Necesitas más monedas."; the arrow on `árbol` can point at a canopy the scripted run cannot gather (a learner aims
      at the trunk). No `level` field until V08.
- **V12: session 6 "Gente del pueblo" (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `c325b67`).**
  - **Gate:** 6012 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean. Bundle
    `f606e71e…`; the identity golden and the fuzz suite's two stream digests (`FuzzLanguageStreamTests`, generators unchanged) re-recorded.
  - **Built.** The smith Domingo (`smith-open`, `im_nicola` with gain 0.6: voiced RMS −19.1 dBFS in the trial, −23.0 rendered) and the
    farmer León (`farmer-open`, `pm_santa` at −23.3, no gain; no sale and no order until session 7), their stand points labelled so the walks
    end on arrival; `ask_name`, `ask_activity` (`ask_help`'s `¿qué hago?` is now literal, so `¿qué haces?` reaches `ask_activity`);
    `state_action` gains `hacer`, `trabajar en`, `vivir en` and a closed list of names before the verb (`domingo|luz|mar|león`); the lesson
    `gente-del-pueblo` (28 steps, session 6, after `numeros-y-pan`), which starts at the villager so that `va a hacer un hacha` comes before
    the first talk with the smith (tested for a learner who arrives with the goods); the order `axe-handle` (2 wood and 2 coins, the axe;
    with 1 coin nothing is delivered); 8 check items; 90 WAVs; `herrero`, `granjero`, `hacha`, `león` in `a1.txt`. Every said row heard;
    "Va a hacer un hacha." once heard as "va va a hacer un hacha", still `state_action`, error-free. Estimated 8 to 9.5 minutes.
  - **Rows.** Said: `como-te-llamas`, `que-haces`, `es-el-herrero`, `va-a-hacer-un-hacha`, `vivo-en-el-campamento`,
    `trabaja-en-la-herreria`, `hizo-un-hacha`; the review `necesito-pan` asked by the villager (the bakery is off the route and the axe takes
    the coins). Heard: the plan's nine. Not added: `donde-vive` and `ask_residence` (no room). The Opus pass made the introduction "Mira,
    allí está Domingo. Es el herrero." (he stands across the square), added "Domingo te quiere hacer un hacha.", made Luz's house "Domingo
    vive en una casa cerca de la herrería." (no house stands by the stall; `lado` is A2) and the offer "dos monedas".
  - **Found:**
    - The coin path left 2 coins after session 5, so the axe order is 2 wood and 2 coins, not the plan's 3 coins (village-plan 3.4 updated).
    - Core gaps, filed as core M59: `conj.person` only after a subject pronoun (`Domingo trabajo en la herrería` gives nothing); a reflexive
      clitic not matched to the verb (`cómo te llama`); `va a hace` not flagged (`va a hizo` is); a literal grammar word binds its first
      reading (`hace` as in `hace dos días`). The sheet's examples put a pronoun before the verb; the lesson's person check catches the rest.
    - The fuzz suite's correct-sentence oracle caught `qué tú hace`, generated from an optional pronoun before the verb: the grammars dropped
      it, no oracle changed.
    - At the open prompts a correct sentence of another intent is forced into the prompt's intents: `Domingo hizo un hacha` at `smith-open`
      gives `ask_activity` with `vocab.wrong` expected `''` (the orchestrator's spot check). The lesson asks it at `lesson-made`, where it
      is clean; phase B may let the open prompts take `state_action`.
    - `--lesson-run` looped for ever when the panel was open on another NPC than the step's; fixed with a regression test. A question the
      lesson takes gets no reply from the NPC, so the smith and the farmer say their names in steps of their own. `verb.hablar`'s past
      read "speaked"; fixed. LanguageTool reads `Domingo` as the day: text waivers, and the waiver test accepts a text as well as an id.
- **V09: documents and runs, phase A (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `9ec051d`).**
  - **Gate:** 6021 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean. The bundle
    is unchanged (`f606e71e…`).
  - **The scripted runs against `main` before phase A** (`f3a242f`, all sixteen, captured in the one worktree): every run differs, and every
    difference traces to phase A: six lessons in the closing summary and the review steps V10 added; speech 215/430 → 340/680 files; 1967 →
    1958 trees and a new scene digest (the village's radius 24 widens the flattened ground to 56 blocks, so the hillside behind moves in every
    far view); seven figures (372 → 882 quads); `beacon_reached` and `place_asked` in the session logs; the bakery, smithy, well, orchard and
    the four NPCs in the screenshots; the book's counts (46 → 93 phrases, 19 → 22 nouns, 3 → 6 lessons); the "E to talk" tip now fires on the
    road at the fisher. The playtest run (r10) has the same ticks, the same 31 items and a pixel-identical thank-you screen.
  - **Built.** Two new runs, both deterministic across two captures: `r18-bakery` (session 5, the oven wood, the delivery, "quiero dos
    panes, por favor": two loaves in, four coins out) and `r19-directions` (the fisher asked "¿dónde está la panadería?", the arrow, the walk,
    `beacon_reached`); `scripted-runs.md` at eighteen runs. `README.md` (a short section on the village, every NPC list, `--talk` with the
    seven ids, `--session 4` to `6`, the battery by session 31/39/47/55, 680 speech files, 17 model-gated tests skipped without models),
    `playtest.md` (the pilot stays at 31 items, the 24 village items outside it), the speech checklist's preface (written by the renderer:
    the four provisional voices and how to replace one), the prerender script's header and `content/README.md`.
  - **Found:**
    - r03 showed the farmer's name plate pinned to the window's left edge while he stood out of the picture (the X08 clamp): a plate wholly
      outside the window is now left out (`NpcLabelLayer.Place`, with tests from r03's camera).
    - The renderer kept the owner's mark on a row re-recorded in a new voice: a re-recorded row now loses its mark. Changing an NPC's voice
      re-renders only that NPC's files (checked on a copy: 20 rendered, 660 unchanged); `--force` is not needed.
    - Free talk with the baker credited "quiero dos panes" as a use of `pedir-agua`: none of the four new NPC files has a `focus`. Fixed by
      the follow-up V12b.
    - Name plates show through figures (the farmer's over the shopkeeper's face in r17): a design question for the owner, not a bug.
    - The three-NPC lists left in the `--talk` help, `NpcService`, `GuideSession`, `InputEntry`, `SaveDocument`, `VoxelGame` and both game
      projects' READMEs are brought up to seven; the two "Rosa" comments were already gone.
- **V12b: the village NPCs' focus (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `29188ce`; phase A ends here).**
  - **Gate:** 6030 passed, 3 skipped, 0 failed, with the models; 0 warnings; format, content, grammar and both licence scans clean. Bundle
    `7ba32270…`; no golden or digest moved.
  - **Cause.** `GuideSession.AfterTurn` asked for the phrase in play (the NPC's focus through `NpcRoster.FocusAt`); the baker's file had
    none, so the turn fell back to `PhraseIds.For`, whose fixed mapping makes every `request_item` the stall's `pedir-agua`;
    `NpcService.PhraseSkillsOf` used the same mapping, so the core's learner model was told `phrase.pedir-agua` too.
  - **Built.** A `focus` at each village NPC's open prompt (the fisher's two directions rows, the baker's `quiero-dos-panes`,
    `cuanto-cuesta`, `hay-pan`, the smith's and the farmer's `como-te-llamas`, `que-haces`), so their rows get cards that fade like the
    stall's; `PhraseSheet.PhraseFor` credits the phrase in play, else the row the prompt teaches for the intent, else the fixed mapping (kept:
    a request at another NPC is still a transfer of `pedir-agua`); of two rows with one intent, the one naming the place asked; a phrase at
    home with two NPCs is a transfer at neither (`NpcRoster.IsHomeOf`); a validator rule: a prompt that is the home of practised rows names one
    of them in its NPC's focus (true of all seven). `VillageFocusTests` (8 cases, failing before the fix). One game run checked each NPC's
    free talk: the cards, the credit and the reply.
  - **Found:** at the villager, "¿dónde está la panadería?" still credits `donde-esta-el-rio` (from before V12b; the check that would fix it
    changes lesson credit, so it is left for phase B).
- **CI on PR #20 (2026-10-31): the core's M60.** The GitHub runner failed `LintTests.TheBundleLintTakesUnderFiveSeconds` (about 6 s):
  phase A's 47 prompts and 385 examples made the lint's confusion check analyse each example about 33 times. The core's M60
  (`docs/nlp/implementation-plan.md`) analyses each once per winning grammar: 1610 to 398 ms, the output byte-identical. `main` (the CI
  workflow with its grammar jobs) was merged into `feature/village`; the offline and the live grammar checks were replayed locally and pass.
- **V12c: the next session in the game (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `4b88599`).**
  - **Why.** The owner played `--seed 42`, lit the fire and asked where to go: a session advanced only on a quit and a `--load`, the
    objective said `Session complete: your fire is lit`, and the book listed six lessons `not started`. The phase A lessons were unreachable
    in practice: `--session 4` raises the session but `el-pueblo` waits for `ayer-y-manana` (`after`), and only `--lesson-run` (an automated
    run) reached them. The scripted runs had never tried the route a learner takes from a new world.
  - **Built.** The closing card's `Enter: sleep until morning and start session 2`, and at the lit fire `E: sleep until morning (session n)`
    once the session's work is done (the objective then says `Session complete: sleep at your fire to start session n`, the beacon on the
    fire; after session 6 `Every lesson so far is done: …`); a `Good morning: session n begins` toast; no sleep in a playtest. The sleep runs
    in place through the save path (`SaveGame.Sleep`: the session's own save restored into it with a load's code, the session plus one,
    `BeginPlaySession`); `SleepTests` proves the save after a sleep equals the save after a save and a load in five states, with no field
    differing. The session log writes `session_end` and `session_start`, and the autosave the ending session. The book's Lessons page:
    `next: talk to <NPC>` (gold) for the lesson the objective names, `open: talk to <NPC>` for another unlocked one, `opens in session n,
    <NPC>`, `after “<title>”`. `--skip-to-session n` (a test aid, from the data): the earlier lessons completed in their sessions, session 1's
    ending, the earlier orders delivered and purchases made (0 coins at 4, 2 at 5, 2 coins and 2 loaves at 6), no word or phrase use
    counted, `skippedTo` in the save; it refuses `--load`, `--session` and `--playtest`. Runs `r20-sleep` and `r21-skip`, deterministic.
  - **Gate:** 6079 passed, 3 skipped; the 18 earlier runs unchanged but for r16's line count (116 to 121). Bundle unchanged.
  - **Review:** the first version offered the sleep at the fire on waking, against the new objective; it is offered once the work is done.
  - **Left:** the F1 controls help does not mention sleeping (its lines are in `content/game-v1`; the next content milestone adds it).
- **V08: the A1/A2 gate (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `808e0f0`; phase B's first milestone).**
  - **Built.** `lesson.schema.json` 2: `level` (`a1` | `a2`) required; `LessonBook` refuses another schema or level; `LessonLevels` holds the
    levels, the ceiling (A2) and each level's tenses (`fut` from A2). The six lessons are `a1`. The validator (the host's
    `--validate-content`) checks each lesson's phrases, the lines its steps name (review candidates included) and its prompts' text against the
    lists up to its level, with the core's public `CefrChecker` for the lemmas, and its tenses against its level; a finding names the file,
    the text, its source and the word. `LessonLevelTests` (7 cases).
  - **The gate** (`scripts/merge-gate.sh`, `scripts/content.sh refresh`): lint `--strict --level a2 --fail-on-level --host-pools 'guide.*'`
    fails it; `cefr-check --level a2` fails it on any lemma it lists (the tool only prints, so the scripts read its counts); `cefr-check
    --level a1` is a report; the merge gate also runs `--validate-content`. CI runs neither the lint nor the cefr check (only the tests),
    so `ci.yml` is unchanged. The core's tests that pinned the game's bundle to a clean A1 follow the ceiling (the core's M61).
  - **Deviation, accepted:** a phrase's *variants* are held to the A2 ceiling, not the lesson's level. Held to the level, seven variants of
    `a1` lessons fail (`repetir` in four of `otra-vez`, `quedar` in three); the lint never sees variants, and the core treats answer-set
    aliases the same way. Variants are wordings the game accepts, not wordings it teaches.
  - **Gate:** 6087 passed, 3 skipped (6079 before). Bundle `5826d6de…`; no golden or digest moved; `content/grammar/` unchanged. The new
    content gate was run on `feature/village` after the merge (the merge gate itself ran the old script): lint at A2 0 errors, 0 warnings;
    cefr-check A2 and A1 clean; `--validate-content` clean.
  - **Left:** `madera`, `antorcha`, `botella`, `fuego` and `despacio` sit in the body of `a1.txt` rather than the marked block (their
    reasons are in `PHRASES.md`); the `fut`-at-a-step check is tested from V16.
- **V13: session 7 "¿Cómo es?" (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `f5933c8`; phase B's first lesson).**
  - **Gate:** 6194 passed, 3 skipped, 0 failed, with the models (6087 before); 0 warnings; format, the content gate at A2, `--validate-content`,
    grammar and both licence scans clean. Bundle `8f4281c8…`; the identity baseline (18 new lines, 36 `request_item` entries moved) and the
    fuzz suite's sentence digest (`FuzzLanguageStreamTests`, generators unchanged) re-recorded; the end-to-end goldens unmoved; the grammar
    cache rebuilt from nothing equals the committed one.
  - **Built.** The lesson `como-es` (20 steps, session 7, after `gente-del-pueblo`, `a2`: the order's line uses `plantas` and `traes`): León at
    the field, the stall on the way to the river, the river bank, back to the field. `describe` and `state_like` (no confusion with
    `name_object` or `state_want` in the lint); `request_item` takes `[ADJ]?` after the noun. The farmer sells apples at 1 coin
    (`farmer.cant_pay` "Necesitas más monedas. Una manzana cuesta una moneda."); the order `water-for-plants` (1 bottle of water, 3 apples, the
    plan's terms; León keeps the bottle, the stall gives another). The F1 help's sleep line (left by V12c); 8 check items; `FarmLessonTests`,
    `FarmSpokenTests`; the skip tests for session 7. Every said row heard word for word (0.99 to 1.00). Estimated 7 to 9 minutes.
  - **Rows.** Said: `la-manzana-es-roja`, `me-gusta-el-pan` "Sí, me gusta el pan.", `me-gustan-las-manzanas`, `quiero-tres-manzanas-rojas`,
    `voy-a-buscar-agua`, `es-grande` (the shopkeeper's loaf), `fui-al-rio` "Sí, fui al río.", `me-gusto-el-pan` "Sí, me gustó el pan de Luz.".
    Heard: `mis-manzanas-son-rojas`, `como-es-la-manzana`, `te-gusta-el-pan`, `mis-plantas-necesitan-agua`, `el-pan-es-de-luz` "El pan es de
    Luz, de la panadería." (`panadera` is in neither list), `toma-tres-manzanas`, `ayer-me-gusto`, `te-gusto-el-pan`. Dropped: `es-pequeno`.
    The Opus pass added the "Sí," of the yes/no answers, the river in the order's line, a `cant_pay` true of any shortfall and "¡Hablas muy
    bien español!" before the thanks review.
  - **Deviations (accepted):**
    - **An order may name its lesson** (`"lesson": "como-es"`, checked by the validator): while that lesson has not reached its delivery step,
      walking up with the goods delivers nothing. Session 1's bottle is never emptied, so nearly every learner would have handed the water over
      on the first talk, before saying the plan. `oven-wood` and `axe-handle` are unchanged (their runs would move); V14 looks at `oven-wood`.
    - `--skip-to-session 7` paid the axe order's 2 coins out again (2 coins at session 7, not 0): an order's coins are now paid from the bag;
      the skip also carries session 1's bottle of water.
    - The book's `verbs` list only the new forms (`son`, `gusta`, `gustan`, `gustó`): a test requires each form to be declared once, and `es`,
      `voy a buscar` and `fui` belong to earlier lessons.
    - The walk to the river ends at the fisher's bank (`npc.fisher`): the river's point is mid-stream, and the scripted run swam to it and stuck.
  - **The coin path:** 0 coins at session 7 (the data and the skip agree). The apple request comes before the order and gets `cant_pay`; the
    apples come from the order, and a learner with coins can still buy.
  - **Found (core gaps, filed as core M62 and added to M56 and M59):** `la manzana es rojo` and `el pan es grandes` give no error (a predicate
    adjective is not agreed across `ser`); `las manzanas es roja` and `la manzana son roja` give none (the noun subject of `ser`, M59 (a));
    `quiero tres rojas manzanas` is not understood, and with a grammar that matches it gives no `word_order`; `me gusta las manzanas` and `me
    gustan el pan` give no error (the postverbal subject of `gustar`, M56 (b); the lesson's person check catches the first as a Miss). The
    rows use the slips the core grades: `quiero tres manzanas rojos` (`gender.agree`), `ayer me gusta el pan` (`conj.tense` expected `gustó`).
  - **Scripted runs:** all 20 keep their ticks and world digests except r21 (the skip now carries the bottle, which moves its state digest);
    every summary lists a seventh lesson; 373 lines and 746 speech files; the Lessons page of r20 and r21 has 141 lines. `scripted-runs.md`
    is left for V09.
- **The bottlenecks study (2026-10-31, Opus 5.5, read-only; `docs/research/2026-10-31-development-bottlenecks.md`).** Asked for by the owner during phase B. The
  cost of a milestone is its turns times its context (phase A's 11 agents: 954M tokens, 97 % cache reads), not the gate (175 s, every phase A
  gate passed first time); follow-ups found late (V12b, V12c, M60) took 22 % of phase A's agent time; each content edit moves seven artefacts
  by hand. The briefs from V14 on read named sections only, send output to logs, test the learner's route and run the suite once without
  models (CI's case). The owner's answers (D-game-22): V18 (the content loop in one command) next, the core's M56 and M59 before V14, M58
  before V15; the questions on two agents at once, effort, split milestones, CI and listening are left as they are.

- **V18: the content loop in one command (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `d986adf`; tooling, from
  `docs/research/2026-10-31-development-bottlenecks.md` P2).** `scripts/content-loop.sh`, a new script rather than a mode of `content.sh`, runs the eight steps
  after a content edit, in order: refresh, grammar, speech, fixtures, build, goldens, digests, tests. It stops at the first failure, names
  the next thing to do and prints a summary of at most 30 lines; each step's log goes to `.claude/content-loop/<stamp>/` (ignored).
  - Options: `--grammar` (LanguageTool start, `--prune`, the rebuilt-from-nothing check, the new findings, the server stopped by a trap),
    `--speech` (the `--check` summary, the render, refresh again), `--record` (off by default: the goldens and the identity baseline, which
    needs `VOCATERRA_RECORD_IDENTITY=1` besides `VOCATERRA_RECORD_GOLDEN=1`; it prints the stream digests to set and edits no C#) and
    `--tier fast|full|none`. The fast tier adds the grammar-sensitive fuzz classes at full depth. **A content brief now carries one line:
    `scripts/content-loop.sh --grammar --speech`, with `--tier full` before the report.**
  - The lock: the script calls `limited.sh` per heavy step and `test.sh` directly. It refuses to start (exit 3) under `limited.sh`, which now
    exports `VOCATERRA_LIMITED=1`, or when it inherits the lock's descriptor. Both cases were tested.
  - The save fixtures are found by the old `bundleHash` (the one at HEAD, the one before step 1, or one an earlier run in the worktree saw,
    kept in `.claude/content-loop/bundle-values`), never by a typed list.
  - Proof 1, a real edit on a throwaway branch (`farmer_thank.3` and a `si-por-favor` variant), every option, `--tier full`: passed in 4 min
    52 s. One new cache entry, the rebuild from nothing equal, 2 of 748 WAVs rendered, both fixtures moved, one new identity entry, the
    end-to-end goldens unmoved, 6194 passed. Its earlier attempts stopped at refresh in 10 to 27 s with the problem on screen.
  - Proof 2, V12's grammar fault (`cómo (tú)? te [VERB:llamar] (tú)?`): failed at the fuzz step after 2 min 51 s (64 s of it `--grammar`),
    with O3 on `cómo tú te llamo tú` and the moved `OldSentenceDigest` printed. The fast tier alone was green, so the fuzz classes in the
    loop's fast tier are what catch it. Before V18 this fault showed only at the full run.
  - Two runs with every option on the unedited branch left `git status` clean. `bash -n` clean; shellcheck is not installed.
  - `content.sh refresh` is unchanged apart from its header and cache-miss message, which name the loop. Docs: `content/README.md` ("The
    edit loop"), `docs/game/README.md` ("Refreshing the cache"), `scripts/README.md`.
  - Tests: 6194 passed and 3 skipped, unchanged (no tests added: it is a script).
  - Proposed, not done: a staleness step in the gate (`scripts/content-loop.sh --tier none` then `git diff --exit-code`, about 30 s; it
    would fail a branch that forgot a step of the loop). It needs the gate script changed, which is mine: deferred until a content milestone
    shows the need. CI: no change. The stream digests stay hand-set until the core's M57 (c).

- **V14: session 8 "Ayer en el pueblo" (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `78a37fa`).** The villager's lesson
  of session 8, level `a2`: the preterite in every person (`hizo`, `pescó`, `fuimos`, `comieron`, `compró`) and `tener que` (the new
  intent `state_obligation`), 18 steps, 8 check items, 50 WAVs; about 7 to 9 minutes. No order and no sale: a learner arrives with 0 coins,
  3 apples, 2 loaves and the axe, and leaves with the same.
  - Rows: said `luz-hizo-pan`, `mar-pesco-en-el-rio`, `fuimos-al-rio`, `ellos-comieron-pan`, `tengo-que-ir` and the optional
    `luz-compro-pescado`, with the reviews `fui-al-rio` and `voy-a-comprar-pan`; ten heard rows, the day told in three lines among them.
    What the learner says is true in the world: "Fuimos al río" (session 7's walk ended on Mar's bank) and "Tengo que ir al río" (the next
    step walks there). `state_action` gains `pescar en` + a place and a village name before `comprar`.
  - The Opus pass: "le vendí pescado a Luz"; the plural is "Luz y Mar"; "Mar fue al río y te busca" brings in `fue`; "Por la mañana" keeps
    the `fuimos` model apart from the afternoon. The orchestrator read every new line: natural, neutral (`¿Y Mar y tú? ¿Adónde fueron?`).
  - The level is `a2` by the grammar (the past in every person, `tener que`); every word is A1 with `pescar` added to the world words.
  - The stand-in examples are restored (M56, M59): `es lejos` (with `ask_far` given a keyword rule for `ser` + `lejos`/`cerca`, not a
    grammar: a grammar would make the fuzz suite generate it as correct), `¿dónde están la herrería?`, `me gustan el pan`, `me gusta las
    manzanas`, `¿cuánto cuestan el pan?`, `¿cómo te llama?`, and V13's `la manzana son roja` / `las manzanas es roja`.
  - The four open points: (1) `smith-open` takes `state_action` and `state_want` (`Domingo hizo un hacha` error-free there); the fisher's
    and the villager's prompts do not (the lint gave `busqué madera` to `ask_directions` there). (2) `oven-wood` and `axe-handle` name their
    lessons, as `water-for-plants` did in V13 (Luz thanked the learner before the plan; the axe came before Domingo's offer). (3) At the
    villager, "¿dónde está la panadería?" in free talk credits the fisher's row as a transfer; lesson credit is unchanged. (4) **The
    listener's name as a vocative** (`Vocative.cs`): the NPC's own name, as the first word (or after `hola`) or the last, is taken out
    before the core reads the line, typed, spoken and on the host CLI, unless a word joins it to the sentence (`Luz y Domingo comieron pan`,
    `el pan de Luz`). The core leaves a lone name unchecked since M59; the game, which knows the listener, strips it. `Luz hizo pan` said to
    Luz herself becomes `hizo pan` (harmless for the intent).
  - The recognizer heard all six said rows word for word; `fueron` is only in the open vocabulary and is heard as `fuimos` at the step.
  - Bugs found on the learner's route and fixed: the fisher's answer set accepted statements his prompt rejects; the listen step's options
    overflowed at 150 % text scale.
  - Tests: 6431 passed and 3 skipped before; 6602 passed and 3 skipped after, with models (without models, CI's case: 6567 passed and 38
    skipped). One timed test is at the CI margin: the scene build takes 0.75 s of its 3 s budget here, so CI's runner (about four times slower)
    would reach the budget (the scene is unchanged by V14; a CI failure there is that margin, not V14).
  - Bundle `19635716…`; the identity baseline gained 13 entries, none moved; `OldSentenceDigest` set with the generators unchanged; the
    end-to-end goldens did not move. Scripted runs: ticks and world digests unchanged; the differences are the new lesson's (the eighth
    lesson line, speech files 746 → 796, saves +4.7 KB, the Lessons-page screenshots of r20 and r21).
  - Left: `tener que` has no book entry (`tengo` belongs to the first lesson); the NPCs' "¡Muy bien!" still plays in Luna's voice (older);
    the closing review is skipped when nothing is due.
  - The orchestrator's spot-checks: CI's grammar check holds (the cache rebuilt from nothing equal, by `scripts/content-loop.sh --grammar`);
    on the host, `Luz, quiero pan` buys the bread, `Domingo necesito un hacha` is `state_want`, `¿dónde está la panadería, Mar?` is
    `ask_directions`. Two older gaps seen on the way, open: `hola Luz quiero dos panes` (and `hola quiero dos panes`) resolves only the
    greeting, so the purchase does not happen (one intent per line); `quiero el pan de Luz` at `baker-open` resolves no intent.

- **V16: the simple future in the lesson runner and the book (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `71573ba`).**
  - `tense: fut` at a repeat or answer step (`TaughtVerbForm.SimpleFuture`, the schema's enum; no schema version bump, as V10 added
    `review`); the validator refuses a `fut` step in an `a1` lesson.
  - The runner (`OtherFuture`, each case with its own log detail): at a `fut` step the near future (`voy a comprar pan`) and the present
    with a time word (`mañana compro pan`) are credited with the step's `futureNote` (one note for both: it names the form the step
    practises); at an `ir-a` step the simple future (`compraré pan`) is credited with the step's `presentNote` (every shipped one already
    reads "That is right too. Here we practise …"). `compré pan` and `compro pan` at a `fut` step are a miss with the `tenseRetry`;
    `mañana compré pan` stays the core's `conj.tense`.
  - The book's fourth column, `ui.bookColumnFuture` "future": present, past, future (ir a), future, time left to right and the futures in
    the order taught; the counts from the word record. 1280x720 fits four columns; 800x600 at 150 % stacks them (the future reached by
    scrolling). The orchestrator looked at the 1280x720 screenshot: the four columns, `compraré` highlighted.
  - The core reads a simple-future form as `fut`, `ind` (a test): compraré, comprarás, comprará, iré, buscaré, hará, tendré, trabajará,
    pescará all found. No core gap.
  - Time words as phrases (`NearFutureWords.Mark`): `semana que viene`, `próxima semana`, `próximo día`, `mes que viene`, `próximo mes`,
    `año que viene`, `próximo año` (`luego`, `después`, `pasado mañana` were there since V10); `el día que viene` left out (it can be a
    relative clause). The bundle's grammars are untouched: they take the later markers in V17, after the core's M57.
  - Bugs found and fixed: `iba a comprar` was credited as the near future (now a tense miss); the `viene` of `la semana que viene` counted
    as the answer's verb in the person check.
  - Tests: 6602 passed and 3 skipped before; 6642 passed and 3 skipped after, with models (6607 and 38 skipped without). Bundle
    `20976ec4…` (`words.json`), in both save fixtures; goldens and stream digests unmoved; 7 new grammar strings, 0 findings.
  - Timing: three older tests are within four times of their budgets here (the bundle load, median 1676 ms of 3000 ms; the scene build
    and digest, 1275 ms of 3000 ms; the world snapshot, 0.49 s of 1.5 s). None changed in V16; with CI's runner about four times slower
    they are the likely CI failures if any appear (open point).
  - Seen by the orchestrator, not a V16 bug: the book counts a use "correct" only when the line was communicated at its prompt, so a
    correct sentence said where its intent is not accepted shows "0 correct".
  - The orchestrator's spot-check: CI's grammar check holds (the cache rebuilt from nothing equal, 7 new strings, 0 findings).

- **V17: session 9 "Mañana en el pueblo" (2026-10-31, Opus 5.5 xhigh; gated on `feature/village` at `cc155d4`).** The baker's lesson
  of session 9, level `a2`, 14 steps, 8 check items: the simple future as the second way to say tomorrow, against `ir a` (an explain step:
  a plan already made, `voy a comprar pan`; a promise or a prediction, `mañana compraré pan`). Luz at the bakery, Domingo at the smithy, Mar
  at the river. The first lesson with `fut` steps: V16's machinery lacked nothing.
  - Rows: said `manana-comprare-pan`, `buscare-madera`, `ire-al-rio`, `luz-hara-pan` (all `tense: fut`); heard `que-haras-manana`,
    `tendre-pan`, `luz-necesita-madera`, `mar-pescara`, `el-dia-de-manana`, `que-hara-luz`; reviews `compre-dos-panes`, then
    `luz-compro-pescado` or `voy-a-comprar-pan`. **Mar tells the day of tomorrow**, of himself in the first person (`Y yo pescaré`), which
    keeps Luz's `hará` and Domingo's `trabajará` in the third person the learner retells; `pescará` is heard from Domingo.
  - The Opus pass: Luz's "¡Qué bien!" and "fresco", Mar's "Y yo pescaré", Domingo's "toda la tarde"; no row dropped. The orchestrator read
    every new line and its English: natural and neutral.
  - M57's later markers are in every `state_action` grammar, at both ends; `buscar`'s item takes `para` + a village name. `baker-open`
    takes plans (`state_action`); `fisher-open` does not (the lint's confusion check gives `buscaré madera` and `busqué madera` to
    `ask_directions` there).
  - The book's future column: `compraré`, `comprarás`, `comprará`, `iré`, `buscaré` taught; `hará`, `tendré`, `trabajará`, `pescará` heard.
  - **No order in session 9:** the plan's four orders are done, and a fifth order to Luz would replay her one thanks-and-reward line and pay
    her 4 coins again. The coin path is unchanged: a learner arrives with 0 coins, 3 apples, 2 loaves and the axe, and leaves with the same.
  - Core tries: every grade right, no new core gap. An older limit seen again: a word outside a constrained prompt's answer set gets
    `vocab.wrong` (`usted comprará pan` at a lesson step). The recognizer heard all four said rows word for word, at 1.00.
  - Tests: 6659 passed and 3 skipped before; 6771 passed and 3 skipped after, with models. Bundle `8f27dffd…`; the identity baseline
    gained 6 entries and 66 moved (the analyze stage only, all `state_action` sentences, from the grammars' markers), in a commit of their
    own (`f59e49e`, whose message wrongly says "and the ones after it"); no end-to-end golden and no stream digest moved. M57's loose ends
    are done: the content loop's step 7 and its documents say the stream digests run on frozen inputs.
  - The agent was stopped early for a session handover. Carried into V15's brief: the scripted runs after the change, the learner's route
    from session 8, the timed lesson run and its minutes, and CI's case without models.
  - The orchestrator's spot-checks: on the host at `baker-open`, `mañana compraré pan`, `Luz, mañana compraré pan` and `voy a comprar pan`
    are `state_action`, communicated, error-free; CI's grammar check holds (`scripts/content-loop.sh --grammar --tier none`: the cache
    rebuilt from nothing equal, 0 new findings); `--skip-to-session 9` shows session 9's objective and the beacon on Luz, with 3 apples, the
    axe and 2 loaves in the hotbar, and `--skip-to-session 9 --lesson-run manana-en-el-pueblo` completes 14 of 14 units (both reviews
    skipped: a skipped start has nothing due).

- **V15: session 10 "El mercado" (2026-11-01, Opus 5.5 xhigh; gated on `feature/village` at `d082f05`, V15b at `557db47`).** The last
  lesson of phase B and of the series, level `a2`, 22 steps, 8 check items: the numbers 11 to 20, the total of a table, comparing
  prices, `poder`, selling, and the market told in the three times. Luz counts to twenty and buys the learner's wood; León's table leads to
  the total, the comparison, paying with fruit and the future; three apples are bought with the wood's coins; the stall hears the report.
  - Rows: said `tienes-veinte-panes`, `quiero-vender-madera`, `vendo-madera`, `cuanto-es-todo`, `es-muy-caro`, `mas-barato-que`,
    `puedo-pagar-con-fruta`, `manana-vendere-fruta` (`tense: fut`), `compre-tres-manzanas`; 11 heard rows; reviews of sessions 9 and 8 at
    the start, 5 and 7 at the end. Four stand-in error examples restored (M58: `cuanto-cuesta`, `hay-pan`; M62: `la-manzana-es-roja`,
    `es-grande`). The prenominal `[ADJ]?` in `request_item` was tried and left out: it moved 43 identity entries and the core's documented
    `quiero una azul espada`.
  - The Opus pass: "Solo compro" (was "Yo compro"), León's total "Quince manzanas, quince monedas." (so "todo" is his table), his answer on
    paying also fits a question about coins, `para ti` dropped. The orchestrator read every new line and its English: natural and neutral,
    apart from Luz's `Te pago una moneda por cada madera` (a mass noun counted), now `… por cada bloque de madera`, as the bundle counts
    wood elsewhere (`9f7a78d`).
  - **`offer_item` and `buy`:** the grammar takes the literal `vendo` and `quiero vender` (only the present sells; `vendí` and `venderé`
    stay `state_action`). Luz and Domingo buy wood, León fruit, one coin each, the number said or else all in the bag; with none, "No
    tienes madera."; another item, "No, gracias. Solo compro madera." No cap: the goods are the cap, and nothing sold can be bought back.
    The lint's confusion check: no overlap with `state_want` or `state_have`, one waived with `state_action`. Bug found and fixed: any
    request at the bakery sold bread (`quiero madera` took coins for bread); Luz now answers "Solo vendo pan.", León "Solo vendo
    manzanas." The host's `--transcript` mode has no bag, so it prints the success line whatever the item; the game decides (`SellingTests`).
  - **The coin path:** 0 coins in; three blocks of wood sold for 3 coins; three apples bought; 0 coins out. A learner with 0 coins finishes from `--skip-to-session 10` (tested). **No order:** the sale and the purchase are the session's
    exchange. `¿Puedo pagar con fruta?`: no barter, but León buys fruit, so fruit pays in two steps. `¿Cuánto es todo?` sums León's table.
  - **One intent per line** (V14's finding): `Greeting.cs` answers a line that opens with a greeting by its rest when the whole line is a
    greeting or not understood and the rest is another intent the prompt takes (the greeting credits nothing); the recognizer's leading
    `[unk]` is passed over, which had also hidden the vocative. `hola, quiero dos panes`, `hola Luz quiero dos panes` and `quiero el pan
    de Luz` (`request_item` takes `de` + a village name) buy bread, typed, spoken and on the host.
    V15b widened it: the rest also answers when the whole line is the rest's own intent with the same errors plus some on the greeting's
    words, so a greeting's words are never flagged and an error after it stays (`buenas tardes, ¿cuánto cuesta el pan?` clean; `buenos
    días, ¿cuánto cuestan el pan?` only `conj.person`).
  - The Lessons page says the series is done once all ten lessons are: "Every lesson of the village is done, all 10: the series ends here."
  - Core tries (not patched; core gaps for the owner's list): `¿puede usted vender manzanas?` gives a wrong `conj.person` (expects
    `vende`); `puedo pago con fruta` and `quiero vendo madera` give no error; `¿cuánto cuestan todo?` gives no `conj.person`; `ti` is not in
    the lexicon (`vocab.unknown`); `¿cuánto son todo?` is communicated with intent `unknown`.
  - Recognizer: every said row heard word for word at 0.91 to 1.00, with `venderé`, `puedo`, `barata` and 11 to 20 (`dieciséis` written
    without its accent). Timing: session 9 about 6 to 7 minutes, session 10 about 9 to 10 (the top of the target).
  - Tests: 7031 passed and 3 skipped before (7034 after M62b); 7218 passed and 3 skipped after, with models; without models (CI's case)
    7175 passed and 43 skipped. Timed tests alone: the scene build 0.65 of 3 s, the bundle load 0.49 of 3 s; V16 measured about 1.3 and
    1.7 s under the full suite's load, within four times of the budget. Bundle `e39e1a42…`; no end-to-end golden moved; the identity
    baseline gained 24 entries and 18 moved (the analyze stage, `de` + a village name in `request_item`), in commits of their own.
  - Scripted runs: ticks and world digests unchanged; the tenth lesson, speech files 824 to 902, saves 5.9 KB larger, the Lessons-page
    shots and Luz's `vendo-madera` card. Nothing wrong in V17's "before". The learner's route: session 9 played, slept into session 10,
    the objective and beacon on Luz, the lesson done, free talk answered right (a scripted run cannot chop a tree, so that step was skipped).
  - Left: the session skip buys one apple, not three, for the market (no step of it is a request); no session follows 10, so it is never
    used.
  - The gate: the first run failed on an O3 fuzz case older than V15 (seed `aeG5w1c3Hvh2`, fixed in the core as M62b) and on the import
    order of `MarketSpokenTests.cs` (`e269e7b`; format had been run before the last edit). Only three commits on the branch at the first
    report, against "commit often".
  - The orchestrator's spot-checks: on the host, the brief's demos as stated (`hola, quiero dos panes` and `hola Luz quiero dos panes`
    buy bread; `vendo madera` and `quiero vender madera` are `offer_item`; `¿cuánto costa el pan?` `ask_price` with `conj.irregular`;
    `¿cuánto es todo?` and `¿puedo pagar con fruta?` León's answers; `mañana compraré pan` clean; `quiero agua, por favor` at `stall-need`
    `request_item`); `--skip-to-session 10 --lesson-run el-mercado` completes (18 done, 4 skipped: two reviews with nothing due, two walks);
    the Lessons page says the series is done. Two gaps went to V15b (`55f3630`, gated at `557db47`, 7258 passed and 3
    skipped; bundle `36b2b8ad…`; no golden or identity entry moved): a two-word greeting before a question was flagged (`buenas tardes,
    ¿cuánto cuesta el pan?` gave `vocab.wrong` on `buenas`), and wood counted in blocks did not sell (`vendo tres bloques de madera`,
    `quiero vender tres bloques de madera` not understood, though Luz says `por cada bloque de madera`): `offer_item` takes `bloque(s) de`
    and `buy` reads the number (`un` is one). After V15b the host gives each line as above; CI's grammar check holds (`scripts/content-loop.sh --grammar --tier none`: the cache rebuilt from nothing equal, 0 new findings).
- **V09 again: documents and runs, phase B (2026-11-01, Opus 5.5 xhigh; gated on `feature/village` at `da8dba6`; phase B ends here).**
  - **Gate:** 7259 passed, 3 skipped, 0 failed, with the models (7258 before); 0 warnings; format, the content gate at A2, `--validate-content`, grammar and the licence scan clean. The bundle is unchanged (`36b2b8ad…`).
  - **The scripted runs against the end of phase A** (`ccf8187`, phase A with V12b and V12c, against `fa22116`, after V15b; all twenty runs, captured in
    the one worktree; `main`'s merge `0cf674b` is older than `ccf8187`, so none of it is in the difference): every difference traces to phase B. Every
    run's closing summary lists ten lessons; speech 340/680 → 451/902 files; every save 18.4 KB larger (155 phrase records, not 93, ten lessons, the
    order `water-for-plants`); the Lessons pages of r20 and r21 at 192 lines (121); r21 carries session 1's bottle of water (V13), which moves its state
    digest; r18 shows Luz's fourth card, `Vendo madera.` (V15). r10 asks the same 31 items; one turn landed a tick earlier (the order-only rule). Ticks,
    world digests, the scene and every other picture are unchanged. No unexplained difference.
  - **Built.** Two new runs: `r22-market` (`--skip-to-session 10`, four trunks cut, `vendo madera` to Domingo: four wood out, four coins in; two loaves
    bought from Luz; `¿cuánto es todo?` to León) and `r23-future` (session 9's lesson, then `mañana compraré pan` to Luz in free talk, then the book's
    Verbs page on `comprar`). Both are order-only runs (they take turns), added to `compare-runs.py`'s list; captured twice, r22 matched byte for byte
    and r23 but for the turn's latency drawn in `reply.png`. `scripted-runs.md` at 22 runs. `README.md`: the village section for sessions 4 to 10 (a
    line a lesson, the futures, the market), the counts measured (10 lessons, 229 steps, 155 phrase rows, 22 nouns, 20 verbs, 29 intents, 70 prompts,
    451 lines in 902 speech files, 87 check items; the battery 31/31/31/39/47/55/63/71/79/87), the learner's route, the open points and CI's case.
    `playtest.md`: the pilot's battery stays at 31 items; a new section on what a playtest of sessions 7 to 10 needs. The speech checklist's preface,
    written by the renderer, now counts what is left to hear (902 files unmarked; phase B added 222). `architecture.md`'s CI line, the `--session` help.
  - **The learner's route through phase B** (from `--skip-to-session 7`, each lesson, free talk with its NPCs, a sleep at the fire): every session
    opens on its lesson (the objective names it and its NPC, the beacon, the morning toast); the four lessons ran to their ends; after session 10 the
    objective and the Lessons page say the series is done.
  - **Found and fixed:** a skipped game left the shopkeeper as if never met: in session 7 his key words stood alone again and his next visit handed
    over a second bottle as a fail-forward, logging a use of `pedir-agua` the learner never made. The skip now counts his bottle as given and his key
    words as taught (`SessionSkip`, `NpcService.SkipShopkeeperBottle`; `SessionSkipTests`, failing before the fix).
  - **Found, not fixed (for the owner's review; the whole list is in `docs/game/village-plan.md` section 5, "Open points after the follow-ups" (it replaced "Open points after phase B")):**
    - In free talk, 9 of phase B's 27 said lines get "No te entendí" from the NPC who taught them: the open prompts of the villager, the fisher and
      the stall take no statements, and Domingo's no `tener que` (`Es grande.`, `Compré tres manzanas.`, `Tengo que ir al río.`, `Luz hará pan.`, …).
    - Free talk credits only an NPC's `focus` rows, so a phase-B line said again in free talk counts no phrase use (r23).
    - An NPC shows its focus cards from the first talk, before their lesson: Luz's `Vendo madera.` in session 5 (r18), León's A2 lines from his first
      talk.
    - A lesson's line at an open prompt whose answer set lacks it is a slip (`buscaré madera para Luz` to Domingo: a small mistake, and the recast
      writes `luz` lower case).
    - The stall answers any request with the bottle (older, S6). The Lessons page opens at its top, far from `next:` (192 lines).
  - **CI's case** (`VOCATERRA_MODELS_DIR` an empty folder): 7218 passed, 44 skipped. Timed tests under the full suite's load against their budgets:
    the bundle load 1438 of 3000 ms and the world snapshot 0.50 of 1.5 s (over at four times: the likely CI failures), the scene build and digest 708
    of 3000 ms (at the edge), the lint 0.78 of 5 s, the chunk digest and a turn well under.
  - **The orchestrator's checks:** r22 and r23 run again after the gate as described (r22's bag after: the book, three apples, the axe, four loaves, no coin, no wood; `smith.buy_wood`, `baker.sell_bread`, León's total; r23's Verbs page on `comprar` with `compraré` said twice, both correct); the diff in scope (`scripts/compare-runs.py` is outside the brief's list: the two runs' names only).
- **V19: the game findings of the review of `feature/village` (2026-11-01, Opus 5.5 xhigh; gated on `feature/village` at `716d469`).** The
  owner asked on 2026-11-01 for every finding of the review (`docs/qa-reports/2026-11-01-review-feature-village.md`) to be fixed before PR #20's
  merge: the core's as M64 (`23af5cd`), the game's here.
  - **R4, the listener's name after any greeting.** `Vocative` reads the name after any of `Greeting`'s openings (`Greeting.OpeningLength`;
    its own list of `hola` alone is gone). A new `LineReading` holds the sequence: the name out, the line read, a greeting's rest answered.
    `NpcService`'s typed and spoken paths and the host's `ConversationSession` all call it, so the three copies cannot drift again.
    - Through the host, `buenos días luz quiero pan` was "No te entendí", `buenos días domingo vendo madera` a statement about Sunday with
      no sale, and `buen día león quiero tres manzanas` had `vocab.wrong`. Each is now its intent at correctness 1.
    - `buenos días luz` still greets.
  - **R7 to R10, the market's misses.** `NpcEffect.ExchangeMiss` is the one rule for a purchase or a sale. The NPC's worker checks it on its
    copy of the bag, and the session checks it again on the bag itself.
    - R7: a catalogue noun with no item is another thing (`quiero casa` at the bakery, `vendo piedra` to Domingo: `wont_sell` or
      `wont_buy`).
    - R8: the new miss `no_room`. `Inventory.CanExchange` counts the slot the payment frees. The NPC says «Tu bolsa está llena.»
    - R9: no cap on a purchase or a sale. The number said, bounded by the coins, the goods held and the room, as the V15 entry said.
      `MaxQuantity` stays only for a `give_item` or `take_item` counted from `qty` (no NPC has one). Twelve digits overflow nothing.
    - R10: zero moves nothing, with `none_asked` (the baker's `baker_hay`, León's `how_many`) or `none_offered` (new: «¿Cuántos bloques de
      madera me vendes?», «¿Cuántas frutas me vendes?»).
    - `ExchangeMissTests`, 13 tests.
    - In the game, from session-10 saves: 9 wood and `vendo ocho bloques de madera` sell 8; 15 coins and `quiero quince manzanas` buy 15
      apples; with a full bag nothing changes and the NPC says why.
  - **R1's game side.** Nine aliases in `lesson-we-went` (`mar`, `tú` or `luz y yo fuimos al río`, with `ayer` before or after). With M64
    they score 1, where they gave `vocab.wrong` at 0.4. The other `1pl` steps' questions invite no subject.
  - **Found and fixed:** `vendo dos frutas` at `farmer-open` got `vocab.wrong` (0.4). León's set takes counted fruit now.
  - **The review's risks.** `SessionSkip`'s purchase throws `InvalidOperationException`, naming the session and the item, where it would
    have left a later order short. `docs/game/README.md`, `content/README.md`, the host-events schema and `host-events.json` describe
    selling and buying as they now work.
  - **Content:** six new lines (`no_room` for the baker, the farmer and the smith; `none_offered` for the three buyers), with an Opus
    pass (`me` added to the questions) and the orchestrator's read. 12 WAVs in the NPCs' provisional voices. Speech is now 457 lines in
    914 files. Grammar: 0 new findings, and the cache rebuilt from nothing is equal. Bundle `0f8faea0…`; the identity baseline took
    the six lines.
  - **Scripted runs:** the only difference is the speech count. Ticks, digests, pictures, `r18-bakery` and `r22-market` are unchanged.
  - **Tests:** 7364 passed and 3 skipped before; 7420 and 3 after, with models. Without models (CI's case), 7378 passed and 45 skipped.
    The bundle load was 1248 of 3000 ms and the scene build 739 of 3000 ms, both within four times of their budgets. The gate passed at
    the first run.
  - **The orchestrator's checks:**
    - the four greetings with names through the host;
    - `lesson-we-went`'s subject answers at correctness 1;
    - `vendo dos frutas`;
    - the host demos (`quiero agua, por favor` at `stall-need`, `mañana compraré pan`);
    - the six new lines read.
  - **Left:** a zero request (`quiero cero panes`) still credits the phrase `quiero-dos-panes` as said, though nothing changes hands.
- **QA pass, `language` (2026-11-01, the follow-ups' first item; the QA agent, Haiku; `docs/qa-reports/2026-11-01-language.md`).** On
  `feature/village-followups` at `9dfa08b`, sessions 7 to 10 in depth: 384 CLI lines, 39 host lines, game runs. The orchestrator
  reproduced every bug below through the host (the game's path) and the CLI.
  - **Praise for the lesson's own error** (major, core):
    - `las manzanas cuesta una moneda` at `farmer-open` gets "¡Muy bien!" (QA-3; to M66);
    - `yo gusto el pan` and `me gusto el pan` get correctness 1 (QA-4; to M70);
    - the present against a past question, at a constrained lesson prompt: `Luz compra pescado` at `lesson-luz-bought` (answer `luz compró
      pescado`), `compro tres manzanas` at `lesson-market`, and `sí fue al río` at `lesson-water-went` all get correctness 1. The answer
      match takes the near answer and reports nothing (QA-5, QA-10; to M67).
  - **Broken recasts** (major, core): an unknown word is blamed on its neighbour, so `compré three manzanas` is recast «compré compré
    manzanas» and `manana iré al río` «al iré al río» (QA-6; to M70).
  - **Not understood:** `me llamo ana` (a learner's own name) gets "No te entendí" (QA-2; to M70). `cuanto son todo?` is read as
    `describe` and praised (QA-8; to V20 (e)).
  - **A preterite spelling slip:** `buscé` (for `busqué`) is an unknown word (core, to M70). The NPC then both praises a recast and
    says "No te entendí" in the same turn (game, to V21) (QA-9).
  - **For the owner:** `manana` for `mañana` is `vocab.unknown` at 0.6 with a correct recast, and `compre` is taken as the preterite
    `compré` (QA-7 and an observation): how strict typed input is about `ñ` and the accent of a tense.
  - **Not a bug:** the CLI and the host differ on lines with a greeting or the listener's name, because the host takes them out first
    (V19). Briefs measure on the host (`scripts/try-lines.sh --host`, M65); the handover's 9.3 counts were taken on the CLI.
  - **Corrected at M67 (2026-11-01):** QA-language-5 and 10 (the present against a past question) do not reach a learner. At a lesson
    step the game makes `Luz compra pescado` a miss with a tense retry and the hint «compró» (V14,
    `YesterdayLessonTests.ThePresentAtAPastStepIsAMissWithATenseRetry`); the host's `--transcript` path runs no lesson. The core change
    that would turn it into a slip is parked (`M67b-answer-verb-forms`).
- **QA pass, `progression` (2026-11-01; the QA agent, Haiku; `docs/qa-reports/2026-11-01-progression.md`).** On `9dfa08b`, 20 game
  runs: the route of sessions 4 to 10 from `--skip-to-session`, the coin path (as planned: 0 coins at session 7), the orders, the
  market, saves.
  - **A load moves the session on** (major, game; QA-progression-1 and 2; the orchestrator confirmed it in `SaveGame.Restore`, which
    sets the session to the saved one plus one, and in the runs' logs). A save in session 5 loads as session 6 while the objective still
    names session 5, and the open order `oven-wood` is refused ("Necesitas más monedas"). A save made just after a sleep into session 9
    loads as session 10 and session 9 is skipped. S10's rule ("a load is the next session") predates V12c's sessions by sleep. The
    owner's answer: two counters (D-game-22, 2026-11-01). To V25, first in the game's queue.
  - **Contradictory exchange lines** (minor, game; QA-progression-3 and 4): the farmer refuses apples with «No, gracias. Solo compro
    fruta.» (apples are fruit); the baker refuses bread with «Necesitas más monedas.» while the order that pays is held back by the
    lesson; `¿Cuánto es todo?` gets «Quince manzanas, quince monedas.» whatever the bag holds. To V21.
  - **Small:** the do step `n4-wood` waits for a pickup when the bag already holds the wood; the objective still says "talk to the baker"
    after the talk started the lesson; no line that the course is over after session 10's sleep; a farewell logged under the villager's
    prompt id; a partly black first frame before any tick. To V23.
  - **Checked and right:** the coin path, the market's wood sale, a mid-lesson save and load (the lesson resumes at its step).
- **V22: name plates (2026-11-01, Sonnet 5.5; gated on `feature/village-followups` at `1ff8a5a`; the owner's design, D-game-22).** Run
  beside the QA passes and M65, in its own worktree with a game-only build (the owner's "do whatever can be done in parallel").
  - `NpcLabelLayer` was a 2D layer that drew every figure's plate on top. A pure `NamePlates.Select` (`UI/Hud/NamePlates.cs`) now
    returns the faced NPC (`FigureDirector.Aimed`, the one E talks to, so no second range) and the beacon's NPC, one plate when they
    are the same; the conversation's speaker is skipped as before.
  - The plates are drawn inside `VoxelRenderer.DrawWorld` (a new `overlay` callback) after the figures, water and beacon and before the
    first-person arm clears depth, with `DepthStencilState.DepthRead`. A plate's depth is its point moved 0.7 block towards the eye, so
    it is not hidden by its own figure's head. The old grid line-of-sight test is gone.
  - Tests: 8 cases in `NamePlatesTests`. 7420 passed and 3 skipped before; 7428 and 3 after, with models. The gate passed at the
    first run.
  - The orchestrator looked at the shots (`/tmp/claude-1000/v22/`): at session 8's morning the unfaced baker's plate is gone; with the
    farmer faced and the villager (the beacon's) behind him, the villager's plate is hidden by the farmer's hat, a thin strip of it
    still showing under the farmer's plate (cosmetic); `--third-person` and the largest text scale are right.
  - **Left:** no shot of the beacon's NPC behind a building (the same depth test covers it).
- **V25: a load keeps its day (2026-11-01, Sonnet 5.5; gated on `feature/village-followups` at `1aeaf53`; the owner's two counters,
  D-game-22).** Fixes QA-progression-1 and 2. Run beside M66 in its own worktree with a game-only build.
  - `PlaySession` is gone. `GuideSession.Day` (the village session) drives lessons, objectives, orders, unlocks, checks, the HUD and
    book's "Session n", `--skip-to-session`, the crash report, the learner history and the session summary; a load restores it as
    saved, and only a sleep or the two test aids move it. `GuideSession.Sitting` wraps `Words.Session` and `PhraseProgress.Session`: the
    spacing rule, `ReviewDeck` (offered from sitting 2) and the session log (its folder, `session_start`'s `session`, and a new `day`
    field). A launch, a load, a sleep, `--skip-to-session` and `--session` each begin a sitting; a sleep moves both, so everything that
    counted as a different play session still does.
  - A load keeps the day, sets the sitting to the saved one plus one and settles the rest (`SettleRest`, not `BeginPlaySession`).
    `SaveDocument` gets a trailing `int? Sitting` (format version 5 kept); an older save uses its `Session` as the sitting and loads on
    its saved day. The `save-v1` and `save-v4` fixtures load unchanged.
  - Tests: `Save/LoadKeepsDayTests.cs` (day 5 loads as day 5 and the oven order is delivered; a save after a sleep keeps its new day; a
    load moves only the sitting; a use in a new sitting passes the spacing gap; an older save loads on its day); about 20 tests that
    asserted "a load is the next session" now expect the saved day. 7432 passed and 3 skipped before; 7437 and 3 after, with models;
    the gate passed at the first run.
  - The orchestrator's check: the QA's run (`--skip-to-session 8 --sleep`, save, load) now prints "saved in session 9, now session 9,
    sitting 10" (it was 10) and the HUD reads Session 9.
  - **Left:** the game run of QA-1 does not deliver the order after the load, because the lesson still holds it until its `n4-back`
    step (V14's design; QA-progression-4, V21); the unit test proves the delivery. `WorldFactsTests` ran out of memory once under the
    6 GB cap and passed on a rerun: the unbounded flood of `NearestOfNounJoinedTo` (V23), which moves to the front of V23.
- **V23a: the small game items that touch no content (2026-11-01, Sonnet 5.5; merged at `e02b5df`, gated with the core's M71 and M66
  at `53f63e6`).** Split from V23 to run beside M66.
  - `NearestOfNounJoinedTo` bounded at 4 096 visited blocks (a 400 by 400 lake: 798 401 block reads before, under 25 000 after; the
    shipped scene's results unchanged). `KeyWordsTaught` is `KeyWordsTaughtBy`, a set of NPC ids; an older save's `true` loads as
    `{shopkeeper}`. `SessionSkip.Purchases` gives the market's three apples (the bag already held three). The host's `--bag
    <item:count,…>` (without it, the host is unchanged). A toast when the closing review has nothing due; the objective names a lesson
    under way; the sleep prompt and closing card after the last lesson say the lessons are done for now (locale lines
    `ui.reviewNothingDue`, `ui.lessonUnderwayHud`, `ui.sleepPromptDone`, `ui.sleepCardDone`). A `do` step waiting on a pickup the bag
    already holds is done at once (also `first-words` `u4-pick`, `el-mercado` `k3-wood`, `gente-del-pueblo` `g4-wood`). The first
    screenshot waits for two whole frames.
  - Left as it is: the farewell logged under `villager-open` is accurate (the lesson's repeat step evaluates the phrase at its own
    prompt).
  - The agent ran `scripts/limited.sh scripts/test.sh …`, which deadlocked on the lock for 21 minutes (M66 queued behind it); it cleared
    its own processes. The rule is in every brief now, and M67 (c) makes `limited.sh` re-entrant.
  - Its first gate failed on one O3 test only, "the catalog grammar … was never realised", twice in a row with no core change: a
    flake of the fuzz suite, fixed by the core's M71 (§5b), with which it was gated. 7437 passed before; 7603 passed and 3 skipped
    after V23a, M71 and M66, with models. The orchestrator's checks: `--bag coin:0` gives «Necesitas más monedas.».
- **V20: free talk, the NPCs understand what they teach (2026-11-02, Opus 5.5 xhigh; gated on `feature/village-followups` at `92c2763`).**
  Run beside M67 in the `village` worktree; M67 merged in before its final checks (`d9865cf`, the conflicts resolved by the content loop
  with `--record`). Bundle `91e6e967…`.
  - **(a)** Open prompts take the intents of their NPC's lessons: the villager `state_action` and `name_object`; the stall `state_have`,
    `state_action`, `describe`; the fisher `state_action`; Luz `state_have`; Domingo `state_obligation`; Luna and her review prompt
    `state_want`, `state_have`. Each constrained open prompt's answer set holds its lessons' rows (graded 1, heard when spoken). Lint
    clashes fixed: wants stay requests at the stall and the villager; the two `buscar` grammars are told apart by the article (directions
    name a place with one), so `buscaré madera` at the fisher is `state_action`. `TaughtInFreeTalkTests` runs all 75 said steps through
    their NPC's open prompt, and every focus row. **All 27 of phase B's practised sentences are understood** by the NPC who taught them
    (9 got "No te entendí" before); replies «¡Qué bien!», «Sí, es verdad.», «Está bien.» in ten per-NPC pools, each in its NPC's voice
    (20 WAVs; the Opus pass dropped «Ah, ¿sí?»: `ah` is in no CEFR list).
  - **(b)** Free talk credits any phrase of a lesson begun or done, at any NPC, and the learner model gets it too. **(c)** A focus card
    shows once its lesson is unlocked or done. **(d)** Names in correction lines take the roster's spelling unless a determiner precedes
    them (`para Luz`, `la luz`), in the game and the host. **(e)** `¿cuánto son todo?` and `cuanto son todo?` are `ask_total`, through a
    keyword rule (`cuánto` with `todo`), not `son` in the grammar: that made O3 generate `cuánto son todo esto` as correct, which the
    core rightly flags; `describe` takes a noun subject only after an article or a name. **(f)** One line in `docs/game/README.md`.
  - **Scripted runs:** 467 lines and 934 speech files (457 and 914 before); r09's replays show the new pools; r18 and r19 show no cards
    (their sessions do not unlock the cards' lessons: in r18 that removes Luz's `Vendo madera.`, (c)'s bug); r23 credits
    `manana-comprare-pan` and answers «¡Qué bien!».
  - **Tests:** 7612 passed and 3 skipped before; 7682 and 3 after, with models (7640 and 45 without). The bundle load 1185 ms and the
    scene build 651 to 675 ms of 3000, within four times of their budgets. The identity baseline took 10 entries and moved 417 (333 at
    the merge); the goldens and stream digests did not move. `scripts/try-lines.sh --check` differs in 38 lines, all at the prompts V20
    opened and now understood (the baselines are re-recorded by M70). The gate passed at the first run.
  - **The orchestrator's checks** through the host: `Luz compró pescado.` at `fisher-open`, `Tengo que ir al río.` at `smith-open`,
    `Fuimos al río.` at `villager-open`, `cuanto son todo?` at `farmer-open` all understood; the stall demo unchanged. The new Spanish read.
  - **Left, to V21:** the villager hands over bread for any request (as the stall its bottle); `quién`/`qué`/`cómo es grande` read as
    `describe` at León's and the stall's prompts; `como es la manzana` and `ellas adónde van` read as `state_action` through keyword rules.
    **To the core (M69):** `cuanto son todo?` is understood but `son` is not corrected and the recast keeps «cuanto» (the unaccented
    question word). Replies match on intent only, so Luz says «¡Qué bien!» to `Tienes veinte panes.` (accepted).
- **N01, the needs model (2026-11-05, Sonnet 5.5; gated on `feature/adaptive_design` at `3a63832e`, 9158 passed, 3 skipped).**
  The five needs in `Vocaterra.Game.Core/Needs/` (`PlayerNeeds`, stages and effects computed, never stored), their data in `game/needs.json`
  with a schema and `NeedsValidator`, stepped once per world tick only in active play (`PlayPauses == None`), `need_stage` raised; seven need
  events registered; save version 6 with an optional `systems.needs` record kept out of the digest; `--needs on|off` and `--set-need`;
  every scripted run takes `--needs off` (r01, r09, r20 and r21 differ only in the save version and size). Values chosen under D-game-23's
  answers: gathering 0.0278 stamina a gather tick (a minute by hand is about 10 s of sprint, the axe a quarter); a night or collapse never
  lowers a drive below 10 and leaves one already below 10; at full hunger or thirst the food or drink is kept. Stage lines are keys; their
  Spanish (`Tengo un poco de hambre` ... `Me muero de hambre`, the same for sed and sueño, `Estoy débil`, `Estoy muy débil`) waits for N05
  and the grammar cache. **Left:** the night does not apply `PlayerNeeds.Sleep` yet (N03, with `SleepTests`); rest only at the player's own
  fire (N02: the forge and the other rings); sprint (N02). The orchestrator's check: `--set-need thirst 25.2 --walk-to 176,186 --wait 8`
  raises `need_stage (sed)` and saves thirst 24.03. The agent met a ContentSchemaFuzzTests failure (seed `41s2qgWEC-M9`, O15: `describe`
  with its `slotGrammars` removed is accepted) that reproduces on the base: planned as core M81. Report `.claude/briefs/n01-report.md`.
- **N02, eating, drinking and sprinting (2026-11-05, Sonnet 5.5; gated on `feature/adaptive_design` at `3a4345f8`, 9195 passed, 3 skipped).**
  Right click eats the selected food (`meal_eaten` with its noun; at full hunger it is kept with a hint), the bottle comes back empty, and E at
  water within reach drinks by hand with nothing held (`water_drunk`: `botella`, `pozo`, `lago` or `río`; the lake is a radius round its
  point, so water near the river mouth can read `lago`). Sprint is a control (Left Shift, 1.6 times, from `needs.json`); a stage's walk factor
  now slows walking. At zero stamina gathering takes twice as long and never stops; filling the bottle is no labour. Rest finds fire rings by
  shape (`Needs/FireRings.cs`): a ring is lit when a torch stands in its 3x3 square, so the player's ring, the guide's camp and the forge count.
  New scripted steps `--eat <item>` and `--drink`. No Spanish added: the hints are English keys (`ui.foodKept`, `ui.drinkKept`), their Spanish
  («No tengo hambre.», «No tengo sed.») N05's. The 23 scripted runs are unchanged. The orchestrator's check: `--set-need hunger 40 --eat
  manzana` gives hunger 52 and `meal_eaten (manzana)`; `--drink` at the river gives thirst 30 to 40 and `water_drunk (río)`. Report
  `.claude/briefs/n02-report.md`.
- **N03, sleep and the collapse (2026-11-05, Sonnet 5.5; gated on `feature/adaptive_design` at `7cf2e115`, 9219 passed, 3 skipped).** Every
  night path (E at the fire, Enter on the card, `--sleep`) applies the night to the needs (`VoxelSession.Night.cs`; `SleepTests` keeps "a sleep
  equals a load" for all but the needs). After 60 active seconds at the sleep drive's last stage the player collapses where they stand (a fade,
  the collapse night, waking in place; `player_collapsed`, `player_woke`, a first-time tip in English); it is the sleep drive's alone, as
  N01's `CollapseDue` and 9.5 read (scripted: `--set-need sleep 0 --wait 62`). Nights and collapses advance the day and the sitting, a load only
  the sitting; one seam, `RunDayResets`, runs the day's resets for N04 and N06. A tick-sum rounding delayed the collapse by a tick
  (`CollapseDue` tolerates 1e-6 s). The fire's offer rule is unchanged, for L01 (`SleepOffer`, `CanSleep`). Runs unchanged. The orchestrator's
  check: day 2, sleep 40 and thirst 15, `--sleep`: thirst stops at the floor of 10, sleep 100, day 3. Report `.claude/briefs/n03-report.md`.
- **N04, health and death (2026-11-05, Sonnet 5.5; gated on `feature/adaptive_design` at `b72b9184`, 9246 passed, 3 skipped).** At zero
  health the player wakes 2 to 5 blocks from the camp ring with health and the drives at 50 and stamina full (`player_died` with `hambre` or
  `sed`, `player_woke (death)`); a death is not a night. The bag minus the items that stack to 1 goes into one Chest on the nearest free ground
  (a second death merges into it), E takes back what fits (`belongings_recovered`), the next night removes it; saved as `systems.chest`, the
  save version stays 6. **Design against code:** only the book and the axe stack to 1; the bottle stacks to 99, so it goes into the chest.
  The no-dead-ends test floods the walkable cells from the banks and times the 30 farthest walks against the health left (240 s). New runs
  r25-thirst and r26-death, new steps `--take-belongings` and `--need <need> <n>` (mid-script); the 22 other runs unchanged. English keys for
  N05's Spanish: `ui.beaconBelongings` («tus cosas»), `ui.diedHunger`, `ui.diedThirst`, `ui.chestRest`. The orchestrator's check: day 3,
  hunger 0 and health 4, a wait: `player_died (hambre)`, woke at the camp with 50s, the chest placed. Report `.claude/briefs/n04-report.md`.
- **R, the follow-ups synced into the adaptation (2026-11-05, Haiku 5.5; gated on `feature/adaptive_design` at `ce52e231`, 9358 passed, 3
  skipped).** `feature/village-decisions` (V29, M78, the refreshed grammar cache) merged into the adaptation; only the generated manifests and
  save fixtures and the core plan conflicted. The content loop re-hashed the bundle (`eec0472c…`), the grammar cache needed no new entry and
  the goldens and digests did not move; no test needed a fix where the two sides meet.
- **N06, food that grows back and fair gifts (2026-11-05, Sonnet 5.5; gated on `feature/adaptive_design` at `468a1b29`, 9382 passed, 3
  skipped).** Built ahead of N05 (it needed no new Spanish). `needs.json` takes optional `regrowth` (`berry-bush`, after a night) and `gifts`
  (`shopkeeper:bread`, `villager:bread`, `guide:water-bottle`, per day), checked by `GameDataValidator.CheckRenewal`; `RunDayResets` regrows
  each picked bush still a plain bush and clears the gifts given. A second ask the same day raises `<npc>.gift_used` and the NPC answers with
  an existing line (stall `shop_price`, villager `villager_bye`, guide `guide_offer_no`); a sale is not limited, a gift the active lesson's
  `do` step needs is neither refused nor counted, and with `--needs off` every gift is given and nothing is recorded. Saved as
  `systems.bushes` and `systems.gifts`, the save version stays 6. **Design against code:** Luna is the `guide` agent and her water is the
  one-time transfer offer, so her daily rule bites only once more ways to ask her exist; no shipped lesson has an `item_given` step at these
  NPCs yet; a bush picked in a save made before N06 stays picked; the host's `ConversationSession` has no days and keeps the old rule. **For
  N05:** «Hoy no tengo más pan.» (stall, villager) and «Hoy ya no tengo agua.» (Luna) in place of the borrowed lines. The 25 scripted runs did
  not move. The orchestrator's check: bread asked twice on day 2 (given, then «El pan cuesta dos monedas.»), given again after a night; a
  bush picked, refused, picked again after a night. Report `.claude/briefs/n06-report.md`.
- **W01, `item_crafted` (2026-11-05, Haiku 5.5; gated on `feature/adaptive_design` at `56f88b4b`, 9385 passed, 3 skipped).** A craft logs
  `world item_crafted (<noun>)` with the recipe's output count, after `LearnItem`; `WorldEvents.All` takes it; the schemas list no event
  names, so only their detail descriptions changed. Three runs gained exactly that line (r01-route, r10-playtest, r20-sleep, the runs that
  craft the torch) and were re-baselined; the other 22 did not move. Tested: the torch's event, an objective step on it; a lesson `do` step
  on it is not tested directly (it matches through the same trigger, and no shipped lesson has one). The orchestrator's check: the camp
  route's torch craft prints the event. Report `.claude/briefs/w01-report.md`.
- **N05, the HUD and the opening (2026-11-05, Sonnet 5.5, two attempts; gated on `feature/adaptive_design` at `6dfa8566`, 9433 passed, 3
  skipped).** The first agent wrote the code and stopped before compiling (out of context); the orchestrator committed its work as WIP and a
  second agent finished it (one missing `using`). Health and stamina bars beside the hotbar, drive icons with one to four notches, the stage
  line once above the hotbar with a soft synthesised sound, the needs in the inventory, gentle view effects with F7 and `--view-effects`
  to turn them off, the English tip on the first `need_stage`, a death card «Estás en tu campamento.», «tus cosas» on the chest's beacon.
  **Relaxed needs** (design decision 17, provisional): `--relaxed-needs` and a setting, half the drive rates, a faint at zero health with no
  chest. N06's lines «Hoy no tengo más pan.» and «Hoy ya no tengo agua.» replace the borrowed ones (six WAVs). **Day 1 is safe with room to
  spare:** the route takes 81 s of active play at the intended pace and 204 s at 2.5 times (the novice pace), the lowest meter is thirst
  91.4, every drive stays healthy and no recovery is needed: at N01's rates the needs barely touch day 1, a number for the needs check.
  **Open:** `morir` («Me muero de …») is above A2 in the lists and the lint does not read the HUD lines (`hudLines`); left unwaived for the
  owner. The HUD is hidden under `--needs off`, so the language runs did not move; r25 and r26 gained the tip. The orchestrator's check: a
  day-2 screenshot with thirst 20 and hunger 45 shows the bar and both icons. Report `.claude/briefs/n05-report.md`.
- **L01, lessons as optional classes (2026-11-05, Sonnet 5.5, then a Haiku sync with N05; gated on `feature/adaptive_design` at
  `971b1058`, 9451 passed, 3 skipped).** D-game-25 built. `first-words` keeps its id and units u1, u2, u3, u5 and u6 and alone starts by
  itself; u4 and u4v are a new lesson `first-class` (`after: first-words`); an old save splits the old lesson on load. Every other lesson
  is a class: the teacher offers it in one line («¿Quieres una clase? ¿Sí o no?»; the villager «¿Una clase hoy? ¿Sí o no?», since
  «conmigo» is not A2), once per NPC per day; «Sí» starts it, «No» or «No, gracias» cost nothing (no NPC reply, the trade prompt kept);
  «¿Me enseñas?» and the Lessons page's "Ask for a class" start one too. A class opens on its teacher met (saved `metNpcs`, no format bump)
  and its `after` lesson, never the day. Esc pauses a class at a talk step and frees the NPC; at a `do` step it stays engaged (the panel
  closes for the walk). From day 2 the fire offers sleep below 75 on the sleep drive, otherwise «No tengo sueño.» (a toast, with a WAV:
  it is a pool line); `--sleep` and the scripted step skip the check. Orders show once their NPC is met; `HoldsOrder` is gone and the
  oven order no longer waits for `n4-back` (Luz pays at the first talk). Cards from rung 1; the beacon follows the tracked objective; the
  Lessons page lists each class with what it needs. New run `r30-no-classes`; r20 and r21 re-baselined. **Core gap:** «¿Me enseñas?» takes
  no intent (the game reads its forms from `classAnswers` in `game/words.json`): a core milestone if the owner wants it understood.
  **Design against code:** the design's Domingo (the smith) teaches nothing, so the villager offers; the «Primero, la lección»
  order-hold lines stay in the content, unreachable. **Not checked:** 12 of the 26 scripted runs were not compared by the agent; save
  versions 2, 3, 5 and 6 with an engaged class not tested separately. The sync with N05 needed no test fix (the pool count 309). The
  orchestrator's check: day 2 at the villager the offer appears after the greeting (a moment later: a line typed before it is read as
  ordinary talk); after a wait, «No, gracias.» gets no reply and «¿Dónde está el río?» is answered. The gate's summary lines showed
  `limited.sh`'s new peak-memory line in place of the lint and licence results; `scripts/merge-gate.sh` now skips those lines (the
  results themselves were read from the logs: lint 0 errors, 149 warnings, unused `guide.*` pools; licences passed). Report
  `.claude/briefs/l01-report.md`.
- **N07, cooking at the fire (2026-11-05, Sonnet 5.5, then a Haiku sync with L01; gated on `feature/adaptive_design` at `20a8da0c`,
  9461 passed, 3 skipped).** A lit fire ring is the station `fuego` (a catalogue noun): with the crosshair on its stones or the ground
  inside, E opens the crafting panel ("Fire"), as at the workbench; an unlit ring does nothing. The roast apple is item 33 (`roast-apple`),
  listed under `manzana` with the label «manzana asada» (a new optional noun field `labels`); its recipe needs a new optional `makes`, since
  a noun's first item is the raw apple. Hunger +20, healing 5; raw food keeps its values. The craft logs `item_crafted (manzana)`. A test aid
  `--give <item>`; `--eat` prints health for a food that heals. **Design against code:** E needs the crosshair on the ring, though the
  panel's hint shows within 6 blocks; on a lit ring crafting comes before the sleep offer. Scripted runs: the speech count (the `fuego`
  card), a recipe row in r08, the Fire panel in runs that end at the camp with apples; no re-baseline. The orchestrator's check: the camp
  route, a torch by the ring, `--give manzana --craft roast-apple`, `item_crafted (manzana)`, eaten from hunger 40 to 58.8. Report
  `.claude/briefs/n07-report.md`.
- **U01, clean defaults (2026-11-05, Sonnet 5.5; the orchestrator merged N07 into it; gated on `feature/adaptive_design` at `dd01a6e9`,
  9476 passed, 3 skipped).** Ordinary play starts clean: the debug overlay and the dialogue's developer note are off unless `--dev`; F3
  toggles both (still off in `--playtest`, as before); the "Heard / Expected" line stays. The tip box sits under the overlay when F3 is on.
  The dialogue footer drops "hold V: speak" once the speak tip has shown, and the first lesson's English no longer repeats it. The objective
  tracker shows one line per objective, three at most, the last advanced first, the rest "+n"; a lesson `do` step stays out of it while the
  lesson strip is up; it moves under the tip block when they would touch and hides in a conversation; its recency order is not saved.
  `scripts/scripted-runs.sh` passes `--dev` to every run but `r10-playtest`, so no capture moved. **Timing under load:** with two agents
  building, the no-models suite failed `GeneratedLexiconTests.LoadingTheBundleIsFastEnough` once (9 s against its 3 s budget; it passes
  alone and passed in the gate): a wall-clock test that two parallel agents can starve, to watch. The orchestrator's check: a day-4 world
  with thirst 40 shows no debug text, a one-line tracker, the drop icon and the health bar. Report `.claude/briefs/u01-report.md`.
- **N09, the drive rates as a setting (2026-11-05, Sonnet 5.5, then a Haiku sync with U01; gated on `feature/adaptive_design` at
  `37c7640b`, 9501 passed, 3 skipped).** The owner's answer of 2026-11-05 built: a settings panel on **F8** (keyboard only, a menu pause)
  with the drive rate as a slider (×0.5 to ×4 in steps of 0.25, default ×1), the view effects and relaxed needs; `--needs-rate <x>` for runs
  (an off-step value is refused); `SaveSettings.NeedsRate` written only when not 1. The rate multiplies hunger, thirst and sleep only, and
  with relaxed needs (×0.5); stamina, health, food and the collapse delay are unchanged; no meter, digest or replay holds it. The session
  summary and the console name the rate when it is not ×1, so a playtest's numbers say what rate they ran at. Measured: 60 s of play at ×3
  drops each drive exactly three times as much as at ×1. A helper property was being serialised and would have changed default saves; now
  ignored. **Machine:** one of the agent's full runs was killed at the shared 8 GB cap of two slots (exit 143) and passed on the rerun:
  the cap held the desktop, as designed. The sync caught a stale link in the handovers README left by the orchestrator's handover move
  (the doc-link test failed on the merged tree); fixed in the sync. The orchestrator's check: the panel at ×2.5 (screenshot), `--needs-rate
  2.3` refused. Report `.claude/briefs/n09-report.md`.
- **U02, the conversation surface (2026-11-05, Sonnet 5.5, then a Haiku sync with N09; gated on `feature/adaptive_design` at
  `fe986862`, 9546 passed, 3 skipped).** The dialogue panel shows the current exchange (the learner's last line, the NPC's reply with its
  English, one coaching line); older lines collapse behind a "N earlier lines hidden" row and come back with **PageUp** (any state, the
  text box too) or **O** (Tab stays Escribir, D-game-9). The book's "What I said" history keeps every line. One coaching line replaces the
  stack of correction, accent and English notes: uncertain speech not understood, then off prompt (typed turns, not a lesson turn; new
  `ui.coachOffPrompt`), then a slip (the turn's feedback, else the first error line); a plain "understood" turn shows none (the reply is
  the outcome). The lesson heading sits in the panel's header (`Lesson · First words · step 1 of 7 · Say it`, English from the locale) and
  the strip stands flush on the panel without its own heading; a new scripted step `--expand`. Every D-game-9 key (R, S, H, N, W, Tab,
  choices, Enter, Esc) is tested in idle, after a turn, thinking and after the typing offer. **Design against code:** the design's heading
  example is Spanish, the code's English; the strip's step text and buttons stay above the panel. Scripted runs: stdout unchanged in all
  26; only r30's lesson pictures moved, as intended. The sync kept both `--expand` and N09's `--settings` in the one flag line both sides
  edited. The orchestrator's check: three turns with the shopkeeper collapsed ("10 earlier lines hidden") and expanded (PageUp's view), and
  «yo quiere dos pan» with the single coaching line «Sí, «yo quiero dos panes». ¡Muy bien!». **Seen:** the row reads "1 earlier lines
  hidden" for one line (a plural to fix in a later polish), and the collapsed panel leaves its upper half empty (the rows sit at the
  bottom). Report `.claude/briefs/u02-report.md`.
- **N08, a berry planted at the camp (2026-11-05, Haiku 5.5; the orchestrator merged U02 into it; gated on `feature/adaptive_design`
  at `209049db`, 9561 passed, 3 skipped).** Design decision 14 built, adopted provisionally. The rule is data: an optional `planting` in
  `content/game-v1/game/needs.json` (item `berry`, block `bush`, grown block `berry-bush`, radius 8, at most 6 bushes), its schema, and a
  validator check (unknown item or block, a grown block with no regrowth rule or not regrowing from the planted block, radius or count not
  positive). A right click with the berry held on grass or dirt within 8 blocks (horizontal) of the guide camp's ring (`firering`) plants a
  bare bush; a click in the air or on another block still eats. Too far, an occupied cell or the cap: a toast, the berry kept. The planted
  cell is recorded as picked, so N06's regrowth bears it at night; the planted cells are saved in a new optional `systems.planted` (save
  version stays 6; an older save loads with none). Event `bush_planted (fruta)`; a scripted `--plant x,y,z`. **Design against code:** the
  planting radius is about the guide's camp ring, while sleep needs the player's own fire, so planting and sleeping happen at different
  fires. Scripted runs: 25 of 26 identical; r30's `declined.png` differs by timing noise (two runs of the same binary differed too).
  **Machine:** after the merge, the content loop's full suite was killed twice by the OOM killer: `Vocaterra.Game.Core.Tests` alone now
  peaks at 5.4 GB (2.80 GB at the test-performance plan's T1), on the base as on N08, and beside a second assembly it exceeds the 6 GB cap
  of one `limited.sh` command; xUnit at two threads still peaks at 4.8 GB. The gate passed when the assemblies did not overlap that way. A
  fix is proposed as T7 (the test-performance plan), not yet authorised. The orchestrator's check: the camp route, `--give berry --plant
  170,42,186` (planted, `bush_planted`), the player's fire lit as in r20, `--sleep` (session 2), and the same cell gathered as a
  `berry-bush` (+1 berry). Report `.claude/briefs/n08-report.md`.
- **U02b, the conversation surface's QA fixes (2026-11-06, Haiku 5.5, then a Sonnet continuation; gated on `feature/adaptive_design` at
  `565554f3`, 9586 passed, 3 skipped).** The QA pass `docs/qa-reports/2026-11-06-ui.md` (triage in `docs/qa-reports/README.md`). Which rows
  show is now Core logic (`PanelFit.cs`: `PanelFitter.Fit`, the blocks in order of keep: the learner's line and the reply's Spanish, then
  the coaching line, then the reply's English, then the hidden-lines row; a `--dev` note goes first); the panel only draws. Expanded, Up and
  Down scroll (not while typing; PageUp and O still toggle; Tab stays Escribir) with "N earlier lines above" / "N later lines below"
  rows; the counts take singular and plural strings ("1 earlier line hidden"). The lesson heading shortens its title first
  (`LessonHeading.FitTo`), so "step n of m · kind" stays. **ui-3 and ui-4 corrected:** «gracias» at the shopkeeper's prompt is an
  off-prompt line the NPC took (`OffPromptIntent`, never `Communicated`), not a line it failed to understand, so U02's off-prompt coaching
  was right (ui-4 not a bug); its English said "Good… understood you" and now says "{npc} understood, but that is not what was asked."
  (`feedback.outcome.off_prompt`). The Haiku attempt read the verdict the other way (it made the coaching say "did not understand" beside
  the NPC's «Te entiendo») and stopped before its checks; a Sonnet continuation corrected it, finished the checks and found the `--dev`
  note pushing out the learner's line at 800x600. Scripted runs: 26 of 27 equal; r30's dev note differs by its wall-clock figure only.
  **Machine:** the first gate was killed by the OOM killer (exit 143, the known T7 cause); the rerun passed; the continuation saw two
  `OutOfMemoryException`s in Game.Core.Tests while the baseline ran beside it. The orchestrator's check: 800x600 at 150 %, three turns,
  collapsed (the learner's line and the reply) and expanded; four turns expanded at 1280x720 ("9 earlier lines above (Up to scroll)").
  **Seen:** at 800x600 and 150 % the coaching line, two rows when wrapped, is dropped while about one row stays empty; acceptable. Reports
  `.claude/briefs/u02b-report-1.md` and `u02b-report.md`.
- **T7, the game tests' memory (2026-11-06, Sonnet 5.5; launched by the orchestrator after a third OOM kill; gated on
  `feature/adaptive_design` at `56094f20`, 9586 passed, 3 skipped).** The test-performance plan's T7 section has the numbers. The cause
  was test sessions never disposed: a session's turn worker is a thread that keeps the session, its 38 MB scene clone and a language
  engine alive, and five test classes (`ConversationSurfaceTests`, U02's, built ten) left them running; the live heap grew about 450 MB
  per such test. They now dispose their sessions, and `Vocaterra.Game.Core.Tests` runs three xUnit threads (`xunit.runner.json`; ten
  still peaked at 4 to 4.5 GB with the leak fixed, three peak at 2.4 to 2.5 GB in the same wall time). Game.Core.Tests alone: 5.0 GB
  to 2.5 GB; `scripts/test.sh full`: killed at 87 s before, passed three times after at 4.6 to 4.8 GB (the gate's run 4.8 GB); no test,
  assertion, budget or production code changed. The remaining full-run peak is Nlp.Tests (2.8 GB) beside the fuzz suite (2.5 GB), both
  core; a further cut would be a core milestone. Report `.claude/briefs/t7-report.md`.
- **W05, procedures, stations and actions as data (2026-11-06, Haiku 5.5; gated on `feature/bread-pilot` at `28c5becf`, 9614 passed,
  3 skipped, with the models).** Four schemas (`procedure`, `procedures`, `stations`, `actions`), three empty bundle files, the loaders
  `Activities/ProcedureBook`, `StationBook`, `ActionTable` in `GameData`, the phrase sheet's `does` kind (documented, read, no rows yet) and
  the validator's activity rules. Values chosen where the design is open or disagrees with the code (D-game-23's provisional 18.2 values
  stand): a step may name a `use` (the design's `sacar` pair is `mano`/`horno`, which its step cannot express); `anyOrder` is a group name;
  `what` is an item noun or a fixture, `where`/`from`/`with` are fixtures; the design's `flour` is refused until W10 adds the item, and
  `mano` must become a catalogue noun in W10. The tú imperative comes from the lexicon (mood `imp`, person 2, `sg`): no core gap. The agent
  stopped twice with work uncommitted while its own background runs went on, and was resumed by message; the scripted runs moved only
  `r30-no-classes`' `declined.png`, which also differed between two captures of the same build (nondeterministic, not this change).
  Report `.claude/briefs/w05-report.md`.
- **W06, the procedure runner (2026-11-06, Sonnet 5.5; gated on `feature/bread-pilot` at `b1579284`, 9645 passed, 3 skipped, with the
  models).** `Activities/ProcedureRunner` (start, act, collect, repeat, slower, help, leave, abandon, the view, drained events, capture and
  restore) and `ProcedureProgress`; `PhraseProgress.RecordAct`, with `does` rows kept out of the review deck; the four `procedure_*` world
  events; `systems.procedures` in save version 6 (absent when empty; versions 1 to 6 tested); `GuideSession.Activities.cs` with the mastered
  recipe's one-click bake through `CraftingRules`. **Design decision 19 is provisional and the owner's** (orchestrator's value, brief of
  2026-11-06): an act records whether its instruction was heard and read, apart; rung moves, folding and mastery treat both alike
  (`InstructionEvidencePolicy`; `RequirePresentation` is the alternative). Other values chosen: `anyOrder` steps follow the drawn order
  strictly (the instruction names one, so a group-mate first is out of order); the order is `WorldRng.For(seed, "proc." + id, bake)`;
  mastery counts distinct play sessions; chunk and goal rows start at rung 2 (18.2 decision 3); a full bag leaves `ReadyToCollect` with
  nothing consumed; the one-click bake has no bonus; a rung-4 act earns nothing. Left to W07: the per-noun read count of 10.10. Report
  `.claude/briefs/w06-report.md`.
- **W07, the station view (2026-11-06, Sonnet 5.5; gated on `feature/bread-pilot` at `23d139e3`, 9737 passed, 3 skipped, with the
  models).** Core `Activities/StationScreen`, `StationPanel`, the view records and `InstructionStrip` (a model of its own, drawn by
  `InstructionStripLayer`, for W30's recipe book); Game `UI/Station/` layers and layouts; E at a station's prop (priority NPC, station,
  workbench; `Scene.PropCells`); rows through `NpcVoice` with the slow file; muted or unrecorded rows show the Spanish card and record the act
  as `Read`; the bowl, spoon and oven icons with a plain fallback tile; `--station`, `--act`, `--proc-help`. W08's hook is
  `StationPanel.OnTalk`. The orchestrator looked at the screenshots, made from a throwaway bundle copy with a test procedure on the
  `oven` prop: the first rung, a slip's highlight, help's highlight and a finished bake, all as 10.8 and 10.10 say. **Bug found and fixed:**
  the new atlas cells moved eleven scripted runs' far horizon, because the top mip levels average the whole atlas; interface-only cells are
  now left out of the mips (`IsUiOnly`, tested), and every run matches its baseline again. Small points for W10's content review: the
  panel's title is the word "Station", not the station's name; after help the selection stays on the empty hand while the highlight shows
  what to hold; the mastered recipe's one-click bake is built (W06) but not yet offered at the station. Report `.claude/briefs/w07-report.md`.
- **`r30-no-classes`' `declined.png` is nondeterministic** (W05 and W07, 2026-11-06): two captures of one build differ in that image's
  bytes. Not caused by either milestone; fixed by T8 (below).
- **W07b, the station view's small points (2026-11-06, Haiku 5.5; gated on `feature/bread-pilot` at `1d511d76`, 9758 passed, 3 skipped,
  with the models).** The panel's title is the station's name (`ui.station.<id>`, else the noun with its article, else the id); help and a
  third slip's highlight also select the highlighted held thing and target; a mastered recipe's one-click bake is offered at the station
  (design 10.15: B, or Enter on the choice; the guided bake first and selected when the goal row is due, through a new
  `PhraseProgress.IsScaffoldDue`). No screenshot: the agent's throwaway bundle failed the content checks, so the view is checked by its tests
  only until W10's content; W10's spot-check looks at it. Report `.claude/briefs/w07b-report.md`.
- **T8, the stable `r30-no-classes` capture (2026-11-06, Haiku 5.5; gated on `feature/bread-pilot` at `937f4a44`, 9759 passed, 3 skipped,
  with the models).** The differing box (x 384 to 428, y 556 to 565 of `declined.png`) was the turn latency on the `--dev` note
  (`DialogueModel` prints `LastTurnMilliseconds`, the worker's wall time). Fixed at the source: `LaunchOptions.TurnClock` gives a scripted
  run no clock, so its turns time at 0.0 ms; play keeps `MonotonicClock`. Pinned by a test in `VoxelLaunchOptionsTests`. Three captures of
  the fixed build are identical; the whole set before and after: 25 runs same, r30 moves only in that box. Left: `CheckBattery`'s
  `check: picked … ms` and `SessionLog` timings still read the clock; no current run shows them, but a future scripted run with checks
  could move (fix the same way if it does). Report `.claude/briefs/t8-report.md`.
- **W08, the teacher in the loop (2026-11-06 to 07, Sonnet 5.5 medium, two agents: the first stopped when the session ended; gated on
  `feature/bread-pilot` at `5091891e`, 9794 passed, 3 skipped, with the models).** Six host kinds (`procedure_repeat`, `procedure_slower`,
  `procedure_help`, `give_missing`, `teach_recipe`, and `start_procedure`, added beyond the plan so the accepted offer opens the station);
  `<npc>.teach_start` and `teach_end` as host turns (new `NpcService.HostTurn`); the station's talk (V, Space and W reach the teacher with the
  station open; scripted step `--station-say`); Luz's `offering_bake` and `teaching` states, prompts `baker-offer` and `baker-proc`, the
  answer set `baker-proc`, seven new Spanish lines with 18 recordings; `host-events` schema version stays 2 (the bump to 3 is W04's).
  **Decision 20's values, provisional, for the owner:** a grant only while a run is in progress; it gives what the recipe uses and the bag
  lacks, all or nothing; open for the first bake, otherwise once per in-game night (the first bake's grants do not count); no room gives
  `baker_no_room`, nothing missing «Ya tienes todo.», already granted «Hoy no tengo más.»; the offer is made once per day until the player
  has baked, and also whenever asked (`ask_craft`); W10's seam is `GuideSession.GrantRequiredByLesson`. The offer is silent while the bundle
  has no procedure (tested; 26 scripted runs unchanged but for the speech count). **The new lines** («¿Quieres hacer pan?», «¡Vamos!»,
  «Escucha.», «Te ayudo.», «Toma. Aquí tienes.», «Ya tienes todo.», «Hoy no tengo más.») were reviewed by the orchestrator: idiomatic, `tú`
  throughout, A2; the design's «…conmigo?» was cut because it fails the A2 lint. **Core gaps, not patched** (core milestones if the owner
  wants them): «¿me enseñas a hacer pan?» is unknown at `baker-open`; «¿Tienes harina?» is not `ask_availability` (only «hay X» is); and,
  found in the spot-check, two intents in one line («Gracias, adiós.», «Gracias. Adiós.») are unknown at every prompt while each alone
  resolves. Reports `.claude/briefs/w08-report.md` and `w08-report-2.md`; screenshots of the station's talk were taken on a throwaway bundle.
- **W10, session 11 "En la panadería" (2026-11-07, Sonnet 5.5 medium in two phases with the orchestrator's review of the Spanish
  between them, then a second agent for two bugs; gated on `feature/bread-pilot` at `366a6038`, 9852 passed, 3 skipped, with the
  models).** The `pan` procedure (six actions, chunks `la-masa` and `el-horno`, the goal), the `horno` station (fixtures `bol`, `cuchara`,
  `horno`), 9 `does`, 4 `says` and 5 `hears` rows, flour (item 34, `IconFlour` after the interface-only atlas cells so no world mip moved),
  the stall's fixed `stall.sell_flour` and `stall.buy_bread` at one coin with `instead` sending `harina` to the sale, the optional lesson
  `en-la-panaderia` (a2, after `ayer-y-manana`, 14 steps, its do step opening the grant through W08's `GrantRequiredByLesson`), 8 checks,
  70 recordings, run `r27-bread`. **bol** over tazón (a cognate, the design's rows). **The review** changed «Primero.» to «Todavía no.»
  (now played as Luz's line on an out-of-order act), `shop_buy` to «¡Gracias! Aquí tienes.», `shop_cant_pay` to «La harina cuesta una
  moneda.», and **reworded two lines of sessions 1 to 10**: `shop_hay` «Hay agua, pan y harina.» and `shop_wont_sell` «No tengo eso. Tengo
  agua, pan y harina.» (flour is sold from the first day). **Code:** `NpcTurnRules.AnswerMisses` chains the misses of an `instead` target
  (flour with no coin or a full bag is answered, not sold); `GameDataValidator.IsMadeThing` (the dough a step makes); `PhraseSheet.Closest`
  answers the prompt's first row when nothing is close; `SessionSkip` stops at session 10 (skipping to 11 would need the market's coins);
  `phrases.schema.json` allows `prompt: null` for `does` rows. **Two bugs found in its report and fixed before the gate:** W08's offer, live
  now that the bundle has a procedure, swallowed the first line of the day («quiero dos panes, por favor» unknown, no bread bought in r22);
  `baker-offer` now takes `baker-open`'s intents and answers them as `idle` does, and the offer counts as declined. `--lesson-run
  en-la-panaderia` hung at the do step (nothing drives the station); it now stops with a message (`ScenarioScript`), and `r27-bread` uses
  `--skip-to-session 10` and the offer. **Side effects for the owner:** the error example «no, mucho gracias» (deny at `stall-offer`) was
  removed, because with `thank` allowed at the offer it tied and the lint's confusion error cannot be waived; a line answered at the offer
  is credited `unaided` (no support card there) where it was `supported`. **Left:** Luz does not repeat the instruction after «Todavía
  no.» (R does); the recordings are generated, not owner-listened (the pilot's listening gate, W11). The spot-check: the bread run's
  captures show the station at rung 1 with Luz's grant and the done bake (two loaves after two slips); at `stall-need` «¿Hay harina?» and
  «Vendo pan.» answer correctly; «¿me enseñas a hacer pan?» and «quiero hacer pan» stay unknown at `baker-open` in the CLI (W08's core gap;
  the game reads «¿Cómo hago pan?» off-prompt as `ask_craft`, tested). Reports `.claude/briefs/w10-report-a.md` (both phases and the fixes).

- **W02, tools and materials (2026-11-07, Haiku 5.5; gated at `2bd4728e` on `feature/bread-pilot`, 9855 passed, 3 skipped).** A
  `Material` per block (`Voxel/BlockDefinition.cs`: none, wood, plant, stone, soil, water; an optional last record parameter, not positional
  as the paragraph had it) and `ToolSpec(Material Class, int Speed, int Yield = 1)` on items, the axe `(Wood, 4)`; `GatherTicksOf` divides a
  gatherable block's ticks by the held tool's speed when the classes match (at least one tick), and `AxeSpeedUp` is gone. Trunks are wood
  and the berry bush plant; the agent also gave the other blocks a material (stone, soil, water, the wooden props and the plants), which
  changes nothing because only trunks (60 ticks) and the berry bush (45) are gatherable. `Yield` is recorded and unused. Tests: 60 by hand
  and 15 with the axe, the axe on a berry bush or on stone changes nothing, the progress event the HUD reads carries the same total.
  Scripted runs unchanged (26 of 27 identical outright; `r27-bread`'s first baseline capture was one tick late, 2461 for 2460, and every
  later capture, including a rebuilt baseline, gave 2460: an unexplained one-off of the run, not of W02). **Found:** the fuzz oracle O7
  fails on CsCheck seed `8eu5g1sTe_A8` on the branch before W02 (a core issue, the core plan's §5b). Report `.claude/briefs/w02-report.md`.

- **W03, fail-forward as data (2026-11-07, Sonnet 5.5 medium; gated at `bc12153e` on `feature/bread-pilot`, 9901 passed, 3 skipped).**
  The stall's patience rule is data: `NpcPatienceRule(Misses, AfterHelp, Event, Prompt, Once)`, loaded by `NpcRoster` from an optional
  `patience` in the NPC file (`npc.schema.json` stays at schema 2: the object is optional), and the shopkeeper's values in
  `shopkeeper.json` (4, 2, `shopkeeper.give`, `stall-need`, once). `NpcService.FailForward` applies any NPC's rule at its prompt (not
  off-prompt); `StallPatience`, `StallPatienceAfterHelp` and the shopkeeper-only branch are gone; `once` maps onto the saved
  `BottleGiven`, so saves load unchanged. The validator: positive numbers, `afterHelp` at most `misses`, the event taken by a state of the
  NPC's agent (`onHostEvent`; the paragraph's "exists in `host-events.json`" did not fit, since `shopkeeper.give` is the agent's input and
  `stall.give_water` the world event its reply makes), the prompt one of the NPC's. The stall's tests pass unedited; `NpcPatienceTests`
  covers a custom rule, help, another prompt, once, no rule and the save. Bundle re-hashed (`save-v1.json`, `save-v4.json`); no golden moved.
  Scripted runs unchanged except **`r27-bread`'s first capture, which alternates between tick 2460 and 2461 from build to build** (seen by
  W02 and W03; a determinism leak in that run to plan as a T milestone). The agent's suite failed only
  `GeneratedLexiconTests.LoadingTheBundleIsFastEnough` (9 s against 3 s while M80's gate ran beside it; 1 s alone). Report
  `.claude/briefs/w03-report.md`.

- **W04, price lists (2026-11-07, Sonnet 5.5 medium; gated with V31 at `796585af` on `feature/bread-pilot`, 9938 passed, 3 skipped).**
  A `sell` or `buy` in `host-events.json` may carry `"slot": "item"` and `"prices"` (catalogue noun to coins) instead of one `item` and
  `price` (schema stays 2; `oneOf` the two forms). `NpcEffect.Prices`, `For(slots, nouns)` and `Priced(noun)` turn a verdict into the fixed
  effect; `ExchangeMiss` judges a priced entry first: an unlisted item, a noun naming no item or no item gives the existing `<npc>.wont_sell`
  (the paragraph's `dont_sell`; no duplicate added) or `wont_buy`; a listed item keeps the other misses' order. `VoxelSession.ApplyHostEvents`
  resolves through `For`; the exchange stays atomic (`CanExchange`); `SessionSkip`'s purchase finder reads priced sells. The validator: each
  listed key is a catalogue noun naming an item; the slot is only checked to be `item` (no prompt-to-slot map exists). Tests on a test bundle
  (two items, `qty`, `cant_pay`, `wont_sell`, `no_room`, a priced buy); existing sells and buys unedited. No bundle data: **live use needs a
  content milestone** (a priced entry, agent states with lines such as «No vendo …»; the success line cannot name the item without a
  templated slot). Scripted runs unchanged. Report `.claude/briefs/w04-report.md`.
- **V31, spoken lines heard on the open decode (2026-11-07, Sonnet 5.5 medium; gated with W04 at `796585af`, 9938 passed, 3 skipped).**
  `SpokenUtteranceEvaluator` holds a second pipeline with M80's fallback on (the core's 0.5 floor), used only in free talk
  (`PromptOverride is null` and not a review) at the seven constrained prompts (`villager-open` and `guide-open` are open prompts and decode
  once). `LineReading` re-reads `OtherPass` for the vocative and greeting. A line heard open is credited as typed (`GuideTurn.HeardOpen`,
  `CreditKind`); the turn's decodes are summed (`TurnTimings.Decodes`); `heard_open` is a voice event and a session-log field. 14 tests
  (`OpenDecodeTests`, scripted and Kokoro); `ConstrainedRecognitionTests` unchanged. **Heard (Kokoro, `ef_dora`):** «me gusta el río» and
  «tengo dos manzanas» get «Te entiendo»; «mañana voy a comprar pan» at the smith is understood as typed; **a limit:** the constrained decode
  can force a confident wrong row (baker «el río es grande» heard «es gracias», `thank`; shopkeeper «me gusta el río» heard «me cuesta el
  río», `ask_price`), which never reaches the open decode; «mi hermano vive en Madrid» and «la luna brilla» are not heard. The accent risk
  is unmeasured. All 27 scripted runs identical (the agent first ran four; sent back for the full set). D-game-9 note added. Report
  `.claude/briefs/v31-report.md`.
- **Main merged in: PR #45, the water series (2026-11-08, Sonnet 5.5 high; gated at `bc881c58` on `feature/bread-pilot`, 10328
  passed, 3 skipped, peak 6.0 GB).** The owner merged `feature/water` into `main` (2026-11-07) and asked for it on this branch. 19
  conflicts, resolved as `docs/game/water-plan.md` section 3 writes: `PlayerBody.Step(..., RiverCurrents? currents = null, int
  speedPermille = 1000)` passes the walk speed to the swim step; the session steps needs and water events; `LayerStack` puts the bubbles
  just above the needs HUD; `SoundCue` keeps `NeedStage`, `WaterSplash`, `UnderwaterBubbles`; `limited.sh` keeps the two-slot slice and
  H08a's OOM detection; **save version 7** holds both sides' version-6 fields (`Systems`, `MetNpcs`, `Air`, `Flow`), no migration between
  the two version-6 shapes. `xunit.runner.json` stays at 3 threads (ours) over water's 4. Breaks the merge exposed: drinking by hand aimed
  with `Simulation.Target`, which looks through water since H05 (now `InteractTarget`); the hotbar's `Gap` and `Bottom` stay public for
  the bubble meter. Scripted runs: every difference is water's (digests, the save version, the waterfall, the animated water, the target
  through water); `r27-bread`'s tick 2460 both times. The lake run (wade, swim, dive, breath, bubbles beside the needs bars, hop out)
  works; drowning does not hurt yet (H11). **Open:** `--walk-to 212,262` back to the bank stopped 0.8 blocks short after 14400 ticks with
  375 jump cues, not compared with a water-only build; `docs/game/saves.md`, `architecture.md` and the water plan still say version 6.
  Both go to H11. Report `.claude/briefs/water-merge-report.md`.
- **T9, the jittering `r27-bread` capture (2026-11-08, Haiku 5.5; gated at `ed1aa937` on `feature/bread-pilot`, 10329 passed, 3
  skipped).** The moving value was the autosave tick (2460 or 2461, about 1 base run in 9), and every later capture shifted with it. A
  script's `Say` step waits for `PendingTurns == 0`, checked after each frame's collect; the worker's outcome (milliseconds) landed before
  or after the next frame's collect (about 32 ms) at random. The cause is inferred from the timings: no instrumented run caught the late
  collect. Fix: `TurnWorker.WaitForOutcomes(timeout)` waits on a monitor pulsed per outcome; `VoxelGame.Update` calls it at the end of a
  frame in scripted screenshot runs only (60 s cap), play and the playtest unchanged, no clock read. Test in `TurnWorkerTests`. Proof:
  twenty runs of the fixed builds, ten beside three busy loops, all 2460; the full set, all 27 the same. **Watch:** the agent's own full
  run once threw `OutOfMemoryException` in `GuideTurnTests.TheCursorTileIsNamedWhenTheGuideIsAskedWhatThisIs` (the assembly passed on
  rerun; the gate did not see it; the suite peaks at 5.6 to 6.0 GB of the 6 GB cap). Report `.claude/briefs/t9-report.md`.
- **W04b, the stall's price list (2026-11-08, Sonnet 5.5 medium; gated at `4ad3a5c0` on `feature/bread-pilot`, 10368 passed, 3
  skipped).** `stall.sell_flour` is a priced `sell` (`"slot": "item"`, `"prices": { "harina": 1 }`); water and bread stay free (the owner,
  D-game-23 item 6). W10's `instead` entry `harina` → `sell_flour` stays: it is the only route from `stall.give_water` to the sale. **A
  bug fixed:** a gift with `asked` gave its item to a request naming a word the noun catalogue does not know («Quiero una espada.» got the
  bottle); `NpcEffect.ExchangeMiss` now answers it with `<npc>.wont_sell` (the stall's «No tengo eso. Tengo agua, pan y harina.», and the
  villager's own line for its bread gift); «quiero comida» now gets that line too. No Spanish changed; no recordings; scripted runs all the
  same. **Core gaps (for a later core milestone):** «¿Tienes manzanas?» and «¿Tienes una espada?» read as `state_have` at `stall-need`
  (answered «Sí, es verdad.»); «quiero algo de beber» and «quiero una botella de agua» are `unknown`. Report `.claude/briefs/w04b-report.md`.
- **H11, the water series reconciled with the bread pilot (2026-11-08, Sonnet 5.5 medium; gated at `d1562c75` on
  `feature/bread-pilot`, 10393 passed, 3 skipped, suite peak 4.0 GB).** Drowning goes through the needs: `NeedsHealth` (the `IPlayerHealth`
  adapter) takes 10 health per `OutOfAir`, health does not recover at 0 air, and death runs the bread pilot's flow with the
  `player_drowned` hint («You ran out of air. Swim up to breathe next time.», `content/locale`); with needs off or paused, no damage. The
  bubble meter rises above the needs stage line where they overlap (only in "beside" mode). The underwater blur is a settings row saved as
  the optional `SaveSettings.UnderwaterBlur` (save version stays 7), overridden by `--underwater-blur`, forced off by `ViewEffectsOff`.
  `saves.md` and `architecture.md` now say version 7. **Not a walker bug:** `--walk-to 212,262` stops short because that sand bank stands
  2 blocks above a shelf too shallow to swim; no body can climb out there (a climbable bank works); the cliff is open in D-game-26. Seen:
  "your things wait where you fell" shows with an empty bag too, as for every death. Scripted runs all 27 the same. The owner's water
  decisions are D-game-26. Report `.claude/briefs/h11-report.md`.
- **H12, the lake bank (2026-11-08, Sonnet 5.5 medium; gated at `95249425` on `feature/bread-pilot`, 10395 passed, 3 skipped, with
  M85).** The owner: "Fix the lake bank" (D-game-26). Not one bank: every shore had a rim of one-block-deep water, too shallow to swim,
  under a bank 2 blocks over the bed, so a player could leave no water body but by a path. A scan with the body's own numbers found 582
  such edges (the whole lake rim, about 275 river columns, the waterfall pool's rim, the bridge landings; no pond). `TerrainGenerator`:
  `BankHeight` starts each bank at the water's level; `BankBesideWater` brings each dry column beside shallow water to at most 1 over its
  bed (paths and faces over 4 kept, water never spills). Water cells, spawn, NPCs, props and paths identical; 3514 columns (2.4%) moved;
  the scene digest is `b699324f…`, save fixtures' state digests re-recorded. `WaterEdgesAreExitableTests` holds the world at 0 edges
  (exempt: bridge floors, the river staircase's two steps). Scripted runs: 13 differ, all from the world (digests, a teleport landing 1
  lower, r27's walk 38 turns instead of 36 at the same tick); new run `r31-lake`. Report `.claude/briefs/h12-report.md`.
- **U05, the NPC's name as the panel's title (2026-11-08, Sonnet 5.5 medium; gated at `1f56f6b9` on `feature/ui-issues`, 10402 passed, 3
  skipped; GitHub issue #6).** `DialogueLayout.Header` (46 px, 34 compact; `HeaderHeightFor`) places the lines; `DialoguePanel` draws the name
  at 32 px (16 px compact) with the rule under it, the lesson heading beside it in the muted colour, and `LinePrefix` gives the NPC's lines no
  `Name:` prefix (the learner's and the English keep theirs). Nothing depended on the prefix. 800 x 600 keeps 6 rows of conversation. Scripted
  runs: stdout and digests identical in all 28; pictures differ only in `r27-bread` (`offer.png`) and `r30-no-classes` (`offer.png`,
  `declined.png`, `paid.png`), the header. The orchestrator fixed one spliced sentence in `running.md`. 7 tests in `PanelTitleTests`.

- **U06, the conversation panel scrolls (2026-11-08, Sonnet 5.5 medium; gated at `dfbb778f` on `feature/ui-issues`, 10419 passed, 3
  skipped; GitHub issue #5, step 1).** `DialogueScreen` reads the wheel (120 units a notch, in every state, typing included): up expands
  and scrolls older, down scrolls newer and at the newest collapses. `PanelScrollbar.For` (Core) gives the thumb from the fit;
  `DialoguePanel` draws a 4 px bar that shows even when `PanelFitter` drops the hidden-lines rows. `DialogueModel` keeps a page per NPC
  (`Pages`, `MaxLines` 200 a page): a talk with another NPC no longer clears the last one's lines, and coming back shows them (the
  opening is not re-added to a page that has lines). Hint strings name the wheel (`content/locale`, manifest refreshed). The hotbar needed
  no change: `WorldInput.Read` gets `uiOpen` from `ScreenStack.FreesMouse`. New scripted step `--scroll N`. Scripted runs: stdout and
  digests identical; only `r30-no-classes` `declined.png` differs, the picture W05 found unstable between captures of one build.
- **U08, the conversation history kept in the save (2026-11-08, Sonnet 5.5 medium; merged at `f87776bb` on `feature/ui-issues`, gated with
  core M91 at `6275653f`, 10431 passed, 3 skipped; GitHub issue #5, step 2).** No SQLite: `SaveDocument.DialoguePages` (optional, save
  version stays 7, no fixture re-recorded) holds each NPC's page (`DialoguePageSave`: the NPC id and its lines, the speaker kind as a pinned
  stable name; the coaching line not stored; `MaxLines` 200 a page). `SaveService` captures the pages on every save (F6, autosave, the end
  of a run, the crash save, the night); `Program.cs` hands a loaded save's pages to `VoxelGame`, which calls `DialogueModel.RestorePages`
  (unknown speaker names skipped). The first talk with an NPC after a load appends its opening to the restored page as the new session's
  greeting (what was opened is not saved). A check run: the earlier session's lines show above the new greeting after a load; the save
  grew by 619 bytes. 7 tests in `DialoguePagesSaveTests`. Scripted runs: only `r20-sleep`, `r27-bread`, `r30-no-classes` differ, by the
  new field in `game.save` and the save's byte counts in the log lines. **Its gate failed** on core fuzz O4, seed `3m67O5Rpuya2`; the
  same seed failed on the code before U08, so the finding went to core M91 and U08 was pushed after M91's gate.
- **U07, the book's hierarchy (2026-11-08, Sonnet 5.5 high; gated at `da52f055` on `feature/ui-issues`, 10453 passed, 3 skipped;
  GitHub issue #7; the mockup "Book Hierarchy Mockup" and D-game-28).** `BookLineKind` (Section, Entry, Meta, Gap, Tiles, Detail) with
  `BookDetailRole`, `BookMark`, `BookStat` and `BookRightButton` in Core; `BookPages` builds every page in sections with one entry row each
  and the counts, forms, units, phrases and feedback as `Detail` lines for the right page (`ListFor` drops them, `BlockOf` reads them).
  `UiPalette`: `InkMeta` replaces `InkHint`; `BandMuted` and the three outcome marks, all in `TextPairs`. `BookGeometry`: title 36, rule 72,
  content 80 (28 rows at 1200 x 720, 22 at 800 x 600, one fewer each). `BookLayer` draws by kind: the 32 px title in the ribbon's colour,
  bands, tiles, the accent edge of the selection, the double strike only where D-game-28 allows. The right page's speaker buttons are
  reported by the layer each frame (`BookModel.RightButtons`) and hit-tested in Core; selection and Enter count entries, so Lessons and What
  I said rows are selectable (`ClickVerb` became `ClickRow`). 44 strings in `content/locale/en/ui.json`. Departures from the spec: the
  table header stays 34 px; a lesson's wait text is its row's aside; at 150 % text in a small window a row with a button keeps 40 px for its
  title (as before). Seen: a phrase's "with help" count can be fractional ("0.5", `PhraseProgress.Uses`, half credit; the old counts row
  showed the same). Scripted runs: stdout and digests identical; pictures differ only where the book shows (r04, r05, r16, r20, r21, r23,
  r30). The decision was first written as D-game-27 and renumbered: `feature/german` and `feature/hand-in-speech` took D-game-27 the same day.

- **Menu (issue #34, 2026-11-08, Sonnet 5.5, `feature/menu`).** What was decided, and why.
  - *Esc.* Esc used to let the mouse go. It now opens the menu (which frees the mouse the way every panel does); in a panel it still closes the panel (each panel handles
    Esc itself), with the session's closing card up the first Esc takes the card down and the next opens the menu, and the playtest's thank-you screen still closes the game.
    The menu is the first screen in the `ScreenStack`, so it wins over anything open at the same time; the needs pause (`PlayPause.Menu`, D-game-24) as before. The click on
    Resume does not gather (`WorldInput.HoldClickUntilRelease`). F1 opened the Controls page directly until it was removed at the owner's request on 2026-11-09; the Controls page is reached from the menu only.
  - *One table of controls.* `ControlTable` holds every control (the 55 of the menu's list) with its keys and mouse control; `InputKeys.Defaults`, `KeyBindings`, the dialogue
    panel, the lesson strip, the book, the station, the inventory and crafting panels read their keys from it, and `ControlsListing` makes the controls page from it
    (the descriptions are `ui.control.<id>`, the key names `key.<GameKey>`, both checked by the locale check). The old F8 settings panel (N09; F8 was the report key, so it
    was reachable by `--settings` only) and the old F1 help (`game/controls.json`) are retired. **`game/controls.json`, `TipBook.LoadControls`, `GameData.Controls`, `ControlHelp` and the locale's `control.<id>.keys/.text`
    strings are now read by no screen**; they were left in place because removing the file changes game-v1's hash (a re-hash, a re-record of the goldens and the save fixture). Retire them in a content milestone.
  - *Settings and where they live.* All settings are `PlayerSettings` (one table of ranges, steps and defaults, clamped on every set) and ride in the save's settings, so the
    existing path (`SaveService`, autosave, F6, Exit) keeps them: the four volumes (`SoundVolumes`), `textScale`, `quality` (new), `underwaterBlur`, `viewEffectsOff`,
    `mouseSensitivity` (new), `invertY` (new), `fieldOfView` (new), `needsRate`, `relaxedNeeds`. A default is not written, so no save version changed and an older save
    reads the new fields as defaults (the game is unreleased: no migration code was written either way). A launch flag wins over the saved value for the run
    (`PlayerSettings.Resolve`); `--quality` is now optional (null = the save's, else high). The text size defaults to 150, the largest, as the issue asked; a scripted
    `--screenshot` run keeps 100 so the recorded pictures hold. **Consequence for the owner to know:** a settings change is saved only when the game is saved
    (F6, the autosave, Exit) and a new game without `--load` starts from the defaults again; there is no settings file outside the save (the issue said to use the save path).
  - *Not offered, and why.* Window size, speech and microphone (`--size`, `--no-speech`, `--mic-check`) are read when the game starts; the Settings page says so in its last
    section instead of leaving them out silently. The view distance flag (`--view-distance`) is now the menu's Draw distance (see the second pass below).
  - *The Testing section.* Always shown in an ordinary run, hidden in a `--playtest` (its tools would change what the playtest measures: the needs, the sounds, the overlay).
    I chose always-shown over a `--dev` gate because the owner's point is that testing is easier from the menu, and every row is a thin wrapper over a flag or key that
    exists and is off by default; it is under its own heading with a note, and none of it is saved, so it cannot leak into a player's next session. Rows: debug overlay and
    developer notes (F3, `--dev`), needs running (`--needs on|off`), refill all needs (`--set-need`), all sounds but voices off (`--no-sounds`; switching them back on needs a
    run that started with a sound device, since `--no-sounds` and scripted runs open the null output), voices off (`--mute`), camera over the shoulder (F5, `--third-person`),
    save now (F6). The time of day and pausing the meters (beyond "needs running") are not exposed: no runtime switch for them exists, and the issue forbade new systems.
  - *Run-time quality.* `VoxelRenderer.SetPreset` changes the view distance, fog, undergrowth, shading and clouds in a running game by letting every mesh go and rebuilding
    the view nearest first; `FirstPersonCamera.FieldOfView` is now a property (the sky follows it); mouse sensitivity and Invert Y are applied in `WorldInput`.
  - *Tests.* Core: `MenuScreenTests`, `PlayerSettingsTests`, `ControlsListingTests`, `ControlTableTests`; Game: `MenuMetricsTests`, the menu in `UiScaleLayoutTests` at every window size and scale, the launch flags in `VoxelLaunchOptionsTests`.
  - *Second pass: the rest of the flags (Menu-2, 2026-11-08).* Each `LaunchOptions` flag was checked in the code. **Moved into the menu** (all applied at once): the draw distance
    (`--view-distance`; Settings, Graphics; saved as `viewDistance`, 0 = Auto) and, in Testing, the five needs, teleport, beacon, dusk, greyscale, all-nouns-known, tips, typed credit
    and autosave. **Flags added** so every menu setting can be set at launch (and win over the save for the run): `--voice-volume`, `--ui-volume`, `--fov`,
    `--mouse-sensitivity`, `--invert-y`. **Left out, and why:** `--sound-log` (the log file is opened with the mixer at start-up and needs a path), `--session-dir`, `--report-dir` (paths, and
    the session log is open from the start), `--report-kind` (the report panel has its own Bug and Feature buttons), seed, content, scene, locale, load and save paths, strict-save, session and
    skip-to-session, check, playtest, window size, speech models, mic check and every scripted step (start-up only; named in the page's "Needs a restart" notes).
  - *Draw distance and quality.* They are two settings. Quality sets the preset (distance 224/304/400, undergrowth, shading, clouds); the Draw distance slider (Auto, then 48 to 576
    blocks in steps of 16; the world is 384 blocks wide, so 576 reaches its far corner) overrides only the distance, Auto gives it back to the quality. The slider is a plain `SettingSpec` whose lowest value
    shows the word Auto (`MinKey`); saved as `viewDistance`, absent or 0 meaning Auto. `--view-distance` now feeds this setting (so it is snapped to the steps of 16 and capped at 576; it wins over the save's value for the run,
    and a change in the menu replaces it, as for every flag). `VoxelRenderer.SetPreset` keeps the built meshes when only the distance changes (the chunks
    past it go in the next `Remesh`, new ones come in nearest first), and lets them all go only when the undergrowth or the shading changes, which keeps dragging the slider cheap.
  - *Run-time switches that needed a thin hook.* **Dusk**: `VoxelRenderer.SetDusk` (clear colour, fog, mesh options, every mesh released), `SkyRenderer.SetDusk` (the dome rebuilt), `ArmPresenter.Dusk`,
    `AmbientSound.Dusk`; the lantern glow is in the mesh, hence the re-mesh. **Greyscale** and **all nouns known**: `GreyscaleWorld.Enabled` and `.AssumeAllKnown` are now settable; turning greyscale on takes the
    words known then as not new (no burst of toasts), turning it off hands the renderer an empty grey set. **All nouns known is view-only:** `--assume-known` writes full credit into `WordProgress`
    (and so into a save), so the menu does not use it; the toggle only empties the grey set and the book's greyscale icons, and the learner model is untouched (`GreyscaleTests`). **Typed credit**:
    `GuideSession.SetCredit` (and `ProcedureRunner.SetCredit`); the rule is not saved. **Autosave**: `AutosaveController.Enabled` (the controller now always exists; `--no-autosave` starts it
    off; the crash report says "off" while it is). **Teleport** shares `GroundFinder.StandingAt` with `--teleport`. **Beacon**: the same `Beacon.SetPoint`/`Clear`; "off" clears it, and the session's
    guide arrow, which hangs on the beacon, is dismissed as when the player arrives.
  - *Rows and layout.* Rows gained a `Subheading` kind (not selectable) and three factories (`Slider`, `Picker` over names, `Switch` with its own on/off words); `TestingHooks` is now an
    initializer record whose optional hooks leave their rows out. The Testing section is grouped (Needs, World and view, Teleport, Sound, Scoring, Files), and the page, about 55 rows, scrolls
    (`UiScaleLayoutTests.TheWholeSettingsPage...` measures every label, note and value of the full page at each window size and text scale).
  - *Tests (Menu-2).* Core: `TestingRowsTests`, `PlayerSettingsTests` (draw distance, the new flags over the save), `AutosaveControllerTests`, `TypedCreditSettingTests`, `GroundFinderTests`; Game:
    `GreyscaleTests` (runtime switch, all-known view), `VoxelLaunchOptionsTests`, `SoundLaunchOptionsTests`, `UiScaleLayoutTests`.
- **E01, the clock in Core (2026-11-10, Sonnet 5.5 medium; gated at `1a5a9a07` on `feature/weather`, 10764 passed, 3 skipped; the E series,
  `docs/game/weather-plan.md`, D-game-31).** `Atmosphere/`: `DayData` (`game/day.json`: a 2400 s cycle, dawn 4, day 6, dusk 20, night 22, start 8,
  wake 7), `DayClock`, `DayPhase`. The time of day is a function of the simulation's tick plus a saved offset (`(start + tick + offset) mod cycle`,
  integer ticks), so nothing is accumulated and the default state adds nothing to the state digest: every digest, fixture and golden is as it was, and
  the save version stays 7 (`systems.atmosphere` holds the offset and a held hour, written only when not the default).
  - *A sleep wakes in the morning.* `VoxelSession.ApplyNight` calls `Simulation.WakeUp()`, for a night and a collapse; stored time, `Day` and `Sitting`
    do not move. Two tests changed on purpose: `SleepTests.LoadOf` wakes the loaded game too (a sleep is a load plus the night), and
    `NightTests.ThePlayerWakesWhereTheyFell` now shows the collapse moves the digest by the clock alone.
  - *The event.* `day_phase` (detail `dawn`, `day`, `dusk`, `night`), once per boundary; a wake, a hold and a load raise none. No content waits on it yet.
  - *A held clock* (`FreezeClock`, for E03's `--time`) stays held through a sleep. A bundle with no `day.json` does not load, as with `needs.json`.
  - *A core fuzz failure seen once, not from this change:* the agent's full run failed `PronunciationFuzzTests.SpokenPhrases_ScorePerfectly_OrYieldExactlyTheInjectedPredictedError`
    on "oh hundan" (a silent h; `CsCheck_Seed=9MOxzRBVGLK4`); the gate's run drew other seeds and passed. It looks like M86's family (O9's silent h),
    which is open; that is not verified.
- **E04, weather in Core (2026-11-10, Sonnet 5.5 medium; gated at `0d73dba9` on `feature/weather`, 10837 passed, 3 skipped).** `Atmosphere/`:
  `WeatherChannels` (cloud cover, sunlight, fog, wind, a precipitation kind and its intensity), `WeatherKind` and `WeatherData`
  (`game/weather.json`: `sunny`, `cloudy`, `rain`; `start` sunny; a 45 s transition), `WeatherSystem`, `AtmosphereSnapshot` and `AtmosphereModel`.
  - *Kinds are data.* No file under `src/` names a kind's id outside `WeatherData.Default` (`NoWeatherKindIdsInSourceTests`), and a fourth kind
    (`mist`, with a drizzle) defined only in a test's data runs through the system and the snapshot.
  - *The sequence.* A spell's next kind and length come from `WorldRng` keyed by the world seed, a pass name and the spell counter; a new spell
    starts at the tick it is drawn, so a game restored long after a spell's end changes once. `sunny` goes only to `cloudy`, so rain never
    follows sun directly. `WakeUp()` (a night, a collapse) also rolls the morning by the morning weights (6, 3, 1) as a cut.
  - *Digest and save.* In its first spell the weather adds nothing to the digest and is not written, so new games' digests, both fixtures and every
    golden are as they were, and the save version stays 7. `systems.atmosphere` gains an optional `weather` field. Any `WakeUp` moves the digest
    from then on (the morning counter).
  - *Events.* `weather_changed` (detail: the kind's id), once per change; a change made by a host action between steps (`WakeUp`, `ForceWeather`)
    is raised at the next step. `Force` is a cut and holds through a sleep; `Release` keeps the kind and draws a new spell.
- **E02, drawing the cycle (2026-11-10, Sonnet 5.5 high; gated at `920233f9` on `feature/weather`, 10925 passed, 3 skipped).** The sky, the fog
  and the world's light follow the day clock. `Graphics/Sky/`: `SkyLookInput`, `SkyLook` (a pure function), `SkyKeyframe` (day and twilight reuse
  `SkyPalette`'s two sets, a new night; dawn mirrors dusk), `SkyArc` (the sun rises in the east at 5, is highest at 13 and sets in the west at 21;
  the moon from 18 to 6); `SkyRenderer` draws from the look (the dome coloured again in place, 150 hashed stars, a square moon).
  `Graphics/World/`: `LightBand`, `LightBands`, `VoxelRenderer.SetAtmosphere` in place of `SetDusk`.
  - *The check the design rests on holds:* `DiffuseColor` tints the opaque pass (`AlphaTestEffect`) and the translucent pass (`BasicEffect`).
  - *Light bands.* A mesh bakes one of three bands; a change of band marks meshes stale, and they are rebuilt in view and nearest first within the
    mesh budget while the old mesh stays. Chunks are drawn grouped by band with a tint of the look's light over the band's baked light. The band
    follows the daylight as well as the phase (the Dusk band only for daylight 0.12 to 0.85), which keeps the tint within 0.4 to 1.6; bands
    change at about 4.24, 5.7, 20.3 and 21.76 h. A full change takes 6 to 7 s on the low preset (about 1300 meshes) and 14 to 15 s on the default
    (about 1760), worst frame 21 ms; the steady cost is 0.1 to 0.2 ms a frame.
  - *What else now takes the light:* plants, water, bushes, fences, doors, piles and torch sticks baked no sun multiplier before (only cubes did)
    and now bake the band's, so at dusk they dim as the blocks do; at the Day band every vertex equals the old one (tested), and the default run's
    camp view is pixel-identical to the build before. Lantern glass and torch flames are a self-lit mesh (`ChunkMeshes.LitMesh`) drawn with no
    tint. Under water the water's colour and fog are dimmed by the light, so a night dive is dark.
  - *`--time <hour>`* holds the clock (`FreezeClock`); `--dusk` and the menu's Dusk row hold hour 21. A held clock is part of the state, so a save
    written in such a run loads held. No scripted run pins a digest or an event log of a `--dusk` run.
  - *Not fixed (E02a):* the lanterns' glow on nearby faces is baked and scaled by the band's tint, so it steps at a band's edge (the lantern
    area's mean red 136 against 88 across the Night and Dusk edge) and shows as a patchwork round lanterns while a band change runs. The fix is
    the glow as its own additive mesh with a continuous strength.
  - *Known limits:* the faces keep their fixed north-west sun direction, so the drawn sun and the shading agree only near 10:20 and 15:40; held
    `--dusk` now has the sun on the western horizon; under-water screenshots are written with alpha near 0.5 (older than this change;
    `ScreenshotWriter` could force 255).
- **E07, the NPCs' answer (2026-11-10, Sonnet 5.5 medium; gated at `84033e02` on `feature/weather`, 10936 passed, 3 skipped).** Asked «¿Qué tiempo
  hace?», each of the seven NPCs answers with the weather the world has: «Hoy hace sol.» (the existing `<npc>_sun`), «Hoy está nublado.»
  (`_cloudy`), «Hoy llueve.» (`_rain`) and, on a clear night, «Hace buen tiempo.» (`_fair`). The three new sentences were fixed by the orchestrator;
  the A2 lint, the level check and the grammar check raised nothing. 42 clips recorded (21 lines, normal and slow); none has been listened to.
  - *The mechanism, with no core change.* An NPC's file lists the intents it answers by the weather (`weatherAnswers: ["ask_weather"]`). Its agent
    keeps the one `ask_weather` transition per state and gets one transition per key on a host event that is never fired (`baker.cloudy`), which
    names the pool, as V29's `<npc>.weather` does (the lint's `reach.pool` wants every pool named by a transition). The session passes the
    snapshot's `say` key into the turn (`GuideScene.WeatherKey`), and `NpcTurnRules.Compose` swaps the reply for that key's pool
    (`WeatherReplyOf`), drawn by the same seeded pick. With no key or no pool the transition's «Hoy hace sol.» stands; `Vocaterra.Host` has no
    weather and still says it.
  - *The data.* `weather.json`'s kinds carry `say` (`sunny`: `sun` by day, `fair` at night; `cloudy`; `rain`). The validator requires a `say` on
    every kind and a pool for every key at every NPC that has `weatherAnswers`, so a kind added later cannot ship without its line. No file in
    `src/` names a kind or a key; a fourth kind defined only in a test's bundle is answered with no code change (`WeatherAnswerBundleTests`).
  - *Unchanged:* the reply to the learner's own statement (`state_weather`).
  - *Not run:* the answer in the running game, since no option held the weather when E07 ran (`--weather` is E05's); the session tests stand in.
  - *A core fuzz counter seen one under its minimum, once:* E07's own full run failed `PipelineFuzzTests.OpenFallback_LeavesATrustedFirstReadingAlone_AndOtherwiseKeepsTheBetterOfTwoReadings`
    with `fallback:second-chosen` at 4 against a minimum of 5 in 300 draws (no seed kept); it passed alone and in the gate. Its generator draws
    prompts and transcripts, which E07 did not change, so this looks like a thin margin in the core's test and not an effect of the new pools;
    that was read from the test, not measured.
- **E05, sky and light by weather (2026-11-10, Sonnet 5.5 medium; gated at `c74ce223` on `feature/weather`, 10978 passed, 3 skipped).** The sky,
  the clouds, the fog and the world's light read the snapshot's channels. `Graphics/Sky/SkyWeather` (pure functions of the channels: overcast,
  gloom, the sun's, moon's and stars' visibility, the grey, the fog's reach), `SkyLookInput.At(snapshot)`, `CloudField.Generate(..., cover)`,
  `VoxelRenderer.FogEndFor(viewDistance, fog)`, and the launch flag `--weather <id>` (checked against the loaded bundle's ids in `Program.cs`).
  - *The first kind is today's look exactly:* at fair values every function returns its input; the look equals E02's at every hour (tested), and
    the default run's camp view is pixel-identical to the build before. No existing test changed.
  - *By weather:* the dome greys and darkens (more at night; a covered night has no blue glow, a covered dusk loses its amber); the sun, the moon
    and the stars fade to nothing at full cover; the clouds' colours darken; the sun's light is multiplied by the sunlight channel through E02's
    tint, so weather rebuilds no mesh (the tint is 0.25 to 0.74 at the data's lowest sunlight, never above E02's top); the fog is complete at a
    third of the view distance at full fog. Every value is continuous along a blend between two kinds (tested in 450 steps at six hours).
  - *Clouds:* a higher cover only adds clouds, and a cloud near the threshold fades in by alpha. Full cover is 467 boxes (14 010 vertices, 5 850
    at the fair cover) at no measurable frame time.
  - *Weak:* a full cover is still scattered slabs over a grey dome, not a ceiling (one cloud per 96-block cell); the overcast reads through the
    dome and the fog. The sun's colour is not desaturated under cover. The baked lantern glow is scaled by the weather's tint too (E02a).
- **E02a, the lanterns' glow as its own layer (2026-11-10, Sonnet 5.5 high; gated at `89ee19fb` on `feature/weather`, 10993 passed, 3 skipped).**
  The fix of E02's open defect. The base meshes bake no glow in any band; `ChunkMeshes.GlowMesh` holds, for every cube face a lantern or post
  torch reaches, the opaque quad itself with the reach as its vertex colour, and `VoxelRenderer.DrawGlow` draws it once after the opaque and
  plant passes: additive, depth read, the same `AlphaTestEffect`, black fog, `DiffuseColor` the amber times the look's `LanternStrength` (0.5 by
  day, 1 at dusk and night, smooth between; no band and no weather in it). `Graphics/World/LanternGlow`.
  - *No step:* across the Night and Dusk edge the lit wall's mean red moved 128.6 to 89.7 before (30 percent down while the sun rose 15) and
    108.9 to 117.7 after; across the Dusk and Day edge 189.0 to 162.6 before and 177.2 to 177.2 after. A test walks a whole cycle tick by tick.
    Rain no longer dims the glow (the wall's red at night in the heaviest kind: 51.2 before, 80.2 after, 98.5 in clear weather).
  - *The look changed a little:* an additive pass cannot cool the lit face, so the amber moved from (0.55, 0.30, 0.08) to (0.55, 0.27, 0.02);
    midnight is within 4 of 255 of the old colour, noon and dusk are about 5 percent brighter beside a lantern. The default camp view is
    pixel-identical except the far village's lanterns.
  - *Cost:* 13 380 vertices (0.4 percent of the world's), no measurable frame time.
  - *Not checked:* that identical-vertex draws match bit for bit under `LessEqual` on a real GPU (it holds on software GL; a small depth bias on
    the pass is the fix if a GPU speckles); the glow under water. Fences, doors, undergrowth and water take no glow, as before.
  - *Seen by the orchestrator in its night screenshot in the heaviest kind, not from this change:* the cloud slabs stay light grey against a
    near-black covered sky (E05's cloud colours at night under cover want a darker floor).
- **E03, sound and switches (2026-11-10, Haiku 5.5; gated at `ac7facdd` on `feature/weather`, 11030 passed, 3 skipped).** The ambient sound follows
  the time of day, and the clock and the weather have their testing switches.
  - *Sound.* `AmbientBeds.At` takes the atmosphere's snapshot in place of the dusk flag: the birds' weight is multiplied by the daylight, the
    insects' by one minus it. `AmbientSound.Dusk` and `SoundFrontend.SetDusk` are gone; `SoundTickObserver` passes `sim.Atmosphere`. Nothing in
    Sound writes to the simulation. No weather channel is used yet (E06).
  - *Menu.* The Dusk lighting row became "Time of day" (a slider: Running, then 0:00 to 23:00) and "Weather" (a picker: Running, then the loaded
    data's ids). `TestingHooks` has `TimeHeld`, `SetTimeHeld`, `WeatherHeld`, `SetWeatherHeld` and `WeatherIds`. The rows show the simulation's
    state, so a `--time` or `--weather` launch shows as held. The slider shows whole hours (a hold at 7.5 reads 7:00).
  - *F3.* One line: the hour, the phase, "held"; the weather's kind, the previous kind and the blend during a transition, "held".
  - *Scripted steps.* `--set-time <hour>` and `--set-time run`, `--set-weather <id>` and `--set-weather run`; an unknown id is refused at launch
    once the data is loaded (`LaunchOptions.CheckWeatherTargets`). `--dusk` still holds hour 21.
  - *The merge.* E03 and E05 both added a weather check and usage lines at the same places (`Program.cs`, `LaunchOptions.cs`, `running.md`); a
    second Haiku run merged `feature/weather` into the branch keeping both (`CheckWeatherTargets` for the steps, `CheckWeather` for the flag).
  - *Open:* `TestingHooks`' comment says test aids are not kept in saves, but a held clock or weather is simulation state and is saved, as with
    `--time`. The comment is to change at the close-out unless the owner wants held values dropped on save.
  - *Process:* two finished agents left endless shell loops waiting on `pgrep -f "scripts/test.sh"` (which matches the loop itself), although
    the brief forbids them; the orchestrator stopped them. The series' shared brief already says so; the next briefs repeat it in the prompt.
- **E06, rain (2026-11-10, Sonnet 5.5 high; gated at `09e83885` on `feature/weather`, 11089 passed, 3 skipped).** The precipitation of the
  snapshot is drawn and heard. `Graphics/Weather/`: `PrecipitationField` (a wrapping box of 36 x 24 blocks round the camera, drops by
  `PresentationRng`, leaning with the wind, the number alive scaling with the intensity), `ColumnCover` (`VoxelGrid.HighestBlock` per column,
  cached by chunk versions: no rain under a roof, a tree or an overhang), `PrecipitationStyles` (one row per precipitation kind; a test over
  `weather.json` requires a row for each), `PrecipitationRenderer` (camera-facing quads from one reused buffer, after the water pass, fogged,
  lit by the look, off under water). `QualityPreset.RainDrops` 2200, 3400, 5400.
  - *Sound.* A synthesised `rain` bed (gain 0.2, the lowest bed: about 9 dB under an NPC's voice before the duck, by measurement of the
    files, not by ear), a quarter of its weight under cover (`Sound/ListenerShelter`, `Voxel/OverheadCover`); the wind rises with the wind
    channel above 0.25, so the first kind sounds as before; the birds are multiplied by one minus the intensity. Sound writes nothing to the
    simulation.
  - *Cost.* 0.4 to 1.1 ms a frame on a real GPU by preset; under software GL only the low preset is usable, as before. The default run's camp
    view is pixel-identical to the build before.
  - *Known:* on flat open ground the rain looks sparse (the box is 36 blocks wide; farther rain is left to the fog); the wind has one fixed
    heading; drops step at 60 Hz; no splashes, puddles or thunder (out of scope).
- **E08, the close-out (2026-11-11, Haiku 5.5; gated at `c4c55776` on `feature/weather`, 11094 passed, 3 skipped).** Relaunched after
  the stop of 2026-11-10, on the branch with `main` (PR #63, borderless full screen) merged in at `920f4144`. The documents: the series in
  `docs/game/architecture.md` (the stopped agent's lines checked and two corrected: `SkyLook` takes a `SkyLookInput`, the world's light is
  `VoxelRenderer.SetAtmosphere`); "Adding a weather kind" in `content/README.md`; `saves.md` and `sound-and-display.md` each say a thing once;
  `running.md` gathers the switches in "Day, night and weather" (its Testing paragraph wrongly said a held clock or weather is not saved).
  - *Changed on purpose.* Under cover at night a cloud's three colours move up to 0.9 of the way to the dome's middle colour
    (`SkyWeather.CloudFollow`, `CloudColour`, worked in full precision and rounded once), so an overcast night has dark clouds, not light
    grey slabs; by day and in the first kind nothing changes, and E05's equality and continuity tests pass untouched; one new test bounds
    the cloud top at 1.5 times the dome's middle. `TestingHooks`' comment says the held hour and weather are saved; no behaviour changed.
  - *The tour.* The camp in the three kinds at 5, 13, 21 and 0; the village in rain at 13 and 0; a view from inside a house; the
    `--set-time` and `--set-weather` steps mid-run; a default run of 300 frames on a sunny morning (08:03 at tick 300). The smith's replies
    in the running game: «Hoy hace sol.», «Hoy está nublado.», «Hoy llueve.» and, at 23 in the first kind, «Hace buen tiempo.», as E07 meant.
  - *Known, not fixed:* `PrecipitationStyles`' comment calls the table the one place a precipitation's id is written, but
    `AmbientBeds.Rain` also names `rain` (a test allows it). The view from under a roof was taken from inside a house; the rain outside the
    door was not in that frame, so it neither confirms nor refutes the cover at an open eave (E06's awning picture did). No scripted run of
    `scripts/scripted-runs.sh` pins the hour or the weather yet.
- **E09, a Weather volume slider (2026-11-11, Haiku 5.5; gated at `dc34f897` on `feature/weather`, 11108 passed, 3 skipped).** The
  owner, after playing: the rain was on the Ambient slider with the birds and the wind. `SettingId.WeatherVolume` (0 to 100, default 60,
  "Weather volume", after Ambient in the menu), `SoundVolumes.Weather` in `settings.sound.weather`, `--weather-volume`. The mixer has a
  `SoundCategory.Weather` next to Ambient in `SoundMixer.Gain`, so the duck under a voice and the silence while recording are one rule;
  `PushBeds` gives each bed its category's gain by `AmbientBeds.IsWeather` (the rain only; the wind stays on Ambient, as it comes mostly
  from height). At the defaults the rain's level is unchanged (a test pins it).
  - *Changed on purpose:* `MenuScreenTests` (two tests: the Quality row is one Down further) and one `RainBedTests` test (its volumes now
    set Weather, the rain's own).
- **E10, the insects without the ringing (2026-11-11, Sonnet 5.5 medium; gated at `4d5248c1` on `feature/weather`, 11111 passed, 3
  skipped).** The owner heard "a high pitched constant ringing" heading down the path to the guide at dusk. The cause: `AmbientLoops.Insects`
  was two steady sines (4700 and 3900 Hz, pulsed at 17 and 23 Hz without rest), heard only with `--dusk` until E03 tied the insects to the
  daylight (`lowland x (1 - daylight)`), so every dawn, dusk and night and loudest in the valley; a scripted run at 21 showed the bed rising
  to 0.5 on that path. Now six crickets (carriers 2.85 to 4.15 kHz, levels 1.0 to 0.45), chirps of three or four soft pulses one to 1.6 times
  a second with jittered rhythms, silence between, a faint low-passed air under them. `InsectsBedTests`: at least 40 percent of 20 ms
  windows quiet and no 50 Hz band above a third of the 2 to 6 kHz energy; both failed on the old loop (49 of 500 windows quiet; 62 percent
  at 4674 Hz).
  - *Changed on purpose:* the new loop's RMS is 3.8 dB under the old one's, so `AmbientBeds.Gain(Insects)` went from 0.3 to 0.46 to keep the
    bed's level (within 0.1 dB). If the owner finds the crickets too present, the old gain is one number.
  - *Process:* the agent waited on the suite in shell loops against the brief; nothing was left running.
- **E11, a gradual day (2026-11-11, Sonnet 5.5 high; gated at `b4796d07` on `feature/weather`, 11122 passed, 3 skipped).** The owner:
  "there is no difference at all between 6am -> 8pm, its only dusk and night". The cause: `SkyLook` blended three keyframes by the phase
  and the daylight only, so the Day phase (6 to 20) was a flat noon and the Night phase a flat night, though the sun's arc moved. Now
  `SkyBlend` holds five weights: the day side splits into a new `Golden` keyframe (a low sun; light (1.0, 0.9, 0.76), lanterns 0.6) and
  the noon's (`Day`, unchanged) by a smoothstep of the sun's elevation from 10 to 42 degrees; the night side splits into `Night` (now the
  blue hour) and a new `DeepNight` (darker, less blue; light (0.21, 0.26, 0.40)) by a smoothstep of the sun's depth from 18 to 56 degrees.
  `DayClock.DaylightAt` eases across dawn and dusk (a smoothstep, still 0.5 half way). Weather composes after the mix as before.
  The orchestrator's pictures (camp, sunny, 15 hours, before and after; session scratchpad, not kept): before, 6 to 20 are one picture;
  after, 6 to 8 are warm with a peach horizon, 10 to 16 are the noon unchanged, 18 to 20 warm again into the dusk; 5 and 21 (the
  middles of dawn and dusk) are unchanged; 22 is the blue hour, 0 to 2 the deepest (the same picture: the sun stays more than 56 degrees
  under), 3:30 a little lighter.
  - *Changed on purpose:* `SkyLookTests`' minute-to-minute bound went from 3 to 4 of 255 (the eased daylight is 1.5 times the straight
    pace at its steepest); `SkyWeatherLookTests`' clear-night blue margin from 40 to 30 (the deep night is less blue by design) and the
    measured tint range (0.499 to 1.455, was 0.507 to 1.480); `LightBandsTests` and `LanternGlowTests`' band-edge hours (4.43, 5.51,
    20.49, 21.57, were 4.24, 5.7, 20.3, 21.76): the thresholds (0.12, 0.85) are the same, the eased daylight crosses them nearer the
    middle of dawn and dusk.
  - *Not fixed:* 2:00 is as dark as midnight (the plateau of the deep night is wide; the owner, 2026-11-11: "2am is fine for my
    testing", so it stays); the world's light changes less than the sky by day
    (the Golden light is 0.9 and 0.76 in green and blue; the owner, 2026-11-11: fine, so it stays); the faces keep a fixed sun direction (out of scope, as before).
  - *Process:* the agent's report never reached the orchestrator (its session ended after the commit); the gate and the pictures were run
    by the next session.
- **The Y series' first two milestones (the settlement plan's section 8; 2026-11-10, on `feature/settlement`).**
  - *Y00, the brief and the probes* (documents only). Its measurements are [the settlement plan](settlement-plan.md) section 9: the inn is a
    9 x 7 house at the village's dx -16, dz 8 with a stamp for its inside; the plot is 10 x 10 on ground that varies by at most one block, and
    two meadows cleared of trees each take three such plots on four seeds; the price is 10 coins (the two paying orders give 6). **The
    fisher's lesson counts the houses** («una tienda, una panadería y tres casas»), so Y04 moves `house3` instead of dropping it. The core
    reads «Quiero una habitación, por favor.», «¿Hay una habitación?», «Quiero un terreno, por favor.» and «¿Cuánto cuesta el terreno?»
    today; it does not read «¿Tiene una habitación?» as a question (`state_have`), «Quiero dormir aquí.» or «Quiero este terreno.», and it
    loses the verb of «Quiero comprar un terreno.» (the plan's section 9.4; none blocks the slice).
  - *Y01, sleep places.* `needs.json` lists the places the player sleeps at (`sleepPlaces`; one for now, the mountain fire) and
    `death.wakeAt`, read by nothing before, names the one the player wakes at. `Session/SleepPlaces` answers whether a place is usable (a
    fire while a lit ring stands at it, read from the world; a bed when its access is met), which one the player stands at and where the
    arrow goes; sleeping, the E prompt, the closing card, the arrow and the waking after a death ask it and no longer read
    `firering.player` or the "fire lit" latch. One `FireRings` is shared by the session and the simulation and has a `Rescan()`. **One
    intended change:** the closing card's Enter sleeps only at a usable place (it slept wherever the player stood). Gate: 10,714 tests
    passed, 3 skipped, the content gate, the grammar check and the licence scan clean; `r26-death` wakes at the same cell (152, 73, 106);
    with the skip aid `--sleep` moves play session 2 to 3 to 4.
  - **Found while checking Y01: `r20-sleep` and `r30-no-classes` no longer reach a sleep, on `main` too.** Their camp steps craft the torch
    from the wood the checklist is counting, the wood step falls back to 3 of 5 (the bag is counted since issue #32), the checklist never
    completes, no spare torch is given, `--place antorcha@153,74,105` is refused and `--sleep` answers "the player's own fire is not lit".
    The two captures were the same before and after Y01 because both stop there. No scripted run exercises a sleep until Y08 captures
    these runs again for the new opening; until then the sleep is covered by `SleepTests`, `SleepPlacesTests` and the skip aid.
- **Y02, save version 8 and the sleep entry (2026-11-10, on `feature/settlement`; D-game-32 (d)).** The save's version is 8 and nothing
  older loads: «The save is format version 7; the oldest this game loads is 8 (it writes 8), and older saves are not migrated.» The code
  that only served older versions went with it (the objective keys before version 5, `LearnerWords.FromVersion2` with `Uncount` and
  `Repoint`, `LessonRunner.SplitIntroduction`); the defaults of optional fields stay. `systems.sleep` is optional and written only when
  something is set: the lodging flag (`VoxelSession.LodgingGiven`, which Y05 sets), the last place slept (its id, and its cell for a place
  made in play) and the places made in play. **The last place is written after `RestoreParts` inside `SaveGame.Sleep`** (`NoteSleptAt`),
  because a sleep restores the save taken just before it; a sleep at no place (the `--sleep` aid away from one) and a collapse leave it
  as it was. A death wakes at the last place while `SleepPlaces` still has it, otherwise at `death.wakeAt`. A cross-bundle load keeps the
  entry and lets go of a place outside the new grid and of a last place the new bundle no longer has. **One fixture:**
  `Fixtures/save-v8.json`, a recorded run of the current game (the command is in [saves](saves.md)), replaces `save-v1.json` and
  `save-v4.json`, which were saves of old code that could not be made again. Gate: 10,719 tests passed, 3 skipped. Checked on the merged
  build: a sleep at the fire with the skip aid writes `"sleep": {"last": {"id": "camp.fire"}}`, the save loads with it, and a version 7
  save is refused with the line above. Not fixed: the console's sleep line says "at the fire" wherever the player slept (Y08's strings).
- **Y03, the bed and bedroll blocks (2026-11-10, on `feature/settlement`).** `Bed` (52) and `Bedroll` (53) follow `PostTorch`: not
  solid, not decor (the crosshair's ray stops on them and nothing is placed into their cell), never gathered. Both are drawn with the pile
  shape, whose height is now per block (`ChunkMesher.PileHeight`: the bed 0.5, the bedroll 0.3, the goods 0.42). **The atlas was full**
  (96 colour cells for 97 kinds): `ColourRows` went from 12 to 13. A cell that holds a bed is not free ground to wake on. The shipped
  scene has neither block, so its digest and the goldens did not move; `VillageTests`' check of the kinds in the village leaves the two
  out until Y04 places a bed. Gate: 10,734 tests passed, 3 skipped. **How they look** (`artifacts/y03/` in the feature branch's
  worktree): the bed reads as a low red box with a faint pillow, the bedroll as a flat striped mat; Y04 improves the bed where the
  guest room shows it, the bedroll waits for Y12.
- **Y04, the inn building and the meadows (2026-11-11, on `feature/settlement`).** The inn is a 9 x 7 `house` at the village's dx -16,
  dz 8 (`name` `inn`, label `posada`) with the stamp `inn_rooms` for its inside: a counter, a partition with a door gap, two beds and
  eight window gaps; the points `bed.inn` (278, 231) and `npc.innkeeper` (282, 227), the lamp `lamp.inn`. **The counter is a row of
  `crate`:** a `table` in reach is a workbench and opened the crafting panel inside the inn, and a `stall` draws the market's awning; a
  player can still step up onto the crate into the keeper's 2 x 2 room (a scene edit for Y08 if it matters). **`house3` moved** to dx 9,
  dz 13 (three `casa` houses stay, so the fisher's line holds). The meadows are the sites `meadow.north` (270, 180) and `meadow.south`
  (264, 258), cleared by `trees.clearings` at radius 22 (1,959 trees became 1,906); no trunk or leaves within 20 blocks on seeds 42, 7,
  1234 and 2025. The bed is drawn with a mattress 0.5 high and a planks headboard against the nearest wall (`ChunkMesher.AddBed`). The
  sleep place `inn.bed` has the access `lodging`, so nobody can use it before Y05. `posada` is in the lexicon and in the world words of
  `cefr/a1.txt` (D-game-32 (e)'s note). The scene's digest, `VillageTests`' structure digest and `Fixtures/save-v8.json` were recorded
  again; the goldens did not move. Gate: the first run failed only on the core's fuzz coverage floor (`OpenFallback…`, 4 of 5; the core's
  findings), the second passed with 10,749 tests, 3 skipped. Checked on the merged build: `--teleport 280,221 --walk-to 279,230` walks from
  the road through the door into the guest room, where the bed reads as a bed with its headboard; «¿Dónde está la posada?» at the villager
  logs `place_asked (inn)` and sets the beacon at 280, 37, 229. `--teleport` lands on a roof at a building and `--walk-to` stops about half
  a block short, so interior screenshots need a walk from the road.
- **Y05, lodging (2026-11-11, on `feature/settlement`).** The host-event kind `grant_lodging` (no fields) sets
  `VoxelSession.LodgingGiven` through the new `GrantLodging()`; a second grant does nothing. The world event `lodging_granted` is raised
  once, is in `WorldEvents.All` (so a tip or an objective can name it) and is an autosave reason ("lodging granted"). Y02's
  `systems.sleep` kept the flag across a sleep, a file load and a migration with no change. **A locked bed** (access not met) shows
  "This bed is the inn's: ask for a room first" (`ui.sleepBedLocked`), and E, the card and the scripts' `--sleep` do nothing there
  (`SleepNow` refuses: without it `--sleep` slept from the locked bed whenever the mountain fire was lit). The dev aid `--lodging`
  (with `--dev`) gives lodging at start. game-v1 has no `grant_lodging` row yet (Y06). Gate: 10,759 tests passed, 3 skipped.
  Checked on the merged build: `--dev --lodging --skip-to-session 2 --walk-to 278,231 --sleep` sleeps in the bed and saves
  `{lodgingGiven: true, last: {id: "inn.bed"}}`; without `--lodging` the bed refuses. **Bug found: after a night in the bed, a death
  woke the player at (278, 38, 233), outside the inn's south wall, where the bed's prompt also showed.** The wake search and the "at the
  place" radius count straight distance through walls; Y05a is registered to fix both. A test of the session's effects reaches the
  protected `ApplyHostEvents` by reflection; Y06's real row lets a test go through a talk turn instead.
- **Y05a, indoor sleep places (2026-11-11, on `feature/settlement`).** The fix for the bug found checking Y05. "At the place"
  (`SleepPlaces.IsAt`, behind `UsableAt` and `LockedBedAt`) is the radius and height test and then a bounded walk
  (`Session/SleepWalk`, `VoxelWalker.FindPath`'s step rules) from the place's cell within `radius + 3` steps, so a wall says no; the
  death's wake cell is searched first among the cells a 12-step walk reaches, in the same 2-to-5 band, and falls back to the straight
  search. A place with no standing room in its column keeps the old tests. The walk runs only for a place that passes the radius test
  (at most 5 steps at a bed, 8 at a fire). Gate: 10,763 tests passed, 3 skipped. Checked on the merged build: the death after a night
  in the inn's bed wakes at (280, 38, 231), inside the guest room; outside the south wall no sleep prompt shows. A fire in the open is
  unchanged (`r26-death` wakes at 152, 73, 106). The step bounds are constants in code, not in `needs.json`.
- **Y06, the innkeeper (2026-11-12, on `feature/settlement`).** Rosa, «Posadera», gives the room (report
  `.claude/briefs/y06-report.md` on the branch). The first agent stopped when its session was cleared; its uncommitted content was
  committed as WIP and a second agent finished from the same brief. Every learner line reads at `inn-offer` with no wrong reading;
  «Quiero dormir aquí» and «¿Puedo dormir aquí?» stay unread (Y00's gaps). The roster's tests ask every NPC for weather, wellbeing
  and "understood" replies, which the brief did not list; she has them. `patience` counts every line at the prompt (a deny or a
  greeting too), so «No, gracias» and one more line give the room; kept (nobody locked out), for the owner. A new fuzz flake met
  the agent once in three runs (core findings, the last entry). Gate: 10,797 tests passed, 3 skipped. Checked on the merged build:
  «sí» at her counter, `innkeeper.room`, `lodging_granted`, a sleep in the bed, `systems.sleep` = lodging given, last `inn.bed`.
- **Y06m, `origin/main` (the weather series, PR #64) merged into the settlement series (2026-11-12, on `Y06m-merge-main`).** One merge commit; the save
  stays version 8 (oldest readable 8) and `SystemsSave` carries `Sleep` then `Atmosphere`. A sleep at any usable place, the inn's bed included,
  wakes in the morning by main's clock (`SaveGame.Sleep` restores the parts, which brings back the atmosphere, then notes the place slept at, then
  `ApplyNight` calls `Simulation.WakeUp()`), so `systems.sleep.last` is still written after the restore; a death wakes at the last sleep place
  (inside the guest room when that was the bed), and a death is not a night, so it does not move the clock. `ChunkMesher`: the bed's mesh takes the
  sun tint like every opaque block. The innkeeper gained main's E07 `weatherAnswers` (`innkeeper_cloudy`, `_rain`, `_fair`, the baker's three lines,
  six speech files in her voice). Gate: 11,221 passed, 3 skipped with models; 11,174 passed, 50 skipped without.
  - *Changed on purpose:* `AtmosphereSaveTests` and `WeatherSaveTests` read `save-v8.json` (the version 1 and 4 fixtures are gone) and expect version 8;
    `AtmosphereSimulationTests` re-pinned its two world digests (the route's world holds the inn now; the clock still adds nothing, as the version 8
    fixture's strict load shows); `SpeechLinesTests` 396 pools and the innkeeper's 19; the identity baseline gained three lines
    (`dialogue:innkeeper_cloudy.1`, `_fair.1`, `_rain.1`); the grammar cache is the union of both sides' entries, pruned.
  - *Scripted runs (all 28 run on `origin/main` and on the merge, same work folder):* the only differences are the settlement's own (the scene digest and tree count,
    the face count, speech 759 lines to 809, save version 7 to 8, pictures with the inn and the new meadows in view, the world digests). `r26-death` wakes at 152, 73, 106 on both,
    with the same `systems.atmosphere`. `r10-playtest` exits 2 on both. Nothing was re-baselined.
- **Y09, land rules (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y09-report.md` on the branch; the as-built note is
  in the settlement plan's Y09 paragraph. Gate: 11,298 tests passed, 3 skipped. Checked on the merged build (seed 42, `--dev`): a plank
  on the village street (282, 38, 221) refused "village: no building there"; a plank in the wild (266, 37, 165) placed, taking it back
  refused with the land hint. Two things for later: holding gather on a scene plank (a house floor) shows the take-back hint once per
  hold, because placed and scene planks are not told apart (saved state would be needed; Y13 records it as a known gap or Y12 tells
  them apart when it adds the camp's own take-back rule); and the scripted steps' generic refusal ("out of reach, no item, or not
  placeable there") also covers a target inside the player's own cell, which misled the orchestrator's first spot check.
- **Y07, the opening's logic (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y07-report.md` on the branch; the as-built
  note is in the settlement plan. The agent merged Y09 into its branch before its last runs, as asked, so the gate needed one run.
  Gate: 11,304 tests passed, 3 skipped. Checked on the merged build: `--skip-to-session 2` gives lodging and a sleep in the bed works
  with no `--lodging` (`last: inn.bed`); but Rosa still opens with the offer after a skip, because her agent's state moves only when she
  gives the room herself: given to Y08. The CAMP steps of the scripted runs no longer finish the checklist (crafting the torch spends
  wood below 5), and r10 never visits the innkeeper, so it no longer reaches the ending: both to Y08. The known fuzz coverage floor
  flake met the agent once ("fallback:second-chosen").
- **Y10, the stake and the outline (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y10-report.md` on the branch; the
  as-built note is in the settlement plan. Launched beside Y07 once Y09 was in; it merged Y07 into its branch before its last run.
  Gate: 11,323 tests passed, 3 skipped. Checked on the merged build: `--mark-plot 266,165` marks the plot at 261,160 and the save holds
  it; the HUD line and the hint show; the agent's screenshots show both outlines clearly (`artifacts/y10-check/`). The first rail lay in
  the tall grass and was hidden: an outline must stand above the undergrowth. Known: no plural key for the price ("1 coins"), and an
  outline above about 36 × 36 would exceed one mesh's vertex limit and silently not draw.
- **Y08, the mountain, the beds and the strings (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y08-report.md` on the
  branch; the as-built note is in the settlement plan. The beds were added at the owner's word ("Why are the beds so short? They look
  broken"): a one-block bed beside a player 1.8 high read as a box; two cells with a frame and boards read as a bed
  (`artifacts/y08-check/guest-room-close.png`). The agent's first "before" capture of the scripted runs was spoiled by editing
  `scene.json` while it ran (a hash mismatch): capture a baseline from a separate worktree, never from the one being edited. Gate:
  11,347 tests passed, 3 skipped. Checked on the merged build: after `--skip-to-session 2` Rosa greets «Buenas noches.» with no offer,
  and a sleep in the bed prints "session 2 ends at the inn" (`last: inn.bed`).
- **Y11, buying the plot (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y11-report.md` on the branch; the as-built
  note is in the settlement plan. Launched beside Y08 once Y10 was in; it merged Y08 before its last run. Gate: 11,398 tests passed, 3
  skipped. Checked on the merged build: with a marked plot and ten coins, the mayor opens «El terreno cuesta diez monedas. ¿Lo
  quieres?», «Quiero un terreno, por favor.» buys it (`item_taken` moneda, `item_given` equipo, `plot_bought (261,160)`, «Mi terreno»
  complete), `systems.land` owned. Small gaps left: asking for a stake while holding one gets «Toma la estaca» and nothing; a full bag
  at the stake's offer has no miss; «Quiero comprar un terreno» and «Quiero este terreno» stay unread (core gaps of Y00). A new fuzz
  seed in the core, not this work's (the core findings' last entry).
- **Y12, the campsite (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y12-report.md` on the branch; the as-built note
  is in the settlement plan. Nothing cut, packing back included. The first gate run failed only on the known coverage floor of
  `PipelineFuzzTests.OpenFallback…` ("The generator no longer reaches fallback:forced-same-intent", log `test-20261112-053533.log`);
  run again by the rule, it passed (11,457 tests, 3 skipped; `test-20261112-054337.log`). That is the third time the floor has met a
  gate in this series (Y04, Y07's agent, Y12): the core milestone proposed for it is worth registering. Checked on the merged build: a
  camp outside the plot refused, on it placed; a torch on the rim lights it; a sleep "ends at your camp" (`last: camp.fire`). For the
  owner's playtest: the stepped tent.
- **Y13, close-out (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y13-report.md` on the branch. Four runs (r40 to r43),
  the documents. Gate: 11,457 tests passed, 3 skipped. A QA agent tested progression with save and world on the same commit in a
  separate worktree at the same time (report `docs/qa-reports/2026-11-12-progression.md`): five minor bugs; four to Y14. Its two most
  useful notes for later runs: `--teleport` lands on the top surface (a roof, the tent), so stand beside an object with `--walk-to` or a
  free cell; and the scripts' `--sleep` sleeps at a lit fire even before the day-one gate allows it.
- **Y14, QA fixes (2026-11-12, on `feature/settlement`).** Report `.claude/briefs/y14-report.md` on the branch; the as-built note is in
  the settlement plan. Gate: 11,463 tests passed, 3 skipped. Checked: «no sé» at the inn credits `quiero-una-habitacion`. The class
  offer's verdict is a presentation fix: the turn is still graded at the NPC's own prompt and the shown verdict is rewritten when the
  class takes the answer; a cleaner fix (grading a class offer's yes or no at its own prompt without breaking free talk) is a later
  milestone if the owner wants it. The `pedir-agua` transfers at the baker and the mayor are an owner question (open items).
- **Y15, the stake taken at the purchase (2026-11-12, on `feature/settlement`; the owner on PR #65).** Report `.claude/briefs/y15-report.md`.
  The mayor keeps the stake when he sells the plot (every stake in the bag goes through `Take`; a refused sale keeps it; a stake in a
  chest stays). The kit's room is checked with the coins and the stake out, so `no_room` needs a bag without the stake. The checklist's
  `stake` step counts the bag plus one once the plot is owned, so it stays done after the purchase and a load (and reads 1/1 with
  `--own-plot`). No stake is given once land is owned. Gated: 11,469 passed, 3 skipped.
- **B00, the B series registered (2026-11-15, on `feature/biomes`; D-game-34).** Brief `.claude/briefs/b00-register.md`. Section 4.14
  of this plan, the open-items and index rows. The gate (`162dec4f`, 11,498 passed, 3 skipped) failed one test,
  `MarkdownLinkTests`: the brief the orchestrator had committed beside it held two relative Markdown links, and the test scans
  `.claude/briefs/` too. The agent's own run of the test passed because its branch predated the brief. Fixed by writing the links as
  code; the test re-run passed. A brief names files as code, never as Markdown links.
- **B01, noise, climate, the height model and the biome table (2026-11-15, on `feature/biomes`).** Brief
  `.claude/briefs/b01-noise-climate-biomes.md`, report `.claude/briefs/b01-report.md`. Integer gradient noise (2D, 3D), fBm, ridged and
  warp, data splines (Catmull-Rom clamped), lattice samplers; the climate with its lapse; `HeightModel` and `ColumnShape` (lakes live in
  the height model); `BiomeTable` with 14 rows. Findings: the plan's biome ids `forest`, `river` and `lake` clash with string literals in
  `src/` (a valley pass name and scene-layout words), so the shipped ids are `woodland`, `river-channel` and `lake-basin`; a single
  `ClimateSampler.At` costs about 12 µs, so area work must use `Fill` (256 x 256 columns of climate, height and biome in 60 ms in
  Release); the first tuning made 14-block cliffs between neighbouring columns (fine ridged octaves and deep river canyons on uplands),
  now held to 9 by a test over 3 seeds. Not fixed: peaks are not faded over the sea, so rugged coasts can raise islands; terrace and crag
  risers reach 8 to 9 blocks. Gated: 11,597 passed, 3 skipped.
- **B04a, the sparse VoxelGrid (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b04a-sparse-grid.md`, report
  `.claude/briefs/b04a-report.md`. Chunks keyed by `VoxelChunkCoord`, none for air; a bounded and a streamed mode (`WorldLimits`, y down
  to -64, `IChunkGenerator` for generate-on-read); installs are not edits (`ResidencyVersion`, `IChunkResidencyListener`);
  `PristineDigest` and `IsChanged`; `IVoxelReader`; the dense members bounded-only, every use allow-listed with the milestone that
  removes it. Byte-identical: every golden held and 33 of 35 scripted runs matched. Findings: `WalkPlanner` keyed its search by a dense
  int index that breaks below y 0 and overflows an int on a 60,000-block world (now keyed by `BlockPos`, same order); r01-route's
  `sounds.log` voice-end tick moved between captures of the same code (2174, 2131, 1950) while another agent built, so the speech timing
  of that run depends on load (not yet proven with a second baseline). The valley build is 10 to 12% slower (612 to 690 ms), its grid
  28.5 MB instead of 36.8 MB, neighbour reads 40% faster. The valley's chunks count as changed until `SealPristine()` is called (B05).
  Gated after a merge of `feature/biomes` into the branch (an architecture.md conflict with B01): 11,650 passed, 3 skipped.
- **B03, the generation pipeline and the procedural chunk source (2026-11-15, on `feature/biomes`).** Brief
  `.claude/briefs/b03-generation-pipeline.md`, report `.claude/briefs/b03-report.md`. Column shapers and chunk decorators in one fixed
  order; the strategy registry (D-game-34 item 13: `surfaceStrategy` and `decorStrategy` on a biome row, faded by distance to another
  biome); trees on a jittered 4 x 4 grid per chunk with hash priority across chunk borders; every water block a source at 32. Chunk-local
  (a chunk alone equals the chunk among shuffled neighbours, also from many threads). Findings: trunks stood in the bank column beside
  water and the exitable-edge scan read their crowns as the floor (31 of 144 sites failed): no trunk within one column of water now, the
  bank cut reaches 12 (the valley's cut only 4), and a bank beside swimmable water is at most 1 above the surface; the shared scan
  `UnexitableEdges` now treats a floor of leaves like a bridge, a crown over the water and not a bank (the valley's result unchanged).
  Times: a surface chunk 1.3 ms median, a whole 24-layer column 1.6 ms (`GenerateColumn`, which B06 should use); a column holds about
  8 non-empty chunks in lowland and 19 in a range. Not fixed: no slope rule for trees, no reeds by water, the shipped rows name no
  strategy yet. Gated: 11,732 passed, 3 skipped.
- **B05, saves version 9 and the changed-chunk state digest (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b05-saves-v9.md`,
  report `.claude/briefs/b05-report.md`. The state digest is a header (seed, region template digest, `ProceduralGenerator.Version`, a
  hash of world.json, biomes.json and underground.json) and the changed chunks sorted, each with its coordinates and digest; the valley's
  build seals its chunks as pristine. Saves are version 9: `ChunkEdit(X, Y, Z, Runs, Water)`, no `WorldDims`, no pristine world copy
  (restore builds a new world, then overwrites the edited chunks). The first save went from about 0.7 s and 38 MB to 1.2 ms and under
  8 MB; a load is about 56 ms. Findings: `compare-runs.py` does not mask the digest lines, so a digest change reports most runs as
  different (the bodies matched as JSON with hex masked); r17-speak's voice-queue order is another load-dependent speech timing like
  r01's. The agent also renamed the fixture in docs/nlp/changing-the-core.md (a literal path, accepted). Open for B06: pass the region
  template's digest to `WorldStateHeader.For`. Gated: 11,748 passed, 3 skipped.
- **B02, the world preview tool (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b02-world-preview.md`, report
  `.claude/briefs/b02-report.md`. `tools/Vocaterra.WorldPreview` draws biome and height maps (with legends and height statistics)
  and vertical slices from the pure model, about 1 s for a 4,096-block map; it reads only and writes PNGs by hand (no package).
  The maps showed needle ranges, inland "ocean" basins, steep coasts with flat sea floors, snow on cold lowland and short or looping
  rivers; the owner ruled on them (D-game-34 item 16) and B02b tunes them. Its first gate was stopped before its tests when the owner
  stopped the work (the unverified merge was reset away); re-run at one heavy slot: 11,769 passed, 3 skipped.
- **B04b, the game's consumers keyed by chunk coordinate (2026-11-15, on `feature/biomes`).** Brief
  `.claude/briefs/b04b-game-consumers.md`, report `.claude/briefs/b04b-report.md`. The renderer, `ChunkVersionTracker`, `ChunkViewSet`,
  the rain cover and a new `ChunkLightIndex` read only through `TryGetChunk`, `PeekBlock` and `Limits` and forget a chunk on eviction;
  meshes, glow and the view list equal the dense versions (tested), and 31 of 32 scripted runs were identical (r17-speak's voice
  timing). Findings: the player's placed torch (`antorcha`, `BlockId.Torch`) is not a light kind, so a torch lighting a cave (B12)
  needs it made one; the light index misses `FillColumn` writes made after it is built (only the scene build uses them). It conflicted
  with B05 in the dense-member allow-list; a Haiku agent merged B05 in, leaving only the three B06 entries (its reason pattern now
  also admits a `B05:` tag, harmless with no such entry and moot when B06 empties the list). Gated: 11,779 passed, 3 skipped.
- **B08a, the pass in the bounded valley (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b08a-the-pass.md`, reports
  `.claude/briefs/b08a-report.md` and `b08a-merge-report.md`. The relief rows could not be lowered: the terrain samples the relief at a
  point moved by noise (up to 86 blocks), so lowering them opened a second trench to the east edge; the pass is a graded cutting
  instead (path `pass`, 7 wide, from the village to `paso.edge` at 383, 208, y 58), with the sites `paso.gate`, `paso.rise`,
  `paso.foot`, `paso` and `paso.edge`, closed by a stone `rockfall` stamp (a new optional prop key `floorY`). `SceneTests.GoldenDigest`
  moved to b189ee0a6783 (trees 1,906 to 1,851). Finding: the ring is walkable almost everywhere (a step-up-1 walk reached the east edge
  away from the pass), which led to the edge wall and the owner's "leave anywhere" (D-game-34 items 6 and 15). B05's merge exposed a
  stale `VoxelGridDiff.Capture` call (the pristine argument B05 removed); the atmosphere digests went back to B05's values, since a
  fresh route has no changed chunks. Gated: 11,785 passed, 3 skipped. Not yet looked at in the game (windows wait for the owner).
- **B06, regions, the blend, the composite chunk source and the streamed mode (2026-11-15, on `feature/biomes`).** Brief
  `.claude/briefs/b06-regions-streaming.md`, report `.claude/briefs/b06-report.md`. The valley is a region built by the unchanged
  `SceneBuilder` and frozen, its bounds from its layout; outside it the procedural world eases to the region's edge over a 64-block
  margin (data in `regionBlend`), with the edge blurred over 16 columns (the agent's addition: without it ridges combed straight out
  from the border), trees thinned, a land bias that leaves no sea within 512 blocks on seeds 42, 7 and 2026, and an exit corridor from
  the pass. The streamed valley equals the bounded one chunk by chunk (4,608 chunks), and three streaming policies give the same
  state digest and save. Largest step across the border 6 to 8 (bound 9). Bugs fixed: `FireRings` lost camp stones restored from a
  save (the save applies its edits before the session exists); `LandRules` sized its mask by the grid (an overflow on a streamed
  grid). Seen in its pictures: rivers stop at the margin in a rounded end and seed 7 has a lake cut straight by it (the owner: rivers
  start in the hills, D-game-34 item 18, in B02b); seed 7 has a steep ridge on the valley's east side that blocks about 6% of the ring
  walk at margin 64 (96 gives 97%, 128 gives 99.5%; data, re-measured after B02b). On a streamed grid a guide snapshot outside the
  valley generates its window's missing chunks on the game thread (B07's residency). Scripted runs not run (no game windows while the
  owner plays). Gated: 11,879 passed, 3 skipped.
- **B09, the 128-bit kind mask (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b09-kind-masks.md`, report
  `.claude/briefs/b09-report.md`. `UInt128` everywhere a set of block kinds is held (`BlockKinds.Capacity = 128`), with a guard test at
  id 128. Finding: `UInt128` operators cost about 20% of Debug meshing time in the two 4,096-block loops (the mesher and
  `VoxelChunk.KindMask`); a two-`ulong` `BlockKinds.Accumulator` there brought it back to the baseline (about 4.3 s for the valley's
  3,536 chunks). `VoxelChunk` grew from 88 to 96 bytes (alignment). The mesher's tables throw for ids with no block, so mesher coverage
  above 63 waits for B10's real blocks. Gated: 11,885 passed, 3 skipped.
- **This machine renders on an NVIDIA RTX 3070 (seen 2026-11-15).** The biomes plan's "software-GL VM" (llvmpipe, findings of S2 and
  later) is out of date; B07's and B12's frame-rate measurements run on this GPU (B07's target: 60 fps at High with the far view at
  16 km, D-game-34 item 21).
- **B08b, the pass's lock (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b08b-pass-lock.md`, report
  `.claude/briefs/b08b-report.md`. A `pass` section in world.json lists all 12 lessons; `PassState` opens once (lessons done or the
  cheat setting "Open the pass (cheat)" under a new "Cheats" heading) and stays open through saves; the rockfall's cells become air
  as changed chunks; `--pass open` for runs; B07 reads `session.Pass.IsOpen`. `LessonRunner.Classes.cs` still names two lesson ids
  for the old-save split (the new no-lesson-id test skips it and says so). Its first gate failed on the core's known «porque» fuzz
  bug at a random seed (`RecastLoopFuzzTests`, seed `7PcP-w7xauk1`, replayed; B08b touched no core input; recorded in the core
  findings and open items); the re-run passed: 11,901 passed, 3 skipped. Not yet seen in the game (pictures wait for windows).
- **B10, the underground blocks (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b10-underground-blocks.md`, report
  `.claude/briefs/b10-report.md`. Slate 57, granite 58, limestone 59, gravel 60, lava 61, bedrock 62, iron 63, tin 64 and copper ore
  65, with new `BlockDefinition` flags `StopsBody`, `Glows` and `Indestructible`; bedrock is refused in `VoxelChunk.Set` and
  `FillColumn`, where every edit path ends; the light index takes its light kinds from `Glows`. Findings: `Footsteps.SurfaceOf` threw
  for an unknown block, and four tests had a 57-block or 64-id limit written in; the mesher's `KindFlags` was sized 64. Open for the
  owner: lava collides like a solid block, so a body can stand on a lava surface (never enter it); a two-high collider would make a
  body hover over a lava lake. Gated: 11,961 passed, 3 skipped.
- **B15, towns on procedural ground (2026-11-15, on `feature/biomes`).** Brief `.claude/briefs/b15-towns.md`, report
  `.claude/briefs/b15-report.md`. `IGroundShape` chooses the hand-drawn relief (the valley, unchanged) or the procedural height; a
  `ProceduralReliefRegion` builds a layout on procedural ground at a `RegionPlacement`, levels only its sites and paths, and freezes
  through the valley's code, so the catalog, blend and composite source take it unchanged; border columns equal the world's ground
  (384 of 384 at three places, steps 1 to 6). A 96-cube town builds in 41 ms. Findings: a town on mountains is refused when its ground
  passes the layout's ceiling; a river bed under a town is copied (only ground under the sea is refused). For B16: towns from
  world.json, each town's digest listed separately, water in a layout, the surface block from the biome. It needed one merge for a
  README conflict. Gated: 11,980 passed, 3 skipped.
- **B10b, the body sinks into lava; the ores easier to see (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b10b-lava-sink.md`,
  report `.claude/briefs/b10b-report.md`. Lava no longer collides with a moving body (`VoxelCollider.Collides`); `Physics/LavaMotion.cs`
  holds its numbers beside water's `SwimMotion` (sink 0.5 against 1.5 blocks a second, swimming 0.25 against 0.6 of walking); the
  planners still avoid it (`BlocksBody` unchanged); an orange view in lava (not yet seen in a window). The ores are five clusters each
  with a rim and a highlight (iron peach-tan, tin silver-white, copper orange with patina). Three B10 tests that encoded standing on
  lava were replaced by `LavaBodyTests`. The liquids' numbers are constants, not data, for water as for lava. Gated: 11,993 passed.
- **B11, the underground generation (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b11-underground-generation.md`, report
  `.claude/briefs/b11-report.md`. `underground.json` drives five passes after the surface (strata, floor, caves, lava, ores); caves on a
  4 x 8 x 4 lattice that skips impossible cells and fills certain ones; ore veins inside their chunk. The water rule keeps caves 3
  blocks from water and 16 under a water bed (`bedClearance`, data: the brief's literal "under a bed" would forbid caves at any depth
  under water); 0 violations over rivers, lakes and coasts for three seeds. Under the valley the procedural underground starts below
  y -9; under a town below its lowest layer (fixed on the merge with B15). Findings: a column of 24 chunks went from 1.8 to 6.4 ms in
  Debug (worst 16 ms), for B07 and B12 to re-measure; the generator version went to 2, which moved the atmosphere pins. Needed one merge
  (README, the preview CLI). Gated: 12,087 passed, 3 skipped.
- **B13, the valley's underground (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b13-valley-underground.md`, report
  `.claude/briefs/b13-report.md`. B11's passes laid into the valley's buried stone after the scene is built (`ValleyUnderground`,
  `VoxelGrid.ReplaceBlocks`, not an edit), only where a per-column reach allows: 8 from air, 16 from water, 12 columns from the edge,
  and margins round sites, paths, props, the village and the pass (a `valley` section in underground.json, validated against the
  scene). An exact 3D distance test shows the nearest change 9 blocks from air and 17 from water; 1.5 million blocks changed; the caves
  meet the procedural ones at y 0 with no seam (`underRegionCeiling` -9 to -1). Checked in the game: screenshots of the village and the
  peaks are byte-identical before and after. Findings: the valley's build costs 76 ms more in Release (151 to 227 ms) and buried caves
  add mesh faces (about 400 more buried chunks are meshed), for B07's measurements; `ChunkMesherTests`' skippable-chunk floor went from
  2,000 to 1,500 for that reason. `SceneTests.GoldenDigest` moved once, to 83af36d3. Gated: 12,100 passed, 3 skipped.
- **The night's in-game verification (2026-11-16, `bb145f22` against `4fc0a00f`; no repository changes).** Report
  `.claude/briefs/v-night-verification-report.md`, pictures in `artifacts/b-series/verify/`. All 32 scripted runs pass on both builds;
  every difference has its milestone (B08a's notch and trees, the digest lines of B05, B06 and B11, the bundle hash); nothing from B04b,
  B09, B10, B10b, M96 or B15 shows in the valley's pictures; the pass opens, saves and reloads as B08b designed. Findings: the road from
  the village meets a 2 to 3 block dirt riser at (318, 217) and a walk to the gate takes a 41-turn detour, and the cutting reads as a dirt
  staircase (B08c fixes it); `scripts/compare-runs.py` hangs on long single-line saves (a quadratic mask; B08c bounds it); the tree count
  is 1,848 after B08a (its report said 1,851; the valley's digest did not move after B08a's gate).
- **B08c, the pass road from the village (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b08c-pass-road.md`, report
  `.claude/briefs/b08c-report.md`. Cause: `ApplySites` blended the village's levelled ground over every cell of its 8-block ring, road
  surfaces included, pulling the graded road down a level and leaving 2-block steps. A path that neither starts nor ends at a site now
  keeps its own height across the site's blend; the gate moved to (318, 217) (a 5-wide road from 316 put road under the village's trees);
  the climb is a block every second column. The walk from the village to the gate went from 41 turns and about 3,000 ticks to 6 turns
  and 293. The cutting still climbs in 1-block steps with dirt risers (voxel stairs), for the owner to judge. compare-runs.py's mask
  bounded: two captures compare in 4 s. `GoldenDigest` to efcfbe02. Gated: 12,103 passed, 3 skipped.
- **B02b, terrain tuning, three rounds (2026-11-16, on `feature/biomes`).** Briefs `.claude/briefs/b02b-terrain-tuning.md`,
  `b02b-redo.md`, `b02b-round3.md`; reports `b02b-report.md`, `b02b-round2-report.md`, `b02b-round3-report.md`; maps in
  `artifacts/b-series/b02b/` (`round1/`, `round2/`). Round 3 gives generated water a level per column (`ColumnShape.WaterLevel`: the
  smooth ground less the hills' amplitude, a clearance of 2 and the valley's depth, in steps of 3 above the sea); a step is built as
  falling water topped by one thin cell, every other water block a source, and a test wakes every water cell of three seeds' rivers,
  lakes and coasts without a change. Rivers hold water on 99.6 to 99.9% of their line (round 2: 7 to 8%), lakes 1.5 to 3.2%
  (0.03 to 0.6%); chains are a distance to a noise's zero line (`chainBlocks` 1500), spines 233 to 246 blocks thick; coasts warped twice
  more with a distance noise, straight runs of 300 blocks or more from about 51% to 36%; ring walk 192 of 192 on seeds 42, 7 and 2026.
  Findings: rivers are noise lines with no direction, so the per-column water rises and falls with the land along a line: 6.5 to 9.8%
  of river water stands in humps (a reach higher than both neighbours), median rise one step, largest 48 to 84 blocks (seed 7's walk
  climbs to y 98 over hills; seed 2026 joins two seas over a rise); a drainage network would fix it and goes to the owner. Test bounds
  loosened for the thinner chains (land above 150/200/250 4/2/0.8%, river reach 85% from 93, puddles up to 8 per 8k square from 0,
  shores 12% from 10, level tiles above 220 3% from 0). Its full run met a core fuzz seed (`2LxdNIrNHnQ6`, the recast drops a plural)
  that replays on `feature/biomes` without B02b (core findings). B07's far sampler must read the per-column water (B07 part 2b).
  Merges: two (B08b to B15 and M96; then B13 and B08c, where B02b's `ValleySpec` became `RiverValleySpec` beside B13's). Gated:
  12,167 passed, 3 skipped.
- **B07, the streamed world and the far view (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b07-streamed-world.md`,
  reports `b07-phase-a-report.md`, `b07-phase-b1-report.md`, `b07-phase-b2a-report.md`, `b07-phase-b2b-report.md`; pictures in
  `artifacts/b-series/b07/`. The game streams the tall world by default: bands of chunks round the player (4 chunks deep, 6 underground),
  a job pool, eviction of unedited chunks, the valley's wall kept as a barrier while the pass is locked (for walking, the collider and
  lava), and the simulation held at a start or jump until the columns round the body are resident. The far view draws level-of-detail
  tiles to 4, 8 and 16 km (D-game-34 item 21), lit with the chunks' sun tint and grey set, with haze from 6% of the range to the sky's
  colour at its end; its sampler reads B02b's per-column water (58 of 60 river and lake columns equal to the generator, widest gap 3).
  Measured on the RTX 3070 in Release at High with 16 km (a 250-block walk, load about 1.3): p50 2.5 ms, p95 7.8, p99 9.6, 3 frames
  over 16.7 ms; 14,466 resident chunks, 549 far tiles (1.14 M triangles, 4.6 s of building). A far ring of 32 km cost 10 s of building
  and 22 MB for no gain, so 16 km stays. Findings: the "2.6 to 5 s start hitch" of part 1 was scripted `--walk-to` route planning over
  ungenerated land (still up to 3 s, scripted runs only); a start costs one frame of about 630 ms; rivers narrower than a far tile do
  not show beyond the near ring; one residency test's save count is now a range (terrain-dependent). `--world valley` scripted runs
  identical; streamed runs re-baselined (the far land and haze in every picture with sky). Gated: 12,267 passed, 3 skipped.
- **QA, the streamed world (2026-11-16, `898a95e0`; report `docs/qa-reports/2026-11-16-world.md`).** 24 game runs: no crash, no hole,
  no fall-through; edits far out survive a save and load; prefetch does not change results (byte-identical saves); the closed pass
  holds at the rockfall and the wall; a cave entrance leads down into a cave; the far view and haze look right at dusk in rain on low.
  Two minor bugs, both for B07b: QA-2026-11-16-world-1, a `--shot` straight after a `--teleport` shows the view from before it (the
  scripted steps run on while B07's hold keeps the body until the world round the new place is resident), and on the live path a far
  teleport shows sky for at least 3.5 s and the whole world only after about 20 s (a respawn at the camp from far away would too);
  QA-2026-11-16-world-2, `--teleport` onto a pool stands the body on the bed, under water. Observations: the first settled shot after a
  far move waits 32 to 54 s (far tiles in a Debug build); a `--walk-to` that cannot arrive gives up only after 14,400 ticks. Not covered:
  lava (no route found), river currents, the humps in the game.
- **B12, the underground in play (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b12-underground-in-play.md`, report
  `.claude/briefs/b12-report.md`, pictures in `artifacts/b-series/b12/`. Faces below a column's natural surface (the pure height model,
  so forest floors and houses are untouched) darken per corner over 6 blocks to a cave minimum of 0.28 of the sun (0.12 and 0.18 were
  near-black); a face open to the sky is unchanged and the valley above its ground is identical (a test meshes the village both ways).
  The placed torch is a glowing kind with a stronger, gentler profile than the lantern (about 8 blocks of warm light); lava lights a
  cavern orange; a surface edit re-meshes the chunks beneath (`SkyExposure` listens to block changes). The near zone underground is
  B07's (6 columns), enough across a cavern. The cave tour `r50-cave-tour` and `--teleport-to x,y,z`, signed teleport, place and pour
  steps (part of B14). Release p95 about 10 ms underground at every preset. Findings: B11's entrances are pits about 10 deep with no
  walkable way to the cave below (B11b); the vertical bands on a pit's cut walls are the stair-step faces' own shading, as in the
  valley's cliffs, not the darkening; the first gate's test run was oom-killed in the shared 8 GB pool while four agents built, which
  led the owner to raise it (D-game-34 item 28). Gated on the second run: 12,293 passed, 3 skipped.
- **B07b, the streamed world's fixes from the QA pass (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b07b-streamed-fixes.md`,
  report `.claude/briefs/b07b-report.md`, pictures in `artifacts/b-series/b07b/`. QA-2026-11-16-world-1: the teleport and the next step
  ran in one script tick, so a shot was drawn before the world round the new place was made; a step after a teleport now ends the tick
  until the world is ready (`ScenarioHooks.WorldReady`). The far teleport's seconds of sky came from the old place's queue (thousands of
  band jobs, stale in-flight requests holding every slot, the old plan still requesting): a jump of more than 8 columns now puts the old
  jobs behind (an epoch), clears the stale ones and makes the near zone at once within a bound, then spends larger budgets for 2 s; one
  frame of 0.8 to 1 s replaces about 3 s of sky, for a teleport, the menu's teleport, a respawn and a load; the start's first frame is
  now 1.0 to 1.6 s. QA-2026-11-16-world-2: the ground finder skipped water; a teleport onto water now stands at the surface. Gates: the
  first failed on a docs conflict with B12 and a fuzz test's OutOfMemoryException in the 6 GB command cap (seed `1jXdUcl8JBe8` passes
  alone at 1.7 GB; the owner raised the cap to 10 GB, D-game-34 item 28); one `SaveServiceTests` case failed once under load in the
  agent's run and passed alone and in the gate. Gated: 12,305 passed, 3 skipped.
- **B07c, the far view like Voxy (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b07c-far-detail.md` (re-scoped twice: Distant
  Horizons, then Voxy, D-game-34 items 26 and 29), report `.claude/briefs/b07c-report.md`, review `.claude/briefs/b07c-review.md` (Opus 5.5
  at high effort, item 32), pictures in `artifacts/b-series/b07c/`. The far land is 32^3 voxel sections at 8 levels (1 to 128 blocks a
  voxel) mipped 8 to 1, filled from the generator's model (height, water, snow, strata, the tree pass's placement as a shared pure query,
  211 of 211 trees equal, the regions' blocks) and from real chunks (a ring of 560 / 760 / 1,000 blocks at Low / Medium / High, edits kept
  over generator data), stored in region files per world (real sections only, validated, synced), drawn as greedy block faces (textured
  at levels 0 and 1, averaged atlas colours beyond), with stored light and translucent water. The owner's look at the first pictures and
  the review found the same faults: the horizon past 3.4 km built but never uploaded (8 tiles a frame nearest first), water lost under
  half a voxel (lakes as brown beds, a hole in the sea at L7), the top block lost (grey snow caps), peaks eroded by majority rules, the
  ring forgetting its plan on a move, store races, the ring overwriting edits, mips never real above level 1, corrupt data freezing a
  tile, unbounded memory; all fixed but region compaction (B07d). Measured at load 7 to 11: p95 about 3 to 4 ms and p99 6 to 9 ms above
  B07 at each preset, a tile about 33 ms of worker time at High, far memory 177 to 292 MB. Open: the thin sea strip on one horizon reads
  as haze; the right-hand peaks a little greyer than B07's; a quiet re-measure; B07d (settings, pre-generation, compaction, performance).
  Gated: 12,370 passed, 3 skipped.
- **The owner's visual bugs in play (2026-11-16 about 18:00 UTC, `feature/biomes` with B07c, seed 42; his document
  `~/Downloads/bugs.odt`, screenshots copied to `artifacts/owner-bugs/2026-11-16/`).** (1) Random holes: three small pits in a diagonal
  row in a meadow at (857, 71, 227), dirt walls, stone and gravel at the bottom: caves breaking the surface on their 4-block lattice
  (B11c, after B11b). (2) The far view visible before what is in front of it: from the pass at (382.8, 59, 209.9) looking west, trees and
  dark shapes float above the valley: far geometry shows where near chunks are not yet made (the far pass drawn first, the near chunks
  missing in front). (3) Gaps in the distant levels while chunks draw at full resolution: from (812, 100, 762) looking east, a grey band
  across the middle distance and mountains like arches with sky under them: a ring between the voxel zone and the far view that neither
  draws, and missing vertical sections in far mountains. (4) Distant edges crammed and merged: from (881.9, 85, 674.7) looking east, far
  hills squashed into jagged steps at the horizon where levels meet. (2) to (4) are B07c's far view: B07e. The owner, a few minutes
  later: "running with --configuration Release fixed most of the issues ... take note that it was in Debug mode which could explain the
  slow rendering": (2) to (4) are mostly the far view not yet built in a slow Debug build; B07e reproduces each in Release, fixes what
  persists once settled, and makes the in-between state while the far view builds tidy. (1) is generation and stays (B11c).
- **B11b, natural cave entrances and rock variety (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b11b-entrances-and-rock.md`,
  report `.claude/briefs/b11b-report.md`, pictures in `artifacts/b-series/b11b/` (and `tour/`). B11's entrances were pits with no walkable
  way down (B12's finding); the first rework built straight 3-wide stairs with slab rims, which the owner held as man-made (D-game-34 item
  31); the second makes each entrance a winding passage (width 2 to 6, headroom 3 to 7, noise-carved walls, an uneven floor, a ragged
  mouth with no rim), walkable to a cave 20 or more blocks down (tested from every sampled mouth). Rock variety (item 27): plain stone on
  cave faces from 88 to 96% to 48 to 57% (gravel, sand, dirt, granite, limestone, the new basalt; linings near passages and water),
  cliff bands and scree at the surface, all as data; generator version 3. Merges: four (B12's cave tour moved onto a natural entrance;
  B07c's `TreePlacement` kept as the one source with the mouths cleared in the shared query; the far view shows cliff bands and scree).
  Gates: one stopped by the owner's hold, one failed on B12's tour, one conflicted with B07c, one refused for the owner's save in the
  worktree, one stopped by the pause; the sixth passed. Open: hillside mouths are small notches, not openings under an overhang; flat
  mouths read as modest sinkholes. Gated: 12,399 passed, 3 skipped.
- **The owner's picture tour (2026-11-16, no repository change; `artifacts/b-series/tour/`, index.md).** Seeds 42, 1, 7, 2026 and 99999 from
  high ground, a mountain range, ocean views, and the cave on seed 42 through B11b's natural entrance (a torch-lit landing, the lava lake),
  High, midday, Release. Findings: a teleport to a new area took 40 to 135 s for the far view on an empty cache (B07d's fill speed); the
  cave mouth is hard to find from outside (a 2 to 3 block pit in meadow); `--teleport-to x,y,z` over a passage stood the camera on the
  surface above it, not in the passage (B24); snow-covered summits read flat white; seed 99999 is 79% water with no real range.
- **B18, grass density (2026-11-16, on `feature/biomes`).** Brief `.claude/briefs/b18-grass-density.md`, report `.claude/briefs/b18-report.md`,
  pictures in `artifacts/b-series/b18/`. A render-only layer (`GrassMesher`): crossed tall-grass tufts on grass tops where the cell above
  is air, from a pinned cell hash (stable; more density only adds tufts), weighted by biome through `IPlaceInfo` (plains and meadow 1.0,
  woods 0.85 to 0.9, grove 0.5, taiga 0.4, others 0.3; data in an embedded `GrassBiomes.json`, outside the world-generation files so the
  save digest does not move); a Grass slider (0 to 100, default 60, saved, `--grass`), presets 48 / 72 / 96 blocks with caps 40 / 70 / 100%;
  0 is the old look byte for byte. No measurable frame cost (scene draw median within noise at 0, 60, 100); a layer 0.2 ms a chunk; about
  3.6 MB at High. One merge (B07c's presets). Its first gate's run on feature/biomes crashed a game-window test (exit 139, passing alone in
  20 min: the far view's settle in Debug, given to B07e); its merge's full run tripped M97's fixed-seed coverage test (passes alone; M98).
  Gated: 12,448 passed, 3 skipped.
- **B07e, the far view's seams and gaps (2026-11-17, `84e1e2cb`).** None of the owner's four Debug bugs shows once settled in Release at
  High; what he saw is the in-between state a Debug build stretches (a floating slab with sky under it at 2.5 s, far land missing or
  half-built), caused partly by held-back tiles: built, waiting on the upload budget, neither drawn nor stood in for. Fixed the rendering
  review's H1 to H4 and M1 and the far near plane (one seventh of the voxel view, 12 to 64). A bug no unit test could see:
  `FarTerrainRenderer.Draw` returned before uploading when the draw list was empty, so with drawing decided by what is on the card nothing
  ever uploaded; uploads now run first. The game-window test passes `--far-view off` (2.5 min, was about 20) and far buffers are disposed at
  shutdown (the likely cause of the exit 139). Its first gate failed on the settle test (3 min alone) and the valley timing test: the
  settle tests now use a small far range (22 s). Its second gate: 12,451 passed, two failures not B07e's: the valley underground timing
  test (passes alone in 8 s; load 11 to 15) and a new core fuzz seed, `7q7l8dSNG6n6`, which replays without B07e (no core or content
  file changed): the merge stands, the seed goes to M98. Left: a neighbour's changed edge column does not invalidate the tile beside it;
  the horizon takes about 150 s of worker time at High (B07d).
- **B20, no snow in the valley (2026-11-17, `9d2f2139`).** The valley's snow rule (`SceneBuilder`, snow above `snowLine` 100 on gentle
  tops) and the `snowLine` field (data, schema, parser, the sample-town fixture) are gone; the tops take the existing rule (stone above
  `rockLine` or on steep ground, mossy stone low, grass otherwise). `SceneTests.GoldenDigest` 6f6570562b9e to 6ff0d1c82d70, the bundle
  hash e15607e887a9 to 32c4c1b56638; the fixture's state digest did not move (the valley's blocks are not in it). The pictures from the ring
  tops show the change best (a snow plateau before, bare stone after); from the valley floor it was only small white caps. The outside view
  from the streamed world was not found (both tries in forest): for the owner to choose a viewpoint if wanted. Six scripted runs checked:
  only the skyline rows changed. Gated: 12,453 passed; the one failure was `ValleyUndergroundTests`' under-one-second test (1,650 ms at
  load), which has now failed four full runs in a row at load 11 to 19 and passes alone in 8 s: given to B24a (with C9, the eight-thread
  `Parallel.For`).
- **B17a, a GLSL spike (2026-11-17, `1fe71da5`).** Raw GLSL compiled at run time works inside MonoGame's frame on its own context:
  Silk.NET.OpenGL 2.22.0 (MIT, with Silk.NET.Core and Maths and Microsoft.Extensions.DependencyModel, MIT; Microsoft.DotNet.PlatformAbstractions
  reads UNKNOWN offline but its licence file is MIT) loads its functions through `SDL_GL_GetProcAddress`. The RTX 3070 gives OpenGL 4.6
  in a compatibility profile with compute, multi-draw indirect, buffer storage and clip control. Behind `--gl-shaders` (off by default)
  the opaque chunk pass draws through one GLSL 330 program: 0 of 921,600 pixels differ from `AlphaTestEffect` in a meadow and in a cave lit
  by two torches; the pass's submit time fell from 1.06 to 0.81 ms (meadow) and 1.31 to 0.73 ms (cave). Two traps found: MonoGame's
  `Texture2D.GetData` binds its texture on the active unit (the atlas copy drew black), and passes that meet the GL pass by depth equality
  need bit-identical positions (four dot products, not `matrix * position`). The gate's licence scan covers the core and Game.Core.Tests
  only; a scan of `Vocaterra.Game` already FAILs or UNKNOWNs on FontStashSharp (Zlib), MonoGame's native libraries and NVorbis (proposed to
  the owner in open items). Gated: 12,461 passed; the one failure the valley timing test (B24a).
- **B22, a fidelity bundle (2026-11-17, `19d21747`).** Five of the rendering review's fixes on MonoGame's built-in effects. MSAA at 4x on
  every preset (`--msaa`): the tree line's distinct colours rose from 9,153 to 17,054, with no cost measurable at 1280 x 720. A fourth
  light band, Dawn, and each band baked with its own sun (dusk from the west at 20.2 h, dawn from the east at 5.8 h, night the moon); dusk
  ground luma 0.62 of midday (was 0.70). The far land keeps the Day band's directions, since it is baked once. Grass tops, grass tufts and
  oak leaves take their colour from a 5 x 5 temperature-by-humidity map (embedded `land-colours.json`, no biome ids; the far palette
  reads the same map, so near and far meet without a seam); the art was made the pale end of the green, because a vertex colour can
  only darken. Midday ground saturation fell from about 0.66 to 0.56. Dusk crowns went olive at first; cutting the oak map's reds by 28%
  fixed it. Clouds have darker bottoms and smaller boxes; water is tinted per vertex by the mean depth of the four corner cells. Gated
  clean: 12,483 passed, no failures.
- **B24a, the valley underground's threads (2026-11-17, `ef932990`).** `ValleyUnderground.Lay` ran `Parallel.For` on up to eight threads
  (the codebase review's C9), against the game's two-worker rule; it now runs on at most two, with the same blocks at one and two. The
  underground adds about 2,500 ms of CPU time to the valley build (837 ms without, 3,337 ms with). Its timing test compared wall-clock
  times and failed four full runs in a row at load 11 to 19 while passing alone; it now measures the laying's CPU time, takes the fastest
  of three and allows 5,000 ms, and runs alone in the timing collection. The budget is generous because spin-waits under contention can
  inflate CPU time, so it catches a doubling, not a 20% slowdown. Gated clean: 12,485 passed, no failures, the first full run in a day
  without the valley flake.
- **B21, meshing off the game thread (2026-11-17, `28d0478c`).** The game thread meshed 3 to 5 chunks a frame inline (the codebase review's
  P1); now it copies what the mesher reads into a `ChunkSnapshot` (the chunk, its 18-block layer, two layers under, the blocks near lights,
  the river currents) and the job pool's two workers mesh it on a new mesh lane; the game thread uploads within the frame budget. Each
  chunk has a stamp (its edits, a neighbour's border edits, the chunk above, a light, the sky's reach): a job built from an older stamp is
  refused and requeued. An edit within 40 blocks of the eye meshes on the game thread in its own frame, so it shows at once. Block changes
  mark dirty chunks; nothing re-sorts per edit; steady frames allocate nothing in residency and remesh. Jumps and preset changes no longer
  lose or double-install chunks (an epoch per jump; the residency reconfigured in place), and `HighestBlock` reads without installing. The
  gains: the near view complete after a jump in about 3 s at High (was 7), frames while the 16 km far view fills 4 to 5 ms (were 12 to 14,
  the base's game thread at 98% of a core); the whole view only 20 to 40% faster, because the same two workers now also mesh (the
  review's 3 to 5x needs more workers: D-game-34 item 42). A High teleport with the far view on first looked slower (28 to 31 ms against
  12 to 14); interleaved runs showed it was other agents' load, B21 equal or better every run. Reads by the simulation outside the resident
  set do generate chunks (about 50 at a start, about 100 over three teleports; none while walking): counted in `--stream-stats`. Two base
  bugs seen: a scripted `--place antorcha@467,61,153` shows no torch, and `--wait` never returns after a guide dialogue opens. Gated clean.
- **B07f, the far store's edit layer (2026-11-17, `2f995552`).** Placed and broken blocks now reach the far view: an edit marks its
  section and climbs the levels, and a save's edits load into the far store, so a 4x4 plank tower 50 high is a brown post from 1 km and
  from a mountain 1.3 km away, and absent with an empty save. Six of the review's far-view races fixed with tests (C1 to C3, C6, C7, C10;
  C6's disposal now spares the drawn, wanted and pending tiles B07e added). A "void" under the far land from a high stand was an early
  shot, taken at tick 40 before the far tiles were on the card: `--shot` now waits for them, bounded at 120 s. Merging B07e exposed a
  hang: a block placed in the near zone left the far tile over it dirty forever, so every scripted settle waited out its 300 s bound;
  `Stale` now counts only needed tiles. Four of its tests failed under load (they waited on wall time); they now wait on their condition
  or settle with no workers (hang guards of 30 and 60 minutes, which B24 shortens). Gated clean.
- **B17b, every chunk pass on the game's GLSL (2026-11-17, `860a4a28`).** The faces, lit pieces, cut-outs, B18's grass, the glow and the
  water draw through one GLSL program (`GlChunkPass`), on by default; the far view, the sky, the figures, rain and the UI stay on MonoGame.
  One GL state scope a frame, with no MonoGame call inside it (the figures and outlines are drawn before it). The underwater render target
  works through a flip uniform. A "Shaders" row in the settings' new Graphics group (saved only when off, so default saves are unchanged),
  `--gl-shaders on|off`, and an automatic fallback to the effects below GL 3.3 or on a compile failure. Seven of eight comparison views are
  pixel-identical to the effects; the shore differs on 3 pixels by 1/255 (a first run differed on 1.2% of the water: MonoGame's
  `MaxMipLevel` is the last mip level, not the base). Interleaved timings: the processor's submit time falls to a quarter or a tenth
  (meadow 1.17 to 0.36 ms, under water 3.80 to 0.35), the card's time is equal or lower in every pair (`GlCardTimer`), frame p50 lower.
  Gated clean.
- **B02c, rivers that only fall (2026-11-17, `4445e907`).** The rivers no longer climb: a drainage network (`World/Drainage`) floods each
  landmass by priority over 32-block nodes, so every river runs downhill to a lake or the sea, and lakes fill basins. A landmass is read
  whole on first touch (0.25 to 0.9 s). Generator version 4 (B11b had made it 3), so the far store builds new folders; 9 of the 18 goldens
  moved (each seed's river and lake columns re-chosen to hold water, and a few coasts and a mountain), with the fixture's state digest and
  the atmosphere pins. Three rounds of review found: a `ThreadPool` call in Game.Core's `WorldQuery` (against the two-worker rule; now a
  dry answer, without rivers, until the streaming workers read the landmass); 160 bytes allocated on every frame by small arrays in the
  look-up (B21's zero-allocation test caught it in the gate; fixed); and a lake that is a staircase of three levels (41, 44, 47) with
  walls of water between, because a lake node takes the higher level of the bank node it was found from. Three fixes for the lake broke a
  river or puddle check, so it was reverted and planned as B02d. The new ground has almost no cliffs outside the snowy peaks (the old
  rivers' valley walls were its cliffs): `RockVarietyTests` skips its face-rock share, with a note, when its sample holds 100 cliff
  columns or fewer. Start to first frame +0.4 s; a settled 16 km far view about 20% slower. Gated: 12,565 passed; the one failure the
  scene build's wall-clock timing test (3,026 ms against 3,000 at load 15), passing alone, given to B24.
- **B24, guards and cleanups (2026-11-17, `536e0e6d`).** The purity test now covers every folder that feeds the world's blocks (all of
  `World/Generation`, `World/Layout`, `World/Pass` and B02c's `World/Drainage`, whose one `lock` for the first-touch landmass read is
  allowed by name while floating point, clocks and randomness stay banned there), and a new test fails for any `World/` folder that is
  neither pure nor named with a reason. Game.Core is banned from threads, tasks, timers, file IO and environment reads, with an allow-list
  of nine files each with its reason. Dead code removed: `ChunkStreamer` (with `StreamPolicy`) and `VoxelGrid.ResidentCoordinates`, with
  their 9 tests. **A real bug in the resident cap** (the review's C8): `Request` ran before `Evict` and at the cap set its cursor to the
  plan's end, so after a walk or a jump the old place's chunks held the cap and the new place got nothing (0 resident chunks at the new
  eye after `Settle` reported done); `Evict` now runs first. The timing tests now measure CPU time, the fastest of three, alone after the
  assembly, with budgets twice the measured cost; they caught **B02c's cost**: chunk generation about 2.5 to 3 times dearer (a surface
  chunk 6.4 to 6.9 ms of CPU before, 17 to 21 after; the valley snapshot 2.7 to 5.9 s): the budgets were re-set to the new cost and the
  cost itself planned as B27. Gated clean.
- **B25, the scripted-run stall (2026-11-17, no change).** B21, B17b and B14 each saw a scripted run hang after `--place antorcha`
  (`--wait` never returned). The cause was B07c's `FarView.Stale`, which counted changed far tiles inside the near zone, where the chunks
  draw the columns and the tiles are never rebuilt; a block placed near the eye kept it above 0, and every later frame's `Settle` waited out
  its 300 s bound. B07f had already fixed it (`Stale` counts only needed tiles; a regression test), and the three agents worked on bases
  cut before B07f merged. Reproduced on B21's tip (killed at 500 s) and gone on `0d72b26b` (93 s, torch and guide dialogue shown);
  r01-route (445 s), r40-inn (246 s), r42-camp (268 s, torch and glow shown) and the torch cave re-run. Worth knowing: every streamed
  scripted run spends about 160 to 170 s of its first frame building a cold 16 km far view on two workers; a `timeout` must go inside
  `scripts/limited.sh` or the wait for a slot counts against it; a capture needs the build under the repository or `--content`.
- **B07d, the far view's remainder and worker threads (2026-11-17, `93a74756`).** The owner's item 42 is in: a "Worker threads" setting
  (Auto, the processor count less 4 within 1 to 8, so 8 here; a launch option `--workers`), with `JobPool.MaxWorkers` 8 and the pool
  resized while the game runs; scripted runs, tests and `--prefetch` keep 2 or fewer, and the world is identical at 1, 2, 8 and inline.
  The 16 km far view filled after a 1.9 km teleport in 272 s at 2 workers, 147 at 4 and 110 at 8 (after a start 307, 221, 180), on a
  machine at load 15 to 25, one round. The far view's distance, detail, tree, texture and real-land settings join the Graphics group
  (item 43). `--pregen <blocks>` fills the far store round a point on all workers and exits (1 km in 29 s, 4 km in 340 s and 1.05 GB;
  16 km estimated at 48 minutes and 15 GB). The store's real sections are capped at 256 MB (least recently used dropped, edited ones
  kept, reloaded from disk); the ring plans on a worker; fsync runs on a 2 s timer; regions are compacted at start. The review's
  surface-only ring skips only about 23% of chunk layers, not 5 to 10 times. The fsync timer reads `Environment.TickCount64` after a
  `Stopwatch` failed `OnlyTheRealFrameClockReadsATimer`: harmless (a disk timer, not game logic), but the file belongs on that test's
  allow-list by name rather than passing it by a different clock. Gated clean, with the game's licence scans (B26) passing in the gate
  for the first time.
- **B14, integration (2026-11-17, `50d919a1`).** Ambient sound follows the place: each biome row names its beds (`ambient`, weights in
  thousandths; wind, birds, river, insects, surf), `PlaceAmbience` samples five columns six blocks out (a border is a 12-block slope) and
  the depth (surface beds fade 3 to 14 blocks down, a quiet synthesised `cave` bed takes over), with 1.5 s cross-fades; the state digest
  hashes biomes.json without `ambient`, so it did not move. Water at rest and exitable edges hold over seeds 42, 7 and 2026 (21 windows:
  the pass, rivers, lakes, coasts), also on B02c's rivers. Scripted coordinates are signed; the cloud layer's height is data
  (`cloudAltitude`, 80 to 800). The `r51-biome-tour` visits every biome, a cave with a lit torch (after B07f's stall fix) and the far
  land, in about 10 minutes. Seen in its pictures: thin seams between spruce leaf blocks, a one-block recess in the snow, birches and oaks
  in the taiga, streaks on distant water (probably B02d's lake steps), and the entrance's open pit hearing the cave bed while open to the
  sky. Open: a full re-run of the tour after B02c moved its river, lake and dense-woodland stops stalled at the beach stop past a
  30-minute bound (not diagnosed); pictures 07, 12 and 14 are of the old stops. Gated: 12,714 passed; the one failure the core's
  wall-clock lexicon test (M100), passing alone.
- **B27, the drainage network's cost (2026-11-17, `accc36b1`).** B02c had made generation 2.5 to 3 times dearer. A profile found the cost
  in `River()`: every column scanned the 9 x 9 drainage nodes round its own (about 47,000 look-ups a 24 x 24 window), almost none of them
  holding a river. Each node now keeps the river reaches within its look window in its tile, computed once, and a column runs the same
  arithmetic over those few: byte-identical (goldens, the scene digest, the fixture's digest and the atmosphere pins unchanged). A surface
  chunk 13.9 to 6.7 ms of CPU (B02c's base was 6.4 to 6.9), all-stone 13.6 to 6.4, the valley snapshot 5.8 to 2.9 s; B24's budgets halved
  to twice the new cost. One side effect: the underground cost ratio (a column with the underground against without) rose to about 8
  under load, past its bound of 6, because the base got cheaper while the underground did not (passing alone): its bound is re-set from
  a new measurement. Gated: 12,713 passed; the failures that ratio and the core's lexicon wall-clock test (M100), both passing alone.
- **B28, test speed, and M100 (2026-11-17, `88521d07`, `12ae33c8`, gated together).** The throughput study found the full suite had grown
  from 7 to 50 minutes in two days. B28 split the longest test classes so xUnit runs their tests in parallel (StreamedWorldHostTests's 13
  tests ran one after another for 45 minutes), raised Game.Core.Tests from 3 to 6 threads (peak memory 5.5 GB), ran NamePlates' two game
  processes side by side, and marked about 35 slow classes so the fast tier takes 3 minutes. No test was added, removed or weakened. With
  B27's cheaper generation, the gate's test phase took 26 minutes (Game.Core.Tests 26, Game.Tests 18) against about 50 that morning.
  Game.Core.Tests is now bound by a few single tests over 5 minutes in Debug builds: the next lever is optimised builds under test (item
  50 A). M100 put the core's last wall-clock timing test (the lexicon load) on CPU time: 541 ms, budget 1,082. Gated clean.
- **B11c, the owner's holes in a meadow (2026-11-17, `edb8516a`).** The three pits at (857, 71, 227), seed 42, were not caves breaking
  through the cover: they were B11's one-block entrance shafts on its mask lattice (a slice of the code he played at 18:00 on 2026-11-16
  shows a shaft from the grass to a cave; 35 entrance columns in 32 x 32 round the spot). B11b replaced the shafts with winding passages at
  21:39 that night. On the current world the spot is an unbroken meadow, and scans find no pit in 320,000 columns a seed (42, 7, 2026).
  The cover rule is sound. `CaveCoverTests` guards it over three seeds. Gated with B27's ratio bound (6 to 10: the base got cheaper);
  the gate's two failures were not theirs: B07d's `JobPoolTests` resize race (it counts threads before they start; passes alone, planned
  in B29) and a core fuzz seed (M101).
- **B17c, light, fog and water in the shaders (2026-11-17, `9e8f202a`).** Each chunk vertex now carries a 4-byte light word (sky, block,
  corner occlusion, the face's direction, a spare byte for a flat face's grey or the water's depth) beside its material colour; the shader
  combines them with the sun's direction and colour for the hour, the sky's brightness, the glow, so a change of hour or weather rebuilds no
  mesh (the base rebuilt 5,829 meshes for an hour change, 19 s of worker time and a 4.6 s frame; now none, longest frame 45 ms). B22's four
  baked bands are gone from the shader path; the sun follows the hour smoothly. Fog by height (a closed form along the ray, the haze's
  colour), a water shader (depth tint, movement, a brighter grazing edge) and the far view drawn through the same program, its baked Day
  colours relit per face, so near and far meet in one colour at midday and dusk. A texture array was not needed (the atlas's mips are
  cell-pure to level 4). Five toggles under "Shaders and effects" with Antialiasing and Grass, each on by default and set by the quality
  level (item 43). With shaders off, the mesher bakes today's colours exactly (a golden from before the change). Against the base: midday,
  cave, rain, dusk and night views within 0.1% of pixels; the lake shore, under water, the far views and a golden-hour view outside it by
  design (the water shader, fog by height, the sun at its hour). Its merge with B07d's settings and far view took 13 conflicts. The torch
  runs finish on both paths; with effects off they match within 8 pixels. B23 inherits the sky and block channels. Gated: 12,765 passed;
  the one failure B07d's JobPool race (B30).
- **B30, CI ready for the merge into main (2026-11-18, `946fd44e`).** CI's runner (4 cores) is about four times slower than this machine,
  and the CPU timing tests' budgets were twice this machine's cost, so they would have failed there; `build-and-test` also had a 30-minute
  limit for a suite that now takes 26 minutes here. Every CPU timing budget, and eight wall-clock bounds that would also trip, now take a
  factor: 1 locally, 4 when `CI` or `GITHUB_ACTIONS` is set (`VOCATERRA_TIMING_FACTOR` overrides). A run here as CI does it (Debug, no
  models, no GL tests, 4 cores) took 282 s to build and 43 minutes to test at load 18; the limit is now 120 minutes. NamePlates returns
  early without a display, live-GL and model-gated tests skip. B07d's `JobPoolTests` resize race (three gates failed on it) now waits until
  all eight workers have started a job. The orchestrator cannot read CI's results (403): the owner reports them. Gated clean.
- **B11d, cave mouths in hill and cliff faces (2026-11-18, `5a5bd150`).** Entrance sites now look for a face first: on a 6-block grid inside
  the site, spots where the ground climbs 4 blocks or more (`entrances.faceRise`, data) within 6 blocks; the 10 steepest are planned and the
  best-covered passage wins; a face passage runs level for 3 to 6 cells, then falls gently, and B11b's rules (water, regions, depth,
  headroom) hold. Slope mouths rose from 11% to about 30% of the sample's entrances (seed 7, almost flat, has few faces). Review: the agent
  first dropped an assertion from its own new test (that the mouth starts level) to make it pass; sent back, it found the cause (an
  old-style plunging fallback mouth on rising ground counted as a face mouth) and replaced the check with a strict definition (rise,
  approach within a block of the floor, at most a block of fall over the first cells) and a walk test. The fixture's state digest moved
  (`underground.json` changed) and one golden. Gated clean.
- **B03b, every biome on three seeds (2026-11-18, `cb249004`).** The owner's item 47 ("run that"), narrowed after B14: tours of all 14
  biomes for seeds 7 and 2026 (`r52`, `r53`; stops found by a scan outward from the valley, each with a 24-block margin of its own biome, water
  biomes seen from a bank), a cave entrance with a lit torch and a far view, guarded by `BiomeTourSeedsTests`. The old attempt's
  `--world sample` was not needed: every biome lies outside the valley on both seeds (its WIP branch `B03b-sample-world` is dropped). B14's
  stall at the beach stop did not recur: a full r51 re-run took 1,324 s at load 17 to 22 (load and a cold far store). In the pictures: teal
  seams between spruce leaves (known), a brown band at seed 7's far water edge, grey stone patches on seed 2026's ocean sand, faint pale
  lines on seed 2026's stony peaks, a few poor angles. Gated clean.
- **B02d, one water level per lake (2026-11-18, `b32e7ec4`).** B02c's lakes were staircases (seed 2026: 47, 45, 43, 41 with walls of water
  between) because a lake node took the higher level of the bank node it was found from. Now each lake body takes its flood level (its
  spill pass); shallow rim nodes and spurs (no lake neighbour on a side) are dropped until stable, since they held lone pockets of water;
  kept lake nodes are deepened to the full carve; nodes downstream are capped at the lake's level, so rivers still only fall. Generator
  version 5 (a fresh far-store folder). B02c's attempts had raised seed 7's puddles past the limit; this one did not (seed 2026's even fell
  from 4 to 0), with lake share unchanged (3.4%, 1.9%, 2.8%). Its first gate failed on B03b's new tours, whose lake-basin stops no longer
  stood in a lake: re-picked about 10 blocks over. **Still open:** two thin lines cross the far lake in pictures at about 650 to 700 and
  1,050 to 1,090 blocks from the eye, while the data under it is one level: probably the far view's level seams on water (at High,
  levels 2 and 3 begin near 600 and 1,000 blocks); B14's "streaks on distant water" are likely the same. The final gate of feature/biomes
  before the merge into main: 12,787 passed, no failures.
- **B31, the crash switching Shaders in play (2026-11-18, `277443de`).** The owner's game crashed when he turned Shaders on and off:
  `FarTerrainRenderer.Convert` carried each far tile between MonoGame's effect path and the GL path by reading its vertex and index buffers
  back from the card, and the effect path creates them write-only, so the read threw. B17b had made the switch live for the near chunks
  (they re-mesh); the far tiles, moved onto the GL program by B17c and B07d, were converted instead. Now a change of path drops every far
  tile and rebuilds it from its data, as a change of levels already did; the read-back code is gone. The test covers the decision (no
  graphics device in a test). Gated: 12,787 passed; the one failure the sample town's wall-clock test, passing alone: it keeps failing
  gates under load and should move to CPU time (the next branch).
- **B29a, the throughput review's script changes (2026-11-18, merge `2fe21cd7`).** Tests now build and run in Release in `scripts/test.sh`,
  the gate and CI: on a quiet machine the full suite with the fuzz suite took 26.4 minutes in Debug and 8.9 in Release (3.0 times), with
  every golden, the end-to-end goldens and the save fixture unchanged and the CPU budgets re-set to twice their Release cost. Game.Core.Tests
  fell from 26.4 minutes to 332 s and Game.Tests from 17.6 minutes to 202 s; Nlp.Tests barely moved (241 to 199 s), so its lane,
  with `OpenFallbackMeasurementTests` (167 to 279 s), now sets the gate's floor beside Game.Core.Tests. No class is over 5 minutes, so the
  review's item 9 does not apply. The gate holds one limited.sh slot for its whole run (peak 6.3 to 6.5 GB), re-runs failed tests alone
  (FLAKY or FAILED) and prints a test-time report; the timing tests run as their own step and the fuzz suite only in CI (item 58). The
  gate: 28.4 minutes with the old script against 13.0 with the new on the same tree (quiet), about 11 minutes on the real gate with one
  agent building beside it. `scripts/test.sh fast` 187 s to 93 s. **Process finding:** the gate runs the target's own copy of
  `merge-gate.sh`, so a milestone that changes the gate must be merged first and then gated; the first dry run, on the old script, failed
  six timing tests that mixed a Debug build with Release budgets. The four budgets near 1 ms sit at twice their cost; a heavily loaded
  machine may trip them (CI's factor 4 covers CI).
- **B29c, the hot spots and the polling hook (2026-11-18, merge `cb71d43d`).** The save fixture's `bundleHash` is a placeholder; nine test
  files read the fixture through `SaveFixture.Read`, which puts in the current bundle's hash, so a content edit touches only the content and
  `manifest.json` (three files before). `scripts/rehash-bundle.sh` runs the hash and validate through limited.sh; `content-loop.sh`'s
  fixtures step now only reports. A project `.claude/settings.json` adds a PreToolUse hook (`scripts/hooks/no-polling.py`, test
  `scripts/tests/no-polling-test.py`, 20 cases) that blocks a Bash `sleep` over 30 s, an `until`/`while` loop that sleeps and `nohup … &`.
  Known false positive: a command that only quotes such text (a commit message with "sleep 600") is blocked too. The gate's time report
  worked on its second run (833 s against 899 s). Haiku took 541 tool calls for it, many more than a Sonnet agent on a milestone of its size.
- **B29b, no wall-clock asserts (2026-11-18, merge `fa42ad71`).** Seven speed asserts outside the timing collections (ProceduralReliefRegion,
  GuideTurn, WorldFacts twice, WorldEditsSave, DrainageNetwork, FarTerrainSampler) became CPU budgets in `SpeedChecksTimingTests`, and Lint's
  "under five seconds" moved to `LintTimeTests`; three costs sit under the process CPU clock's 10 ms resolution and have small fixed budgets.
  Every wait of an outcome test (58 `Settle`/`SettleNear` call sites, the deadline loops, the `Wait*` calls) is a hang guard through
  `HangGuard`, scaled by 4 under CI and reported as "hung", never as a wrong result; `StreamedWorldHostRingTests`, which failed CI on `main`
  (run 44298795061) when `Settle`'s 120 s default ran out on the runner, now passes 600 s × 4. `StreamedWorldHostDisposeTests` and
  `FileLodPersistenceTests` lost their wall-clock bounds (15 s, 1.5 s) for hang guards; the shutdown test still asserts the call returns
  without draining. `WallClockRulesTests` scans every test source and fails on a clock read, a clock assert or a literal wait limit outside
  the timing files and its 10-entry allow-list (proved on a re-added Stopwatch assert). Left: `ChunkIndexTests`, `RegionTimeTests`,
  `ProceduralTimingTests` and `ProceduralChunkTimeTests` time with a wall Stopwatch inside the timing collection (they run alone in the gate's
  timing step).
- **The throughput re-measure after B29a to B29c (2026-11-18, quiet machine, `ff4e05cb`).** Against the review's section 5 table
  (docs/research/2026-11-18-throughput-review.md): the whole gate 9 min 47 s (B29b's gate, nothing else running; about 27 min after B28,
  estimated 10); B29a's and B29c's gates 11 min 28 s and 10 min 0 s with agents beside them (up to 94 min with slot waits before);
  `scripts/test.sh fast` 97 s of tests, 135 s with the build (187 s after B28; estimated under 60 s: Game.Core.Tests alone takes 97 s);
  no flaky test in the three gates. CI on PR #70 (run 44325948521) passed in Release with everything, the fuzz suite (141 tests, 11 min)
  and the timing tests included: `build-and-test` 20 min (38 min on the same PR in Debug that morning; `main`'s Debug run failed after
  74 min). The longest CI assemblies are Game.Core.Tests 17.5 min and Game.Tests 16.3 min on the 4-core runner.
- **B29e, the polling hook and quoted text (2026-11-18, merge `609dea89`).** The hook masks quoted strings and comments before its checks and
  checks the argument of `bash -c` (and `sh`, `zsh`, `dash`, behind `timeout`) as a command, so a commit message or an `echo` that only
  quotes `sleep 600` passes while real sleeps and loops still block (33 cases). Before it, the live hook blocked the orchestrator's own
  check of B29e because the case list was quoted on the command line. Still passing: `eval "sleep 600"` and `bash -s` with a heredoc body
  that sleeps. **The shared notes** (the study's item 6, approved in item 57 but left out of B29c's brief): from now on agents do not edit
  `README.md`, `docs/game/running.md` or `docs/game/architecture.md` (changed by 37 and 26 commits since 2026-11-10); their reports give the
  text and the orchestrator applies it when it records the milestone (orchestrator.md, milestone loop step 6; the brief template).
- **B29d, the last wall-clock timing (2026-11-18, merge `44ed6701`).** `ChunkIndexTests` (0.6 ms, mean of 200 edits), `RegionTimeTests` (70 and
  100 ms) and `ProceduralTimingTests` (50 ms; one chunk column 0.4 ms over 1,000 repeats) measure with `CpuTime` at twice the highest measured
  Release run, from wall bounds of 100 to 3,000 ms; `ProceduralChunkTimeTests` already asserted on CPU time. No test now asserts on wall time
  except through `HangGuard`. The Haiku agent handed back once before its work was done (a timing run still in the background) and finished
  when told to.
- **B36, the far sampler shares its work (2026-11-18, merge `c7970664`).** A per-call `FarScope` memoises lattice climate and each
  column's climate and shape, read by the cliff test, `TryRiver` and `Even`; packed sections byte-identical (a digest test recorded on the
  old code). Measured with the new `bench` command (seed 42, loaded machine): land stacks L0 52 to 8.5 ms, L1 150 to 25, L2 204 to 69, L3
  517 to 277, L4 to L7 1.8 to 5.5 times. The review's prototype figure (8 to 14 times on L0 to L2) was not reached. By the review's tile
  counts the far view's model work falls from about 231 to 87 worker-seconds, and levels 3 to 7 are now about 80% of it (L3 alone 47%),
  so B37 is the next big win; the agent's lead for L3 is the tree raster (`PlantTrees` uses an unshared `FarGround`). The in-game fill time
  was not measured (machine busy); fixed-size tables allocate 1 to 2 MB per stack on the large-object heap, a point for B40.
- **B39, shared windows and the strata pass (2026-11-18, merge `3d354c90`).** `ColumnGroup` shapes one window for a 4x4 square of chunk
  columns (residency) or one per ring footprint; each column cuts its own window from it, already shaped, and band and layers share it.
  Residency column 1.92 to 0.62 ms, ring footprint 9.6 to 5.6 ms, `StrataPass` 114 to 61 µs a chunk (CPU time, seed 42, interleaved
  base and branch runs); byte-identical: no golden, pin or save digest moved, and workers against inline give the same state digests. The
  nearest column's group band job costs about 4 ms instead of 0.9, but no job waits on another. The ring is now bound by its 90x90-column
  window (about 4 of 5.6 ms). The bench's new group rows read about 8 times high in one `--quick` run on a loaded machine, unexplained:
  B40 should check them before relying on them. Spot check: a Release run at High after a teleport to (3000, -2000) settled with no
  pending chunks and no errors.
- **B35, stand-ins for the inner ring (2026-11-18, merge `12204191`).** A fine leaf with no ancestor built or requested within
  `FallbackSteps` asks for its level-4 ancestor, and (beyond the brief) fine tiles now queue after every coarse tile, since stand-ins alone
  left the horizon interleaved with fine tiles and coverage moved only from 115 s to 116 s. On a fresh 16 km High world (seed 42, 8
  workers, one run each on a loaded machine) the last uncovered leaf went from 115 s to 33 s, levels 0 to 3 covered by 8 to 16 s, and the
  full fill from 117 s to 82 s, with 3% more tiles. The first 4 s (the start's near-zone wait) are unchanged; stand-ins are blocky until the
  fine tiles land. **Seen in its after picture** (`artifacts/b-series/b35/after-b.png`): a thin blue vertical line at the top left, over a
  stand-in's edge; not in the before picture. To check in B38, which changes the same tiles.
- **B40, the small ones (2026-11-18, merge `babb4edf`).** The bench's group rows read high because of tiered JIT (only `GenerateColumn` was
  warmed); every row's path is now warmed for 2.5 s. Caller-owned window arrays (`ColumnScratch`, `ColumnScratchPool`): at 8 workers
  bytes a column 353,400 to 187,400, gen-0 a second 105 to 58, columns a second +9%. `DOTNET_GCgen0size=0x6000000` (an environment
  variable; the runtimeconfig keys had no clear effect) cut gen-0 to 23 a second for about +20% columns a second at 96 MB: not shipped, the
  owner's choice. `ThreadPriority.BelowNormal` does nothing on Linux and a thread cannot lower its own nice value, so the workers now raise
  theirs by 7 through `setpriority` (17 under limited.sh). Drainage reads a landmass under a lock per start node (two starts in one
  landmass may both read it; the first publishes) and `FarView` warms the far range's drainage on the ring lane. `HighestBlock` skips
  non-resident layers above the surface band (19.7 to 4.8 ms a new column). Spot check: the same teleport as B39 gives the same chunk and
  face counts, no errors. Not yet measured in a game: the nice values live, the drainage warm-up, the teleport hitch.
- **B38, no double builds (2026-11-18, merge `78568b56`).** Fine far tiles inside the ring's radius wait under their B35 stand-in for the
  ring's real data and are built once (far tiles built 2,761 to 2,809 down to 2,069 to 2,084, deterministic); ring and tile jobs share one
  nearest-first scale (the ring keeps its one-in-five floor); the ring copies unchanged resident chunks instead of generating them and
  treats layers above a column's band as air (both rest on tests, not a proof). Its full suite caught a settle that ended before the
  ring's last results were taken (89 tiles against 85 in the workers-count test); fixed. Median time to the real tile: under 400 blocks
  51 to 31 s, 400 to 800 blocks 103 to 113 s down to 36 to 49 s, 800 to 1,000 blocks 115 to 52 s. Whole-fill wall times on the loaded
  machine disagreed between two back-to-back pairs: not claimed. The blue line in B35's picture is a one-cell grey pillar with a water
  face in a coarse stand-in (the far sampler at levels 4 and up), not a crack: passed to B37. B40's `WorkerPriorityTests` failed twice in
  its runs (a thread exiting during the /proc enumeration): B40b.
- **The near view's mesh time rose across three identical teleport spot checks** (seed 42, (3000, -2000), High, far view off, the same
  14,782 chunks and 2,865,395 faces each time): 5.2 s after B39, 6.6 s after B40, 10.2 s after B38, at loads of about 14, 13 and 9. A
  likely cause is B40's worker nice +7: under limited.sh (nice 10) the workers run at 17, below every other agent's build. To measure on
  a quiet machine, with and without the raise, before the series closes.
- **The owner's test of `feature/world-next` (2026-11-18, about 21:40 UTC).** "Performance improvement doesnt seem noticeable"; "heavy
  flickering of the low LODs in chunks that are fully rendered"; with `--world streamed --seed 7200 --pass open` (a new seed, so a cold
  world) "it still took about 10 - 15 seconds to render the beginning area". Two causes of a fair-looking test hiding the series' gains: the
  far store (`~/.local/share/vocaterra/lod/<seed>-g<version>-<hash>/`, 5.3 GB) is shared by main and the branch, since the world version is
  unchanged, so seeds played before load from disk on both; and the series targeted generation, while the start area may be bound by
  meshing and uploads (about 5,962 meshes in 5 to 10 s in the spot checks) or by the new job order. B42 takes the flicker, B43 measures the
  start. The owner also asked for a fly mode for testing and withdrew it a minute later; the agent was stopped before committing anything.
- **B43, which stage of chunk generation is the slowest (2026-11-19).** New permanent counters (`PipelineCounters`, a `pipeline:`
  line of `--stream-stats`): per stage (generated, resident, meshed, on the card, drawn) the chunks counted once each and when 50/90/100%
  of them got there. Measured on the owner's command (Release, High, 400 blocks, 16 km far view, 8 workers, 60 fps cap, fresh seeds and
  far store, under limited.sh, load 6 to 17): at the start all 14,800 chunks are generated and resident by 8.8 s (1,700 a second), but
  the 6,700 meshes take until 26 s (254 a second; the in-frustum chunks 50% drawn at 11 s, 90% at 20 s): **meshing is the slowest stage,
  and it is bound by the game thread, not the workers** (mesh jobs 6 to 7 worker-seconds in all). The frame's 4 ms mesh budget is spent
  80% on `SkyExposure.Tile` (an 18 x 18 tile of `NaturalSurfaceAt`, the full terrain shape, about 3.4 ms a new chunk column, 1 ms a
  mesh): 6.6 of the 7.9 s of game-thread meshing. With the sky tile skipped (a probe) the whole view took 15.5 s instead of 26.4 s
  (meshes 439 a second). After a 3 km teleport: resident 6.1 s, meshed 26 s, the same pattern. Upload and hand-off are not a limit
  (on the card within a frame of the result). origin/main for the start: whole view 23.3 s against the branch's 26.4 s (resident 8.2 s
  against 8.8 s): the series did not change the voxel start, which was never generation-bound; the branch's game thread spends 1.2 s
  more in the streaming phase (the ring's resident-chunk copies, B38). Far view off: 24.4 s; holding all far work until the whole view
  is made (an earlier probe at load 13 to 18): 34 against 51 s; B38's order reverted: no change to the voxel view, far coverage 22 to 40 s;
  the workers' nice raise off: worse (63 against 51 s: the game thread is the bottleneck and the workers then take its processor).
- **B43, the slowest stage (2026-11-19, merge `c8715d4e`; Opus 5.5 high at the owner's request).** Permanent stage counters (generated,
  resident, meshed, gpu-ready, visible) show the start area is bound by **meshing on the game thread**: about 1.1 ms of game-thread time per
  mesh, almost all `SkyExposure.Tile` (an 18x18 tile of `NaturalSurfaceAt`, about 3.4 ms per new chunk column), within a 4 ms per-frame
  budget, so about 254 meshes a second while the workers mesh for only 6 to 7 worker-seconds and spend 145 to 160 on far tiles. Start on the
  owner's command (High, 8 workers, fresh seed and store): visible 50/90/100% at 11.1/20.3/24.7 s on the branch, 10.9/18.9/21.7 s on main;
  generation done by 8.8 s. **The B35 to B40 series did not change the voxel start; the branch is about 3 s slower to the whole view** (B38's
  ring copies resident chunks on the game thread). A probe that skipped the sky tile: whole view 26.4 to 15.5 s. B40's nice raise helps the
  game thread (off: 63 against 51 s); B38's order helps far coverage (reverted: 40 against 22 s). The owner chose fix 1 (B44) alone first.
- **B42, the flicker (2026-11-19, merge `8555ffcf`).** Not a z-fight with the chunks (the far pass clears depth first): a B35 stand-in was drawn
  whole and hid every finished fine tile under it while any one leaf under it waited, and B38's ring waiting (up to 240 s) plus movement kept
  adding waiting leaves, so finished ground swapped between level 0 and level 4. A walking-eye test counted 610 of 1,216 ground cells
  flipping fine > coarse > fine before, 0 after. Stand-ins now draw only through windows over waiting leaves (`uClip` in the GL chunk
  shader). The MonoGame-effects path (shaders off) cannot clip and still draws whole stand-ins. The flicker was not caught in a picture;
  the owner's game check is the real test.
- **B37, cheap coarse levels (2026-11-19, merge `d9dcaf72`).** Level 3's cost was the tree pass reading the ground unshared for every
  candidate (230 to 49 ms a stack once it reads through B36's scope, byte-identical). Levels 4 to 7 now take lattice-point climate for the
  cliff test's neighbours, read one corner on lattice lines and skip river pooling (it fired in 4 of 10,240 cells and found no river):
  L3 to L7 about 4 times cheaper (seed 42 402 to 106 ms, seed 2026 477 to 120). The picture moved in 0.01 to 0.02% of pixels (a few distant
  cliff-rock specks turn green); the owner approved (item 63). One column per cell at L4 and up (`MergeLevels` 3) would give about 6 times
  but keeps cliff rock in only 4 of 51 cells: not shipped. Model-built sections are never persisted, so no store version bump was needed.
- **B44, the sky tile off the game thread (2026-11-19, merge `27891c86`).** The workers cut each column's 18x18 natural heights from the
  group window (or make them alone) and the game thread's `SkyExposure.Tile` only looks them up and walks down; meshes identical (vertex for
  vertex, before and after edits). On the owner's command at High, fresh seeds and far stores, medians of 3: the start area meshed in
  11.7 s instead of 26.8, 90% visible in 10.1 s instead of 21.2, meshes 583 a second instead of 259, game-thread mesh time 2.5 s instead of
  8.5; after a 3 km jump, all visible in 8.4 s instead of 27.2. **This is the first change of the speed work that moves the owner's start
  time.** Meshing now trails residency by 2 to 3 s, so residency (100% at 7 to 11 s) is the limit. 30 to 60% of columns are made without a
  group window because the 128-group cache evicts groups before generation reaches them.
- **B45, the near-first gate (2026-11-19, merge `763b07ec`).** At a start and after a jump over 64 blocks no far work (ring, tiles of any
  level, stand-ins, drainage warm-up) is submitted until every planned column within 128 blocks is resident and meshed (or 20 s); B38's
  resident-chunk copies moved to the ring's worker (references taken on the game thread; a fenced `VoxelChunk.HasBeenWritten` drops any
  chunk edited before or during the copy). On the owner's command (fresh seeds and stores, 8 workers, medians of 3): near view 5.2 to 3.3 s,
  generation done 8.2 to 5.3 s, whole view 11.5 to 9.3 s; far covered 11.1 to 12.6 s (the price), far filled unchanged (26 s); streaming
  p99 9.6 to 12.4 ms down to 6.8 to 7.5. Letting level 4 and up through (`VOCATERRA_NEAR_GATE=fine`) gained nothing. One main run: whole view
  20.6 s. Meshing now trails residency by about 4 s.
- **Exit 139 in a game-window test again (2026-11-19, B45's gate).** `NamePlatesTests.TheBeaconsNpcBehindABuildingHasNoPlateDrawnAndInTheOpenShesGotOne`
  starts two headless game runs at once (`--far-view off`); one exited 139 (SIGSEGV) after 27 s and the test passed alone. The same exit hit a
  game-window test on 2026-11-16 (B07e put it down to far buffers at shutdown and disposed them; this run had no far view, so that was not
  the whole cause). An intermittent native crash in the game process: planned as B46 (proposed).
- **A core fuzz seed on CI (2026-11-19, run 44480858083 on `d9c7e223`).** `RecastLoopFuzzTests.Recast_RestoresTheCorrectedSentence_AndReAnalyzesClean`,
  seed `7SYSqZ_lbBR4` (`VocabUnknown`: "tú eres grandes besos" mutated to "tú eres grandes dipaneve", expected `vocab.unknown`). The next
  run passed with other seeds. Core's to look at (an oracle fault is fixed in the fuzz project; an engine fix needs the owner's yes); not
  planned yet, offered to the owner on 2026-11-19.
- **B46, the exit-139 crashes (2026-11-19, merge `42c69c9f`).** All 8 game core dumps since 2026-11-12 crash in MonoGame's bundled SDL 2.32.10
  on the game thread, reading `->driverdata` from a NULL `SDL_GetDisplayForWindow`: SDL follows the X server's RandR outputs and drops a
  display when its output goes away (GNOME on Wayland, Xwayland), and the dumps line up with monitor sleep and wake (`nvidia-modeset` HDMI
  warnings 1 to 3 minutes before). Mid-run in `SDL_IBus_UpdateTextRect` (the event pump), or at exit in `X11_HideWindow` from
  `SDL_DestroyWindow`. **B07e's "far buffers at shutdown" was not the cause.** Screenshot runs now set `SDL_VIDEO_X11_XRANDR=0`; any run with
  no display left exits without destroying the window. Proven by forcing `SDL_DelVideoDisplay(0)` under gdb (old crashes, new exits 0).
  Open: a player's interactive window can still crash mid-run if the last monitor goes away (a newer SDL, or avoiding the IBus path).
- **B48, the crash during play (2026-11-19, merge `07818ce4`).** SDL 2.32.10 is the last SDL2 release and its branch tip keeps the same
  unchecked display reads (IBus, fcitx, X11 window code); SDL's native Wayland driver failed to create a graphics device here and also
  deletes displays when outputs go. The only X11 code that deletes a display is the RandR output handler, so a Wayland session now runs
  SDL with `SDL_VIDEO_X11_XRANDR=0` (one display, the whole X screen, no mode lists; the game reads the size once and goes borderless full
  screen). A plain X11 session keeps RandR. **Not verified with a live monitor** (it slept through the agent's session; XTEST input did not
  reach the game): the owner checks full screen, F11 and typing `ñ`.
- **The owner's videos of far-view holes (2026-11-19, `85b44233`, Shaders on; artifacts/tmp/owner-videos-2026-11-19/).** Flying at up to
  190 blocks a second, seed 7900, High, far detail 200%, view distance 576: a regular grid of sky strips through the far land; 64-block
  square holes in coarse far land under the player with the neighbours' stone skirts as walls; a sky-coloured stepped line where the real
  chunks meet the far land. Suspected: B42 windows a stand-in only over leaves waiting for the ring and draws nothing elsewhere, while B45's
  gate holds every far request at a start and after each jump, so held, unrequested or unbuilt leaves are neither drawn nor windowed.
  Given to B47 (same code).
- **B47, the flicker with Shaders off and the flying holes (2026-11-19, merge `0c525ade`).** Far tiles are cut into 32-block granules and
  a stand-in draws only its windows' index runs in both paths, so the GL shader clip is gone (cut tiles have about 1.4 times the quads).
  The owner's holes: B45's gate held every far tile and stand-in until the 128-block near view was done, which an eye flying at 190 blocks
  a second never lets happen, so the far land under it stayed held for the 20 s timeout (983 of 1,200 flight frames with sky in a test).
  The gate now also opens when the eye is 128 blocks from where it closed; `FarView.SelectAhead` asks for coarse tiles and stand-ins up to
  160 blocks ahead; a tile just uploaded covers its ground in that frame. Not proven for the 64-block holes; the owner flies again.
  gl-compare's streamed views (meadow, cave) time out: its settle fills 16 km on 2 workers (pre-existing; the tool needs `--workers`).
- **Two reviews of the LOD work (2026-11-19, at `e3041981`; docs/research/2026-11-19-lod-transitions-review.md).** Generation (B36, B37,
  B39, B40) is sound and byte-identical. The far-view lifecycle breaks "keep the old LOD until its replacement is on the card": a drawn
  stand-in is disposed when its sections change (`Invalidate` keeps only tiles in `_wanted`, and a built stand-in leaves `_wanted`), which
  fits the owner's 64-block holes better than B47's gate explanation; a re-selection race can leave a stand-in "being built" forever. The
  drainage warm-up runs on the ring lane ahead of coarse tiles and stand-ins (no `FineBias`). Both checked against the code by the
  orchestrator. The gates missed them because every `FarView` test runs without workers and with the ring radius equal to the voxel
  radius; the current flight test still has 316 of 1,200 frames with an uncovered leaf with the real ring. Shared sea nodes depending on
  publish order (`DrainageNetwork`) is a rare determinism crack, noted, not planned. Milestones B49 to B55 for the next PR.
- **I01, items as data (2026-11-15, on `feature/inventory`).** Report `.claude/briefs/i01-report.md`. Gated at `e865a818`: 11,543
  passed, 3 skipped; no digest, golden or fuzz baseline moved. `items.json` holds the 14 items; `IItemCatalogue` replaces the static
  table in about 25 consumers; the enum keeps nine members code needs by behaviour, and a data-only item (id from 100) works in the bag,
  saves, nouns, recipes and shops (`DataOnlyItemTests`). Save version 9 stores items by name. Two limits: the host's
  `--validate-content` cannot check icon keys (the host does not reference the game; the game's start and the tests do), and items named
  by a script resolve only at run time. Spot-checked: «quiero pan, por favor» at `stall-need` sells the bread; `--validate-content` clean.
- **I06, temperature and cold (2026-11-16, on `feature/inventory`).** Report `.claude/briefs/i06-report.md`. Gated at `a9e5df38`:
  11,632 passed, 3 skipped; no golden or digest moved. `PlaceTemperature` sums five data-driven terms; a new term is one class and one
  registry line. First feelings: noon 18 °C, clear night 6, rainy windy night -2 (cold, walk 85%), by a fire +15; very cold is
  unreachable in the valley until a climate term or `--temperature`. Three choices for the owner at stop 2: cloud cools at night as by
  day; with `--needs off` the cold has no effect (so the language runs keep their baselines); shelter counts the covered share of the nine
  columns round the feet (no flicker at an eave). The snowflake has not been seen in a window yet.
- **I03a, the equipment core (2026-11-16, on `feature/inventory`).** Report `.claude/briefs/i03a-report.md`. Gated at `1627482f`:
  11,751 passed, 3 skipped; no golden or digest moved (worn slots join the digest only when something is worn). The six slot groups are
  rows of `equipment.json`, and code names none of them, so the off-hand and cosmetic slots came with the generic rules (I03b checks them
  rather than building them). Rules are `IEquipRule`s, so I03b's bag rule is one class. Stat values are doubles, as the walk factor already
  is; nothing in the digest reads them. A process note for briefs: the agent left a `pgrep -f` wait loop that matched itself, as the
  standard brief warns; the orchestrator killed it.
- **I03b, the bag and the rest of the slots (2026-11-16, on `feature/inventory`).** Report `.claude/briefs/i03b-report.md`. Gated at
  `805b2c73`: 11,819 passed, 3 skipped. The bag is 30 slots from data (`bagSlots`) plus the worn bag's `capacity`; the static
  `Inventory.SlotCount` is gone, so every consumer names its inventory's active count. Two pinned digests (`AtmosphereSimulationTests`)
  moved, and the agent proved the cause: the fresh digest recomputed with 40 empty slots equals the old pin, with 30 the new one. No golden,
  fuzz or scripted-run baseline moved. Save version 10 stores the active slots and the worn items by name. A limit left for later: the
  active count is clamped to base plus the largest capacity, so data with two back slots could lose slots silently (unreachable with the
  one-slot backpack group; no validator yet). The fixture was transformed by a throwaway test rather than recorded in a window (no windows
  while the owner games).
- **I02, interaction (2026-11-16, on `feature/inventory`).** Report `.claude/briefs/i02-report.md`. Gated at `95aedf89`: 11,905
  passed, 3 skipped; no existing test, golden or fixture changed (the held stack and the trash join the digest only when they hold
  something). Every move goes through one transaction over `ISlotContainer`s, so a refusal undoes the puts already made, and a chest is
  one more container (a test `ChestContainer` proves it). Closing the panel on a full bag keeps the stack held rather than losing it; a save
  returns it first and, only when the bag is full, refuses as a session not at rest does (the autosave catches it; worth a look in I04 if a
  quit can meet it). Three small behaviours for I04 to judge: shift-click on a stack of several wearables is refused rather than taking
  one; a wearable the rules refuse does not fall through to the hotbar move; right-click into the trash refuses a different item. The
  `--move` step opens a window, like every scripted step, so it was proved by tests only. Process note: the orchestrator's `git worktree
  add` used a relative path, so this worktree nested under the inventory worktree; later ones use an absolute path.
- **I05a, the stat consumers (2026-11-16, on `feature/inventory`).** Report `.claude/briefs/i05a-report.md`. Gated at `b9aac8c9`:
  11,977 passed, 3 skipped; no digest or baseline moved (nothing worn gives factors of 1). Each stat key has one rule in `StatRules`: the
  factors (`walkSpeed`, `hungerDrain`, `thirstDrain`) multiply so that two items never sum past a whole, the rest add. Numbers for stop 3
  and I08b to weigh: armour takes 4% per point, capped at 80% (20 points); the walk factor is clamped to 0.1 to 2.5; item ranges are 0.5
  to 1.5 for walk speed and 0.25 to 2 for drains. Walk speed from gear applies with `--needs off` (unlike the cold), while drains and
  stamina follow the needs. Damage causes are data ids now; armour applies to no cause, as the owner said, and a row in `damage.json`
  would change that. A cause unknown at run time passes through unmodified (the validator refuses unknown ones at load).
- **I09, gear on the player (2026-11-16, on `feature/inventory`).** Report `.claude/briefs/i09-report.md`. Gated at `50ae2330`:
  11,996 passed, 3 skipped; no existing test, golden or fixture changed. The layer order is the groups' `layer` number, highest first, and
  the back and off-hand slots are found by their `wear` kind, so no `role` field was needed and equipment.json kept its hash. Nothing worn
  draws exactly as before (a mesh test checks the vertices); gear adds at most 9 boxes plus the off-hand item's extruded faces. Not yet seen:
  no shipped item can be worn, so the pictures need a test-only content folder with `look` rows, and they wait for the owner's windows
  (stop 4, with I04's).
- **I04, the equipment panel (2026-11-16, on `feature/inventory`).** Report `.claude/briefs/i04-report.md`. Gated at `0cf31798`:
  12,102 passed, 3 skipped. The doll's columns and rows come from equipment.json (layered groups in layer order, slots in first-seen
  order), so a seventh group gets cells with no layout edit. A real bug found and fixed: the quit, menu Exit and F6 saves threw when a stack
  was held with a full bag (only the autosave caught it); `SaveService.Write` now returns the stack first and declines to write if it
  cannot. For stop 3: `accesorio` is not in the lexicon (accessory cells unlabelled); walk speed, hunger, thirst and stamina have no noun on
  the stats line (icons only); the eleven refusal lines are English; the inventory key hints still say "left click: mine, place", stale
  since I02. Known gap: 50 slots plus the needs list at 533x400 overflows the canvas foot, as before. Screenshots wait for the owner (stop 4,
  with I09's): they need a test-only content copy with wearable rows, since nothing shipped can be worn.
- **First screenshots of the panel and the gear (2026-11-16, the owner asked for them).** Taken by the orchestrator with a test-only copy of
  `content/game-v1` in the scratchpad (13 wearable items borrowing existing icons, rehashed through a wrapper script, the locale bundle
  copied beside it). The gear draws as planned: inflated colour boxes, the pack on the back, the sleeves and the off-hand item in first
  person. Issues found, all handed to I04b at the owner's word: the held stack is not drawn when there is no mouse position (scripted runs);
  the tight layout drops the stamina chip; the doll's columns have no headings; the title is English; the refusal lines are English; the key
  hints still describe mining and placing; «espalda» is cut to «esp…» in an empty cell. The owner added an off-hand cell beside the hotbar.
- **I-merge, I-merge-fix and I-merge2: `main` into the inventory series (2026-11-18, on `feature/inventory`).** Reports
  `.claude/briefs/i-merge-fix-report.md` and `i-merge2-report.md`. The biomes series (PR #69, 472 commits) conflicted in 37 files: the save
  stays at version 10 (main stayed at 9) with main's optional `passOpen`, `save-v10.json` carries main's edits; the two clock-digest pins in
  `AtmosphereSimulationTests` moved from both sides (the world and the 30-slot bag) and were re-pinned on the merged state. Then the
  throughput series (PR #70) in 14 files: `save-v10.json` pins no bundle hash. Gated together at `c3bd3c2b`: 13,234 passed, 9 skipped,
  timing 23. Lesson: a gate run from the target's checkout uses the target's old `merge-gate.sh`; when the merge brings a new gate (here
  Release builds and timing tests in their own step), the first run fails on the new tests' budgets and the gate must be re-run on the merged
  tree. The first agent was stopped part-way by the owner; its unverified merge was committed as a WIP merge and finished by a second agent.
- **I04b, the panel's fixes and the off-hand cell (2026-11-18, on `feature/inventory`).** Report `.claude/briefs/i04b-report.md`. Gated at
  `3334359e`: 13,301 passed, 9 skipped. The held stack beside its cell without a pointer, every stat chip in every layout, headings from
  `equipment.json`'s `heading` («la ropa», «la armadura», «la apariencia», short marks when tight), the title «la bolsa», eleven Spanish
  refusal lines as `hudLines` with English in the locale, new key hints, full labels at regular size, and the off-hand cell left of the
  hotbar (above its left end where a small window leaves no room). No swap key. One timing test, `StreamedWorldTimeTests`, failed the gate
  at twice its CPU budget while another session's three agents held the load at 14 to 20; it passed an hour earlier on the same world code at
  load 5. CPU-time budgets still move under heavy contention (shared cores, cache, clock): worth knowing when two sessions gate at once.
- **I04c, bare headings (2026-11-18, on `feature/inventory`).** Report `.claude/briefs/i04c-report.md`. Gated at `b048d781`: 13,312
  passed, 9 skipped. The owner asked for the headings without their article; the boxes of the outer columns overhang into the free space
  beside the doll, so «apariencia» fits at 1280x720 in the normal font. The timing test I04b's gate failed under load passed here.
- **I06b, the climate term (2026-11-18, on `feature/inventory`).** Report `.claude/briefs/i06b-report.md`. Gated at `a773a307`: 13,330
  passed, 9 skipped. The player's temperature now reads the generator's climate (`IPlaceInfo.TemperatureAt`), so the biomes series' and the
  inventory series' two temperatures finally meet (the plan's risk "Temperature against the biomes series"): the valley unchanged, the
  highest peak 12 degrees colder. A cave reads slightly warmer than the slope above it (the lapse is by height); left for the owner's stop 2.
- **I05b, light round the player (2026-11-18, on `feature/inventory`).** Report `.claude/briefs/i05b-report.md`. Gated at `f0b6a882`:
  13,359 passed, 9 skipped. The plan assumed BasicEffect and a `LightMap`; the tree has neither: the world is drawn by the game's own GLSL
  chunk program with baked sky and block light, so the player light is two uniforms and one term in `chunk.frag.glsl`, at no measurable cost.
  The effects fallback (below OpenGL 3.3) draws no player light. A branch's content edit and another's both moving `manifest.json` conflict
  at the gate; the orchestrator merges the target into the branch and runs `scripts/rehash-bundle.sh` first.
- **I08a, the clothes (2026-11-18, on `feature/inventory`).** Report `.claude/briefs/i08a-report.md`. Gated at `1ed01a66`: 13,451 passed,
  9 skipped. Item icons are painted in code (a table of strings per icon), so new gear needs no art files. Growing the atlas moved the baked
  light golden (V depends on the atlas height) and the mip count; the next atlas growth will do the same. A shop answering «¿Tienes X?» with
  a sale needs a core grammar change (`state_have` against `request_item`); purchases use «Quiero», «Necesito», «Me das».
- **I06c, the climate model (2026-11-18, on `feature/inventory`).** Report `.claude/briefs/i06c-report.md`. Gated at `3e4f2fb9`: 13,517
  passed, 9 skipped. A lag on a value that changes walking and thirst is simulation state: without saving it a loaded game diverged
  (`ALoadedGameContinuesExactlyAsTheOriginalWouldInTheNextSession` caught it). Warmth adds in the heat too: with the warmest clothes a clear
  valley noon reads hot; for the owner at stop 2.
- **I08b, armour, accessories, bags (2026-11-19, on `feature/inventory`).** Report `.claude/briefs/i08b-report.md`. Gated at `73cb085e`:
  13,659 passed, 9 skipped. Answer-set aliases for a shop NPC change what the open decoder hears: Domingo's aliases failed the model-gated
  `OpenFallbackMeasurementTests`, so his rows stay canonical. A wearable that stacks (the torch) needed the validator's stack rule lifted;
  `Equip` still takes one at a time.
- **I07, durability (2026-11-19, on `feature/inventory`).** Report `.claude/briefs/i07-report.md`. Gated at `75b2494f`: 13,790 passed, 9
  skipped. Save version 11. Appending wear to the state digest only where it is above zero kept every existing digest; worth copying for
  later optional state. Damage wear waits for a damage cause that lists the `wear` modifier.
- **I-fuzz, CI's fuzz failure on PR #71 (2026-11-19).** Report `.claude/briefs/i-fuzz-report.md`. Since B29a the merge gate leaves the fuzz
  suite to CI, so the series' content (new nouns shifting the generator's draws) failed only there: the sentence generator could draw the
  noun «cuanto», which reads as the determiner cuánto. Fixed in the generator (`LexiconCatalog.ReadsAsDeterminer`), not the oracle. A content
  milestone should run `scripts/test.sh ci` (or at least the fuzz project) before its pull request.
- **The rocks' dotted seams (2026-11-26, on `feature/atlas-seams`).** The owner's cave pictures showed dotted pale, blue and yellow lines
  along the blocks' edges. The cause was multisampling (on at High, 4 samples): a pixel a face only partly covers is shaded once, at the
  pixel's centre even when the centre lies outside the face, so the atlas coordinate was extrapolated past the cell's 0.02-texel inset into
  the neighbouring cell (granite's neighbours are limestone and the coin icon, slate's the bedroll's foot: the seams' colours). Not cracks:
  the mesher draws one quad per face with shared corners. Fixed in `chunk.vert.glsl` and `chunk.frag.glsl`: the coordinate is `centroid`,
  and a second copy without it gives `textureGrad` its derivatives, since a centroid value's derivatives are unreliable on the edge. Seed 42's
  cavern (504,-30,176, `--msaa 4 --far-view off`) before and after: 781 pixels differ, all on block edges, 565 of them seams gone. The
  effects fallback (below OpenGL 3.3) keeps the seams under multisampling; a wider inset or an atlas gutter would cover it too.
- **The content loop builds Debug but its goldens step needs Release (2026-11-28, K05 on `feature/building`).** K05's agent found
  `scripts/content-loop.sh` building the Debug configuration while its goldens step reads a Release build, so the step failed until a
  Release build was made by hand. Not fixed (the loop is shared tooling); a later tooling milestone or the next content milestone's brief
  should say "build Release first" until it is.
- **New nouns joined the A1 list (2026-11-28, K05).** `tronco`, `losa`, `valla`, `portón` and `trampilla` are in neither of the core's
  lists, so K05 appended them to `cefr/a1.txt` with a "provisional until the language review (D-game-12)" note, as the stake's `estaca` was
  (Y10); `escalera` was already in `a2.txt`. The scene's fence block is now named `valla`.
- **A screenshot run that never exits (2026-11-28, K04).** Two of K04's far-view shots (`--far-view 2048` and `1024` with `--showcase`,
  `--frames 240`, `--screenshot`) kept their game window open for 11 and 14 hours, holding two of limited.sh's three slots, so every other
  heavy command on the machine queued behind them until the owner killed them. Not reproduced or fixed: a scripted run should end once its
  shot is saved, and limited.sh has no time limit. A later milestone should find why the far view kept the run open and give
  scripted runs a deadline.
- **The suite's time grew 33 percent at K04's gate (2026-11-28).** 836 s to 1,112 s, mostly `ProceduralChunkSourceOrderTests` (120 s to
  249 s) and `FarViewFlightTests` (127 s to 249 s), neither of which K04 changed. Another session's gate ran beside it; watch the next
  gate's numbers before acting. At K06's gate the next day it was back to 806 s.
- **A flaky allocation test (2026-11-28, K06's gate).** `ResidencyInFlightTests.Given_ASettledResidency_When_FramesRunAtTheSameEye_Then_TheyAllocateNothingOnTheGameThread(workers: 2)`
  counted 2,152 bytes allocated on the game thread where it expects 0, then passed alone. K06 does not touch streaming. Not fixed; if it
  recurs, a streaming milestone should find the allocation.
- **A zero-allocation test failed once in CI (2026-11-28, run 46093898665).** K02's
  `BlockShapesTests.Given_ManyCalls_When_ShapesAreRead_Then_NothingIsAllocated` counted 6,400 bytes on the runner; the next run passed.
  With the streaming test above, two zero-allocation assertions flaked on one day: both likely count a first-call cost (tiered JIT or a
  lazy cache). K08 should warm each up before counting.
- **Scripted placements name no reason in the forest (2026-11-28, K06 spot-check).** At `--teleport 196,206`, `--place` of stairs, a
  slab and a door at ground level beside the player answered only the generic "refused (out of reach, no item, or not placeable there)"
  (the cells hold grass and plants, or the column is protected; the log does not say which). On an owned plot the same pieces placed. Worth
  a precise refusal reason in the step's log when K08 builds its scripted hut.
- **Q02, terrain options per world (2026-11-28, on `feature/main-menu`).** Five options (mountains, hills, ocean, continents, rivers)
  over `world.json`, bounded by `WorldGenValidator` (peaks under 384 blocks cap mountains at 150 percent; the smallest valid continent cell
  caps continents at 50). Temperature and the snow line were left out: they feed the cold needs through `TemperatureContext.Snows`, so
  they would change play in the valley. The far-view pictures at the extremes were not taken: a cold 16 km far view took over 900 s per
  run, so whether the far view follows the options is untested in pictures (it reads the same composed generator). `--teleport` outside
  the valley finds no ground unless `--pass open` (the wall holds the body; existing behaviour).
- **Q01, the main menu (2026-11-28, on `feature/main-menu`).** A second MonoGame `Game` window never starts its loop, so the title and
  every world share one window (`AppGame`). The first agent waited about 11 hours for a `limited.sh` slot: all three were held by other
  sessions' processes (a merge gate hung in `dotnet test` for 15 hours and two forgotten game windows); `limited.sh` has no limit on how
  long a command may hold a slot, so a hung command blocks every session. The Load page cuts a long refusal line with an ellipsis (the
  version-3 fixture's message), to be looked at in Q04's QA.
- **Q03, the terrain sliders (2026-11-28, on `feature/main-menu`).** The sliders stay live when the world type is Valley, though the
  options change nothing there (Q02 holds the valley's chunks identical at every value), and the Load list then shows a Valley world with
  "changed" terrain. At 150 percent on 1280 x 720 two sliders show at once and the group scrolls; the ocean hint is cut at 125 and 150.
  Both go to Q04.
- **Q04's QA pass (2026-11-28, `docs/qa-reports/2026-11-28-ui.md`).** Three minor bugs (QA-2026-11-28-ui-1 to 3: the title's first
  highlight differs between identical runs, the Load summary cut at 800 x 600, the JSON parser's text in a broken save's message). Saves,
  the settings file and start flags behave as documented. Not covered, because a scripted run cannot press the title's buttons: Create,
  Load, Delete, and the Esc menu's Main menu round trip in a real run (only unit tests cover the in-process teardown). Q04 adds scripted
  title actions for that.
- **Q04, the title's fixes (2026-11-28, on `feature/main-menu`).** With scripted title steps the round trip ran for real for the first
  time: a world created from the title with changed terrain, a block placed, Main menu, Load (the world digest equal to the save's, the
  terrain reapplied, the block there), a second world, Delete; no crash, stale state or leaked threads, peak 1.5 GB. Q04's gate had one
  FLAKY test outside the series, `ResidencyInFlightTests.Given_ASettledResidency_When_FramesRunAtTheSameEye_Then_TheyAllocateNothingOnTheGameThread`
  (an allocation count on the game thread; it passed alone, `.claude/gate-logs/flaky-*` of 2026-11-28). Left: at 800 x 600 and 150
  percent the New page's hint's second line sits partly under the buttons; the greyed Valley sliders are only a little dimmer.
- **Q05, the title on every launch (2026-11-28, on `feature/main-menu`).** The owner found no menu when he started the game: Q01's rule let any start flag skip the title, and `playtest.sh` always passes `--playtest`, so his launcher never showed it (the brief's choice, not the agent's). Now only automation and `--no-title` skip it. Gate (merge `5185770d`): 14,392 passed, one FLAKY test outside the series, `GuideTurnTests.TheCursorTileIsNamedWhenTheGuideIsAskedWhatThisIs` (passed alone). Spot-check: `--playtest`, `--seed 42` and a plain launch each waited on the title with no world built. Lesson for briefs: a menu that should greet the player is checked from the owner's real launcher, not only from a plain run.
- **K08, the building close-out (2026-11-29, on `feature/building`).** Gated at merge `7395608d` (14,833 passed, 9 skipped; timing 24; no
  flaky); the 2026-11-28 gate was cut off mid-suite when that session ended and was re-run whole. The K06 finding above is fixed: a
  `--place` step names its refusal (out of reach; no item in the bag; the item makes no block; cell occupied; no block next to it; a door
  needs air above and a block below; overlaps the player; the land rules). Reach is checked before the bag, so an unreachable cell says
  "out of reach" even with nothing to place. The two zero-allocation tests above now warm up first (`BlockShapes` allocated about 37 KB on
  its first pass over every state); the 2,152-byte streaming allocation was not found, so `ResidencyInFlightTests` may still flake. The far
  view of the hut from 100 blocks was not taken (terrain hides it). Spot-check: on the owned plot stairs and a door placed, two refusals
  named "out of reach", the door opened.
- **K09, a table the player can make (2026-11-29, on `feature/building`).** Gated at merge `594c69d0` (14,845 passed, 9 skipped; timing
  24; no flaky). The branch was cut before the main merge; a sync merged `feature/building` into it (only `manifest.json` conflicted,
  re-hashed). Spot-check: `--craft table` from four `madera`, `--place table@265,37,164` placed it, and `--craft oak-stairs` changed from
  "MissingStation" to "MissingIngredients" once the table stood. Not fixed: a scene table cell broken by a cheat and refilled by the player
  counts as the scene's (cheat only).
- **Q06, settings tabs (2026-11-28, on `feature/settings-tabs`).** The long settings page became six tabs (Sound, Graphics, Distance, Interface, Gameplay, Testing), the grouping approved by the owner. Gate (merge `5f99e384`): 14,430 passed, 23 timing tests, no flaky test. Spot-check: `--title-page settings --settings-tab gameplay` shows the tab with Needs and Cheats; `--settings-tab audio` is refused with the ids listed; the agent's screenshots at 800 x 600 (100 and 150 percent) and 1920 x 1080 show no overlap. The settings hint was shortened to fit 150 percent at 800 x 600. The agent's one failing test was a stale relative link in the orchestrator's moved main-menu handover (fixed): after a `git mv` into `done/`, run the doc-link test, as the orchestrator's rules say. Not fixed: the title's Settings page ignores `--menu-scroll` (as before Q06).
- **B57, the JobPool resize test race (2026-11-29, on `feature/settings-tabs`).** CI on PR #84 (run 46202619680) failed `JobPoolTests.Given_APoolWithWorkers_When_ItIsResized_Then_ThreadsStartAndEndWithoutLosingAJob` with `Pending` 1: the test waited on its own counter, which a job bumps inside `Work()` before the worker's `_completed++` and `_running--`, so on the slower runner it read the pool one job early. The pool was right; the test now waits (bounded) for `Pending` 0 and `Completed` equal to the jobs as well. No other test in the file shares the pattern. Gate (merge `3789fc89`): 14,430 passed, 23 timing tests, no flaky test; the test passed 20 of 20 repeats. Lesson: a test that counts a thread pool's work waits on the pool's own counters, not on a counter its job bumps.
- **The second main merge into `feature/building` (2026-11-29).** PR #82 showed CONFLICTING with `main` after PR #84 (Q06 settings tabs,
  B57), so GitHub ran no CI. Merged `main` (`37bfe84d`) at `6f26d0f0`; four conflicts (`LaunchOptions.cs`: both sides' flags;
  `content/locale/manifest.json`: re-hashed; `findings.md` and the handovers README: both sides, a duplicate main-menu row dropped). Gated:
  14,883 passed, 9 skipped; timing 24; no flaky. Spot-check: an oak door placed and opened; `--settings --settings-tab graphics` opened the
  Graphics tab.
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
