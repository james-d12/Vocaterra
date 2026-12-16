# Implementation plan: Vocaterra (the game)

> **Layout note (R01, 2026-10-23):** the repository now has one root layout. `nlp/src`, `nlp/tests`, `nlp/tools` and `game/src`, `game/tests`, `game/tools` are `src/`, `tests/` and `tools/`; `nlp/docs` is `docs/nlp/`, `game/docs` is `docs/game/`; `nlp/content/v1` is `content/v1`, `game/content/*` is `content/`, `nlp/golden` is `tests/golden`, `nlp/models` is `models/`, `game/assets` is `assets/`, `nlp/scripts` is `scripts/`, `game/playtest` is `scripts/playtest`; `LICENSE` and `NOTICE` are at the root and cover the whole repository (Apache-2.0). The core is the `Vocaterra.Nlp.*` projects (since M52 and M53 one engine, `src/Vocaterra.Nlp`, and the Spanish pack `src/Vocaterra.Nlp.Es`), the game is `Vocaterra.{Game.Core,Game,Host,SpeechRender}` (`Simulation` and `MonoGame` until R16); `Vocaterra.Nlp.slnf` builds the core alone. Paths and links below were updated to match; the narrative is otherwise unchanged. Since then: `content/v1` was deleted (R02; the one bundle is `content/game-v1`) and CI runs from `.github/workflows/ci.yml` (2026-10-31).

This is the plan for the game: the game projects (`Vocaterra.Game.Core`, `Vocaterra.Game`, `Vocaterra.Host`, `Vocaterra.SpeechRender`), `content/game-v1`, `assets/` and `docs/game/`. The language core (`Vocaterra.Nlp.*`) has its own plan
(`docs/nlp/implementation-plan.md`) and decisions; this file never plans core internals. Since 2026-10-21 (D-game-7) one orchestrator runs both. Owner decisions are in `docs/game/decisions.md`. Status values: `planned`, `in progress`,
`in review` (on its branch, not yet merged), `done` (merged to main and gated; for the S series, merged to `feature/prototype` and gated), `blocked` (names the blocker).

## 1. Decisions taken

- **The core by project reference** (D-game-7, 2026-10-21; before it: packages from a submodule's local feed). `Vocaterra.Game` and
  `Vocaterra.Host` reference the projects under `src`; the game never copies core source (core ADR 0009). A call the core does not
  expose is a core milestone in `docs/nlp/implementation-plan.md`, never a workaround in the game. (`docs/game/CORE_REQUESTS.md`, the request file of
  the two-repository era, was closed when the repositories merged; its open rows became M28b to M28d in the core's plan.)
- **Console host until the engine is decided** (D-game-1). The host is engine-agnostic: no engine code under `src/Vocaterra.Host`.
- **Game words live here**, not in the core. The core knows effect kinds and host event names only as opaque strings.
- **Content tool:** the core's ContentBuilder (`tools/Vocaterra.Nlp.ContentBuilder`), run from source by the root `scripts/content.sh`.
- **Model policy:** Haiku 5.5 by default, Sonnet 5.5 for design-heavy milestones, Opus only on the owner's request.
- **The prototype brief** (D-game-8, owner, 2026-10-21): a 3D first-person voxel slice on MonoGame (forest, path, village stall, river; three
  NPCs; five target phrases), speech rules D-game-9, learning measurement D-game-10, full colour (D-game-6 amended), the Spanish reviewer
  deferred with a provisional workaround (D-game-12). The S series was built on the integration branch `feature/prototype` until 2026-10-22; it then merged into `main` until 2026-10-23, and since then work goes to a feature branch, never `main`.

## 2. Repository layout

```
Vocaterra.sln                 the solution for the whole repository: the core's projects (Vocaterra.Nlp.*) and the game's
Vocaterra.Nlp.slnf            the core alone
Directory.Build.props         shared build settings (net10.0, nullable, warnings as errors, deterministic), the core's packing rules and, for the game, the Linux-only native trim (G7)
Directory.Packages.props      central versions for both halves (third-party packages only)
nuget.config                  nuget.org only
global.json                   the .NET SDK pin (10.0.402, latestPatch)
src/Vocaterra.Game.Core/      the game's engine-free systems: the world and its tick, the session, the guide, the language systems, the screens'
                              models and their keys (references the core's projects, no package, no engine; folders in architecture.md)
src/Vocaterra.Game/           the MonoGame front-end (the only engine code): the window, the drawing, the devices, the UI's layers
src/Vocaterra.Host/           the console host: loads a bundle, evaluates lines, runs the text loop
src/Vocaterra.Nlp/            the language core's engine, and src/Vocaterra.Nlp.Es/ its Spanish pack (their own plan, decisions and docs under docs/nlp/)
tests/                        one test project per source project, their folders mirroring the sources' (R16)
tools/Vocaterra.SpeechRender/ the speech prerender tool (the core's tools are beside it)
content/game-v1/              the repository's one content bundle (R02); content/locale/ the English text (C series)
assets/                       CC0 art, fonts and sounds (assets/ATTRIBUTION.md)
docs/game/                    the game's living documents (index: docs/README.md); research, handovers and QA reports sit in docs/ by kind
scripts/content.sh            validate, hash, cefr-check, lint, pack, verify-pack through the core's content tool
scripts/merge-gate.sh         the orchestrator's merge gate (both halves)
.claude/agents/orchestrator.md   the orchestrator's role file (the entry point for a session)
.github/workflows/ci.yml      CI: build, test, grammar replay, LanguageTool (D-game-3, active since 2026-10-31)
```

The S series adds `src/Vocaterra.Simulation/Voxel/` (S1; now `src/Vocaterra.Game.Core/Voxel/`; the 2D simulation, generator and light map are removed at S4),
`content/game-v1/game/scene.json` (the hand-authored route), `content/PHRASES.md` (the phrase sheet, S5), `content/game-v1/speech/` (pre-rendered
lines, S9), `docs/game/design/prototype-brief.md` and `docs/game/scenario-plan.md` (the brief and its plan) and `docs/research/2026-10-21-noun-town/` (D-game-11).

## 3. Rules every agent follows

1. **The core as it is.** A game milestone edits the game projects, their tests, `content/game-v1`, `assets/` and `docs/game/` only: no copied core source, no edit to a `Vocaterra.Nlp.*` project, `content/v1` or `docs/nlp/`. A missing call or a bug in
   the core is reported in the milestone's report with the call and the reason, and the orchestrator plans it as a core milestone.
2. **Determinism is the host's job.** The core is deterministic when the host supplies its inputs: the world seed, the stored time (Unix
   seconds, passed in), the learner model and the repeat counts (`RepeatCounts.Next`, core M19d). The host never draws its own random
   numbers, except world generation in `Vocaterra.Game.Core` (`World/Generation/`), which is a pure function of the world seed through its own seeded generator
   (`WorldRng`); never `System.Random`, never the clock, and no `Math.Sin` or `Math.Pow` in generation. Only the interactive text loop reads the clock; a `--transcript` run uses a fixed time. Dictionaries that reach output are
   ordered with `StringComparer.Ordinal`. Culture is invariant.
3. **Engine code only in `src/Vocaterra.Game`** (D-game-1, later a Godot front-end of its own). Never in `src/Vocaterra.Host` or
   `src/Vocaterra.Game.Core`, which takes no packages at all and holds the game's logic (`docs/process/code-guidelines.md`; its
   `ArchitectureRulesTests` gate it). A screen in Core names keys as `GameKey` and reads the frame as `IInputFrame` (D-p2-1a).
4. **Content procedure.** Every edit to `content/game-v1` (from the repository root): `scripts/content.sh validate`, then
   `scripts/content.sh hash content/game-v1 --bundle-id game-v1` (rewrites `manifest.json`), then `scripts/content.sh validate` and the tests.
   Files that come from the Wiktionary import keep `generatedBy: wiktionary-import` in `provenance.json` and their CC BY-SA notice in
   `ATTRIBUTION.md`. New hand-authored files are listed in `provenance.json` with `generatedBy: hand-authored`.
   A content milestone also runs `scripts/content.sh cefr-check content/game-v1 --level a2` (the bundle's ceiling since V08; `--level a1`
   is a report) and the host's `--validate-content` (each lesson's Spanish within its own `level`); the tool checks dialogue templates only
   (core finding), so prompt text is checked by hand.
5. **Scenes are design, not code.** A scene is intents, slot grammars, prompts, dialogue pools, agent state machines and effects, all in the
   bundle. The host maps the core's host events and effect kinds to game state; the core does not learn game words.
6. **Build hygiene.** `dotnet build Vocaterra.sln -warnaserror` and `dotnet format Vocaterra.sln --verify-no-changes` (from the root) stay
   clean. Public types have `///` summaries. No new package outside the root `Directory.Packages.props`.
7. **Branches and commits.** One branch per milestone (`G<nn>-<name>`, `P<nn>-<name>`, `S<nn>-<name>` or the orchestrator's name), commit
   prefix `G<nn>: <title>`, `P<nn>: <title>` or `S<nn>: <title>`, trailers as the orchestrator's brief says. Agents do not push.
8. **Nothing is gated behind language or voice** (D-game-8). Every failure (a wrong phrase, an uncertain recognition, a dead microphone, a
   timeout) has a recovery path: retry with help, a choice, typing, "no sé", or simply walking on. Objectives complete by host events and the
   inventory, never by a language score.

## 4. Milestones

The session handovers that stood here (2026-10-21 and 2026-10-22) are in [`docs/handovers/`](../handovers/README.md). The milestone table:

| ID | Milestone | Status | Model | Depends on |
| --- | --- | --- | --- | --- |
| G0 | Repository setup: submodule at `db39999`, local feed, content tool, role file, requests file, gate, this plan | done (merged 2026-10-21) | Haiku 5.5 | core M19e |
| G1 | Adopt the core's M19d API: `RepeatCounts.Next` and `ConversationContext.Next` replace `NextRepeatCounts`; show `PromptSpec.Text` before each turn; README and ARCHITECTURE for the submodule route | done (merged 2026-10-21, `0eece5c`) | Haiku 5.5 | G0 |
| G2 | Re-sync `content/game-v1` with the core sample (prompt `text`, the generic intents, the blacksmith's `confirming` state, the stale `ATTRIBUTION.md` wording); decide D-game-4 | done (merged 2026-10-21, `1452c4c`); D-game-4 decided: diverge | Haiku 5.5 | G1 |
| P1 | Simulation skeleton and surface world: `Vocaterra.Simulation` (no packages, no engine, `net8.0;net10.0`), seeded `WorldRng` (SplitMix64), noise, 32 x 32 chunks, heightmap terrain, grass and trees, spawn, fixed 60 Hz `Step(commands)`, player gravity, walking, jumping, tile collision | done (merged 2026-10-21, `9e40db9`) | Sonnet 5.5 | D-game-1 |
| P2 | MonoGame front-end skeleton: `Vocaterra.MonoGame` (3.8.6 DesktopGL), no content pipeline, placeholder tiles drawn in code, camera, input to commands, CC0 font with the Spanish letters | done (merged 2026-10-21) | Sonnet 5.5 | P1 |
| P3 | **The guide, typed (smallest slice proving the core in game):** `Vocaterra.Game` (`GameSession`, `GuideService`, `WorldFacts`), the guide in the bundle (`ask_directions`, `ask_what`, `ask_help`), dialogue panel; `¿dónde está el árbol?` gets a reply and an arrow | done (merged 2026-10-21) | Sonnet 5.5 (scene and session API), Haiku 5.5 (content) | G1, G2, P2 |
| P4 | Nouns, word progress, greyscale: `game/nouns.json`, `lexicon/world.json`, `NounCatalog`, `WordProgress`, the D-game-6 rule, CPU-made grey atlas, `name_object` intent, journal | done (merged 2026-10-21, `00c6c44`) | Haiku 5.5 | P3 |
| P4b | Spaced colour and the guide's review (D-game-6 amended): growing gaps (10 min, then 1 h, or a new session), early uses logged without colour, the guide asks "¿Qué es esto?" about a due word with the pointer on its nearest example; scripted time skip for the demo | done (merged 2026-10-21, `b433647`, fix `9ce62ef`) | Sonnet 5.5 | P4 |
| P5 | Spoken input: push-to-talk, microphone (MonoGame `Microphone`, PortAudioSharp2 fallback), Vosk small, evaluation on a worker thread | done (merged 2026-10-21, `96d4907`) | Sonnet 5.5 | P3 |
| P6 | Mining, building, inventory (durability, drops, hotbar placement, 40 slots with a 10-slot hotbar; the player starts with `hacha` and `pico`) and the **wider world of things** (section 4.3: new surface tiles and items, each in `game/nouns.json` with the colour rule) | done (merged 2026-10-21, `57244dd`) | Haiku 5.5 | P1, P2, P4b |
| P6b | **Crafting and the guide's crafting answers** (owner, 2026-10-21; section 4.3): recipes in `game/recipes.json`, stations (`mesa`, `horno`), crafting panel; the guide answers "¿cómo hago una mesa?" (recipe, station, what is missing) and "¿dónde hay arena?" (where a material comes from and the nearest source) | done (merged 2026-10-21) | Sonnet 5.5 (design), Haiku 5.5 (content) | P6, G6 |
| P7 | Caves (worms, cellular automata), ores, full forest vegetation, flood-fill lighting; ores `carbón`, `cobre`, `hierro`, `oro` join the catalogue and the recipes (`antorcha` from `madera` and `carbón`, metal tools at the `horno`) | done (merged 2026-10-21) | Haiku 5.5 | P1, P6, P6b |
| P8 | The guide speaks (Kokoro through the core) | superseded by S9 (2026-10-21, D-game-8) | Haiku 5.5 | P5, CR-006 |
| P9 | Save and load, playtest build and checklist | superseded by S10 and S12 (2026-10-21, D-game-8) | Haiku 5.5 | P4, P6, P7 |
| P10 | Godot spike (optional): the same seed and guide turn in Godot 4 .NET; a note on the cost of the move | planned (optional, after the S series) | Sonnet 5.5 | P4 |
| G3 | Innkeeper scene (section 4.1) | superseded by S5 and S6 (2026-10-21, D-game-8) | Sonnet 5.5 for the scene design, Haiku 5.5 for the content checklist | G2, P9 |
| G4 | Quest-giver scene (section 4.2) | superseded by S5 and S6 (2026-10-21, D-game-8) | Haiku 5.5 | G3 |
| G6 | Core bump to `53c52b7` (M26a to M26e) and adoption: drop the CR-012 double evaluation, the CR-013 `esta` lexicon entry if no longer needed, read `nouns.json` with `TryReadHostFile` (CR-007), word lists from `PipelineResult.Words` (CR-002), the guide's world line through host slots (CR-003), the named answer through `PipelineResult.Answer` where it fits (CR-004), `word.<lemma>` extra skills (CR-005) | done (merged 2026-10-21; core pin `53c52b7`) | Haiku 5.5 | P6 |
| G7 | Build trim and licence: Linux-only native assets (owner, 2026-10-21; about 1.5 GB less per build), `LICENSE` (MIT, D-game-2) and README licence lines | done (merged 2026-10-21) | Haiku 5.5 | P6b |
| G8 | The spoken-mistake test (`SpokenModelTests.AMistakeInASpokenLineIsHeardAsSaidAndTheCoreCorrectsIt`, section 4.6 R01 findings): Vosk hears `a dónde está la árbol` for Kokoro's `dónde está la árbol`. Fix the cause if it is the game's (stale cache clip, synthesis settings) with a regression test; a core Asr cause is reported as a core gap; if the recognizer only prefers the bundle's own `a dónde`, allow an optional leading `a ` and keep the `la árbol` assertion. No edit to `content/game-v1`. Owner-approved 2026-10-26; branch `G8-spoken-mistake`, gated into `feature/language-packs` | done (merged to `feature/language-packs` 2026-10-27, `00ff1e5`) | Haiku 5.5 | R01 |
| R1 | Research: Terraria-inspired prototype (guide NPC by text and speech, mining, building, movement, forest biome, map and cave generation, language progress tracking, known nouns in colour and unknown in greyscale, inventory) on MonoGame; findings in `docs/research/` | done (merged 2026-10-21, `0e8d601`); proposals await the owner | Opus 5.5 (owner's request) | G0 |
| R2 | Research: the same game on iOS and Android (desk research, no spikes; owner's request 2026-10-30): what carries over, what changes (platform heads, file seams, touch controls, phone UI, drawing budget, Vosk on Android and iOS, JSON under trimming, lifecycle, ARM64 results, toolchain and stores), size, order, owner questions; findings in `docs/research/2026-10-30-mobile-feasibility.md` | done (on `feature/mobile-research`); proposals await the owner | Opus 5.5 (owner's session) | none |
| S0 | Plan and docs for the prototype brief: D-game-8 to D-game-12, D-game-6 amended, this section, the brief as Markdown, READMEs, Noun Town research moved | done (merged to `feature/prototype` 2026-10-21, `0a60928`) | Haiku 5.5 (docs) | `docs/game/scenario-plan.md` |
| S1 | 3D voxel simulation, headless (`Vocaterra.Simulation.Voxel`, `scene.json`, `PlayerBody3D`, `BlockRay`) | done (merged to `feature/prototype` 2026-10-21, `d2329cb`) | Sonnet 5.5 | S0 |
| S2 | First-person voxel front-end (mesher, renderer, camera, figures, beacon; 2D UI over the scene) | done (merged to `feature/prototype` 2026-10-22, `c5af3d6`) | Sonnet 5.5 | S1 |
| S3 | The scenario world and the guide in 3D (`WorldFacts3D`, the route layout, new nouns) | done (merged to `feature/prototype` 2026-10-22, bundle `5b9d0dab…`) | Haiku 5.5 | S2 |
| S4 | Gather, craft, the camp objective; retire the 2D slice (tag `2d-slice-p7`) | done (merged to `feature/prototype` 2026-10-22, bundle `1e13e231…`) | Haiku 5.5 | S3 |
| S4b | The `--greyscale` A/B switch in 3D (D-game-6 amended; S4 left a stub) | done (merged to `feature/prototype` 2026-10-22) | Haiku 5.5 | S4 |
| S5 | Content: `content/PHRASES.md`, the stall and the villager, `request_item`, constrained prompts; Opus review pass (D-game-12) | done (merged to `feature/prototype` 2026-10-22, bundle `c3cac003…`) | Sonnet 5.5 (design), Haiku 5.5 (content) | S0 |
| S6 | NPC exchanges in the world (`NpcService`), filling the bottle, the transfer moment | done (merged to `feature/prototype` 2026-10-22, bundle `eb4f0951…`) | Sonnet 5.5 | S3, S5 |
| S7 | Speech UX: mic check, cancel, watchdog, heard-vs-expected, buttons, choices, uncertainty rule, constrained prompts | done (merged to `feature/prototype` 2026-10-22, bundle `c3ad62fe…`) | Sonnet 5.5 | S6 |
| S8 | Phrase progress and fading scaffolds; the review extended to phrases | done (merged to `feature/prototype` 2026-10-22) | Sonnet 5.5 | S6 |
| S9 | NPCs speak: pre-rendered Kokoro lines in the bundle | done (merged to `feature/prototype` 2026-10-22, bundle `f5f28b88…`); **the owner listens to every WAV** (`docs/game/speech-checklist.md`, D-game-12 step 4) | Haiku 5.5 | S5, S6 |
| S10 | Save, sessions, resume (P9 re-scoped) | done (merged to `feature/prototype` 2026-10-22) | Haiku 5.5 | S4, S8 |
| S11 | Checks (pre, post, recall), the session log and the report script | done (merged to `feature/prototype` 2026-10-22, bundle `cd63077b…`) | Haiku 5.5 | S8, S10 |
| S12 | Playtest build and facilitator checklist | done (merged to `feature/prototype` 2026-10-22); **the owner's pre-flight** (`docs/game/playtest.md` section 12) | Haiku 5.5 | S7, S9, S11 |
| S13 | The large world: 384 x 384 x 128 generated terrain, mountains, cliffs, the river and waterfall, sites, the player's cliff camp and trail, view-distance rendering (`docs/game/scenario-plan.md` section 8) | done (merged to `feature/prototype` 2026-10-22) | Sonnet 5.5 | S12, D-game-14 |
| S14 | The look: code-drawn pixel-art textures, tree species, undergrowth, sun shading, AO, sky, clouds, haze, water, `--quality` presets | done (merged to `feature/prototype` 2026-10-22, `849fd52`) | Sonnet 5.5 | S13 |
| S15 | The village, props, humanoid characters, the reference-B dialogue panel, the HUD icons and recipe panel, the F5 view, the first-person arm without its outline | done (merged to `feature/prototype` 2026-10-22, `788f5a1`) | Sonnet 5.5 | S14 |
| S16 | The English guidance layer (D-game-13) and the data-driven lesson runner | done (merged to `feature/prototype` 2026-10-22, bundle `4be20d61…`) | Sonnet 5.5 | S12, D-game-13 |
| S17 | The opening at the cliff camp, the guide's 5 to 10 minute lesson, the ending; new phrases, checks, Opus pass, speech | done (merged to `feature/prototype` 2026-10-22, `b0ebf5f`, bundle `9582e14f…`); **the owner listens to the 72 new WAVs** (`docs/game/speech-checklist.md`) | Sonnet 5.5 | S13, S16, D-game-15 |
| S17b | The talk key (V) shown in the dialogue in every state; the microphone check, the game's own errors and key hints in English (owner's playtest notes) | done (merged to `feature/prototype` 2026-10-22, `678e5a2`) | Haiku 5.5 | S17 |
| S19 | The learner's record: every spoken and typed input, the nouns and verbs used (from the core's word readings), the lessons completed; save version 2 (D-game-16) | done (merged to `feature/prototype` 2026-10-22, `c92e486`) | Haiku 5.5 | S17, D-game-16 |
| S19b | Check answers do not count in the word record (owner); old saves lose the check uses their history holds | done (merged to `main` 2026-10-23, `7fda074`) | Haiku 5.5 | S19, S24 |
| S20 | The book: the journal as an openable book with Nouns, Verbs, Phrases, Lessons and What I said pages (D-game-16) | done (merged to `feature/prototype` 2026-10-22, `ee2ec79`) | Haiku 5.5 | S15, S19 |
| S20b | Replay any noun or phrase from the book (speaker button, slow with Shift); card recordings for the 12 block nouns; heard-only phrases play their NPC line | done (merged to `main` 2026-10-23, `b9c64de`, bundle `e244285b…`); **the owner listens to the 24 new card WAVs** | Haiku 5.5 | S20, S24 |
| S21 | F8: the in-game bug and feature report, saved as Markdown with a screenshot, game state, recent turns and the session log tail; local only (D-game-17) | done (merged to `feature/prototype` 2026-10-22, `917d2c4`) | Haiku 5.5 | S19, S20, D-game-17 |
| S18 | The playtest refresh (build, checklist, report, launcher message; the consent text mentions that the book keeps what the player said; the facilitator collects the F8 reports) | done (merged to `feature/prototype` 2026-10-22, `3c9a741`); **the owner's pre-flight** (`docs/game/playtest.md`) | Haiku 5.5 | S15, S17, S17b, S20, S21 |
| S22 | The second pass's known issues: an uncrowded conversation screen, the F10 label, measured session durations, a Vosk route step and test, thin pergola posts, the book in greyscale, the book item for old saves | done (merged to `feature/prototype` 2026-10-22, `8609183`) | Sonnet 5.5 | S18 |
| S23 | LanguageTool over the game's Spanish: strings extractor, first waiver round, the `si quiero` and `traveller` findings, an advisory gate step (required after the waiver round) | done (merged to `feature/prototype` 2026-10-22, `ddb834a`); the gate's game-v1 grammar step is required | Haiku 5.5 | S22, core M30, D10 |
| S24 | The audio system (mixer, ducking under the voices, silence while the microphone records), interaction and progress sounds; CC0 packs plus code, no music (D-game-18) | done (merged to `main` 2026-10-22, `9291bab`); **the owner listens to the cues once** (judged by name and length only) | Sonnet 5.5 | S23, D-game-18 |
| S25 | Ambient beds by place (birds, wind, river and waterfall, village, fire, dusk insects) and footsteps per surface | done (merged to `main` 2026-10-23, `6c73d63`); **the owner listens once** | Haiku 5.5 | S24 |
| S26 | Verbs in the lessons: a yo/tú unit in session 1, lesson "Personas" (él/ella/usted, nosotros, ustedes/ellos) in session 2; lessons unlock by session and replay from the book; Opus pass, speech (D-game-19) | done (merged to `main` 2026-10-23, `7748348`, bundle `becd2669…`); **the owner listens to 62 new WAVs** | Sonnet 5.5 | S25, D-game-19 |
| S27 | Verbs, session 3: "Ayer y mañana" (ir a + infinitive, a few preterite forms, time words) | done (merged to `main` 2026-10-23, `ca27650`, bundle `492cbe4b…`); **the owner listens to 44 new WAVs** | Sonnet 5.5 | S26, core M49 |
| S28 | The book remade as a book (two-page spread, ribbons, page turn) with conjugation tables (used, taught, hidden until taught) | done (merged to `main` 2026-10-23, `f966590`) | Sonnet 5.5 | S20b, S27 |

**Standing direction (owner, 2026-10-22, late):** finish the queued milestones (M50, S19b, S20b, S25, S26, M49, S27, S28) and push each
to `main`. Do not work on the German milestones (M31 to M48, D14); they wait until much later. After the queue, the orchestrator researches
and makes its own improvements to the game on a new branch, `feature/experiment` (not `main`).

Each milestone ends with the gate in section 6 and a line in section 5. Since 2026-10-22 (owner) every milestone is gated with
`scripts/merge-gate.sh "S<nn>:<branch>"` from the `main` checkout and pushed straight to `main`. Since 2026-10-23 (owner) nothing is
merged into or pushed to `main`: milestones are gated with `GATE_TARGET=<feature branch>` and pushed to that branch, and the owner merges
it into `main` by pull request. S0 to S23 were merged into
`feature/prototype`, which `main` fast-forwarded to; that branch is retired.

Prototype order (owner, 2026-10-21): G1 and G2 run alongside P1 and P2 (P1 and P2 do not use the packages); then P3, the smallest vertical
slice; then P4 to P9; P10 is optional. Details, demos and test approaches per milestone: `docs/archive/game/research/prototype-plan.md`; reasons and
sources: `docs/research/2026-10-21-prototype-research.md`. G5 is replaced by D-game-1 and P2.

### 4.1 G3: the innkeeper (design, moved from the core's plan section 7.4)

The first new NPC scene, chosen from the loop the core's design names (spells, trade, quests, dialogue): trade and spells exist, quests and
everyday dialogue are the gaps. The innkeeper is an NPC with a small everyday exchange.

| Scene / NPC | New intents | Example utterances | Slots |
| --- | --- | --- | --- |
| Innkeeper (`innkeeper`) | `order_item` | quiero una cerveza; dos panes, por favor | item, qty |
| | `ask_directions` | ¿dónde está la herrería? | place |
| | `ask_name` | ¿cómo te llamas? | |
| | `introduce_self` (exists in the core sample) | me llamo Ana; soy Ana | name (`[WORD:name]`) |
| | `farewell` (exists) | adiós; hasta luego; hasta mañana | |
| | `thank` (exists) | gracias; muchas gracias | |

Cross-cutting, used by every NPC: `confirm` and `deny` (exist in the core sample; `sí; claro; vale, acepto` and `no; no, gracias; ahora no`).

Checklist per new intent: an intent definition with its required slots, at least two slot grammars, a keyword rule and at least five examples
(one with a typical learner error); answer sets where a constrained prompt needs them (`food-drink`, `places`, `yes-no`); open and
constrained prompts for the scene (about twelve, with difficulty); dialogue pools `<intent>_reply` with at least three variants using
template filters, plus `greet_reply`, `not_understood` and the innkeeper's pools, all passing `cefr-check` at A1 and A2 (extend `cefr/a1.txt`
and `cefr/a2.txt` by hand where a template needs a word); the innkeeper's agent in `agents/innkeeper.json` with its variant pools (the
core's bundle format has `agents/`, not `npcs/`; check the core's `docs/nlp/pipeline.md` and the loader before adding any file kind); effects
entries (`order_item` maps to a tavern price curve through the host, not in the core); no change to the feedback policy or the evaluation
config.

The core needs no change for this scene. `[WORD:slot]` already exists in the core (M17b-core): it matches one all-letter token (accents and
ñ included; no digits, punctuation or hyphens), binds the normalized text, and the bound word carries no reading, so it never triggers
`vocab.unknown`, the agreement check or a recast. Known limits to document: hyphenated names do not match, and recasts print names in lower
case. The DSL has no tense constraint, so `report_quest` (G4) accepts any form of the verb; person agreement is still checked.

Gates: the section 6 gate; `cefr-check` clean at A1 and A2; the bundle validated, hashed and re-tested; the host demo lines for the scene
(`--transcript ... --prompt <id>`) recorded in the README; the innkeeper's utterances evaluated through the host with the expected errors.

### 4.2 G4: the quest giver (design, moved from the core's plan section 7.4)

| Scene / NPC | New intents | Example utterances | Slots |
| --- | --- | --- | --- |
| Quest giver (`captain`) | `ask_quest` | ¿tienes trabajo para mí?; ¿hay una misión? | |
| | `report_quest` | he matado tres arañas; maté tres arañas | target, qty |

The quest giver's state machine: idle, then offering_quest (`confirm` or `deny`), then quest_active (`report_quest` with the right target and
quantity), then quest_done. Quest rewards are a game curve (`effects`); the host decides what a finished quest changes. The per-intent
checklist of G3 applies. Answer set `quest-targets` is new. Its `report_quest` example needs at least one wrong-tense learner error to show
the known limit above.

### 4.3 The wider world of things and crafting (owner, 2026-10-21; design for P6, P6b and P7)

The owner asked for more things to name and for crafting, with the guide answering how to make things and where to find materials.
Decided: crafting comes after P6 and before P7 (surface materials first; caves add ores), and some recipes need a station (Terraria style).
Every tile and item below is a catalogue noun in `game/nouns.json` and follows D-game-6 (spaced colour); the word list stays single-word
nouns at A1 or A2 so the slot grammars stay simple. The agents check each lemma's noun reading and gender in the bundle's lexicon and add
missing ones to `lexicon/world.json`; words outside A1 go to the A1 or A2 list with a note for the owner's content review.

| Milestone | Tiles (in the world) | Items (in the inventory) |
| --- | --- | --- |
| P6 | `tierra`, `hierba`, `piedra`, `árbol`, `arena`, `flor`, `seta`; placed: `madera` (planks), `puerta`, `mesa`, `silla`, `cama`, `caja` | `madera`, `piedra`, `tierra`, `arena`, `flor`, `seta`, `hacha`, `pico` |
| P6b | placed: `horno`, `cristal`, `ladrillo` | `espada`, `puerta`, `mesa`, `silla`, `cama`, `caja`, `horno`, `cristal`, `ladrillo` |
| P7 | ores `carbón`, `cobre`, `hierro`, `oro` (caves) | the same, plus `antorcha` |

Recipes (P6b; numbers are a first pass for the playtest, kept in `game/recipes.json`, never in code):

| Station | Recipe |
| --- | --- |
| by hand | `mesa` ← 10 `madera` |
| `mesa` | `puerta` ← 6 `madera`; `silla` ← 4 `madera`; `cama` ← 15 `madera`; `caja` ← 8 `madera`; `espada` ← 2 `madera` + 6 `piedra`; `horno` ← 20 `piedra` + 4 `madera` |
| `horno` | `cristal` ← 2 `arena`; `ladrillo` ← 2 `piedra` |
| P7 adds | `antorcha` ← 1 `madera` + 1 `carbón` (by hand); metal tools at the `horno` |

The guide's crafting answers (P6b, Sonnet for the design, the content by Haiku):
- `ask_craft`: "¿cómo hago una mesa?", "¿qué necesito para una puerta?", "¿cómo se hace un horno?". Slot `item` (a catalogue noun).
  The answer names the ingredients with their numbers, the station, and what the player is missing from the inventory: "Para una puerta
  necesitas seis bloques de madera. Usa la mesa." / "Te faltan dos." Mass nouns (`madera`, `piedra`, `arena`, `tierra`) are marked
  `mass` in `nouns.json` and counted with `bloques de`.
- `ask_find`: "¿dónde hay arena?", "¿dónde encuentro madera?", "¿de dónde sale la madera?". Slot `material`. The answer says where the
  material comes from (`sources` in `nouns.json`: `madera` from `árbol`) and the nearest source, with the P3 arrow: "La madera sale de los
  árboles. Hay un árbol allí, a la izquierda, a cinco bloques." The world line uses the CR-003 workaround (the game renders it).
- An item the game does not know or has no recipe gets a pool line ("Eso no se hace.").
- Crafting panel: recipes the player can make here, with Spanish labels drawn by the colour rule (a grey icon until the word is coloured);
  seeing a label counts as "read", never as a spoken credit. Crafting itself is plain game logic in `Vocaterra.Simulation` (inventory
  arithmetic, deterministic), the recipe data in the bundle, the panel in `Vocaterra.MonoGame`.

### 4.4 The prototype scenario (the S series; owner's brief v1.2, D-game-8)

The design of record is `docs/game/scenario-plan.md`: section 2 maps the brief to the codebase, section 4 gives each milestone's deliverables and
demo, section 5 the determinism and boundary rules that carry over, section 6 the possible core gaps (M29a, M29b), section 7 verification.
The brief itself is `docs/game/design/prototype-brief.md`. Order: S0, then S1 beside S5 (disjoint folders), then S2, S3, S4, S6, then S7 beside S8 only if
their files stay disjoint (otherwise one after the other), S9, S10, S11, S12. P8, P9, G3 and G4 are superseded (section 4 table); the
blacksmith and spell material leaves `content/game-v1` in S5 (the core's sample keeps it). The route: spawn in a forest clearing with the camp
(a `mesa`, an unlit fire ring, the guide), a path south-east to the village (a stall with an awning, three houses, a signpost `Tienda / Río`),
the riverbank (water, a bridge). The five phrases: "¿Qué necesitas?", "Quiero agua, por favor.", "¿Quieres pan?", "Sí, por favor." /
"No, gracias.", "¿Dónde está el río?".

### 4.5 Experiments on `feature/experiment` (the X series; owner's standing direction, 2026-10-22)

The owner: "I want you to research and make improvements to the game against a new branch called feature/experiment for any changes you come
up with." The X series is the orchestrator's own work. It is planned here, gated with `GATE_TARGET=feature/experiment` from a
`feature/experiment` checkout, and pushed to that branch only, never `main`. The rules are the same as everywhere else: briefs, model
policy, machine resources and the merge gate. A change that needs an owner decision (a licence, scope, a D-number) is brought to the owner,
not made. The German milestones stay parked (D14).

| ID | Experiment | Status | Model | Depends on |
| --- | --- | --- | --- | --- |
| X00 | Research: a ranked backlog of improvements (learning effect, player experience, robustness, technical debt), with evidence from the code, plans, findings and screenshots | done (`docs/research/2026-10-23-improvement-backlog.md`, R01 to R18) | Sonnet 5.5 | S28 |
| X01 | Saves survive content updates: a save made under an older bundle loads under a newer one (learner record, lessons, phrases, inventory and world edits kept where their ids still exist; the rest dropped and logged), instead of being refused; a strict mode keeps the refusal for the playtest's frozen bundle | done (merged to `feature/experiment` 2026-10-23, `bf90201`) | Sonnet 5.5 | S28 |
| X02 | Core M51: `ir` + a bare infinitive (`voy comer`) flagged | done (merged to `feature/experiment` 2026-10-23, `e70441c`; see core §5b M51) | Sonnet 5.5 | M49 |
| X03 | Book polish: the right page scrolls; `vamos` glossed "we go" in What you said; ser and estar glossed apart ("to be: what", "to be: where or how") | done (merged to `feature/experiment` 2026-10-23, `08152fb`, bundle `2156744b…`) | Haiku 5.5 | S28 |

| X04 | Session summary card from the learner's record (R01), and a second try after "No sé" in the same session (R02) | done (merged to `feature/experiment` 2026-10-23, `6e14821`) | Haiku 5.5 | X01 |
| X05 | Autosave at safe points, and a crash handler around `game.Run()` that writes a crash report next to the F8 reports (R04) | done (merged to `feature/experiment` 2026-10-23, `001d75a`) | Haiku 5.5 | X01 |
| X06 | Review deck: a session warm-up of due items, a "Review now" button in the book, and a `review` lesson step that brings earlier phrases back inside later lessons (R06, R07) | done (2026-10-30, merged by PR #17): the deck, the warm-up offer, Review now, the `review` step type, tests; the `review` steps in Personas and Ayer y mañana came with V10; no scripted run of a warm-up is recorded | Sonnet 5.5 | X03, X04 |
| X07 | Tools for the owner: `--mic-lab` (measure the real microphone path) and `--bench-route` (a real-GPU benchmark). Built only: the agent runs neither (R03 first half, R13) | planned | Haiku 5.5 | X05 |
| X08 | UI scale and readable text: a text-scale setting and layouts that hold at larger sizes (R09) | done (merged to `feature/experiment` 2026-10-23, `f3cf721`) | Sonnet 5.5 | X03 |
| X09 | Playtest tooling: per-step evidence in the report, and a test that keeps the playtest documents' counts equal to the bundle (R10; the counts drifted in S26, S27 and S28) | planned | Haiku 5.5 | X04 |

**Waiting on the owner** (from X00's open questions; not planned until answered):
- R05: may the pre-check stop early for a lost beginner?
- R12: may lessons adapt per learner?
- R14, R15, R18: numbers, more NPCs and orders, before or after the first pilot?
- R11: a title screen now?
- the voices for new NPCs;
- running the mic lab, the GPU bench and the pre-flight;
- the pilot's date.
The rest of the backlog (R08 feedback audit, R16 technical debt, R17 small issues) follows the first batch.

### 4.6 Repository milestones (R01, R02; owner, 2026-10-23)

Two-digit `R01`, `R02` are repository-wide milestones (both halves at once), not the research items R1 or the backlog items R08 to R18
above. They land on the feature branch `feature/flatten` (never `main`; the owner merges it by pull request). Plan:
the owner-approved plan of 2026-10-23 (the flatten, then one bundle).

| ID | What | Status |
| --- | --- | --- |
| R01 | Flatten `nlp/` and `game/` into one root layout (`src/`, `tests/`, `tools/`, `docs/nlp/`, `docs/game/`, `content/`, `assets/`, `models/`, `scripts/`); one `Directory.Build.props` keyed on project name; `Vocaterra.sln` regenerated (the three duplicated tool entries gone) plus `Vocaterra.Nlp.slnf`; Apache-2.0 everywhere (D-game-20); the gate refuses `main` | done (Sonnet), gated on `feature/flatten` 2026-10-23, pushed |
| R02 | The core runs on `content/game-v1`; `content/v1` (the blacksmith sample, core D7) is deleted. Core tests break when game content breaks the core (the owner wants that signal); hash literals become computed checks; effects, quantity slots and the worked example get in-memory fixtures; goldens re-recorded on game-v1 | done (Sonnet), gated on `feature/flatten` 2026-10-23, pushed |
| R16p2 | R16 phase 2 and the game's folders (`docs/archive/game/game-projects-layout.md`): engine-free logic to `Vocaterra.Game.Core`, `GameKey`/`IInputFrame` (D-p2-1a), Game regrouped by area and feature, tests mirror source folders, stale project names fixed. Batches 1 to 8 on `feature/game_refactor` | done (2026-10-28, on `feature/game_refactor`; see the R16 phase 2 entry in section 5) |

**R01 findings.**
- 1517 renames at 100% in the move commit; `git log --follow` reaches pre-move history on both sides. Test counts identical to the
  pre-move baseline in all 17 test projects (no models). Gate with models: 4909 passed, 3 skipped, 1 failed (below); build 0 warnings,
  format, content, grammar and licence scan clean.
- **Pre-existing failure, not R01's:** `SpokenModelTests.AMistakeInASpokenLineIsHeardAsSaidAndTheCoreCorrectsIt` (needs Kokoro and Vosk)
  hears `a dónde está la árbol` for the synthesized `dónde está la árbol` and expects the latter. It fails identically on the pre-move
  commit `e0ab15a`; model-gated tests are skipped in agent runs without `VOCATERRA_MODELS_DIR`, so it went unnoticed. To be fixed in its
  own game milestone (the constrained grammar now offers `a dónde`; decide whether the test or the recognizer's phrase set is wrong).
- `tests/Vocaterra.Game.Core.Tests/Fixtures/save-v8.json` stores the game-v1 bundle hash: every bundle re-hash must update it, or two save
  tests fail.
- `.github/workflows-pending/ci.yml` still uses the old `nlp/` paths (left untouched; the CI milestone rewrites it).

**R02 findings.**
- Gate with models: 5196 passed, 3 skipped, 1 failed (the pre-existing `SpokenModelTests` failure above); build, format, content, grammar
  and licence scan clean. No per-project count dropped; Content 606 -> 867 and Pipeline 244 -> 264 from data-driven cases over every
  game-v1 intent example, prompt, agent and answer phrase; `GameBundleContractTests` replaces `SampleContentTests`.
- A deliberate break (the prompt `villager-open` removed) fails 172 core tests (Content, Pipeline, Golden, Fuzzing): the coupling works.
- Core bug found by the fuzz suite on game-v1 and fixed: `AgreementChecker` reported `conj.tense` twice on one span when a past marker
  met `ir a` + a finite verb (O2, seed `3KdllRVaJeE6`); regression tests in `NearFutureTenseTests`. Generator and model fixes, no oracle
  weakened: the sentence realiser respects time adverbs and the infinitive after `ir a`; O11's agent model skips host-event transitions
  (CR-015); two conditional O15 tolerances (a dialogue pool no agent names; slot grammars of an intent with keyword rules) and the lint
  fields as optional.
- The core demo is now `eval --transcript "yo quiere dos espada" --prompt villager-open --content content/game-v1` (exactly `conj.person`,
  `noun.number`, `qty=2`); the design document's `yo tiene dos espada` is a pipeline test on an in-memory prompt.
- A model-gated test (`VoskPipelineTests.ARealRecognitionReplaysWithoutTheModel`) still named a v1 prompt; agent runs skip model tests, so
  only the gate with models caught it. Briefs that touch content should ask for one with-models run of the affected projects.
- Game-v1 content notes (reported, not changed): `cefr/a1.txt` and `a2.txt` share 7 lemmas; the `feedback.recast.conj.person` pool needs
  a `verb` slot no game grammar names, so the generic recast answers; `quiero una azul espada` on `villager-open` is `word_order` but not
  communicated (`request_item` has no adjective slot).

**CI requests not yet planned** (moved on 2026-11-03 from `.claude/agents/orchestrator.md`; the text is unchanged). CI itself,
`.github/workflows/ci.yml`, has run since 2026-10-31.

- Still open from the owner's 2026-10-23 answers:
  - **SonarCloud** as in `james-d12/CodeGuard` `.github/workflows/ci.yml` (`dotnet-sonarscanner` begin/end around build and test,
    Cobertura coverage), with organisation `personal-james`, project key `personal-james_vocaterra`, name `Vocaterra`, and a `SONAR_TOKEN`
    secret the owner creates;
  - speech models downloaded and cached in CI, so the model-gated tests run;
  - CI on pushes to `feature/experiment` too;
  - ideally the checks shared with `scripts/merge-gate.sh` (one checks script).
- **The scripted runs as integration tests in CI or the gate** (owner, 2026-11-07, for later): the runs of
  [scripted-runs.md](scripted-runs.md) prove that parts of the game work end to end, but today they are only run by hand before and after a
  front-end change and compared with `scripts/compare-runs.py`; neither CI nor `scripts/merge-gate.sh` runs them. To plan: a headless
  display in CI (Xvfb with Mesa's software GL for MonoGame DesktopGL); a pass/fail rule (the game exits 0, writes its screenshots and saves,
  logs no exception; then perhaps a comparison against a committed baseline with the existing masks); the speech models for the runs that
  need them (r11-mic, r17-speak, the same need as the cached models above); the cost per run (a few minutes for the whole set), and
  whether the gate takes a small smoke subset while CI takes them all. Water runs (swimming with the bubble meter; a pour and a dam) were
  proposed on 2026-11-07 and set aside until then.
- Not chosen: a "no pending rows" gate and a Claude review in CI.

### 4.7 Content as data and the L1 locale layer (the C series; owner, 2026-10-29, D-game-21)

The plan, the milestones C01 to C10 and their states are in `docs/game/content-plan.md` (section 4). The series runs on `feature/content`
(made from `main` at `604903f`, after R16 phase 2 landed): every commit goes straight to it and is pushed there, never `main`, and the
gate runs on it at the end of each milestone. On the owner's
instruction one session (Opus 5.5) does every milestone itself, with no subagents. The findings of each milestone go into section 5.

**Closed (owner, 2026-10-29: "work for content is done").**
- C01 to C08 are done and gated on `feature/content`, and go to `main` by pull request #16.
- C09 (items, blocks, sounds and signs as data) is assessed: sounds first.
- C10, the authoring CLI (`new npc|objective|lesson`, `refs <id>`, `check`), is specified in `content-plan.md` section 3.8.
- Neither C09 nor C10 is built; each becomes a milestone when the owner asks for it.

### 4.8 The village and the lessons (the V series; phase A done 2026-10-31, phase B done 2026-11-01, D-game-22)

The owner's request (2026-10-30): a bigger village with more NPCs (a blacksmith, a baker) and more lessons, without a larger map,
with the NPCs interlinked, the map's space used, the lessons connected, A1 to A2; and, the same day, "past, present, and future use of
verbs" in the lessons. The plan, the design and the milestones V01 to V17 are in `docs/game/village-plan.md`: the village grows inside its
own clearing (a bakery, a smithy, a well, the farmer at the field, a fisher on the bridge's east landing); four NPCs, three items (a coin,
an apple, an axe) and four orders tie them together; seven lessons, sessions 4 to 10, each reusing the last and using its verbs in the
present, the preterite and the future around the order it carries (the plan, the doing, the report), with the simple future at A2 in
session 9. Phase A (V01 to V07, V10 to V12: sessions 4 to 6, A1 complete) and phase B (V08, V13 to V17: A2) are separated by an owner
decision. The series runs on `feature/village`, commit prefix `V<nn>:`. **Phase A started on 2026-10-30** (D-game-22: the plan's
proposals, the farmer León, provisional voices heard afterwards, phase B held; every milestone by Opus 5.5 at xhigh effort); **phase A was done on
2026-10-31** (V01 to V07, V09, V10 to V12 and the follow-up V12b; 6030 tests passing, bundle `7ba32270…`). The owner's playtest the same
day added V12c (the next session in the game), and the CI run on PR #20 the core's M60 (the lint's speed). **Phase B started on 2026-10-31**
on the owner's word: all of it on `feature/village`, reviewed by the owner at the end. V13 (session 7) was done on 2026-10-31; after the bottlenecks study the owner added V18 and moved the core's M56, M59 (before V14) and M58 (before V15) into the series. **Phase B was done on 2026-11-01** (V08, V13 to V18, V15b and V09 again, with the core's M56 to M62 and M62b; sessions 7 to 10 at A2, ten lessons; 7259 tests passing, bundle `36b2b8ad…`); the owner reviews the branch and PR #20. **The review** (2026-11-01, `docs/qa-reports/2026-11-01-review-feature-village.md`) found ten points; on the owner's word all were fixed before the merge: the core's as M64, the game's as V19 (7420 tests passing, bundle `0f8faea0…`). The milestones' statuses are in the plan's section 4. The findings of each milestone go into section 5.

### 4.9 The adaptation: needs, lessons as classes, presentation and the bread pilot (N, L, U and W series; D-game-23 to D-game-25)

The owner's Adaptation Design Document (`docs/game/design/sources/Vocaterra_Adaptation_Design_Document.docx`) is the specification:
section 9 the needs (N), 5.3 and 5.4 lessons as classes (L01), 7.2 and 14.3 the presentation (U01, U02), 10 the bread procedure (W), 15
the sequence and 18 the decisions. The owner said on 2026-11-04 "implement this design" (D-game-23, the answers of 2026-11-04): phases
B to E on `feature/adaptive_design`, branched from `feature/village-decisions` (the follow-ups), with section 18.2's recommendations
adopted provisionally for the owner's confirmation. The W rows are in `docs/game/activities-plan.md` section 5; their status is kept
there. Commit prefixes `N<nn>:`, `L01:`, `U<nn>:`, `W<nn>:`; one milestone branch each, gated into `feature/adaptive_design`.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| N01 | The needs model (design 9.2 to 9.4, 9.10, 9.13): five needs in `Game.Core/Needs/` (`PlayerNeeds`), their stages and links, `game/needs.json` and its schema, save version 6 with the optional systems map, the world events, `--needs off` and `--set-need`; the session told each tick whether play is active | the follow-ups | M/L | Sonnet 5.5 | done (2026-11-05, gated at `3a63832e`, 9158 passed) |
| L01 | Lessons as optional classes (5.3, 5.4; D-game-25): the introduction alone required; classes offered and chosen; sleep when the sleep drive is below 75; orders by NPC met; no lesson holds an NPC, an order or the day; r20 and r21 re-baselined, a new run with no classes | N01 | M | Sonnet 5.5 | done (2026-11-05, gated at 971b1058, 9451 passed) |
| N02 | Eating, drinking and sprinting (9.6): eat and drink actions, water by hand, the sprint control, the gathering cost, rest at a lit fire | N01 | S/M | Sonnet 5.5 | done (2026-11-05, gated at `3a4345f8`, 9195 passed) |
| N03 | Sleep and the collapse (9.5): a night's effects, the collapse and waking where the player fell, every night and collapse advances the day; the offer rule is L01's | L01, N02 | S/M | Sonnet 5.5 | done (2026-11-05, gated at `7cf2e115`, 9219 passed) |
| N04 | Health and death (9.4, 9.7): losses and recovery, death and the belongings chest (decision 10), waking at the fire; runs r25-thirst and r26-death | N03 | M | Sonnet 5.5 | done (2026-11-05, gated at `b72b9184`, 9246 passed) |
| N05 | The HUD and the opening (9.8, 9.9): bars, icons, stage lines, sounds, view effects and their option, the tip and the death screen, the relaxed-needs option (decision 17); layout tests at every scale; the day-1 route proven safe | N04 | S/M | Sonnet 5.5 | done (2026-11-05, gated at 6dfa8566, 9433 passed) |
| N06 | Food that grows back, and fair gifts (9.6; decision 12): berry bushes regrow after a night; bread and water gifts once per in-game day | N05 | S/M | Sonnet 5.5 | done (2026-11-05, gated at 468a1b29, 9382 passed; built before N05, its Spanish lines left to N05) |
| W01 | `item_crafted`: a craft is a world event (activities plan) | N06 | S | Haiku 5.5 | done (2026-11-05, gated at 56f88b4b, 9385 passed) |
| N07 | Cooking at the fire (9.6): the noun `fuego`, an apple to a roast apple at any lit fire, through the crafting path and `item_crafted` | W01 | S/M | Sonnet 5.5 | done (2026-11-05, gated at 20a8da0c, 9461 passed) |
| N08 | A berry planted at the camp (decision 14, adopted provisionally) | N06 | S | Haiku 5.5 | done (2026-11-06, gated at 209049db, 9561 passed) |
| N09 | The drive rates as a setting (owner, 2026-11-05): a slider in the settings and `--needs-rate`, multiplying every drive's rate, for the needs playtest; a fixed value after it | N05 | S | Sonnet 5.5 | done (2026-11-05, gated at 37c7640b, 9501 passed) |
| U01 | Clean defaults (14.3): the debug text off by default; one speak hint; the objective tracker; room for the need meters | N05 | S | Sonnet 5.5 | done (2026-11-05, gated at dd01a6e9, 9476 passed) |
| U02 | The conversation surface (7.2): developer notes behind `--dev`/F3, older lines collapsed, the lesson strip in the header, every D-game-9 route reachable by key | U01 | M | Sonnet 5.5 | done (2026-11-06, gated at fe986862, 9546 passed) |
| U02b | The conversation surface's QA fixes (`docs/qa-reports/2026-11-06-ui.md`, ui-1 to ui-5): the expanded panel scrolls to every older line, the current exchange fits at 800x600 and 150 %, the not-understood turn's English and coaching line, the lesson heading's shortening, the hidden-lines plural | U02 | S | Haiku 5.5, then Sonnet 5.5 | done (2026-11-06, gated at 565554f3, 9586 passed) |
| The needs check | The owner and two or three testers play days 1 to 3 with needs on (9.12) | N01 to N07 | | the owner | waits for the owner |

After U02 come W05 to W08 and W10 (activities-plan section 5; design section 10); W11, the pilot, waits for testers and the owner's
listening (decision 2). Since 2026-11-06 W05 to W07 are built on `feature/bread-pilot` while the owner runs the needs check
(D-game-23, owner's answers of 2026-11-06).

### 4.10 The conversation panel and the book (GitHub issues #5, #6 and #7; U05 to U08; owner, 2026-11-08)

The owner filed three UI issues and asked for them to be investigated and planned on a worktree from `main` (2026-11-08): #6 the NPC's
name in the conversation panel is too small, #5 the conversation panel should scroll through the whole history, #7 the book has no visual
hierarchy. The handover of 2026-11-05 left "a visual redesign of the look (… the book …)" unplanned; the issues make it planned work. U03
and U04 stay reserved for the design document's presentation track (section 18), so these are U05 to U08. Branch `feature/ui-issues`
(from `main` at `ca4b69c8`), one milestone branch each, gated into it; commit prefixes `U05:` to `U08:`. The scripted-run pictures that show
the panel or the book will change; re-record them and say which in the report.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| U05 | The NPC's name as the panel's title (#6): the name at 32 px, the lesson heading moved off its line, the "Guía: " prefix dropped from the NPC's lines; 16 px in the compact panel | | S | Sonnet 5.5 medium | done (2026-11-08, gated at `1f56f6b9`, 10402 passed) |
| U06 | The panel scrolls (#5, step 1): the mouse wheel opens and scrolls the older lines, a scrollbar while lines are out of view, one page per NPC | U05 | S/M | Sonnet 5.5 medium | done (2026-11-08, gated at `dfbb778f`, 10419 passed) |
| U07 | The book's hierarchy (#7): line kinds, a type and ink scale, one row per entry with the details on the right page, each page's layout; a mockup for the owner first | | M/L | Sonnet 5.5 high | done (2026-11-08, gated at `da52f055`, 10453 passed; the owner's answers D-game-28) |
| U08 | The conversation history kept in the save (#5, step 2): each NPC's lines saved, capped per NPC, shown again after a restart | U06 | M | Sonnet 5.5 medium | done (2026-11-08, merged at `f87776bb`; its gate failed on a core fuzz seed found before U08, fixed by core M91; gated with M91 at `6275653f`, 10431 passed) |

**One branch and one pull request** (owner, 2026-11-08): U05 to U08 all land on `feature/ui-issues` and in PR #47, which closes #5, #6 and #7.

**Order:** U05, U06, then U07 (its mockup can start at once, it touches other files), then U08.

**What the investigation found (2026-11-08, at `ca4b69c8`).**

- **#6, the name.** `DialoguePanel.Draw` (`src/Vocaterra.Game/UI/Dialogue/DialoguePanel.cs`) draws `DialogueModel.NpcName` in the body's font
  (`FontProvider.NativeSize`, 16 px), and `DrawLessonHeading` puts the lesson's heading beside it in the brighter `HintColor` at the same
  size, so the heading takes the eye. Every NPC line repeats the name as a prefix ("Guía: ") at the same weight, so the title is not set
  apart from the lines under it. `DialogueLayout` places the lines at a fixed `Panel.Y + 8 + LineHeight + 6`, with no header height of its own.
- **#5, the history.** The history exists but is short and hidden. `DialogueModel` keeps the last 60 lines (`MaxLines`), in memory only;
  `SwitchTo` clears them when the learner talks to another NPC; nothing is saved. The panel opens on the current exchange (U02); PageUp or O
  shows the older lines and Up and Down scroll them (U02b). `DialogueScreen` does not read `input.Wheel` (the book's `BookScreen` does), and
  there is no scrollbar. The only sign of the older lines is the row "N earlier lines hidden (PageUp or O)", and `PanelFitter` drops it first
  when room is short, so in the issue's picture (with the developer note on) nothing shows that more lines exist.
- **#5, the storage the issue asks about.** No database is needed. The save is one JSON document (`SaveDocument`); it already keeps every
  line the learner said, uncapped (`LearnerRecordSave.History`, `InputEntry`: session, stored time, text, NPC, prompt, intent, errors), which
  the book's "What I said" reads. Only the NPC's side is missing, a few kilobytes per NPC. SQLite would be a native package (the
  `Game.Core` references none; `ArchitectureRulesTests` gate it) and a second persistence path beside the one save file. If an uncapped log is
  ever wanted, an append-only `.jsonl` file beside the save is the next step, still not SQLite.
- **#7, the book.** Every list row is 16 px text on one fixed 19 px grid (`BookGeometry.LineHeight`; the scroll, the selection and the
  speaker and practise buttons' hit tests count in rows). The page's title, the entries and their count rows look alike. The five
  `BookTone` inks are all browns on cream: `InkHint` (104,90,74) and `InkUnseen` (108,92,72) are almost the same, and `InkKnown` (116,70,6)
  is lighter than `Ink` (44,32,26), so a known word reads weaker than one being learnt. Each entry carries a count row ("heard 1 read 3
  said 0 correct 0") as heavy as the word, also for words not met (four zeros). `BookPages.Phrases` adds no `BookLine.Gap`, so the
  phrases page is 92 rows without a break. The lessons list writes out every unit and phrase of every lesson; "What I said" repeats
  "session 1" on each entry and cuts the feedback with "…". The font is PixelOperator (`assets/fonts/pixel-operator`), sharp only at whole
  multiples of 16 px, so the scale is 16 and 32, and the rest of the hierarchy comes from ink, spacing and less text.

**U05, the NPC's name as the panel's title (#6).**

- The name at 32 px (`FontProvider.NativeSize * 2`, as the book's titles), in `NameColor`, with a rule under it.
- `DialogueLayout.HeaderHeight`, used by the lines' top, the status and the lesson heading; the layout tests at every UI scale and at
  800 x 600 still hold (the current exchange fits, U02b).
- The lesson heading on a second header line, or right-aligned in the muted colour; it no longer competes with the name.
- The NPC's lines lose the "Name: " prefix; colour and the English under them already say whose they are. The learner's "You: " stays.
- In the compact panel (`CompactBelow`) the name stays at 16 px so the few rows are kept.
- Tests: the layout's header for both sizes; the lines' prefixes; the hit tests of the buttons unchanged.

**U06, the panel scrolls (#5, step 1).**

- The wheel in `DialogueScreen`, as in `BookScreen`: up expands the page (as PageUp) and scrolls towards older lines; down scrolls back, and
  at the newest line collapses to the current exchange. PageUp, O, Up and Down keep working (D-game-9: every route by key).
- A thin scrollbar at the right of the lines while lines are out of view, in place of the hidden-lines row that `PanelFitter` drops for room.
- One page per NPC (a dictionary of line lists in `DialogueModel`), so talking to the baker keeps Luna's page; `MaxLines` per NPC, raised to
  200.
- Tests in `Game.Core`: wheel to expand and back, one page per NPC, the scrollbar's thumb from the fit.

**U07, the book's hierarchy (#7).**

- **First a mockup** of the five pages for the owner (a picture or an artifact), before the build; the owner's answers are D-game-28
  (2026-11-08).
- **Line kinds:** `BookLineKind` (Section, Entry, Meta, Gap) on `BookLine` in `Game.Core`, set by `BookPages`; the layer picks font, ink and
  spacing from the kind, not from tone and indent. A Section takes two grid rows, so the row-based scroll and hit tests stay.
- **Scale and ink:** the page title at 32 px with the page's ribbon colour as accent; entries in the darkest ink; meta clearly lighter and
  not the unseen colour; known items strongest, unseen faded. The `UiPalette` contrast checks stay and cover the new inks.
- **One row per entry:** icon, word, pips or lamps, speaker button. The counts move to the right page, which already shows the selected
  item; no zero counts for items not met.
- **Per page:** Nouns in sections Known, Learning, Not met yet, the unmet ones as a row of icons. Phrases with Spanish dark and English
  light, the "help: …" text dropped (the lamps say it, with a key), a gap or a group per lesson. Lessons one row each (title, progress,
  state), the current one marked; units and phrases on the right page. What I said grouped under a heading per session, the outcome as a
  coloured mark (understood, small mistake, not understood) with the full feedback on the right page. Verbs: the legend as swatches.
- Tests: `BookPages` emits the kinds; the spread and scale layout tests (`BookSpreadTests`, `UiScaleLayoutTests`); the speech and practise
  buttons' hit tests.

**U08, the conversation history kept in the save (#5, step 2).**

- Each NPC's page in the save (an optional map in `SaveDocument`, NPC to its last 200 lines with their speaker kind); restored on load,
  so the panel scrolls back over earlier sessions. Old saves need not load (the game is unreleased; no migration).
- The save fixtures re-recorded; `docs/game/saves.md` updated.
- Tests: round trip, the cap, an NPC's page after a reload.

### 4.11 The menu and the settings (issue #34; owner, 2026-11-08)

Branch `feature/menu`, commit prefix `Menu:`. The owner's issue asked for Esc to open a menu with Resume, Settings (ambient and voice volume, graphics quality, font size),
Controls (a display of the configured keys) and Exit (saves, then closes), and added: configure as much as makes sense so testing is easier. The decisions are listed in
the findings (the Menu entry of section 5).

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| Menu | The menu: `Game.Core/Menu/` (`MenuScreen`, `PlayerSettings`, `MenuRows`, `ControlsListing`), `Game.Core/Input/ControlTable` (every control and its keys in one table that the bindings, the panels and the controls page read), `UI/Menu/` (`MenuLayer`, `MenuLayout`, `MenuMetrics`); the settings in `SaveSettings` (quality, mouse sensitivity, invert Y, field of view added), applied at run time (the mixer, the canvas, the renderer's preset, the camera, the look); the testing section; Esc opens the menu; its Controls page lists the keys (F1 was removed at the owner's request on 2026-11-09); `--menu`, `--settings`, `--controls`, `--menu-scroll`; the old F8 settings panel and F1 help retired | N09, X08, H11 | L | Sonnet 5.5 | done: merged into `main` by PR #46 (2026-11-09) |
| Menu-2 | Every launch-flag setting that can change while the game runs moved into the menu: the draw distance (a saved slider with an Auto position) and `--voice-volume`, `--ui-volume`, `--fov`, `--mouse-sensitivity`, `--invert-y` so each menu setting also has a flag; the Testing section grown and grouped (the five needs as sliders, teleport and beacon over the scene's named points, dusk, greyscale, all-nouns-known view, tips, autosave, typed credit) | Menu | M | Sonnet 5.5 | done: merged into `main` by PR #46 (2026-11-09) |

### 4.12 Day, night and weather (the E series; owner, 2026-11-10, D-game-31)

Branch `feature/weather`, commit prefix `E<nn>:`. The design, the owner's answers and the progress table are in
[the weather plan](weather-plan.md); the statuses below follow its section 7.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| E00 | The series registered: the plan, D-game-31, the index rows, the handover | none | S | orchestrator | done, 2026-11-10 |
| E01 | The clock in Core: `Atmosphere/DayClock`, `day.json`, the simulation's part, digest, save, the `day_phase` event, a sleep wakes in the morning | E00 | M | Sonnet 5.5, medium | done: gated at `1a5a9a07` on `feature/weather` (2026-11-10), 10764 passed |
| E02 | Drawing the cycle: `SkyLook`, the dome, sun, moon and stars, fog, the light bands and their tint | E01 | L | Sonnet 5.5, high | done: gated at `920233f9` on `feature/weather` (2026-11-10), 10925 passed |
| E02a | The lanterns' glow as its own additive layer, so it does not step at a light band's edge (found by E02) | E05 | M | Sonnet 5.5, high | done: gated at `89ee19fb` on `feature/weather` (2026-11-10), 10993 passed |
| E03 | Sound and switches for the time: beds by phase, `--time`, the menu row, F3, the scripted step | E01, E02 | S | Haiku 5.5 | done: gated at `ac7facdd` on `feature/weather` (2026-11-10), 11030 passed |
| E04 | Weather in Core: `weather.json`, `WeatherSystem`, the `Atmosphere` snapshot, `weather_changed`, the morning roll | E01 | M | Sonnet 5.5, medium | done: gated at `0d73dba9` on `feature/weather` (2026-11-10), 10837 passed |
| E05 | Sky and light by weather; `--weather` and its switches | E02, E04 | M | Sonnet 5.5, medium | done: gated at `c74ce223` on `feature/weather` (2026-11-10), 10978 passed |
| E06 | Rain: the drops, the cover check, the rain bed and the wind | E05 | M/L | Sonnet 5.5, high | done: gated at `09e83885` on `feature/weather` (2026-11-10), 11089 passed |
| E07 | The NPCs' answer to «¿Qué tiempo hace?» by weather: lines, speech clips, the content loop | E04 | M | Sonnet 5.5, medium | done: gated at `84033e02` on `feature/weather` (2026-11-10), 10936 passed |
| E08 | Close-out: documents, the full gate, the screenshot tour, the pull request | E03, E06, E07 | S | Haiku 5.5 | done: gated at `c4c55776` on `feature/weather` (2026-11-11), 11094 passed; PR #64 to `main` |
| E09 | A Weather volume slider for the rain (the owner's play-test, 2026-11-11) | E06 | S | Haiku 5.5 | done: gated at `dc34f897` on `feature/weather` (2026-11-11), 11108 passed |
| E10 | The insects without the ringing (the owner's play-test) | E03 | S | Sonnet 5.5, medium | done: gated at `4d5248c1` on `feature/weather` (2026-11-11), 11111 passed |
| E11 | A gradual day: the look by the sun's height, eased dawn and dusk, a deepening night (the owner's play-test) | E02, E05 | M | Sonnet 5.5, high | done: gated at `b4796d07` on `feature/weather` (2026-11-11), 11122 passed |
### 4.13 The inn, bought land and the campsite (the Y series; owner, 2026-11-10, D-game-32)

Branch `feature/settlement`, commit prefix `Y<nn>:`. (Section 4.12 is the E series, day, night and weather, on `feature/weather`.)
The review, the owner's answers, each milestone's scope and the checks are in [the settlement plan](settlement-plan.md) section 8;
the statuses below follow its table in section 8.3.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| Y00 | Brief and probes: the inn's place, the meadows, the plot's size and price, the language probe, the innkeeper's voice trial | none | S/M | Sonnet 5.5, medium | done, 2026-11-10 |
| Y01 | Sleep places: the authored ones in `needs.json` and the run-time ones in `SleepPlaces` replace every `firering.player` assumption; behaviour unchanged | none | M | Sonnet 5.5, medium | done, gated 2026-11-10 |
| Y02 | Save version 8 and the `sleep` entry (lodging, the last place slept); older saves refused | Y01 | M | Sonnet 5.5, medium | done, gated 2026-11-10 |
| Y03 | Bed and bedroll blocks (the pile shape) | none | S | Haiku 5.5 | done, gated 2026-11-10 |
| Y04 | The inn building (a `house` and an interior stamp where `house3` stands; `house3` moves) and the meadows | Y00, Y03 | M | Sonnet 5.5, medium | done, gated 2026-11-11 (10,749 tests) |
| Y05 | Lodging: the `grant_lodging` action, `lodging_granted`, the bed's access and prompt | Y02, Y04 | M | Sonnet 5.5, medium | done, gated 2026-11-11 (10,759 tests) |
| Y05a | Indoor sleep places: the death's wake cell and the sleep radius stop at walls (a bug found checking Y05) | Y05 | S/M | Sonnet 5.5, medium | done, gated 2026-11-11 (10,763 tests) |
| Y06 | The innkeeper: the NPC, the lines, the phrases, the voice | Y00, Y05 | M/L | Sonnet 5.5, high | done, gated 2026-11-12 (10,797 tests) |
| Y06m | Merge `main` (the weather series, PR #64) into `feature/settlement` and resolve the conflicts | Y06 | M | Sonnet 5.5, high | done, gated 2026-11-12 (11,221 tests) |
| Y07 | The opening's logic: `inn-room` ends day one, `light-fire` and its hooks leave, the ending's voice and timing, the skip aid | Y06m | M | Sonnet 5.5, medium | done, gated 2026-11-12 (11,304 tests) |
| Y08 | The mountain camp removed, the strings, the tests and scripted runs captured again | Y07 | M | Sonnet 5.5, medium | done, gated 2026-11-12 (11,347 tests) |
| Y09 | Land rules and protection: `land.json`, `LandRules`, placing refused on protected columns, planks taken back on owned land, `systems.land` | Y00, Y02, Y04 | M/L | Sonnet 5.5, high | done, gated 2026-11-12 (11,298 tests) |
| Y10 | The stake and the plot's outline | Y09 | M | Sonnet 5.5, medium | done, gated 2026-11-12 (11,323 tests) |
| Y11 | Buying the plot from the mayor: `sell_plot`, the mayor's title and lines, the «Mi terreno» checklist | Y10 | M/L | Sonnet 5.5, high | done, gated 2026-11-12 (11,398 tests) |
| Y12 | The campsite: the camp kit placed as one piece, the bedroll and the ring as sleep places, planting on the plot | Y03, Y11 | L | Sonnet 5.5, high | done, gated 2026-11-12 (11,457 tests) |
| Y13 | Close-out: the scripted runs, the documents, QA, the pull request | Y08, Y12 | S/M | Sonnet 5.5, medium | done, gated 2026-11-12 (11,457 tests) |
| Y14 | QA fixes (the fail-forward's phrase, the wake card, the class offer's verdict, r30's baker) | Y13 | S/M | Sonnet 5.5, medium | done, gated 2026-11-12 (11,463 tests) |
| Y15 | The stake taken at the purchase (owner, 2026-11-12, on PR #65) | Y14 | S | Sonnet 5.5, medium | done, gated 2026-11-12 (11,469 tests) |

### 4.14 A tall procedural world and biomes (the B series; owner, 2026-11-15, D-game-34)

Branch `feature/biomes` (merged into `main`; B32 onward on `feature/world-next`, D-game-34 items 56 and 61), commit prefix `B<nn>:`, milestone branches `B<nn>-<name>`. (Section 4.13 is the Y series, the inn and the campsite, on `feature/settlement`.)
The design, the owner's answers and the progress table are in [the biomes plan](biomes-plan.md); the statuses below follow its section 8.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| B00 | Register the series: D-game-34 decided, this section, the index rows, the handover | the owner accepts | S | Haiku 5.5 | done: gated at `162dec4f` on `feature/biomes` (2026-11-15), 11,498 passed |
| B01 | Noise primitives, climate with altitude, the tall height model, `BiomeTable`, `world.json` and `biomes.json` with schemas and validators | B00 | L | Sonnet 5.5, high | done: gated at `94bea060` on `feature/biomes` (2026-11-15), 11,597 passed |
| B02 | `tools/Vocaterra.WorldPreview`: PNG maps and vertical slices of biomes and heights for three seeds (the owner reviews the maps before tuning) | B01 | S/M | Sonnet 5.5, medium | done: gated at `0a389e04` on `feature/biomes` (2026-11-15), 11,769 passed |
| B02b | Terrain tuning after the owner's map review: long ranges with foothills, big connected seas and continents with coastal shelves, snow only up high; cliffs, rivers and islands fixed; the maps drawn again beside B02's; rivers near a region start in the hills (D-game-34 item 18) | B02, B03, B05 | M | Sonnet 5.5, high | done 2026-11-16 (`c2785332`, 12,167 passed, 3 skipped): three rounds; round 3 (D-game-34 item 24) gives every column its own water level, so rivers hold water on 99.6 to 99.9% of their line in 3-block reaches, lakes 1.5 to 3.2%, chains' spines about 240 thick and 4,600 to 6,000 long, coast straight runs 51% to 36%, ring walk 192 of 192 on three seeds; open: river humps (the owner's question) |
| B02c | River drainage (D-game-34 item 33; B02b's river humps): rivers that only fall, from sources in the hills to the sea or a lake, as a drainage network with tributaries; a water surface that never rises along the flow; lakes filling basins to their outlets; still pure, deterministic and the same from any chunk; B02b's figures kept | B02b | L | Sonnet 5.5, high | done 2026-11-17 (`4445e907`); the lake levels moved to B02d |
| B02d | Lake levels (found in B02c's far-view picture, seed 2026 round (5300 to 6900, 600 to 800)): a lake is a staircase of levels (41, 44, 47) with walls of water between, because `DrainageNetwork.ReadLandmass` gives a lake node the higher level of the bank node it was found from; make each lake body one level, keep its outflow from rising, turn banks over or under the level into shore, and keep the puddle limit (B02c's attempts raised seed 7's puddles from within the limit to 9 of 8) | B02c | S/M | Sonnet 5.5, high | done 2026-11-18 (`b32e7ec4`, the final gate before main: 12,787 passed, no failures) |
| B03 | `GenerationPipeline`, the surface passes and `ProceduralChunkSource`, with solid stone down to -64 | B01 | L | Sonnet 5.5, high | done: gated at `3b0d7ef6` on `feature/biomes` (2026-11-15), 11,732 passed |
| B03b | A procedural sample in the game for pictures (`--world sample`, a bounded box with no valley) and a 3D picture set of each biome for 3 seeds (the owner reviews the pictures) | B03 | S/M | Sonnet 5.5, medium | done 2026-11-18 (`cb249004`): every biome on seeds 7 and 2026 (r52, r53, with tests); `--world sample` not needed; B14's tour stall did not recur (load) |
| B04a | Sparse `VoxelGrid` in both modes, the y range from data, coordinate APIs and residency events; Core consumers keyed by coordinate (byte-identical) | B00 | L | Sonnet 5.5, high | done: gated at `e6f4755e` on `feature/biomes` (2026-11-15), 11,650 passed |
| B04b | Game consumers keyed by coordinate: renderer, version tracker, view set, rain cover, light index (identical pictures) | B04a | M | Sonnet 5.5, medium | done: gated at `579491b7` on `feature/biomes` (2026-11-15), 11,779 passed |
| B05 | Saves version 9 and the changed-chunk state digest | B04a | M | Sonnet 5.5, medium | done: gated at `707864aa` on `feature/biomes` (2026-11-15), 11,748 passed |
| B06 | `WorldFactory`, the regions and `CompositeChunkSource`, streamed mode with generate-on-read, `ChunkStreamer`, `WorldQuery` as `IPlaceInfo`; the game stays bounded | B03, B05 | L | Sonnet 5.5, high | done: gated at `f5a8dbbe` on `feature/biomes` (2026-11-15), 11,879 passed |
| B07 | The game streams the tall world by default (`--world valley` keeps the old valley); budgeted generation, residency and eviction, far plane and fog, the valley's edge kept as a wall while the pass is locked, the far view (level-of-detail terrain tiles from the height model to 16 km, 60 fps at High; D-game-34 item 21) and a performance gate on the VM (the owner reviews the pictures) | B06, B08b | L | Sonnet 5.5, high | done 2026-11-16 (`7fd0b8fd`, 12,267 passed, 3 skipped): the streamed world by default with the far view to 4, 8 and 16 km (low, medium, high); Release at High with 16 km: p50 2.5 ms, p95 7.8, p99 9.6 on a 250-block walk, 14,466 resident chunks, 549 far tiles; far land lit like the chunks, haze from 6% of the range; the far sampler reads B02b's per-column water; `--world valley` runs identical; reports `.claude/briefs/b07-phase-a-report.md`, `b07-phase-b1-report.md`, `b07-phase-b2a-report.md`, `b07-phase-b2b-report.md` |
| B07b | Streamed-world fixes from the world QA pass (2026-11-16, QA-2026-11-16-world-1 and 2): scripted steps wait while the body is held, so a shot never shows the view from before a teleport; a far teleport or a respawn far from the camp makes its near zone the way a start does (no seconds of sky); a teleport onto water stands the body on the surface or the nearest dry ground | B07 | S/M | Sonnet 5.5, medium | done 2026-11-16 (`15eb6a1c`, 12,305 passed, 3 skipped): scripted steps after a teleport wait for the streamed world; a far move (teleport, the menu's teleport, a respawn, a load) makes its near zone at once (one frame of about 0.8 to 1 s instead of about 3 s of sky), old-place jobs go behind; a teleport onto water stands at the surface; `--stream-stats` prints a `move:` line; report `.claude/briefs/b07b-report.md` |
| B07c | Far view like the Voxy mod (D-game-34 items 25, 26, 29): a 3D voxel level of detail (cubic sections, 2^L blocks a cell, mipped) from real chunks as they are generated or loaded (edits included) and from the generator's own model beyond a ring of real chunks; on disk per world; greedy textured block faces (a test: never a smooth face), stored light, translucent water; CPU node-tree culling; quality first, measured at each preset | B07 | L | Sonnet 5.5, high | done 2026-11-16 (`23c5795f`, 12,370 passed, 3 skipped): the far view built like Voxy (D-game-34 items 25, 26, 29): 32^3 voxel sections at 8 levels (1 to 128 blocks a voxel) mipped 8 to 1, filled from the generator's model and from real chunks (a ring of 560 / 760 / 1,000 blocks; edits kept), region files on disk per world (only real sections; validated, synced), textured near levels, stored light, translucent water, coarse levels drawn first within an 8 MB upload budget; after an Opus review (item 32) and a fix round: water, snow, peaks and the horizon to 16 km kept; p95 about 3 to 4 ms above B07 on a loaded machine; reports `.claude/briefs/b07c-report.md`, `b07c-review.md` |
| B07e | The far view's seams and gaps, reviewed in Release (the owner's bugs in play, 2026-11-16, `artifacts/owner-bugs/2026-11-16/`, taken in a Debug build; "running with --configuration Release fixed most of the issues"): reproduce each of the four positions in Release and fix what persists once settled; while the far view is still building (slow machines, Debug), no far geometry through missing near chunks, no see-through ring, no floating sections; tests per fix | B07c | M | Sonnet 5.5, high | done 2026-11-17 (`84e1e2cb`) |
| B07f | The far store's edit layer (codebase review C1 to C3, C6, C7, C10; D-game-34 item 37): no stale relight over real sections (one owner per footprint, or light-only writes under the stripe lock), edits loaded from a save reach the far view at start, edit overlays tied to the save (not the seed), the model-byte count exact under `Trim`, dirty tiles kept dirty when a pending mesh is dropped, meshes stamped with the settings version, shutdown that cannot hang on the writer; race tests on two threads | B07c, B07e | M | Sonnet 5.5, high | done 2026-11-17 (`2f995552`) |
| B07d | The far view's remainder (D-game-34 items 29 and 37): the detail settings on the settings page (with a "Worker threads" setting, Auto or 1 to 8, on the settings page and as a launch option; Auto, cores minus 4 capped at 8, the default for play; scripted runs, tests and agents keep 2: D-game-34 item 42), a world pre-generation command, region compaction, and the far store's memory and IO (codebase review P3, P4, rendering review H5 and R1): a bounded LRU of real sections reloaded from disk, the ring's disk checks off the game thread, fsync on a timer, a surface-only ring, pooled tile arrays, no put-then-get round trip, the near planes | B07c | M | Sonnet 5.5, high | done 2026-11-17 (`93a74756`) |
| B08a | The pass through the east ring in the bounded valley: the relief, the road to the east edge, the `paso` site and the rockfall | B00 | S/M | Sonnet 5.5, medium | done: gated at `e6eb6e3f` on `feature/biomes` (2026-11-15), 11,785 passed |
| B08b | The pass's lock: the required lessons in `world.json`, the unlock rule, a cheat setting, the rockfall removed when the pass opens (the owner reviews the pass) | B01, B08a | S/M | Sonnet 5.5, medium | done: gated at `8a589270` on `feature/biomes` (2026-11-15), 11,901 passed; its pictures wait for game windows |
| B08c | The pass road from the village (found by the night's in-game verification, 2026-11-16): one continuous graded road of path blocks from the village through the rise and the cutting to the edge, no riser, no detour; scripts/compare-runs.py's quadratic mask bounded | B08b, B13 | S | Sonnet 5.5, medium | done: gated at `bfcf9b0f` on `feature/biomes` (2026-11-16), 12,103 passed |
| B09 | Widen block kinds from 64 to 128 bits: `KindMask`, the mesher's masks, `WorldFacts` masks, the tracker | B04b | M | Sonnet 5.5, medium | done: gated at `598593b2` on `feature/biomes` (2026-11-15), 11,885 passed |
| B10 | The underground blocks: slate, granite, limestone, gravel, lava, bedrock, and iron, tin and copper ore (none gatherable, no items or nouns) | B09 | M | Sonnet 5.5, medium | done: gated at `9101f1b8` on `feature/biomes` (2026-11-15), 11,961 passed |
| B10b | The body sinks into lava (the owner, 2026-11-15, D-game-34 item 22): a thick liquid for the body, slow sinking and moving, swimming up and climbing out; no damage (a later series); walk planning still avoids it. The ores easier to see: larger, stronger-coloured clusters (item 23) | B10 | S | Sonnet 5.5, medium | done: gated at `1d1adc46` on `feature/biomes` (2026-11-16), 11,993 passed; the lava tint not yet seen in a window |
| B11 | The underground generation configured by `underground.json`: strata, ores, caves on a 3D lattice, entrances, lava level, the bedrock floor, with its tests | B03, B10 | L | Sonnet 5.5, high | done: gated at `9df519e5` on `feature/biomes` (2026-11-16), 12,087 passed |
| B11b | Cave entrances you can walk into and more rock variety (found by B12, 2026-11-16; the owner, D-game-34 item 27): entrances that lead down into the cave network on foot (steps no higher than one block), legible mouths in hillsides and cut banks; pockets and bands of gravel, sand, dirt and the stone kinds in cave walls and floors and on exposed stone at the surface (cliffs, pits, mountainsides, scree), as data; B11's water and region rules kept; the generated world's goldens re-recorded | B11, B12 | M/L | Sonnet 5.5, high | done 2026-11-16 (`80382d33`, 12,399 passed, 3 skipped): natural cave entrances (winding passages 2 to 6 wide, 3 to 7 high, noise-carved walls, a ragged mouth, walkable to a cave 20 or more down, after the owner held its first straight stairs, D-game-34 item 31) and rock variety (plain stone on cave faces 88 to 96% before, 48 to 57% after; gravel, sand, dirt, granite, limestone, basalt; cliff bands and scree), generator version 3; the cave tour through a natural entrance; the far view shows cliff bands and scree; report `.claude/briefs/b11b-report.md` |
| B11c | Caves breaking the surface (the owner's bug 1, 2026-11-16: small pits in a diagonal row at (857, 71, 227), seed 42): find why the cover rule lets a cave cell open at the surface outside an entrance, fix it at the source, a test over three seeds that no cave opens at the surface except through an entrance | B11b | S/M | Sonnet 5.5, medium | done 2026-11-17 (`edb8516a`): the pits were B11's entrance shafts, gone with B11b; a three-seed test |
| B11d | Cave mouths in hill and cliff faces (the owner, 2026-11-17, item 48): entrances favour hillsides and cliffs (a mouth opening sideways into the slope, a passage running in), not only holes in dry level ground; B11b's rules for water, regions and depth kept; a test over three seeds that a share of entrances open into a slope; pictures | B11c | S/M | Sonnet 5.5, medium | done 2026-11-18 (`5a5bd150`) |
| B12 | The underground in play: darkening by depth, lava light, a light index for torches, the near zone underground, a scripted cave tour and a VM check (the owner reviews the pictures) | B07, B11 | M/L | Sonnet 5.5, high | done 2026-11-16 (`54cecc7b`, 12,293 passed, 3 skipped): faces below a column's natural surface darken over 6 blocks to a cave minimum of 0.28 of the sun; the placed torch a light kind (glow re-meshed at once, a stronger profile than the lantern's); a surface edit re-meshes the chunks beneath; the near zone 6 columns underground (B07's); the cave tour `r50-cave-tour`; `--teleport-to x,y,z` and signed teleport, place and pour steps; Release p95 about 10 ms underground at each preset; pictures in `artifacts/b-series/b12/`; report `.claude/briefs/b12-report.md` |
| B13 | The valley's underground: strata, ores and caves in the valley's stone, away from sites, paths, water and the village (the owner reviews the valley golden) | B08b, B11 | M | Sonnet 5.5, medium | done: gated at `fc27512f` on `feature/biomes` (2026-11-16), 12,100 passed; the valley golden moved once (the owner reviews the slices) |
| B14 | Integration: ambient sound by biome and underground, water and edge checks over three seeds, the cloud layer's height as data, a scripted tour, the documents | B12, B13 | M | Sonnet 5.5, medium | done 2026-11-17 (`50d919a1`) |
| B15 | Towns: `IGroundShape`, a `ProceduralReliefRegion` at an offset, and one tiny sample town with no content words | B06 | L | Sonnet 5.5, high | done: gated at `b97f7f39` on `feature/biomes` (2026-11-15), 11,980 passed |
| B16 | Regions that can grow, shrink and multiply: regions declared in `world.json`, relief cells left to the generated ground, rivers and lakes as lists, the valley's trees per chunk (last in the series) | B14, B15 | L | Sonnet 5.5, high | planned, after the merge into main (item 51) |
| B17 | Rendering on the graphics card: custom shaders for light, fog and water (D-game-34 item 30; the design in `docs/game/biomes-plan.md` section 3.9): a shader build that works on Linux (spike first), light as data in the vertex combined in a voxel shader with the hour, weather and glow as uniforms (no re-mesh for a light change), fog by distance and height, a water shader, the far view on the same light model; the midday look kept within a tolerance | B07c, B12 | L | Sonnet 5.5, high | go (the owner, 2026-11-17 about 08:05 UTC, D-game-34 item 41); split into B17b and B17c below, after B21 |
| B17a | B17's step 0: a spike proving raw GLSL compiled at run time draws chunks inside MonoGame's frame through an MIT OpenGL binding (Silk.NET or OpenTK) on MonoGame's context, with its state saved and restored (depth, blend, the alpha test, the far pass, the UI after it); the GL version logged; a picture identical to the built-in effect's within a tolerance; no gameplay change; a report on the binding's fit and risks for the rest of B17 | B07c | S/M | Sonnet 5.5, high | done 2026-11-17 (`1fe71da5`); B17's go is the owner's |
| B17b | B17's first half (the spike's recommendation 1, 2, 3, 5, 6): every chunk pass (opaque, lit pieces and glow, cut-outs, grass, water) on the game's GLSL with today's look; one GL state scope per frame; the underwater render target; the GL path the default with the effects as fallback (below GL 3.3 or a compile failure); a GL timer query in `--stream-stats`; a "Shaders" row in a new Graphics group on the settings page (item 43); the comparison widened to seven views and the scripted runs | B17a, B21 | M | Sonnet 5.5, high | done 2026-11-17 (`860a4a28`) |
| B17c | B17's second half (biomes plan section 3.9, items 2 to 7): light as data in the vertex (sky, block, occlusion) combined in the shader with the hour, weather and glow as uniforms (no re-mesh for a light change; B22's baked bands retired); fog by distance and height; a water shader; the far view on the same light model and fog, its textures mipped; a texture array; the midday look within a tolerance; every effect a toggle in the settings page's Graphics group, on by default and set by the presets, B22's sun per band, climate colours and water depth tint included, with MSAA and the grass slider moved into the group (item 43); frame and card times | B17b | M/L | Sonnet 5.5, high | done 2026-11-17 (`9e8f202a`) |
| B18 | Grass density (D-game-34 item 34): a decorative grass layer on grass-block tops (crossed tufts from a cell hash, render only: no block, no collision, not saved), a "Grass" slider on the settings page (saved; a launch option), a denser default; draw distance and density scaled by the preset; the world and the valley unchanged | B07, B12 | M | Sonnet 5.5, medium | done 2026-11-16 (`72c3cd53`, 12,448 passed, 3 skipped): a render-only grass layer on grass tops (crossed tufts from a cell hash, 3 heights, 3 tints; no block, no collision, not saved), lush in plains, meadows and woods, sparse in taiga (weights in an embedded `GrassBiomes.json`), a "Grass" slider (0 to 100, default 60, `--grass`), presets 48 / 72 / 96 blocks with caps 40 / 70 / 100%; no measurable frame cost; report `.claude/briefs/b18-report.md` |
| B19 | The far view at scale (D-game-34 item 35; the design in `docs/game/biomes-plan.md` section 3.10): a measured spike at 32 and 64 km; merged buffers per level, a 3D section tree, occlusion culling, camera-relative rendering and depth ranges on B17's shaders; card-driven rendering only if the spike needs it (the owner's engine-level choice); the owner's Voxy pictures as the target look; detail chosen by screen pixels (about 2 per block at High), the distance kept at 16 km, settlements far off placed by the far model as trees are (item 45) | B07c, B07d, B17 | L | Sonnet 5.5, high | planned (documented only, 2026-11-16; not to be launched until the owner says) |
| B20 | No snow in the valley (D-game-34 item 36): the valley's ring tops lose their snow (scene.json's `snowLine` and `SceneBuilder`'s snow rule), taking the stone or grass the slope would carry; the valley's golden re-recorded once (an owner-review stop, before and after pictures of the peaks); weather snowfall unchanged; the far view shows the change (the regions' blocks) | B13 | S/M | Sonnet 5.5, medium | done 2026-11-17 (`9d2f2139`) |
| B21 | Meshing off the game thread (codebase review P1, P2, P5, C4, C5, C11): the 18^3 neighbourhood snapshot taken on the game thread, meshing on the job pool, uploads on the game thread; a block change marks only its chunk and neighbours dirty; re-sort only when the eye changes chunk; no per-frame allocation in residency and remesh; old in-flight packages and preset changes handled; no air chunks installed by `HighestBlock` | B07e | M/L | Sonnet 5.5, high | done 2026-11-17 (`28d0478c`) |
| B22 | A fidelity bundle with built-in effects (codebase review G4, G3, G2, G5, G6): 4x MSAA; each light band baked with its own sun azimuth and a deeper dusk; biome colour maps for grass and leaves (less saturated, the far palette from the same map); darker, higher clouds; water tinted by depth with lighter shallows | B07c | S/M | Sonnet 5.5, medium | done 2026-11-17 (`19d21747`) |
| B23 | Sky and block light propagation (codebase review G1): Minecraft-style light 0 to 15 flood-filled per chunk across borders (sky from above, torches, lanterns and lava), smooth per-vertex light, relit on edits, in vertex colours with the built-in effects; shade under crowns and roofs, lit caves | B21, B17c | L | Sonnet 5.5, high | planned, after the merge into main (item 51); B17c, its dependency, is merged: it fills B17c's sky and block channels |
| B24 | Guards and cleanups (codebase review A1, A2, C8, T1, T2, docs; C9 moved to B24a): the purity tests over every folder that feeds the world, Game.Core banned from threads, `Parallel`, file IO and environment reads (with an allow-list); dead code removed; the resident cap as documented; concurrency tests for the streaming and the far store; timing tests that guard something; the docs' contradictions fixed | B07f, B21 | S/M | Sonnet 5.5, medium | done 2026-11-17 (`536e0e6d`) |
| B25 | Scripted runs stall after a torch or a guide dialogue (B21's, B17b's and B14's reports: `--place antorcha` then `--wait` never returns, the simulation held with the workers idle; worked at B17a's `1fe71da5`): find the first bad merge, fix the cause, a test; re-take r42-camp, r01-route, r40-inn and the torch cave view | B21, B07f | S/M | Sonnet 5.5, medium | done 2026-11-17, no change needed: the stall was B07f's (`FarView.Stale` counted changed tiles inside the near zone, never rebuilt, so every scripted settle waited 300 s after a placed block), already fixed by B07f's merge `2f995552`; r01-route, r40-inn, r42-camp and the torch cave re-run, each ending with the torch shown |
| B26 | The game's packages in the gate's licence scan (the owner, 2026-11-17, item 44): `Vocaterra.Game`, `Vocaterra.Host` and `tools/Vocaterra.SpeechRender` scanned by the gate; Zlib allowed (FontStashSharp, SDL); overrides with evidence for NVorbis and PlatformAbstractions (MIT) | B17a | S | Haiku 5.5 | done 2026-11-17 (`a1371449`) |
| B27 | The drainage network's cost (found by B24's CPU timing tests): B02c made chunk generation about 2.5 to 3 times dearer (a surface chunk 6.4 to 6.9 ms of CPU before, 17 to 21 ms after; the valley snapshot 2.7 to 5.9 s); find where the time goes (the per-column look-ups into the network, `IsRead`, `Shape`), cache or restructure it without changing a block (the goldens and the fixture stay), and bring the cost back near B02c's base; B24's budgets lowered to twice the new cost | B02c, B24 | S/M | Sonnet 5.5, medium | done 2026-11-17 (`accc36b1`; the ratio bound 6 to 10 in `586ae2be`) |
| B28 | Test speed (the throughput study, docs/research/2026-11-17-ai-development-throughput.md, its items 1, 3 and 9): split `StreamedWorldHostTests`, `FarViewTests`, `LodStoreTests` and `ChunkResidencyTests` into classes that run in parallel; Game.Core.Tests from 3 to 6 threads after measuring peak memory (under 10 GB); why `NamePlatesTests` takes 9 minutes; the slowest 20 or so classes marked Slow so `scripts/test.sh fast` takes a few minutes; no test removed or weakened; the full suite's time before and after | B24 | S/M | Sonnet 5.5, medium | done 2026-11-17 (`88521d07`) |
| B29 | The throughput changes (the owner's item 50, the study docs/research/2026-11-17-ai-development-throughput.md): (A) one measured Release test run against Debug, then the gate, `scripts/test.sh` and CI on Release if it is clearly faster and the goldens are unchanged (timing budgets re-set from Release); (B) limited.sh: one slot reserved for the gate, commands weighted (a full suite two tokens of five), the wait on CPU pressure and free memory, the slice's 14-core and memory caps kept; (C) the gate skips the test run when the agent's full run stamped the exact merged tree; (D) a test-time report in the gate (per assembly and the largest class, against the base; a warning past 10% or a class over 5 minutes); the hot spots (the save fixture stops pinning the bundle hash, a re-hash script, shared docs written by the orchestrator); `JobPoolTests`' resize race (it counts threads before they start); `FileLodPersistence` named in `OnlyTheRealFrameClockReadsATimer`'s allow-list | B28 | M | Sonnet 5.5, high | split into B29a to B29c, all done (2026-11-18); parts B (token policy) and C (stamp skip) **dropped** after the re-measure (item 60); the JobPool race done by B30 |
| B29a | The throughput review's script changes (docs/research/2026-11-18-throughput-review.md, items 1, 2, 3, 5 and 7a): tests in Release (measured once against Debug; goldens unchanged; CPU budgets re-set to twice their Release cost) in `scripts/test.sh`, the gate and CI; `merge-gate.sh` holds one `limited.sh` slot for its whole run; the gate re-runs its failed tests alone and labels them FLAKY or FAILED; a test-time report in the gate; timing tests tagged, left out of `test.sh` (a `timing` mode) and run by the gate as their own step; the fuzz suite out of the gate and `test.sh`, in CI only (item 58) | B28 | S | Sonnet 5.5, medium | **done** (2026-11-18, merge `2fe21cd7`, gated: 12,631 passed plus 16 timing tests, no flaky test, gate about 11 min under load; Release 3.0 times faster than Debug, the gate 28.4 to 13.0 min on a quiet machine; report `.claude/briefs/b29a-report.md`) |
| B29b | No wall-clock asserts (the review's item 4): every assert on elapsed wall time, or on a wall-clock-limited wait such as `Settle`, moved to a CPU-time budget in a timing collection or made a hang guard (candidates: `ProceduralReliefRegionTests`, `DrainageNetworkTests`, `FarTerrainSamplerTests`, `GuideTurnTests`, `WorldFactsTests`, `SpeechUxFrontendTests`, `LintTests`, and `StreamedWorldHostRingTests`, which failed CI on `main` on 2026-11-18, run 44298795061, when `Settle`'s 120 s wall-clock timeout ran out), an architecture test rejecting new ones | B29a | S | Sonnet 5.5, medium | **done** (2026-11-18, merge `fa42ad71`, gated: 12,631 passed plus 23 timing tests, no flaky test; seven speed asserts to CPU budgets, 58 waits to scaled hang guards (`HangGuard`), `WallClockRulesTests`; report `.claude/briefs/b29b-report.md`) |
| B29c | The hot spots and the polling hook (the review's items 6 and 7; split from B29b on 2026-11-18): the save fixture checks the bundle hash against `manifest.json`; a re-hash script; a PreToolUse hook in a project `.claude/settings.json` that rejects a Bash `sleep` over 30 seconds, `until`/`while … sleep` loops and `nohup … &` | B29a | S | Haiku 5.5 | **done** (2026-11-18, merge `cb71d43d`, gated: 12,631 passed plus 16 timing tests, no flaky test; a content edit now touches two files, not three; report `.claude/briefs/b29c-report.md`) |
| B29d | The last wall-clock timing: `ChunkIndexTests`, `RegionTimeTests`, `ProceduralTimingTests` and `ProceduralChunkTimeTests` (in the timing collection) measure with `CpuTime` instead of a wall `Stopwatch`, budgets twice their Release cost (item 60) | B29b | S | Haiku 5.5 | **done** (2026-11-18, merge `44ed6701`, gated: 12,631 plus 23 timing, no flaky test; three classes on `CpuTime`, `ProceduralChunkTimeTests` already was; report `.claude/briefs/b29d-report.md`) |
| B29e | The polling hook (`scripts/hooks/no-polling.py`) lets a command that only quotes `sleep` text pass (a commit message, an echo), still blocking real sleeps and loops; its test gains the cases (item 60) | B29c | S | Haiku 5.5 | **done** (2026-11-18, merge `609dea89`, gated: 12,631 plus 23 timing, no flaky test; hook test 33 of 33; report `.claude/briefs/b29e-report.md`) |
| B30 | CI ready for the merge into main: a factor on the CPU timing budgets on CI (default 1 here, 4 on CI), `build-and-test`'s timeout set from a 4-core, no-model run here (or Release if that brings it under), anything else CI would trip on (display, GPU, game processes, models), and `JobPoolTests`' resize race | B28 | S | Sonnet 5.5, medium | done 2026-11-18 (`946fd44e`) |
| B31 | The crash when Shaders is switched in play (the owner, 2026-11-18 08:29: `NotSupportedException` in `FarTerrainRenderer.Convert`, which read a far tile's `WriteOnly` vertex buffer back from the card to carry it to the other path): rebuild the far tiles from their data on a Shaders change, both directions; a test; blocks PR #69 | B17c, B07d | S | Sonnet 5.5, medium | done 2026-11-18 (`277443de`): the last change for PR #69 |
| B32 | Grass-step sides (the owner's pictures, 2026-11-18: brown stripes on terraced slopes close up, and a brown band where the far view takes over): greener grass-step sides near and far (the near side's green fringe, the climate tint), checked at his two spots at midday and dusk | B17c | S | Sonnet 5.5, medium | planned (the new branch from main, item 56) |
| B33 | Leaf aliasing (the owner, 2026-11-18: spruce trees shimmer like a mesh with anti-aliasing on or off): alpha to coverage for cut-out leaves in the shader path with MSAA, coverage-preserving mips for cut-out textures, the teal seams between spruce leaf blocks, optionally solid leaves far off (a Graphics toggle where it costs speed) | B17c | S/M | Sonnet 5.5, medium | planned (the new branch, item 56) |
| B34 | More and bigger rivers, kept logical (item 55): measured first; a lower source threshold so streams appear and join; widths and depths growing with the catchment (major rivers about 12 to 40 blocks); downhill to a lake or the sea, widening downstream; the parameters as data; tests; pins and tour stops re-recorded; the per-chunk cost within about 20% | B02d, B27 | M | Sonnet 5.5, high | planned (the new branch, item 56; brief `.claude/briefs/b34-rivers-tuning.md`, base to set) |
| B35 | Chunk speed 1, stand-ins for the inner ring (the speed review `docs/research/2026-11-18-chunk-generation-speed.md`, #2; D-game-34 items 52 and 61): each far leaf with no built ancestor within `FallbackSteps` gets its level-4 ancestor requested at coarse priority, so the sky-coloured gap between the near zone and the hills is covered within about 3 s on a fresh world; rendering only | B07e | S | Sonnet 5.5, medium | done 2026-11-18 (`12204191`: 12,667 passed, 0 failed, 9 skipped): level-4 stand-ins plus coarse-before-fine ordering; on a fresh 16 km High world no leaf uncovered after 33 s instead of 115 s, the full fill 82 s instead of 117 s (one run each, loaded machine); report `.claude/briefs/b35-report.md` |
| B36 | Chunk speed 2, the far sampler shares its work (review #1) and a committed generation bench: `FarTerrainSampler` takes climate from a lattice table and computes each column's climate and shape once per stack, reused by the cliff test, `TryRiver` and `Even`; byte-identical packed sections (a test); the review's 8 to 14 times on levels 0 to 2 and 3.3 on level 3 measured with the bench | B11b, B07d | M | Sonnet 5.5, medium | done 2026-11-18 (`c7970664`: 12,644 passed, 0 failed, 9 skipped): far stacks on land L0 and L1 about 6 times, L2 3, L3 1.9, L4 to L7 1.8 to 5.5 (below the review's 8 to 14); byte-identical by digest test; the `bench` command; report `.claude/briefs/b36-report.md` |
| B37 | Chunk speed 3, cheap coarse levels L3 to L7 (review #3): nearest-lattice climate, the cliff test from the child grid, river pooling from the grid (or `MergeLevels` 3); 4 to 10 times on those levels; the far picture changes slightly, never the world's pins; **the owner signs off on before/after pictures** | B36 | M | Sonnet 5.5, high | done 2026-11-19 (`d9dcaf72`: 12,703 passed, 0 failed): far stacks L3 to L7 about 4 times cheaper (seed 42: 402 to 106 ms; L3 230 to 49 through the trees in the scope, byte-identical); L4 and up take lattice-point climate for the cliff test and no river pooling; pictures 0.01 to 0.02% of pixels apart, approved by the owner (item 63); `MergeLevels` 3 measured, not shipped; report `.claude/briefs/b37-report.md` |
| B38 | Chunk speed 4, no double builds (review #4 and #7): no model-built fine tiles inside the real radius (the stand-in until the ring's data lands; ring footprints at the waiting tiles' priority), and the ring ingests resident chunks instead of making them again | B35, B36 | S/M | Sonnet 5.5, medium | done 2026-11-18 (`78568b56`: 12,682 passed, 0 failed, 9 skipped): fine tiles inside the ring radius wait for the ring (stand-in until then) and are built once from real data; ring and tile jobs nearest first on one scale; the ring ingests resident chunks; a settle waits for the waiting leaves; far tiles built 2,761 to 2,809 down to 2,069 to 2,084 (-26%); detail at 400 to 800 blocks at 36 to 49 s instead of 103 to 113 s; report `.claude/briefs/b38-report.md` |
| B39 | Chunk speed 5, shared windows and the strata pass (review #5 and #6): one shaped window per group of columns (residency and ring), band and layers from the same context; `StrataPass` skips rows its band misses; byte-identical (the goldens prove it); the near view after a jump about 2 times faster | B07d | M/L | Sonnet 5.5, high | done 2026-11-18 (`3d354c90`: 12,665 passed, 0 failed, 9 skipped): `ColumnGroup` shared windows (residency 4x4 groups, one window per ring footprint) and strata skips; residency column 1.92 to 0.62 ms, ring footprint 9.6 to 5.6 ms, strata 114 to 61 µs a chunk; byte-identical, no pin touched; report `.claude/briefs/b39-report.md` |
| B40 | Chunk speed 6, the small ones (review #8 to #11): pooled window arrays (server GC only with the owner's yes: it raises memory); the worker threads' nice value through `setpriority` (check first whether `BelowNormal` does anything on Linux); drainage warmed ahead with a lock per landmass; `HighestBlock` from the band, not one `Generate` per layer (a 30 to 70 ms game-thread hitch per teleport) | B39 | S/M | Sonnet 5.5, medium | done 2026-11-18 (`babb4edf`: 12,674 passed, 0 failed, 9 skipped): caller-owned window arrays (bytes a column -47%, gen-0 a second 105 to 58, columns a second +9% at 8 workers); workers at nice +7 through `setpriority` (`BelowNormal` did nothing on Linux); drainage read per start node and warmed ahead; `HighestBlock` from the band (19.7 to 4.8 ms a new column); the bench's JIT warm-up fixed; `FarScope` pooling left for after B37; `DOTNET_GCgen0size` measured (+20%, 96 MB) but not shipped, the owner's choice; report `.claude/briefs/b40-report.md` |
| B40b | `WorkerPriorityTests` flaky (found by B38's runs, 2026-11-18): `NiceOf` enumerates /proc/self/task and reads each thread's `stat`; a thread that exits between the listing and the read makes `File.ReadAllText` throw. Skip vanished tasks (read only the two test threads by tid, or catch the not-found case); a stress check | B40 | S | Haiku 5.5 | done 2026-11-18 (`22820ac9`: 12,682 passed, 0 failed): the test reads only its two threads' stat files by tid; 30 runs in a row passed; report `.claude/briefs/b40b-report.md` |
| B42 | Coarse far tiles flicker over fully rendered chunks (the owner, 2026-11-18, testing `feature/world-next`: "heavy flickering of the low LODs in chunks that are fully rendered"): reproduce against main, find the cause (suspect: B35's level-4 stand-ins spanning into the voxel zone and z-fighting), fix it so no far tile draws over a region the voxel zone shows, keeping B35's and B38's purposes; a test | B35, B38 | S/M | Sonnet 5.5, high | done 2026-11-19 (`8555ffcf`: 12,700 passed, 0 failed): stand-ins hid finished fine tiles while any leaf under them waited, so ground swapped fine and coarse; stand-ins now draw only through windows over waiting leaves (clipped in the GL chunk shader); the shaders-off path still draws whole stand-ins; report `.claude/briefs/b42-report.md` |
| B43 | The start area takes 10 to 15 s (the owner, 2026-11-18, seed 7200, a fresh world, default settings: "performance improvement doesnt seem noticeable"): measure main against the branch on fresh seeds and fresh far stores, break the start down (generation, meshing, uploads, far work, job order, B40's nice raise) and rank fixes; diagnosis only; relaunched 2026-11-18 at the owner's request on Opus 5.5 high with permanent stage counters (generated, resident, meshed, GPU-ready, visible chunks a second) | B40 | M | Opus 5.5, high (owner) | done 2026-11-19 (`c8715d4e`: 12,699 passed, 0 failed): meshing is the slowest stage, bound by `SkyExposure.Tile` on the game thread (about 80% of the 4 ms mesh budget); generation was never the start's limit; permanent `pipeline:` stage counters in `--stream-stats`; the branch about 3 s slower than main to the whole view (B38's resident copy on the game thread); report `.claude/briefs/b43-report.md` |
| B44 | The sky tile off the game thread (B43's fix 1; the owner chose it alone first, 2026-11-19): the residency column job computes the 16x16 natural surface heights on the worker and keeps them with the band, so `SkyExposure.Tile` becomes lookups plus the short downward walk; meshes byte-identical; measured with B43's counters | B43 | M | Sonnet 5.5, high | done 2026-11-19 (`27891c86`: 12,709 passed, 0 failed): the 18x18 natural heights cut on the workers with each column and kept in `ColumnNaturalHeights`; meshes identical; start area meshed 26.8 to 11.7 s, visible 90% 21.2 to 10.1 s, a 3 km jump visible 27.2 to 8.4 s, game-thread mesh time 8.5 to 2.5 s; residency is now the limit; report `.claude/briefs/b44-report.md` |
| B45 | Near-first gate for far work (B43's fix 4; item 62; the owner chose it after B44, 2026-11-19): no ring or far-tile submits (stand-ins excepted only if needed for the sky gap; say) until the near view (128 blocks) is resident and meshed at start and after a jump; B38's resident-chunk copy (`TakeResident`) moved off the game thread; the branch's about 3 s against main removed; measured with the pipeline counters | B44 | S/M | Sonnet 5.5, high | done 2026-11-19 (`763b07ec`: 12,718 passed, 1 flaky: `NamePlatesTests`' game process exited 139, passing alone; B46): far work waits for the 128-block near view (20 s timeout); B38's copy on the workers; start near view 5.2 to 3.3 s, generated 8.2 to 5.3 s, whole view 11.5 to 9.3 s, far covered 11.1 to 12.6 s, far filled unchanged; main's whole view 20.6 s in one run; report `.claude/briefs/b45-report.md` |
| B46 | Intermittent exit 139 (a native crash) of headless game processes in tests: `NamePlatesTests.TheBeaconsNpcBehindABuilding...` (B45's gate, 2026-11-19, two game runs in parallel, `--far-view off`, passing alone) and a game-window test on 2026-11-16 (B07e blamed far buffers at shutdown, but this run had no far view). Reproduce by repetition, get a core dump or a native stack, fix the cause | B45 | S/M | Sonnet 5.5, high | done 2026-11-19 (`42c69c9f`: 12,721 passed, 0 failed): SDL 2.32.10 (bundled with MonoGame) reads a NULL display when the X server's last RandR output goes (monitor sleep or wake), in the event pump or `SDL_DestroyWindow`; screenshot runs set `SDL_VIDEO_X11_XRANDR=0`, and a run with no display left exits without destroying the window; a player's window mid-run is not covered (an SDL bug); report `.claude/briefs/b46-report.md` |
| B47 | The far-tile flicker with Shaders off (the owner, 2026-11-19: "ideally, we shouldn't have that at all"): B42 fixed it in the GL path by clipping stand-ins to windows in the chunk shader; MonoGame's effects path still draws whole stand-ins over finished fine tiles. Make stand-ins draw only their windows in the effects path too (for example window sub-meshes or index ranges built on the CPU, which could serve both paths, or a stencil buffer); B42's test in both modes; **widened 2026-11-19** to the owner's recorded far-view holes (a grid of sky strips while flying, 64-block square holes, a sky line at the voxel zone's edge; artifacts/tmp/owner-videos-2026-11-19/): every visible far leaf not drawn by its own tile must be covered by a drawn ancestor, whatever the reason (gate-held, unrequested, unbuilt) | B42, B45 | M | Sonnet 5.5, high | done 2026-11-19 (`0c525ade`: 12,741 passed, 0 failed): far tiles cut into granules and stand-ins drawn by index runs in both paths (the shader clip removed); the near-first gate opens when the eye is 128 blocks from where it closed (a flying eye never completes the near view), a look-ahead for coarse tiles and stand-ins, same-frame cover after uploads; the 64-block holes not proven fixed: the owner to fly again; report `.claude/briefs/b47-report.md` |
| B48 | The crash during play when the last monitor goes away (B46's leftover; the owner, 2026-11-19: "get some agent to investigate that"): SDL 2.32.10 reads a NULL display in the event pump (`SDL_IBus_UpdateTextRect`) after a monitor sleep or wake; B46 covered scripted runs and exit only. Investigate and fix for the player's window without losing full screen or multi-monitor: a newer bundled SDL, SDL's native Wayland driver, avoiding the IBus path, or RandR off if nothing is lost | B46 | S/M | Sonnet 5.5, high | done 2026-11-19 (`07818ce4`: 12,733 passed, 0 failed): RandR off (`SDL_VIDEO_X11_XRANDR=0`) in a Wayland session as well as in scripted runs, so SDL's one display cannot vanish; a newer SDL2 (none after 2.32.10), native Wayland and avoiding IBus rejected; full screen, F11 and typing not checked (the monitor slept): the owner to check; report `.claude/briefs/b48-report.md` |
| B49 | Never retire a drawn LOD (the LOD review's findings 1, 2, 8, 9; `docs/research/2026-11-19-lod-transitions-review.md`): `Invalidate` marks tiles in the draw, fallback or below sets dirty instead of disposing them; re-selection keeps in-flight ancestors of the current leaves in `_wanted`; `Trim` never evicts an ancestor of a waiting leaf; backdrop windows that do not fit are skipped, not marked unfit. A `FarViewLifecycleTests` with real workers, `RealRadius` 1,000 against a voxel radius of 400, a flight out and back, `Uncovered == 0` asserted every frame after the first cover; its section-change case fails on the old code | B47 | M | Sonnet 5.5, high | planned (the next PR, from main after #72) |
| B50 | Far scheduling fixes (review findings 3, 4, 6, 10, 11): the drainage warm-up behind the far work (`FineBias` or its own lowest lane; a `JobPoolTests` case); `LodRing` re-plans a failed footprint and `Awaits` uses `_plannedFor`; `IsMeshedAround` true when the column under the eye has no chunk in the view set; no duplicate continent reads (an in-flight landmass mark under the publish lock, or warm rows in sequence); far digests unchanged | B49 | S/M | Sonnet 5.5, medium | planned (the next PR) |
| B51 | LOD seams: the sky line where the voxel zone meets the far land (overlap the far leaves a chunk under the zone, drawn behind it) and the openings along a coarse tile's interior cut edges (review 2 found a five-block one, `FarTileMesher`); no visible sky through any seam in the owner's flight | B49 | S/M | Sonnet 5.5, high | planned (the next PR) |
| B52 | Hysteresis in `FarTileSelector` (split at `SplitDistance`, merge only beyond about 1.15 times) and for the near-first gate's reopen; leaves still partition the ground (a test); zero switches for back-and-forth movement inside the band | B49 | S/M | Sonnet 5.5, medium | planned (the next PR) |
| B53 | Test and allocation clean-up (review findings 5, 12, 13): the level-3 test compares with the scope-less sampler; the `FarScope` corner table sized on its own; a bounds assert in `ColumnGroup.CopyWindowTo`; a distinct far digest place for the duplicate coast | B49 | S | Haiku 5.5 | planned (the next PR) |
| B54 | Dithered hand-over in the GL path (an 8-frame complementary Bayer mask at stand-in hand-over and the voxel/far ring; the shaders-off path keeps the pop) | B49, B51 | M | Sonnet 5.5, high | proposed (only if the owner wants it after testing B49) |
| B55 | Screen-space error for far LOD (a per-tile geometric error and its projected pixels instead of distance bands; review 2's throughput lever; review 1: not now at a fixed field of view) | B52 | M | Sonnet 5.5, high | proposed (the owner's go) |
| B24a | The valley underground's threads and its timing test (codebase review C9; the test failed four full runs in a row at load 11 to 19 on 2026-11-17, passing alone in 8 s, B07e's and B20's gates): `ValleyUnderground.Lay` on at most two threads (or the host's degree) instead of `Parallel.For` on up to eight; `TheUndergroundCostsUnderOneSecond` measures something that holds under load (CPU time of the laying thread, or a count of cells visited, or marked slow with a wide bound), without hiding a real slowdown | B13 | S | Haiku 5.5 | done 2026-11-17 (`ef932990`) |
| B57 | A race in `JobPoolTests.Given_APoolWithWorkers_When_ItIsResized_Then_ThreadsStartAndEndWithoutLosingAJob` (CI on PR #84, run 46202619680, 2026-11-28: `Pending` 1, expected 0): the test waits for its own counter, which the job bumps before the pool's `_completed++` and `_running--`, so `Pending` can still count the last job. The test waits (bounded) until the pool reports every job done; `JobPool` unchanged. Branch `B57-jobpool-pending` on `feature/settings-tabs`. (B56 is taken on `feature/lod-lifecycle`.) | none | S | Haiku 5.5 | done (2026-11-29, merge `3789fc89`) |

The build order is the plan's section 4 "Order": each milestone starts once its dependencies are gated, up to four building agents at once (D-game-34 item 19) (owner, 2026-11-15, 17:27 UTC: "only have 1 agent max"; it was three earlier that day), the critical path first. The owner reviews at four stops, and only the work that depends on a stop waits for it: B02 (the maps, before tuning), B07 (the performance gate and the pictures), B08b (the pass) and B13 (caves and ores in the valley).
### 4.15 Inventory and equipment (the I series; owner, 2026-11-15, D-game-35)

Branch `feature/inventory`, worktree `.claude/worktrees/inventory`, commit prefix `I<nn>:`. (Section 4.14 is the B series, biomes, on
`feature/biomes`.) The design, the owner's answers, the build order and the owner-review stops are in
[the inventory plan](inventory-plan.md); the statuses below follow its section 8.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| I00 | The series registered: these rows, the activities plan's notes, D-game-23 (c) amended, the open items | acceptance | S | orchestrator | done, 2026-11-15 |
| I01 | Items as data: `items.json` and its schema, `IItemCatalogue` in place of the static table, icons by key, the validator's item checks, the save's next version (W12 taken over) | I00 | L | Sonnet 5.5, high | done: gated at `e865a818` on `feature/inventory` (2026-11-15), 11543 passed |
| I06 | Temperature and cold: `PlaceTemperature` and its terms, `temperature.json`, the cold bands and walk factor, the HUD's cold icon, «Tengo frío», `--temperature` | I00 | M | Sonnet 5.5, high | done: gated at `a9e5df38` on `feature/inventory` (2026-11-16), 11632 passed; owner-review stop 2 waits |
| I03a | The equipment core: `equipment.json`, `Equipment`, the items' `wear`, `stats` and `look`, the equip rules, `StatSheet` and its contributors, the equip commands | I01 | L | Sonnet 5.5, high | done: gated at `1627482f` on `feature/inventory` (2026-11-16), 11751 passed |
| I03b | The bag (base 30 plus the worn bag), the off-hand and cosmetic slots, the death rule, the state and digest, the save's next version | I03a | M | Sonnet 5.5, high | done: gated at `805b2c73` (11,819 passed); save version 10 |
| I02 | Interaction: `ISlotContainer`, `InventoryOps`, the held stack, swap, merge, split, shift-click, sort and trash as commands | I03b | M | Sonnet 5.5, medium | done: gated at `95aedf89` (11,905 passed) |
| I09 | Gear on the player: the avatar's layers, the bag on the back, the off-hand item, the sleeve's colour | I03b | M | Sonnet 5.5, medium | done: gated at `50ae2330` (11,996 passed); screenshots wait for the owner |
| I05a | Stat consumers: walk speed, a drain factor per need, the stamina bonus, the `IDamageModifier` pipeline and `damage.json` | I03b, I06 | M | Sonnet 5.5, medium | done: gated at `b9aac8c9` (11,977 passed) |
| I05b | Light round the player (a spike), the frame time measured | I03b | M | Sonnet 5.5, high | done (2026-11-18, `f0b6a882`, 13,359 passed, 9 skipped) |
| I04 | The equipment panel: the paper doll, the bag grid, Spanish slot labels, the stats line, sort and trash, the compact layout | I02 | M | Sonnet 5.5, medium | done: gated at `0cf31798` (12,102 passed); screenshots wait for the owner |
| I04b | The panel's fixes from the first screenshots and the off-hand cell by the hotbar (owner, 2026-11-16) | I04 | S | Sonnet 5.5, high | done (2026-11-18, `3334359e`, 13,301 passed, 9 skipped) |
| I10a | The close-out's documents and scripted runs | all | S | Sonnet 5.5, medium | done (2026-11-19, `38ad4243`, 13,796 passed, 9 skipped) |
| I10b | The QA passes' fixes and colder nights (owner, 2026-11-19) | I10a | M | Sonnet 5.5, high | done (2026-11-19, `31bff0ab`, 13,871 passed, 9 skipped) |
| I09b | The player's looks and the axe's durability (owner, 2026-11-19) | I09, I08b, I07 | S | Sonnet 5.5, medium | done (2026-11-19, `abec8f65`, 13,796 passed, 9 skipped) |
| I06c | The temperature as a climate model (owner, 2026-11-18) | I06b | M | Sonnet 5.5, high | done (2026-11-18, `3e4f2fb9`, 13,517 passed, 9 skipped) |
| I06b | The world's climate in the player's temperature (owner, 2026-11-18, stop 3) | I06 | S | Sonnet 5.5, medium | done (2026-11-18, `a773a307`, 13,330 passed, 9 skipped) |
| I04c | The doll's headings as bare nouns (owner, 2026-11-18) | I04b | S | Sonnet 5.5, medium | done (2026-11-18, `b048d781`, 13,312 passed, 9 skipped) |
| I-merge3 | Merge `main`'s world-next series (PR #72) into `feature/inventory` (owner, 2026-11-19) | I10b | S | Sonnet 5.5, medium | done (2026-11-19, `6c19e3ad`, 13,981 passed, 9 skipped) |
| I-merge2 | Merge `main`'s throughput series (PR #70) into `feature/inventory` (owner, 2026-11-18) | I-merge | S | Sonnet 5.5, medium | done (2026-11-18, `c3bd3c2b`, 13,234 passed, 9 skipped; timing 23) |
| I-merge | Merge `main` (the biomes series, PR #69) into `feature/inventory` (owner, 2026-11-18) | I04 | M | Sonnet 5.5, high | done (2026-11-18, gated with I-merge2 at `c3bd3c2b`) |
| I08a | Gear content, first half: the materials and the clothes, Pablo's `sell` rows, the starting clothes, warmth numbers | I03b, I06, stop 3 | L | Sonnet 5.5, high | done (2026-11-18, `1ed01a66`, 13,451 passed, 9 skipped) |
| I08b | Gear content, second half: armour, accessories, the two bags, the shield and the lantern, Domingo's `sell` rows | I05a, I08a | L | Sonnet 5.5, high | done (2026-11-19, `73cb085e`, 13,659 passed, 9 skipped) |
| I07 | Durability: `Wear` on the stack, `IWearSource`s, repair recipes, the wear bar, `tool_worn`, the save's next version (W13 taken over) | I04, I05a, I08b | M | Sonnet 5.5, medium | done (2026-11-19, `75b2494f`, 13,790 passed, 9 skipped) |
| I10 | Close-out: the documents, the scripted runs, QA, the full gate, the screenshot tour, the pull request | all | S | Haiku 5.5 | todo |

### 4.16 Building: the oak set and shaped blocks (the K series; owner, 2026-11-27, D-game-36)

Branch `feature/building`, worktree `.claude/worktrees/building`, commit prefix `K<nn>:`. The design, the owner's answers and the
review stops are in [the building plan](building-plan.md).

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| K00 | The series registered: the building plan, D-game-36, this section, the open items, the handover | the owner's request | S | orchestrator | done, 2026-11-27 |
| K01 | The state byte: the chunk's lazy state array, `GetState` and `SetBlock` with a state, the snapshot, the digest rule, `StateRun`s, the save's next version | K00 | M | Sonnet 5.5, medium | done (2026-11-27, `d5bfbb3e`, 14,038 passed, 9 skipped; timing 23); save version 12 |
| K02 | The oak blocks' ids and state layouts, `BlockShapes.Of` and the covers, the per-block tables except art and the mesher | K01 | M | Sonnet 5.5, medium | done (2026-11-27, `4e36ccc8`, 14,136 passed, 9 skipped; timing 23); ids 67 to 73 |
| K03 | Collision, the ray and steps on shapes (the half-block step, the ray's box test and hit point); timing before and after | K02 | L | Sonnet 5.5, high | done (2026-11-27, `147e64ec`, 14,166 passed, 9 skipped; timing 24); r01-route walks as before |
| K04 | Drawing: boxes and cropped faces, culling by cover, ambient occlusion, sky exposure, the far view, the art; screenshots (owner review) | K02 | L | Sonnet 5.5, high | done (2026-11-28, `56f8fda2`, 14,238 passed, 9 skipped; timing 24; no report: the owner stopped the agent, the gate checked the work); the far-view screenshot not taken |
| K05 | Items, nouns and recipes: `ItemId` members, `items.json` rows and icons, nouns and lexicon entries, the `mesa` recipes, the re-hash | K02 | M | Sonnet 5.5, medium | done (2026-11-28, `3b834f31`, 14,206 passed, 9 skipped; timing 24); items 123 to 129, data-only |
| K06 | Placing and breaking: state from the yaw and the hit point, double slabs, the two-cell door, the true-shape overlap, the land rules (valley only), the item back on breaking, `SaveMigration` carrying the state (K01 left it ids only) | K03, K05 | M/L | Sonnet 5.5, high | done (2026-11-28, `749128db`, 14,407 passed, 9 skipped; timing 24; one flaky streaming test, a finding; no report: the owner stopped the agent, the gate checked the work) |
| K07 | Opening doors, gates and trapdoors with the use key | K04, K06 | M | Sonnet 5.5, medium | done (2026-11-28, `78dc02e2`, 14,439 passed, 9 skipped; timing 24; no flaky); right click toggles, `--toggle x,y,z` |
| K09 | A table the player can make: a `mesa` item crafted by hand from four `madera`, placing a `Table` that works as a workbench (owner, 2026-11-28, D-game-36 item 6) | K06 | S/M | Sonnet 5.5, medium | done (2026-11-29, gated at merge `594c69d0`: 14,845 passed, 9 skipped; timing 24; no flaky); `table` item 130, four `madera` by hand (`--craft table`), `--place table@x,y,z`, a placed table is a workbench, the scene's tables never come back |
| K08 | Close-out: a scripted hut, the screenshot tour, the shared documents, the world preview's colours for the oak ids (K02 left the default), QA, the pull request | all | S | Haiku 5.5 | done (2026-11-29, gated at merge `7395608d`: 14,833 passed, 9 skipped; timing 24; no flaky); the scripted oak hut and its tour (`docs/game/screenshots/k08/`), `--place` refusals with their reason, the preview's oak colours, warm-ups before the allocation counts; QA and the pull request left to the orchestrator |
| K10 | CI fix: the zero-allocation tests flake on the CI runner (`BlockShapesTests...NothingIsAllocated` counted 3,096 bytes in run 46323099889 after K08's warm-up, 6,400 in run 46093898665; `ResidencyInFlightTests` 2,152 locally); count so that a JIT or tiering cost on a slow machine cannot fail them, without letting a real per-call allocation pass | K08 | S/M | Sonnet 5.5, medium | done (2026-11-30; gated at merge `29cdecd4`) |
| K11 | Fix QA-2026-11-30-world-1: a save with any player-placed block hangs on load; the oak states checked across a load | K10 | M | Sonnet 5.5, medium | done (2026-11-30; gated at merge `6cb25286`) |
| K12 | Fix QA-2026-11-30-world-2: the walk planner passes open doors, gates and trapdoors as the body collision does | K07 | S/M | Sonnet 5.5, medium | done (2026-11-30; gated at merge `a6689301`) |
| K13 | Fix QA-2026-11-30-ui-1: every refused placement (out of reach, occupied, no neighbour, no room for a door, overlap with the player) and refused toggle (out of reach, would shut the player in) shows a learner-readable hint as the land refusal does, mapped from `BuildRefused` and `ToggleRefused` in `Vocaterra.Game.Core`, text in `content/locale/en/ui.json` | K08 | S/M | Sonnet 5.5, medium | done (2026-12-01; gated at merge `ddaa8f45`) |
| K14 | Fix QA-2026-11-30-ui-2 and ui-3: the bag's item names tell the oak words apart at 800 x 600 and 150 percent (as I10b did for `madera` and `manzana`), and the doll's row labels, headers and footer keys are kept or shortened rather than dropped at that size | K05 | S/M | Sonnet 5.5, medium | done (2026-12-01; gated at merge `93e20cbe`) |
| K15 | Wood places as a log; planks are an item (`tabla`), four from one `madera` by hand; the building recipes and the `mesa` cost planks with today's counts; the `tronco` item and recipe removed (D-game-36 item 7, owner 2026-12-01) | K14, the fourth main merge | M | Sonnet 5.5, medium | done (2026-12-01; gated at merge `d01d46bd`) |

### 4.17 The main menu and new worlds (the Q series; owner, 2026-11-27, D-game-37)

Branch `feature/main-menu` (Q01 to Q05, merged by PR #83 on 2026-11-28; Q06 on `feature/settings-tabs`, worktree `.claude/worktrees/settings-tabs`, cut from `main`), commit prefix `Q<nn>:`. (Section 4.16 is the K series, building, on
`feature/building`.) The owner asked for a main menu with Load game, New game, Settings and Quit, whose New game shows the world
generation options, terrain sliders included; saves are kept one folder per world (D-game-37).

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| Q01 | The main menu: an interactive run without a start flag opens a title screen (New game, Load game, Settings, Quit) before any world is built; New game asks a world name, a seed (typed or random) and the world type (streamed or valley); one folder per world under `~/.local/share/vocaterra/saves/<world>/` with its save and a small metadata file, the autosave and the Exit save written there; Load lists the worlds (name, seed, type, last played) with Delete behind a confirmation; Settings is the existing settings page, the player's settings moved out of the save into one global settings file; the Esc menu gains "Main menu" (saves, closes the world, back to the title); scripted runs and runs with a start flag skip the title as today, and flags open each title page for screenshots | none | L | Sonnet 5.5, high | done 2026-11-28 (merge `66a05b0f`, gated: 14,259 passed, 0 failed, no flaky test): one window for the title and every world (`AppGame`), worlds in `saves/<slug>/`, settings in a global file, save version 12 shared with Q02; the first agent waited about 11 h for a slot and was stopped, a second finished it; report `.claude/briefs/q01-report.md` |
| Q02 | Terrain options per world: a few of `world.json`'s generator values (chosen from what the generator reads, with ranges as data) become per-world options with today's values as defaults; the generator, the far store's cache key and the save carry them; `--terrain <id>=<value>,...`; at the defaults the world is unchanged to the block | none | M | Sonnet 5.5, high | done 2026-11-28 (merge `d9dbda6f`, gated: 14,081 passed, 0 failed, no flaky test): five options (mountains, hills, ocean, continents, rivers), the valley's chunks identical at every value, save version 12, far-view pictures not taken (cold runs over 900 s); report `.claude/briefs/q02-report.md` |
| Q03 | The terrain sliders on the New game page, reading Q02's option rows; a "Defaults" button; the chosen values in the world's metadata and shown in the Load list | Q01, Q02 | S/M | Sonnet 5.5, medium | done 2026-11-28 (merge `ccdea6d8`, gated: 14,313 passed, 0 failed, no flaky test): sliders from the rows, Defaults, the changed mark, a scrolling group, the Load summary, `--title-terrain`; report `.claude/briefs/q03-report.md` |
| Q04 | Close-out: QA (ui and save) on the branch; fixes for its bugs and for two known ones (the sliders stay live for a Valley world, where the options change nothing; the Load page cuts a long refusal line); the documents; the pull request | Q03 | S/M | Sonnet 5.5, medium (fixes); qa agent | QA and fixes done 2026-11-28 (merge `b28413df`, gated: 14,383 passed, one unrelated FLAKY allocation test; the three QA bugs fixed; a real Create / Main menu / Load / Delete round trip passed); report `.claude/briefs/q04-report.md`; the pull request is open for the owner |
| Q05 | The title screen opens on every normal launch (the owner, 2026-11-28: the menu must appear when the game loads). Before this, any world flag, including the `--playtest` that `playtest.sh` passes, skipped the title. Now `--seed`, `--world` and `--terrain` fill in the New page, and only automation or `--no-title` skips the title | Q04 | S/M | Sonnet 5.5, medium | done 2026-11-28 (merge `5185770d`, gated: 14,392 passed, one unrelated FLAKY guide test; `--playtest`, `--seed 42` and a plain launch open the title); report `.claude/briefs/q05-report.md` |
| Q06 | Settings tabs (the owner, 2026-11-28: "reorganise the settings into clear sections and put them under new tabs, so its easier to navigate"): the one long settings page (Esc menu and title) becomes a row of tabs, each a short page: Sound (the five volumes); Graphics (quality, field of view, blur, view effects; "Shaders and effects"; the restart notes at its foot); Distance (view distance, the far view's rows, worker threads); Interface (text size; mouse sensitivity, invert Y); Gameplay (needs; cheats); Testing (only where the testing section is shown today). Tab and Shift+Tab, a click, or Up from the first row then Left and Right switch tabs; `--settings-tab <id>`; no setting added, removed or renamed; the grouping approved by the owner on 2026-11-28 ("this is fine") | Q05 | M | Sonnet 5.5, medium | done 2026-11-28 (merge `5f99e384`, gated: 14,430 passed plus 23 timing tests, 0 failed, no flaky test): the six tabs as planned, Tab/Shift+Tab, click and tab-bar keys, the last tab remembered (`SettingsTabMemory`), `--settings-tab`; report `.claude/briefs/q06-report.md` |

### 4.18 Lessons that build on each other (the Z series; owner, 2026-11-30, D-game-38)

Branch `feature/lessons`, worktree `.claude/worktrees/lessons`, cut from `main` on 2026-11-30, commit prefix `Z<nn>:`. The owner found
the first lesson too much and missing core Spanish (no «me llamo»), asked for lessons in the spirit of Paul Noble's courses, where useful
verbs, phrases and nouns build up and come back throughout, and for the player to pick a name at the start. The review, the design, the
budgets and each milestone's scope are in [the curriculum plan](curriculum-plan.md); the statuses below follow its section 7.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| Z01 | Core (M102): the opening's Spanish: `es madera`, `esto es madera`, `no es agua` as naming; `mucho gusto`, `encantado` as a greeting; `soy <name>`; `¿y tú?`; host phrases for the constrained grammar | | M | Sonnet 5.5, high | done: gated at `bdc034dd` on `feature/lessons` (2026-11-30), 14,663 passed, none flaky; negation left to Z01b |
| Z02 | The player's name (New game page, save version 13, `--name`, `{player}`, the prompt `lesson-my-name`) and the build step flag | | M | Sonnet 5.5, medium | done: gated at `6d697b46` on `feature/lessons` (2026-11-30), 14,545 passed, none flaky; save version 13; the terrain sliders are left off the New game page at the smallest canvas (533 x 400) |
| Z02b | The name to the recognizer through Z01's host phrases; Z05's build column switched on | Z01, Z02 | S | Haiku 5.5 | done: gated at `6a40754b` on `feature/lessons` (2026-11-30), 14,668 passed, none flaky (the first gate failed on one space added after the agent's full run; fixed in `5d0fe82e`) |
| Z01b | Core (M103): negation in the verdict («No tengo agua» against «Tengo agua») | Z01 | M | Sonnet 5.5, high | done: gated at `b62f9724` on `feature/lessons` (2026-11-30), 14,772 passed, none flaky |
| Z02c | A lesson step compares the line's negation with its phrase's | Z01b | S | Haiku 5.5 | done: gated at `bdbca427` on `feature/lessons` (2026-11-30), 14,788 passed, none flaky; no shipped phrase's crediting changed |
| Z03 | Content: lesson 1, «Hola» (the new `first-words`) | Z02b | L | Sonnet 5.5, high | done 2026-12-01 (`960a2267`, 14,834 passed): 16 steps, 8 new items, the guide takes `ask_name` in free talk, `numeros-y-pan`'s `n8-no` waits for Z04 |
| Z04 | Content: Luna's two classes (`first-class` rewritten, `tengo-y-necesito` new, `personas` after it) | Z03, Z02c | L | Sonnet 5.5, high | done 2026-12-01 (`820d5665`, 14,969 passed): «¿Qué es esto?» and «Tengo y necesito», 18 steps each; `personas` after them; the battery 36 items |
| Z04b | The owner's review of lessons 1 to 3 applied (2026-12-01): lesson 1's fast line becomes the camp task «Necesitas madera, frutas y agua.», its quiz and the end without a second «Me llamo»; lesson 2 opens with «¿Qué tal?» back, one echo step cut; lesson 3 «Tengo madera.», the build moved before the answer, one chain step cut; the name asked again in `personas`; Luna's greetings simplified (review `.claude/briefs/z04b-review.md`) | Z04 | M | Sonnet 5.5, high | done 2026-12-01 (`2d67f684`, 15,625 passed, none flaky): lessons of 15, 18 and 17 steps; `holdEnglish` on a listen step; Rosa's name question left for a later milestone |
| Z05 | The recycling check: each lesson measured against the plan's budgets (section 3.2) | | S | Sonnet 5.5, medium | done: gated at `c3266015` on `feature/lessons` (2026-11-30), 14,435 passed, none flaky; the build column waits for Z02's flag |
| Z06 | Phase 2 specified, the village lessons re-cut round the spine, with the owner | Z04 | M | Sonnet 5.5, high (draft), then the owner | done 2026-12-01: the draft `.claude/briefs/z06-phase2-draft.md`, accepted whole by the owner ("go with all recommendations"; D-game-38, phase 2) |
| M104 | Core (bundle `intents.json`): the spine's readings for phase 2: `quiero/necesito/puedo comprar <item>` read as `request_item` at a shop (G1); `buscar`, `hacer`, `vender` as infinitives after the spine (G2); a person's name as the subject of `quiere/necesita/tiene` (G4) | | S | Sonnet 5.5, medium | done 2026-12-01 (`e9f40174`, 15,695 passed, none flaky): `quiero/necesito/puedo comprar <item>` read `request_item` at the stall and the bakery (`voy a comprar` stays `state_action`); `puedo/quiero/necesito buscar`, `puedo hacer`, `puedo/quiero vender` read `state_action {item}` (`quiero hacer X` stays `state_want`, pinned by the smith's tests, so lesson 6 says «puedo hacer»); names (`luz`, `domingo`, `mar`, `león`, `luna`, `rosa`, `tomás`; `pablo` is not in the lexicon) as subjects of `quiere/necesita/tiene`; identity baseline re-recorded |
| Z06b | Game: the three question chunks in `LessonMetrics`; a step's `lemma` check with `lemmaRetry` (G3: «puedo buscar» against «voy a buscar»); a `do` step whose trigger is a free gift fails forward | | S | Sonnet 5.5, medium | done 2026-12-01 (`7d3864c0`, 15,642 passed, none flaky): the three chunks; step `lemma` + `lemmaRetry` (from the verdict's finite verbs: «voy a buscar» is `ir`, «puedo buscar» `poder`); `do` step `alsoOn` (no world event for Pablo's refused gift yet: `GiftRequired` may already cover lesson 4's replay, for Z07 to check) |
| Z06c | Game: the `<npc>.meet` event on a first meeting, and Rosa asking the player's name on day 1 | | M | Sonnet 5.5, medium | done 2026-12-01 (`dc2753f3`, 15,720 passed, none flaky; the first gate stopped on a `manifest.json` conflict after M104, re-hashed): `<npc>.meet` on the first opening of an NPC not met (`NpcHostEvents.Meet`, saved through `metNpcs`; an agent with no transition opens as before); Rosa's `meeting` state «¡Hola! Soy Rosa. ¿Cómo te llamas?» → «¡Mucho gusto! ¿Quieres una habitación?», a miss or «no sé» falls forward to the offer; leaving during `meeting` asks again next time |
| Z06d | Content: the owner's asks of 2026-12-01: every NPC answers the same small talk, like the weather ("we should be able to ask these for all npcs"): «¿Qué haces?» (today the smith and the farmer only), «¿Cómo te llamas?» (the smith, the farmer, Luna), «¿Dónde está…?» (the fisher, Luna, the villager), «¿Qué tal?» answered with «Bien, gracias. ¿Y tú?» (the villager only), «Otra vez» and «Más despacio» (check), and a test that every agent takes the set; Luna's «Hay agua en el pueblo.» in lesson 1 and the arrow to the village while the camp's water is open | Z06c | M | Sonnet 5.5, medium | done (2026-12-02, merge `a29a37e8`: 15,797 passed, timing 24, no flaky) |
| Z07 | Content: lesson 4 `en-la-tienda` (Pablo, the stall), and the book's new order | M104, Z06b | L | Sonnet 5.5, high | done (2026-12-02, merge `551836ac`: 15,864 passed, timing 24, no flaky; report `.claude/briefs/z07-report.md`) |
| Z08 | Content: lesson 5 `el-pueblo` re-cut (Mar, the bridge) | Z07 | L | Sonnet 5.5, high | done (2026-12-02, merge `c243dda2`: 16,010 passed, timing 24, no flaky; report `.claude/briefs/z08-report.md`) |
| Z07b | Content: the gaps of Z07 (the owner, 2026-12-02: "yes fix the gaps"): every NPC answers a negated want or plan («no quiero comprar pan») with a reply that fits (a `negated` transition before the plain one, its own voiced pool) instead of «¡Qué bien!»; the stall reads «no quiero pan» and declines «no, gracias» (`deny` back on `stall-need` if M106 settles the tie); `s3-buy`'s person retry back with its test (M105) | M105, M106, Z08 | S/M | Sonnet 5.5, medium | done (2026-12-02, merge `add2d821`: 16,263 passed, timing 24, no flaky; report `.claude/briefs/z07b-report.md`) |
| Z08m | Merge `origin/main` (PRs #87 and #88: G01 plants, G02 grass and placement, G03 speech models found by default, G04 springs and rivers with a new generator version, the save's `LeafDecay` and `GeneratorVersion`) into `feature/lessons` (the owner, 2026-12-02: "we also need to merge from main at some point and fix any conflicts"); the save stays version 14 with both sides' fields | Z08 | M | Sonnet 5.5, medium | done (2026-12-02, merge `4bddf5e3`: 16,251 passed, timing 24, no flaky; report `.claude/briefs/z08m-report.md`) |
| Z07c | Game: the lesson step checks the person of every verb itself (a 1sg step's line has only 1sg verbs, outside a typed question), independent of the core's `conj.person`, so the person retry of Z07b keeps working when core M107 removes M105's error (CI's fuzz suite found M105 flags correct Spanish; the owner, 2026-12-02: "Yes, Z07c then M107") | Z07b | S/M | Sonnet 5.5, medium | done (2026-12-02, merge `ab5aafd6`: 16,279 passed, timing 24, no flaky; report `.claude/briefs/z07c-report.md`) |
| Z09 | Content: lesson 6 `numeros-y-pan` re-cut (Luz, the bakery) | Z08 | L | Sonnet 5.5, high | done (2026-12-04, merge `4d8c3dc8`: 16,351 passed, timing 24, no flaky; report `.claude/briefs/z09-report.md`) |
| Z10 | Content: lesson 7 `gente-del-pueblo` re-cut; with lesson 6's `b4-two` fix (Luz's «Necesitas más monedas.» before the coins question; the owner, 2026-12-04: "go ahead with Z10 and include the Luz fix") | Z09 | L | Sonnet 5.5, high | done (2026-12-04, merge `ff6154d9`: 16,415 passed, timing 24, no flaky; report `.claude/briefs/z10-report.md`; with the bake offer and the session numbers 3 to 5, the owner's addendum) |
| Z10b | Fixes from the review of PR #90 (the owner, 2026-12-04): `holdShop` also stops sales and purchases; lesson 7's build cues hold the Spanish back; no bake offer on a replay; checks told apart by negation and verb; lesson 6's tests on session 4 | Z10 | S/M | Sonnet 5.5, medium | done (2026-12-04, merge `565e0ef7`: 16,442 passed, timing 24, no flaky; report `.claude/briefs/z10b-report.md`) |
| Z11 | Content: lessons 8 and 9, `personas` and `como-es` | Z10 | L | Sonnet 5.5, high | done (2026-12-04, merge `b6dc38bd` after PR #90 merged: 16,557 passed, timing 24, no flaky; report `.claude/briefs/z11-report.md`) |
| Z11m | Merge `origin/main` (PR #95, dev-velocity phase 5: `Vocaterra.World.Tests` split out; `LaunchOptions`, `VoxelRenderer`, `VoxelGame` and `GuideSession` in partial files) into `feature/lessons`; Z11's first-talk lines moved into `GuideSession`'s partial files | Z11 | M | Sonnet 5.5, medium | done (2026-12-07, merge `644c5731`, gated `--pr`: 16,555 passed, timing 24, fuzz 147, no flaky) |
| Z11b | Content fixes (the owner, 2026-12-04, D-game-38): lesson 6's review `b1-how` gets a phrase due at session 4; lesson 9's `c5-thanks` says «¡Gracias! Toma tres manzanas.» once; the Lessons page's «meet León first» note for `como-es` checked against the `meeting` flag | Z11m | S | Haiku 5.5 | done (2026-12-07, merge `84bb93f8`, gated `--pr`: 16,558 passed, timing 24, fuzz 147, no flaky; `b1-how` was already due on time, now pinned by a test; report `.claude/briefs/z11b-report.md`) |
| Z12 | Content: lesson 10 `ayer` (new, the first past) | Z11 | M | Sonnet 5.5, medium | done (2026-12-07, merge `8fe3f2ec`, gated `--pr`: 16,638 passed, timing 24, fuzz 147, no flaky; natural past lines, D-game-38; report `.claude/briefs/z12-report.md`) |
| Z13 | Content: lessons 11 and 12, `ayer-en-el-pueblo` and `manana-en-el-pueblo` | Z12 | L | Sonnet 5.5, high | done (2026-12-07, merge `2351f3c1`, gated `--pr` with M112: 16,728 passed, timing 23 and 1 flaky, fuzz 148) |
| Z14 | Content: lesson 13 `el-mercado`, the optional bakery lesson, `ayer-y-manana` deleted, `requiredLessons` final; lesson 10 `ayer` listed in `RewrittenLessons` with its 8 new items allowed and one step added to reach 12 (owner, 2026-12-07, `docs/game/decisions.md`) | Z13 | L | Sonnet 5.5, high | done (2026-12-07, merge `0005071d`, gated `--pr`: 16,630 passed, timing 24, fuzz 148, no flaky; parts A and B on one branch) |
| Z15 | Content clean-up (the owner, 2026-12-07): the old lesson 13's NPC pools, phrase rows, prompts, answer sets and speech that nothing in the game reaches any more are deleted; those free talk still uses are kept and listed | Z14 | S | Haiku 5.5 | done (2026-12-07, merge `4a3f0795`, gated `--pr`: 16,617 passed, fuzz 148; timing: `StreamedWorldTimeTests` FAILED under load from a parallel agent, and failed the same way on the pre-Z15 tree at the same load, so it is not Z15; `ChunkIndexTests` FLAKY) |
| Z15m | Merge `origin/main` (PR #98, nlp-tightening: clause-scoped tense, agreement checker, `LessonRunner` question spans) into `feature/lessons` (the owner, 2026-12-07: "pull latest from main and resolve any conflicts"); the identity baseline conflict resolved by re-recording on the merged tree | Z15 | S | orchestrator | done (2026-12-07, merge `bacda9a6`; gate `--pr`: 16,684 passed, fuzz 148, content and licences clean; timing `StreamedWorldTimeTests` and `ChunkIndexTests` FAILED with another session's tests holding the load at 21; to be re-run quiet, and CI runs them) |
| Z16 | Fixes from the review of PR #100 (the owner, 2026-12-07): a lesson step and a check can expect a slot value or a word beyond the intent (lesson 13's quince/veinte and caro/barato were accepted swapped; lesson 11's `lesson-mar-went`), with a retry line; `TenseLessonTests`' general tests moved to a live lesson; lesson 13's recap and wood step made true; `lesson-dear`'s hearing list; the vosotros line «¿Adónde fuisteis?» | Z15m | M | Sonnet 5.5, medium | done (2026-12-08, merge `99608e97`, gated: 16,809 passed, timing 23 and `ChunkIndexTests` FLAKY; its first `--pr` gate failed on 2 identity moves its `fast` run could not see, re-recorded) |
### 4.19 Craft anything: a creative-mode item browser (the J series; owner, 2026-11-30, D-game-40)

Branch `feature/craft-anything` (cut from `main` at `7c5edf69`, the PR #85 merge; worktree `.claude/worktrees/craft-anything`), commit
prefix `J<nn>:`. (Section 4.18 is the Z series, lessons, on `feature/lessons`.) The owner asked for a "craft anything" cheat like Minecraft's
creative mode: a JEI-like screen to search for any item and get it (D-game-40).

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| J01 | Craft anything: the cheat toggle (Gameplay, Cheats, after Break all; settings file); its own screen on G while the cheat is on, with a search box (Spanish noun, English word, item key; case and accents ignored), a grid of every catalogue item, a hover pane with the item's labels and its recipes (JEI); click gives one, Shift and click a full stack, free, through a simulation give command refused while the cheat is off; no word marked read; a launch flag and a scripted open for pictures; tests and screenshots at 800 x 600 and 1920 x 1080 | none | M/L | Sonnet 5.5, high | done 2026-12-01 (merge `0da6c286`, gated: 14,587 passed, 23 timing, no flaky test); a give raises `ItemGiven` and teaches nothing; Shift+G types a g |

### 4.20 Content in layers (the CL series; owner, 2026-12-02, D-game-41)

Branch `feature/content-layers` (cut from `main` at `f2e4ad8a`; worktree `.claude/worktrees/content-layers`), commit prefix `CL<nn>:`.

**What the series does:**
- `content/` is split into layers: `game/` holds ids, numbers and rules; `languages/<l2>/` holds a course per language learnt;
  `locales/<l1>/` holds the interface.
- The copies go, through shorthand that loads to the same objects.
- One naming convention is adopted.
- The language learnt and the interface language become pluggable, proved with a toy course and a pseudo-locale.
- An authoring CLI is built, and the Studio after it.

**Where the detail is:** the design, the guards and the notes for the briefs are in [the content-layers plan](content-layers-plan.md),
and the review behind it in [the research report](../research/2026-12-02-content-structure.md). The statuses below follow the plan's
section 4.

**The core's part:** CL02, CL03, CL06 and CL10 carry core milestones M120 to M123 ([the core plan](../nlp/implementation-plan.md)
section 5), which replace M27b and M27c.

**When each part can run:**
- Phase A (CL01 to CL06) and CL10 move no content and can run now.
- The content rewrites and moves (CL07 to CL09, CL12 to CL14, CL19, CL20) wait for the Z series to be in `main`.
- **Trimmed on 2026-12-07** (D-game-41, last paragraph): the authoring tooling removed (CL23, core M126), CL12 to CL18 parked,
  CL19 and CL20 standalone; PR #91 lands what is done. The series plan holds the detail.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| CL00 | The series registered: the review, the plan, D-game-41, the core rows, the index rows, the handover | none | S | orchestrator | done 2026-12-02 |
| CL01 | One content locator for the tests and the scripts; the game's host-file paths in one table; no file moves | none | S | Haiku 5.5 | done 2026-12-02 (merge `8baac6ec`; Haiku 5.5, high effort) |
| CL02 | Core M120: the agent shorthand (positional `include` of modules with `{npc}`, `anyState`, bare pool ids, derived `variantPools`) and a converter; proved on all 8 agents | none | M | Sonnet 5.5, high | done 2026-12-02 (merge `60aa1a10`; Sonnet 5.5, high effort; core M120) |
| CL03 | Core M121: defaults (`lineId`, `poolId`, `variantPoolId`), dialects per set, shared answer lists, prompt defaults, several files per kind | none | M | Sonnet 5.5, medium | done 2026-12-02 (merge `eb66df64`; Sonnet 5.5, medium; core M121) |
| CL04 | JSON schemas for the core's formats, mapped to editors by glob | none | S | Haiku 5.5 | done 2026-12-02 (merge `1e8dbd38`; Haiku 5.5) |
| CL05 | The authoring library and a read-only CLI: `check --watch`, `refs`, `graph`, `talk`, `lesson` | CL01 | M | Sonnet 5.5, medium | done 2026-12-02 (merge `8a9283a2`); removed by CL23 (owner, 2026-12-07) |
| CL06 | Housekeeping: prose out of hashed data, `effects.json` optional (core M122), one key style | none | S | Haiku 5.5 | done 2026-12-02 (merge `97b999ed`; Haiku 5.5; core M122; stopped and resumed by the owner) |
| CL07 | The agents migrated to behaviour modules (`content migrate agents`) | CL02, the Z series in `main` | M | Sonnet 5.5, medium | done 2026-12-07 (merge `f525ce88`, with core M125) |
| CL08 | Dialogue, answer sets and prompts migrated to the defaults (`content migrate defaults`) | CL03, the Z series in `main` | S | Haiku 5.5 | done 2026-12-07 (merge `ffd28d69`) |
| CL09 | Shared small talk with per-NPC overrides; one naming convention; the NPC `villager` renamed `mayor` (owner, 2026-12-02); speech files and glosses renamed without new recording | CL07, CL08 | L | Sonnet 5.5, high | done 2026-12-07 (merge `d16bb83d`) |
| CL10 | Core M123: the `IBundleSource` seam and the layout file; ADR 0013 | CL03 | M | Sonnet 5.5, high | done 2026-12-02 (merge `028955aa`; Sonnet 5.5, high; core M123, ADR 0013) |
| CL11 | The game, host, speech renderer and scripts read through the source | CL01, CL10 | M | Sonnet 5.5, medium | done 2026-12-02 (merge `81d2cd91`; Sonnet 5.5, medium) |
| CL12 | The move to `game/`, `languages/es/`, `locales/en/` and `languages/es/support/en/` with every byte and the hash unchanged (`content migrate layout`) | CL09, CL11 | M | Sonnet 5.5, medium | parked until a second language is real (owner, 2026-12-07) |
| CL13 | Neutral world ids (T03 redone); lemmas mapped to ids at the NLP boundary | CL12 | L | Sonnet 5.5, high | parked until a second language is real (owner, 2026-12-07) |
| CL14 | Per-NPC and per-lesson folders; the game and course split (NPC names and labels per course, owner 2026-12-02); the "ids only" guard; the completeness validators | CL13 | L | Sonnet 5.5, high | parked until a second language is real (owner, 2026-12-07) |
| CL15 | `--language` and `--locale`; save profiles per language (T04 redone); speech per course; the toy course `xx` and the pseudo-locale `qps` | CL14, CL20 | L | Sonnet 5.5, high | parked until a second language is real (owner, 2026-12-07) |
| CL16 | Spanish-shaped code into course data (`LessonBook`'s tenses and ceiling, the address roles, the `Spanish*` names) | CL15 | M | Sonnet 5.5, medium | parked until a second language is real (owner, 2026-12-07) |
| CL17 | The CLI's writing commands: `new`, `rename`, `fmt` (with `fmt --check` in the gate), `coverage`, `strings export` and `strings import` | CL05, CL14 | L | Sonnet 5.5, high | parked until a second language is real (owner, 2026-12-07) |
| CL18 | The Studio re-planned on the library and the new layout | CL17 | L | Sonnet 5.5, high | parked until a second language is real (owner, 2026-12-07) |
| CL19 | The phrase sheet generated from the data (owner, 2026-12-02): its sheet-only columns into a course file outside the hash; `PHRASES.md` written by `content phrases` and checked current; D-game-10 amended | CL05, the Z series in `main` | M | Sonnet 5.5, medium | standalone, not scheduled (owner, 2026-12-07) |
| CL20 | The recordings out of the bundle's hash (owner, 2026-12-02): pinned by their own index, with a freshness test; the manifest and provenance lose the 1,758 speech entries | CL12 | M | Sonnet 5.5, medium | standalone, not scheduled (owner, 2026-12-07) |
| CLm1 | The series' core milestones renumbered M109 to M112 (now M120 to M123); `origin/main` (PRs #87 to #89) merged in | CL11 | M | Sonnet 5.5, medium | done 2026-12-04 (merge `371b74fd`) |
| CLm1b | CI's fuzz suite after CLm1: the harness's `fuzz_plain` action takes an explicit `"variantPoolId": null` | CLm1 | S | Haiku 5.5 | done 2026-12-04 (merge `392543d5`) |
| CL21 | Core M124: `grammar --layout` | CL10 | S | Haiku 5.5 | done 2026-12-04 (merge `dcd371a0`) |
| CLm2 | The series' core milestones renumbered M120 to M124 (block M120 to M139); `origin/main` (PR #90) merged in | CL21 | M | Sonnet 5.5, medium | done 2026-12-05 (merge `ce5aeafc`) |
| CLm3 | `main` merged in (PRs #93 to #95) | CL06 | M | Sonnet 5.5, medium | done 2026-12-07 (merge `a81da2a9`) |
| CLm4 | `main` merged in (PRs #92, #96: lesson 10), migrations re-run | CL09 | M | Sonnet 5.5, medium | done 2026-12-07 (merge `32ba368c`) |
| CL22 | Docs: ADR 0013 and `api.md` for a per-course layout | CL09 | S | Haiku 5.5 | parked (owner, 2026-12-07) |
| CL23 | The trim: the authoring tooling removed, five bugs fixed | CLm4 | M | Sonnet 5.5, medium | done 2026-12-07 (merge `da6f7eca`; core M126 `ddefed4f`) |
| CLm5 | `main` merged in (PR #99: lessons 11 and 12, core M112), names converted by hand | CL23 | M | Sonnet 5.5, medium | done 2026-12-07 (merge `7cddb447`) |
| CLm6 | `main` merged in (PR #98, NLP tightening) | CLm5 | S/M | Sonnet 5.5, medium | done 2026-12-08 (merge `52a7407a`) |
| CL24 | Stale docs and schema text after CL09 and CL23 (PR #91 review) | CL23 | S | Haiku 5.5 | done 2026-12-08 (merge `4399bb68`) |
| CL25 | Speech-line crash and `--host-pools` bundle argument (PR #91 third review; core M129 beside it) | CL24 | S | Haiku 5.5 | done 2026-12-08 (merge `efd9b031`) |
| CLm7 | `main` merged in (PRs #100, #101), names converted by hand | CL25 | M/L | Sonnet 5.5, high | done 2026-12-08 (merge `749af8da`) |

### 4.22 The diary (the DY series; owner, 2026-12-12, D-game-43)

Section 4.21 is held by `feature/ui-overhaul` (D-game-42). Branch `feature/diary`, worktree `.claude/worktrees/diary`, cut from `main` on
2026-12-12, commit prefix `DY<nn>:`. The owner asked for a place to record the day in Spanish and practise three tenses, separate from the
book; the design, the owner's answers and each milestone's scope are in [the diary plan](diary-plan.md), whose section 5 holds the
statuses. DY01 to DY09 and core M141 to M142 are reserved.

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| DY01 | The day log and the diary item | | M | Sonnet 5.5, medium | done 2026-12-12 (merge `ff2a8842`) |
| DY02 | Core M141: the present perfect | | M/L | Sonnet 5.5, high | done 2026-12-12 (merge `e86109ae`) |
| DY03 | Guided questions, replies and the truth check | DY01, DY02 | L | Sonnet 5.5, high | done 2026-12-15 |
| DY04 | Plans and the reward | DY03 | M | Sonnet 5.5, medium | done 2026-12-15 |
| DY05 | The Entries tab, the bedtime offer, flags and docs | DY03 | M | Sonnet 5.5, medium | done 2026-12-15 |

### 4.23 The first journey and village life

The [onboarding plan](onboarding-plan.md) gives the player journey, acceptance checks and camp dependencies
for D-game-44. Design the route, village layout and early lesson order together before moving the scene.
Sizes are estimates. ON08 and ON09 are independent follow-up projects outside the opening release.

| ID | Deliverable | Depends on | Size | Status |
| --- | --- | --- | --- | --- |
| ON01 | Correct NPC audio and grass discovery, soften footsteps, remove automatic tips and adjust journal visuals | — | M | Implemented |
| ON02 | Revision in conversation, journal audio and favourites using existing learning progress | ON01 | M–L | Implemented |
| ON03 | Compact chat, lesson controls and individually playable suggestions | ON01, ON02 | L | Implemented |
| ON04 | Journal objectives, search, conversation history and favourites | ON02, ON03 | M–L | Implemented |
| ON05 | Larger village, homes, subtle ambience and wild fruit | — | XL | Implemented |
| ON06 | Forest encounter, mandatory handover, accompanied walk and replacement of camp dependencies | ON03, ON04, ON05 | L | Implemented |
| ON07 | Playtest the first session and pace later crafting, camping and language introductions | ON06 | L | Implemented and scripted through morning. Learner pacing needs a live playtest. |
| ON08 | Work animations, schedules and journeys home | ON05, ON06 | XL | Separate follow-up |
| ON09 | Explore free travel with Luna as a companion | ON08 | To scope | Future |

## 5. Findings log

The findings log is in [findings.md](findings.md) (moved out on 2026-11-09; "section 5" in other documents means that file). Record a
milestone's findings there, one entry at the end, and its status in section 4's tables.

## 6. Definition of done (every milestone)

1. `dotnet build Vocaterra.sln -warnaserror` with 0 warnings and `dotnet test Vocaterra.sln` green, with the test count in the report.
2. `dotnet format Vocaterra.sln --verify-no-changes` clean.
3. `scripts/content.sh validate` passes; after a content edit the bundle is hashed and its manifest committed; `cefr-check` is clean at A2 (the
   bundle's ceiling since V08) and the host's `--validate-content` holds each lesson to its level, for any content that adds templates or lessons.
4. The demos run (since S4 the 3D voxel world is the only world; the 2D demos retired with the slice, tag `2d-slice-p7`):
   the host `dotnet run --project src/Vocaterra.Host -- --transcript "quiero agua, por favor" --prompt stall-need` prints `request_item`,
   communicated, and `--transcript "quiero dos agua por favor" --prompt stall-need` prints `noun.number` (expected 'aguas'); the core demo
   (`docs/nlp/README.md`) still yields exactly `conj.person` and `noun.number`. The game (needs a display, `DISPLAY=:0`): `dotnet run --project
   src/Vocaterra.MonoGame -- --seed 42 --look 120,-5 --say "¿dónde está el río?" --screenshot <scratch>/s3.png --frames 300` prints
   `ask_directions, entendido` and "El río está allí, adelante, a la izquierda, a cincuenta y cuatro bloques." (V02); the PNG shows the dialogue panel and the beacon
   arrow. Each later milestone's demo is in `docs/game/scenario-plan.md` section 4. Look at every PNG.
5. No violation of section 3: no copied core source, no edit under `nlp/` in a game milestone, nothing under `.github/workflows/`, no
   engine code outside `src/Vocaterra.MonoGame`.
6. `git status` is clean after the commit: no `bin/`, `obj/` or `nlp/artifacts/` output is staged.
7. The milestone's line in section 5 and its row in section 4 are updated by the orchestrator, not by the agent.
- **V21: replies and exchanges (2026-11-02, Sonnet 5.5; gated on `feature/village-followups` at `4a4a440`, 7885 passed, 3 skipped, with the models).**
  - **Built:** `give_item` takes an optional `asked` list of nouns (`host-events.json`, its schema, `NpcEffect.Asked`), so `ExchangeMiss` answers any other noun
    with the NPC's `wont_sell` line: the stall takes `agua` and `botella` («Solo tengo agua.», `shop_wont_sell.1`), the villager `pan` («Solo tengo pan.»,
    `villager_wont_sell.1`); the missed gift leaves the turn's host events, and the offer of bread after it is dropped. León refuses apples with «No compro
    eso. Compro fruta del bosque.» (`farmer_wont_buy.1`, apples are fruit). The baker says «Primero, la lección. Luego, las monedas.» (`baker_wait.1`, the
    new host event `baker.cant_pay_wait`, `GuideScene.OrderHeld`) when the order that would pay her is held by the lesson. One reply per turn: a recast's
    praise is dropped when the line is not understood, and no recast is given with the NPC's bare acknowledgement («¡Qué bien!», `answer_accepted`). A sink
    intent `ask_how` at the free-talk prompts takes the questions V20 found read as statements (`quién/qué/cómo/cuál es grande`, `como es la manzana`, `ellas
    adónde van`), answered by the fallback («No te entendí»). `ask_name` binds a name (`me [VERB:llamar] [WORD:name]`, M70's finding). 10 WAVs; the speech
    lines 934 to 940 files; the scripted runs differ only in those counts.
  - **The gate:** the first gate failed two tests that V21 and M70 broke together, each on its own branch green: V21's not-understood case `buscé madera`
    is understood since M70 (the preterite's slip), and M70's `me llamo ana` test pinned the bundle's missing name slot. A Sonnet fix merged the feature
    branch into V21 (`0ec4afd`) and moved both tests (`buscaré madeda` for the not-understood case; the real bundle binds the name), with the try-lines
    baselines `m66` and `m70` re-recorded for V21's intended changes (`ellas adónde van` is `ask_how`, `me llamo ana` and `me llamo luis` are `ask_name`).
  - **The orchestrator's Spanish pass (D-game-12):** the stall now refuses what it has: it gives the bottle, then offers bread, and its lesson says «Sí,
    hay pan», yet `quiero pan` gets «Solo tengo agua.» and `¿hay pan?` «Hay agua.» (V21 changed it from «Hay agua y pan.», which was true). To V21b:
    `shop_hay.1` back to «Hay agua y pan.», `shop_wont_sell.1` «No tengo eso. Tengo agua y pan.» for items the stall has neither of, and a request for
    bread never refused. The other new lines stand.
  - **Found by the spot-check:** the host's `--transcript` path does not follow the game's turn. With `--bag`, `quiero madera` at `stall-need` gives
    «¿Quieres pan?» and then «Solo tengo agua.» (the game drops the offer), and `compré three manzanas` at `farmer-open` and `buscaré madeda` at
    `lesson-will-fetch` still give the recast's praise and a second reply (the game gives one). `ConversationSession` copies the game's miss handling
    instead of calling it, so `try-lines --host` and the QA agent see replies the game never says. To V21b: the host's replies come from the game's turn code.
  - **Left:** the total of `¿Cuánto es todo?` («Quince manzanas, quince monedas.», the lesson row `quince-monedas`) does not follow the bag (to V21b: the
    unit price in free talk). A fuzz O3 failure seen once in the fix's content loop, seed `2cqJbc9y05h3` (`delicado danó hechos`, `dañó` typed with `n`,
    given `word_order`), likely M70's `ñ` fold: to M69.
- **V21b: voice, book and pages (2026-11-02, Sonnet 5.5; gated on `feature/village-followups` at `d6afaba`, 8133 passed, 3 skipped, with the models).**
  - **The Spanish pass over V21's lines:** `shop_hay.1` «Hay agua y pan.» again; `shop_wont_sell.1` «No tengo eso. Tengo agua y pan.» only for
    an item the stall has neither of; `quiero pan` at the stall gives the bread (`stall.give_water` takes `instead: {pan: give_bread}`, a
    `shopkeeper.give_bread` transition). León answers `¿Cuánto es todo?` in free talk with «Una manzana, una moneda.» (`farmer_unit.1`, the
    NPC's `freeTalkPools`); the market lesson keeps «Quince manzanas, quince monedas.».
  - **The shared feedback lines in each NPC's voice:** 10 lines (`answer_accepted`, `not_understood`, `feedback.hint`, `hint.gender.agree`,
    `slow_repeat`) × 6 NPCs, 120 WAVs at two speeds, about 10.8 MB; ids `<line>.<npc>`, the guide's file the fallback. Proof: the sound log
    plays `not_understood.1.shopkeeper`; no screenshot of a «¡Muy bien!».
  - **`tener que` in the book:** a fifth column «must (tener que)», tener's present and the infinitive; `ayer-en-el-pueblo` declares it.
  - **The Lessons page** opens with the `next:` lesson at its top (session 9: lines 158 to 186 of 192).
  - **M70's accent note** under the reply in the correction colour (`GuideTurn.AccentNotes`, `DialogueSpeaker.Accent`); the host prints
    `note: «compré», con tilde: es pasado` for `ayer compre pan`.
  - **V23b's two items:** the five world words moved into `a1.txt`'s block (lint and cefr counts unchanged). The book already counts a use
    as correct wherever the line was understood; the «0 correct» V20 saw came from a prompt whose answer set rejects the line (`vocab.wrong`,
    intent `unknown`, the core's verdict: the open point below). A regression test pins a free-talk `ayer compré pan` counted correct.
  - **The host's replies from the game's turn code:** `NpcTurnRules` (`AnswerMisses`, `Compose`) in Game.Core, called by `NpcService` and
    the host's `ConversationSession` (one path). Through the host: `quiero madera` at `stall-need` «No tengo eso. Tengo agua y pan.»;
    `compré three manzanas` at `farmer-open` the recast's praise alone; `buscaré madeda` at `lesson-will-fetch` «No te entendí» alone.
  - **Runs and baselines:** the scripted runs differ in the speech count (940 to 1062 files), `r20-sleep` and `r21-skip`'s screenshots (the
    Lessons page) and `r22-market`'s total line. The identity baseline: 1 new entry, 3 moved. `try-lines --check` unchanged.
  - **The orchestrator's checks** on the merged tree through the host: the lines above as stated; the host demos hold. A fuzz O3 failure
    in its content loop (seed `emOiS5FTcQv3`, `me catorce dañó seguro uno` typed with `n` given `noun.number`) ran on the core before M69;
    replayed on the merged tree it passes (M69's fix: a typed accent picks the form that has it).
  - **Left:** a correct line with a word outside an open prompt's answer set gets `vocab.wrong` and "No te entendí" (V17, seen again by
    M69 and here); the commit that holds item 1 also holds the content refresh, so the earlier commits do not all pass on their own.
- **V24: documents and runs after the follow-ups (2026-11-02, Haiku 5.5; gated on `feature/village-followups` at `56d2790`, 8133 passed, 3 skipped, with the models).**
  - **The scripted runs against `1dbb0e5`** (22 runs): every difference traces to a follow-up. `session_start` gains `day` and every save
    the sitting (V25); speech 914 to 1062 files (V20, V21, V21b); r15 no plate on the fisher (V22); r18 and r19 no early focus cards
    (V20 (c)); r20 and r21 the Lessons page at `next:` (V21b); r22 León's «Una manzana, una moneda.» (V21b) and «Nothing to review yet»
    (V23a); r23 the free-talk line credited and answered (V20). Nothing unexplained.
  - **The new run `r24-followups`:** `mañana compraré pan` and `ayer compre pan` to Luz in free talk, `quiero madera` at the stall;
    deterministic after the masks but for the turn's latency label in the pictures, so it joins `compare-runs.py`'s order-only runs.
  - **The learner's route, sessions 4 to 10:** each objective and beacon lead to the lesson's NPC; the seven lessons ran to their ends; 11 of
    11 taught lines understood in free talk by the NPC who taught them, 6 of 11 untaught ones. Four runs were needed: a scripted run stops
    at 18 000 ticks with no message.
  - **The documents:** `docs/game/README.md` (the counts: 30 intents, 531 lines in 1062 speech files; the follow-ups' paragraph; the route;
    CI's case; "Open points after the follow-ups"), `playtest.md`, `scripted-runs.md`. The speech checklist had nothing to render. The
    follow-ups added 74 lines and 148 files, none heard yet.
  - **CI's case:** without models 8091 passed and 45 skipped. The bundle load (1.1 to 1.7 s of 3000 ms) would likely fail at four times;
    the scene build (668 of 3000 ms), the world snapshot (923 ms) and the chunk digest (105 ms of 100, the whole test) are at risk.
  - **The orchestrator's checks:** in the game, `ayer compre pan` to Luz in free talk does show the accent note under the reply, and
    `manana compraré pan` is understood (M70); the agent's report and documents said otherwise, corrected in `236e741`. Confirmed: a line
    not understood at an open prompt gets two replies («No te entendí. ¿Me lo dices otra vez?» and the core's repair «¿Cómo?»).
  - **Left (game, in the README's open points):** the two replies; the book credits `quiero-dos-panes` for a refused `Quiero dos
    manzanas.`; the book keeps the typed form `compre`; the scripted run's silent stop at 18 000 ticks; an untaught statement understood at
    some NPCs and not others (the owner's rule to choose); `vocab.wrong` outside an open prompt's answer set (core and game, V17).
- **V26: V24's four game bugs (2026-11-02, Sonnet 5.5; gated on `feature/village-followups` at `01db096`, 8142 passed, 3 skipped, with the models).**
  - **One reply to a line not understood:** `NpcService` passes no repair when the core's is `AskAgain` and the NPC's reply asked already
    («No te entendí. ¿Me lo dices otra vez?»); `SlowRepeat`, `OfferChoices` and `GiveUp` stay. The host's `repair:` line stays a diagnostic.
  - **No credit for a refused request with another noun:** `PhraseSheet.OfIntent` returns an intent's only row only when the turn's item is
    the row's (`quiero dos manzanas` at Luz is no use of `quiero-dos-panes`; `quiero tres panes` is). The refused line is now a `pedir-agua`
    transfer through the older fixed mapping `PhraseIds.For`, left as it was.
  - **The accented form in the book:** `GuideWord.From` takes the accent note's form (`compré (1 sg pret ind)`, not `compre`).
  - **A scripted run cut at 18 000 ticks says so:** one line to stdout and a `run_truncated` event in the session log (the tick, the steps
    not started, the first of them), and exit code 2.
  - **Runs:** r19, r22 and r23 unchanged; r24 credits `quiero madera` at the stall as `quiero-madera` (was `pedir-agua`) and counts `compré`.
    `try-lines --check` unchanged.
- **V27: the off-prompt lines in the game (2026-11-02, Sonnet 5.5; gated on `feature/village-followups` at `4b01f1d`, 8212 passed, 3 skipped, with the models).**
  The owner's option 2 (D-game-22, 2026-11-02), on M72's `Verdict.OffPromptIntent`. Bundle `e429e60e…`.
  - **The reply:** in free talk a line the prompt does not take but the core understands gets the NPC's one off-prompt line and nothing
    else: no correction, no repair of any kind (`NpcService`, `NpcTurnRules.OffPromptReply`, drawn from the interaction's seed; the pool is
    `NpcEntry.OffPromptPool`, `offPromptPool` in each NPC's file and its schema). Seven pools `<npc>_understood`, the owner's lines verbatim,
    the guide's «Te entiendo. ¿Qué quieres aprender?» and the shopkeeper's «Te entiendo. ¿Quieres comprar algo?» the orchestrator's; 14
    WAVs, English locale lines. `cefr-check a1` reports `lugar` (Mar's line) above A1; within the A2 ceiling.
  - **No failed attempt:** the repeat counts and the learner model are put back as they were before the turn, so the next line not
    understood gets the ladder's first step. A spoken line under the uncertainty threshold (0.55) keeps the uncertain reply. The stall's
    fail-forward does not count it.
  - **The book credits it** (V20 (b)) through `GuideTurn.Taken` (communicated, or an off-prompt intent): its nouns, a phrase of a lesson
    begun or done, its verb forms, and the turn's sound cue. No NPC action.
  - **Lesson steps unchanged** (tested). **The host** prints the NPC's line and `off-prompt: <intent>`, with no `repair:` line, and
    restores the repeat counts too.
  - **Tests:** `OffPromptTests` in Game.Core and Host; M72's two renamed (`ATypedLineThePromptDoesNotTakeIsNoUncertainRecognitionAndMarksNoErrorOnTheLearner`;
    `ALineTheOfferDoesNotTakeButTheStallUnderstoodCountsItsWordsAsCorrectUses`, now 2 of 2: the stall understands `quiero agua, por favor`
    off its offer). The identity baseline took 7 rows, none moved. Try-lines unchanged (their host rows print the intent line only).
    Scripted runs: only the speech counts (538 lines and 1076 files, from 531 and 1062) and the work folders' paths differ.
  - **CI's case:** without models 8169 passed, 45 skipped and one fuzz failure, a new family for M73: O5 `26dVDqElv1l2`, the realiser
    draws the noun `son` (a tune) in `estómago son vencido` and the analyzer reads it as `ser`. The timing lines were not printed.
  - **The orchestrator's checks** in the game at session 10: Domingo `me gusta el río` «Te entiendo. Yo hago hachas.» then `xyzzy qwerty`
    «No te entendí…» (the first step); Luna at `guide-offer`, the stall at `stall-need`, the villager (`el río es grande`) each their line;
    León `la tienda está en el pueblo` «Perdón, ¿qué dices?» (no off-prompt intent); the summary credits `río` 4 of 4 and `gustar` 3 of 3.
  - **Left, to V28:** each NPC's agent file gained an `<npc>.understood` host-event transition in every state only so the lint counts the
    pool as used; the game says the pool directly and nothing fires the event. The learner's route with every NPC was the orchestrator's.
- **V28: the small game points after the follow-ups (2026-11-02, Sonnet 5.5; gated on `feature/village-followups` at `81023b2`,
  8286 passed, 3 skipped, with the models).** The owner's word (D-game-22, 2026-11-02). Bundle `500b3df3…`.
  - **«Sí, es verdad.»** In free talk a statement about the listener gets the NPC's `<npc>_true` line, not a bare «¡Qué bien!».
    - `NpcTurnRules.AboutListener` reads the core's analysis, not the text: a word read as a second-person verb, or `tú`, `usted`,
      `ustedes` not after a preposition (the lexicon reads `usted` as person 3).
    - Three new pools, `baker_true`, `smith_true` and `fisher_true`, each with a normal and a slow WAV and an English line; the
      shopkeeper, the villager and the farmer had theirs.
    - The game and the host call the same `Compose`. An off-prompt line keeps «Te entiendo.».
  - **The name plate behind a building:** a test that launches the game with the beacon on the baker. From the square her plate is
    drawn; from north of the bakery it is not. V22's code needed no change. The test does nothing without `DISPLAY` or the built game,
    as `PlaytestReportTests`.
  - **The `<npc>.understood` transitions** are now the one place that names a pool. The game reads the pool from the agent's
    transition (`NpcTurnRules.PoolSaidOn`, `OffPromptPoolOf`), so `NpcEntry.OffPromptPool`, `offPromptPool` and its schema field are
    gone. No event is fired, so no state or counter moves. The `<npc>.true` transitions declare the new pools the same way.
  - **The speech folder in subfolders:**
    - `speech/<speaker>/` for the seven speakers and `speech/cards/` for the guide's 44 `card.*` files, each slow file beside its
      normal one; 1076 files moved with `git mv`.
    - The index, the provenance and the checklist paths followed.
    - In the code: `SpeechFiles.FolderOf` and `RelativePath`, and a new `SpeechStore` (one core `StaticLineStore` per folder, so no
      core change); `NpcVoice`, `SpeechSummary` and the renderer.
    - In the scripts: `playtest-build.sh`, `content-loop.sh` and `prerender-speech.sh`.
    - The core's `ContentManifest` hashes the subfolders as it is.
    - The start line reads `speech: 541 lines, 1082 files, 0 missing`.
  - **The README's open points** without `buenas tardes`, with the counts, and two new points: the «Sí, es verdad.» scope and the
    display-gated plate test.
  - **Unchanged:** try-lines, and the scripted runs, which differ only in the speech counts (538/1076 to 541/1082) in the same work
    folder. The identity baseline took the three new lines, none moved.
  - **CI's case:** without models, 8243 passed, 45 skipped, one fuzz failure. It is O5 `8ogzm5GU5h-8`, a `word_order` recast of
    `magos relacionados compañero`, a core finding. The orchestrator replayed it on the merged branch (`CsCheck_Seed`). It is the family M73 left recorded (`2tpLGUOSqj41`): the
    pattern `([NOUN:item] [ADJ]|[WORD:qty] [NOUN:spell]) [NOUN:thing]` lets `[WORD:qty]` bind the moved adjective `relacionados`. V28
    changed no intent or lexicon file, so it is older. The owner kept that family recorded, not narrowed (D-game-22, 2026-11-01), so it can
    fail a gate or CI now and then; `docs/handovers/done/2026-11-02-after-followups.md` section 7 carries it.
  - **The orchestrator's checks** in the game at session 10: the start line `speech: 541 lines, 1082 files, 0 missing`; Luz `Tienes veinte panes.` «Sí, es verdad.»,
    `Tengo veinte panes.` «¡Qué bien!»; Domingo `me gusta el río` «Te entiendo. Yo hago hachas.»; León `usted tiene manzanas` «Te
    entiendo. ¿Quieres manzanas?» (off the prompt, so not «Sí, es verdad.»). Not understood, older and outside V28: `usted hace hachas muy
    buenas` at Domingo, `tú pescas mucho` at Mar.
- **V30: the PR #28 review's game fixes (2026-11-02, Sonnet 5.5; gated on `feature/village-followups` at `b455b1c`, 8817 passed,
  3 skipped, with the models).** The owner's review of PR #28, triaged by the orchestrator (D-game-22). No content changed.
  - **A failed `--shot`** keeps the run's exit code (`ScriptedRunEnd.WorstExit`, tested on the helper; a real failed shot needs a device).
  - **An accent fix** takes the person, number, tense and mood from the note's reading (`GuideTurn`). It was a real bug: `luz compro
    pescado` was recorded as `compró` in the first person; the test failed before.
  - **A refused gift is never made,** with or without a transition (`NpcTurnRules`; the no-transition case failed before).
    - `GameDataValidator` now fails on an `instead` target that no agent state takes, and on an `asked` or `instead` noun that is not in
      the catalog.
    - `asked` holds nouns, not events.
  - **An NPC's copy of a shared line with no file** plays the guide's file, counted as `NpcVoice.FellBack` with a log line. There is no
    speech summary to extend.
  - **The save's old flag** is the shopkeeper's (`KeyWordsTaughtBy.Contains(ShopkeeperAgent)`); no fixture pinned it.
  - **The recall message** names `Day`, not `Day - 1`: a load keeps the saved day (the test failed before, "session 2" for 3).
  - **A plural-only phrase** is credited: `PhraseSheet` matches the item's lemma and plural from the noun catalog.
  - **The skip's number** goes with the item as a whole word: 3 apples and 2 loaves in `Compré tres manzanas y dos panes`,
    `treinta y dos panes` 32, `panadería` none.
  - **The host** already called `NpcTurnRules` for misses.
    - The two copies left, the host events and the bottle rule, are shared helpers now (`HostEventsOf`, `SkipLineOfBottleGift`).
    - After a miss the host always updates the agent's state, and an off-prompt line keeps the learner model, as in the game.
    - No host case moved, and no miss test runs through both paths.
  - **The Lessons page's selection** starts at the first row at or after `next:` (`BookModel`; a real bug, tested on synthetic rows).
  - **Dead code:** `NpcService.FeedbackLinePrefix` and `NpcTurnRules.Prepositions` are removed. `NpcTurnRules.FeedbackLinePrefix`, from
    the core's `ReservedPools.FeedbackPrefix`, is the one definition, and `VerdictReport` uses it.
  - **The scripted runs:** 21 of 23 are identical. `r20-sleep` and `r21-skip` differ only in their last picture: the Lessons page now
    highlights the row after `next:`.
  - **Not tested before the fix:** most of the regression tests, which follow from the old code by reading it. The report marks the
    three that failed first.
