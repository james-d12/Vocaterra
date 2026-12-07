# Architecture: how the game consumes the language core

Vocaterra is the game: the projects `Vocaterra.Game.Core`, `Vocaterra.Game`, `Vocaterra.Host` and `tools/Vocaterra.SpeechRender` of the repository. The language core, Vocaterra.NLP (the engine project `Vocaterra.Nlp` and its `Vocaterra.Nlp.*` tests and tools, Apache-2.0), is the other half of the same `src/`, `tests/` and `tools/` folders;
the two were separate repositories until 2026-10-21 (D-game-7) and sibling folders until the root layout of R01 (2026-10-23). The game references the core's library projects under `src` directly
(`Vocaterra.Game.Core` and `Vocaterra.Host` list them as `ProjectReference`s) and copies nothing of its source. This document says what the game
takes from the core, what the game owns, and how the two meet. The core's contract is [docs/nlp/api.md](../nlp/api.md), and the
boundary is [ADR 0009](../nlp/adr/0009-core-and-game-boundary.md). The game design is [specification.md](specification.md).

## The boundary

The core takes a learner's utterance, from audio or a transcript, to a deterministic verdict, feedback, a conversation step and the agent's
response text. The game takes that outcome and decides what it means in the world.

| The core provides (`Vocaterra.Nlp`) | The game owns (this repository and its engine) |
| --- | --- |
| The verdict contract: intent, communicated, correctness, tagged errors | Scenes, characters, dialogue pools and the agents' stories |
| Speech recognition, phonology, pronunciation, NLP and evaluation (behind interfaces) | Items, spells, quests, prices and rewards, and the meaning of each effect kind |
| The learner model (BKT), scheduling (FSRS) and the feedback policy | The save file, the world seed, the stored time and the host state digest |
| The conversation state-machine engine (`ConversationAgents`), with opaque host event names | Mapping host events and effect kinds to game state |
| Response templates, recasts, speech synthesis, and the effect resolver with opaque kinds | Rendering, device audio capture, playback, and the engine itself |
| Content formats: the bundle loader, validator, hashing, provenance, the lexicon and CEFR lists | The game's content bundles (`content/`), built with the core's content tool |

The core knows nothing about prices, items, spells or quests. An effect's `kind` and an action's `hostEvent` are strings the game interprets.
A change to a public type in the core's API document is a change to this boundary, and the core updates its ADR when it makes one.

## What the game takes from the core

The host in `src/Vocaterra.Host` makes the calls of the core's API document, in order, against the packages only (no project references
to the core). Each step below names the call in the host.

1. **Load a bundle.** `SpanishContent.Load(directory)` (the core's `ContentLoader.Load` with the Spanish pack registered) verifies every file's hash and the cross-references, and returns the bundle with its
   `ContentHash`. The game's bundle is `content/game-v1`, found by `GameContentPaths.LocateBundle` (`VOCATERRA_CONTENT_DIR` first,
   then the folders above the executable and the current directory); the host files the game reads are named once, in `GameFiles`
   (`Vocaterra.Game.Core/Content`), and a test checks that every JSON file of the bundle's `game/` folder is in it (CL01). The authoring
   tools, `tools/Vocaterra.Authoring` (a library on Vocaterra.Game.Core) and `tools/Vocaterra.Authoring.Cli`, read the content and never
   write it; nothing depends on them but their tests (CL05). The content is opened once, by `GameContentPaths.Open`, as a
   `GameContentRoot` (the bundle source, the locale source, the root's paths); loaders take the source, never a directory, and only the
   locator reads `layout.json` (CL11). A bundle is hashed and its manifest rewritten by the core's content tool, through
   `scripts/content.sh`.
2. **Build the services.** `PipelineServices` takes a word recognizer, an optional phoneme recognizer, an embedding model, a synthesizer and
   the bundle. The host uses the scripted recognizer (the typed line is the transcript), `FakeEmbeddingModel` and `SilentSynthesizer`, so no
   model file and no audio are involved yet. Real models come from the core's model store (`ModelStore.FromEnvironment()`, with
   `VOCATERRA_MODELS_DIR`) once the game needs them.
3. **Build a pipeline and evaluate.** `UtterancePipeline.Evaluate(clip, prompt, context)` returns a `PipelineResult`: the verdict, the
   decision (agent step, learner, rating, feedback), the agent's lines, the resolved effects and an optional repair step. `PromptSpec.Text`
   is the line the agent says before the player answers (null when there is none). The text loop shows it before each turn, under the
   prompt's header (`VerdictReport.WritePrompt`); a prompt without text shows the header alone. A `--transcript` run prints no prompt line,
   so it prints no prompt text either.
4. **Carry the conversation.** `ConversationContext` holds the world seed, the agent id and its state, the stored time, the learner model
   and the repeat counts per error tag. After each utterance the host calls the core's `ConversationContext.Next(result, now)`
   (`ConversationSession.Evaluate`), which builds the next context from this one and the result; it calls `RepeatCounts.Next(before,
   verdict)` inside it (core M19d, API document sections 4 and 5). The counts count each error tag, and `not_communicated` when the player
   was not understood, one more in a row, and an int stops at `int.MaxValue`. The host keeps the state of each agent it talks to in its own
   map, because `Next` carries only the agent of the utterance.
5. **Read the outcome.** The verdict's errors and correctness, the lines of the response plan and the effects are what the game maps to its
   own rules. The host prints them; the game does the mapping.

Speech, replay and the save of a log are the core's other calls (API document sections 6 and 7). Since P5 the game recognizes speech (Vosk) and, for the scripted `--speak` lines, synthesizes it (Kokoro behind `CachedSynthesizer`); it does not use replay logs yet, and the guide does not speak until P8.

## What the host owns

The core cannot know these, so the host supplies them (API document, "The host owns what the core cannot know"):

- **The world seed** (`ConversationSession.DefaultWorldSeed` until the game has saves). It seeds every random draw with the agent id and the
  interaction counter.
- **The stored time.** The text loop reads the clock; a one-shot `--transcript` run uses a fixed time so its output is repeatable.
- **The learner model.** It is persisted by the game and passed back in, as `LearnerModel.New()` for a new player.
- **The repeat counts** per error tag, counted in a row, which the feedback policy uses to vary its repair. The core provides the rule
  (`RepeatCounts.Next`, called by `ConversationContext.Next`); the host keeps the counts and passes them into the next utterance. A
  restored conversation passes the counts it saved to the `ConversationSession` constructor.
- **`HostStateHash`.** `ConversationContext.Create` computes it over the values above. A game with its own state digest uses the
  constructor instead, and recomputes it after `Next`.

## Versions and the build

- The game and the core are built from the same commit by the root `Vocaterra.sln`: `Vocaterra.Game` and `Vocaterra.Host` reference the
  core's projects (`../Vocaterra.Nlp/Vocaterra.Nlp.csproj` and, since M53, the Spanish pack `../Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj`, which `GameBundle` and the host register), so a core change is visible to the game in the same build. There is no
  package version to bump, no feed and no pack step (M50 retired the packaging scripts and the sample host; core D5 is superseded); the root
  `nuget.config` lists nuget.org only.
- Third-party package versions for both halves are in the root `Directory.Packages.props`.
- A core change the game needs is a core milestone in `docs/nlp/implementation-plan.md`; a game milestone never edits the engine `Vocaterra.Nlp` or its `Vocaterra.Nlp.*` projects.
- The content tool is the core's `tools/Vocaterra.Nlp.ContentBuilder`, run from source by `scripts/content.sh`.
- The core is Apache-2.0 (core D3); the game is Apache-2.0 too (the whole repository since R01; D-game-2 in [decisions.md](decisions.md) was MIT).
- The core's sherpa-onnx dependency carries GPL-3.0 code in its native build (core D2). Nothing here ships the native libraries, and the
  game does not distribute a build that includes them until D2 is settled in the core.

**Native-asset trim (G7).** The speech packages and MonoGame ship native libraries for every platform, and a plain build copied all of them
(about 400 MB in the front-end's `bin` alone). `Directory.Build.props` therefore sets `RuntimeIdentifier=linux-x64` (with
`SelfContained=false` and `AppendRuntimeIdentifierToOutputPath=false`, so the output stays at `bin/Debug/net10.0/`) when the build host is
Linux x64. NuGet then copies only that runtime's natives, and the same `dotnet build`, `dotnet test` and `dotnet run` commands work. The
property `VocaterraAllRuntimes=true` turns the condition off, so a release build that must carry every platform restores the full copy; other
build hosts never get the trim. Restore again after changing the property, because the assets file records the runtimes restored.

## The engine

The engine is MonoGame for the prototype and the final engine is open (D-game-1 in [decisions.md](decisions.md)); a Godot .NET front-end is a
later spike. The console host stays as the cheapest way to exercise the core's calls and the content. A front-end references the same packages
(through `Vocaterra.Game.Core`), calls the same sequence and renders the outcome itself. Audio capture and playback belong to the front-end and stay
out of the core.

## The game layer (P3)

The game is one engine-free library and one front-end (`docs/process/code-guidelines.md`, R16), so that the engine can change without rewriting the
game: `Vocaterra.Game.Core` holds the systems and mechanics, `Vocaterra.Game` what needs MonoGame or draws. The old `Vocaterra.Simulation` and
the engine-free half of the old `Vocaterra.Game` are `Vocaterra.Game.Core`; R16 phase 2 (2026-10-28, `docs/archive/game/r16-phase2.md`,
`docs/archive/game/game-projects-layout.md`) moved the screens' models, the screens and their keys, the turn flow, the scripts and the tick there. A folder is a
namespace (`src/Vocaterra.Game.Core/Language/Book/` is `Vocaterra.Game.Core.Language.Book`), and a file holds one type.

**`src/Vocaterra.Game.Core`**, folders by system: no package, no engine type, no clock and no `System.Random` (its `ArchitectureRulesTests`).

```
Content/          GameData (every game file of the bundle, read once from its verified bytes), GameDataValidator (the checks between the files,
                  content-plan C02), LocaleBundle and LocaleText (the learner's support language from content/locale, C03)
Event/            the game's events (WorldEvents, GameEvent), EventPrinter (the console's event lines) and Trigger (what a tip, a lesson step
                  or an objective waits for, C06)
Needs/            PlayerNeeds (the five meters and the exhaustion timer, stages and effects worked out from them), NeedsData (game/needs.json), NeedsValidator,
                  the Drive, NeedMeter, NeedActivity and PlayPause kinds (N01), FireRings (the world's fire rings found by shape, with a `Rescan()`, and which burn; one finder shared by the session and the simulation, Y01), SleepPlaces (Session/: where the player can sleep, Y01) and NeedActionResult (N02)
Input/            the keys without the engine (GameKey, IInputFrame, D-p2-1a), the command pattern (IGameCommand, DelegateCommand,
                  GameCommands, KeyBinding, KeyBindings, ControlTable: every control of the game with its keys, in one table, which InputKeys, the bindings, the panels and the menu's controls page read; InputKeys: the controls' keys by name, which the locale's {key:…} spells),
                  InputFocus, KeyRepeater, OpenKeySwallow, TextEntry, AccentShortcuts, TextEdits, TextEditKeys, the push-to-talk
                  (PushToTalkSpeechCapture, ListenSession, ListenTarget), BookItemUse
Items/            Inventory (the active slots: base 30 and the worn bag's capacity, I03b), ItemDefinition (one row of game/items.json: name, id, stack, icon, held, tags, tool, wear, stats, look, capacity), IItemCatalogue and its loader ItemCatalogue (I01: the one source of
                  items, read once into GameData.Items and passed to what needs an item), ItemHeld, ScriptItemNames, InventoryScreen and its panel (InventoryPanel)
  Crafting/       Recipe, RecipeBook and their records, CraftingRules, CraftingScreen, CraftingRow, RecipePanelModel, CraftingPanel
  Creative/       the craft-anything screen (J01): SearchText, CreativeItem, CreativeCatalogue, CreativePane, CreativeScreen, CreativePanel
Activities/       the procedures at a station (W05 to W07): StationBook, ProcedureBook, ActionTable, ProcedureRunner (the run), and the station overlay: StationScreen (state and
                  the view it makes), StationView and StationCell (plain values: the strip, the fixtures, the targets, the page of what can be held, the selection, the verb
                  choice), InstructionStrip (the strip as a model of its own, built from a ProcedureView; W30's recipe-book page shows the same one), StationPanel (the IScreen: the
                  keys of design 10.8, every act to GuideSession.ActInProcedure with how the row was presented, the audio through IInstructionAudio, the OnTalk hook; TeacherTalk (W08: the learner's text box, recording and the teacher's answer on the station's talk line) and ProcedureCue (what her answer asks of the station)),
                  StationProps (E at a cell of a station's prop: Scene.PropCells, the cells each named stamp placed)
Atmosphere/       the day and the weather as data and state (E01, E04): DayData (game/day.json), DayClock and DayPhase (the hour, the phase, the daylight), WeatherData, WeatherKind and WeatherChannels (game/weather.json: the kinds as rows of channels), WeatherSystem (the spells, drawn from the world seed), AtmosphereModel and AtmosphereSnapshot (the blended channels, one per tick, which every consumer reads)
Temperature/      the temperature where the player stands and how it feels (I06): PlaceTemperature and its ITemperatureTerm terms (climate, day, weather, shelter, fire) built by TemperatureTermRegistry from the data's rows, ITemperatureContext and TemperatureContext (what terms read), TemperatureEnvironment (the ground, the biomes' rows), IWarmthSource and NoWarmth, PlayerTemperature (the feeling, the lag, the band, the line once), TemperatureData (game/temperature.json) and TemperatureValidator
Stats/            the player's stats (I03a): StatSheet (read-only sums and factors by open key), StatBuilder, IStatContributor, StatPipeline (the contributors in order, built each tick) and StatKeys (the keys code reads by name), StatDisplay and StatChip (the stats line's rows, I04)
  Gear/           what the player wears (I03a, under Items/; the folder is not called Equipment because the type is): EquipmentData (game/equipment.json), EquipmentGroup and EquipmentSlotSpec, EquipSlot (group and slot index), Equipment (the worn items), EquipRules and the IEquipRule classes, EquipResult (the reasons), EquipmentStats (the first IStatContributor), EquipmentValidator
  Containers/     moving items by hand (I02, under Items/): ISlotContainer (one address scheme, a container id and a slot index, with read, can-put and put), BagContainer, EquipmentContainer (its accept check is the equip rules) and TrashContainer, HeldStack (the cursor, also a container), SlotContainers (the registry the commands name by id), InventoryOps (the moves), MoveAction, MoveReason and MoveResult (the reasons), IQuickTarget
Land/             where the player may build and where land is bought (Y09, D-game-32 (c)): LandData (game/land.json) and LandValidator, LandRules (a mask per column built once from the scene and the file: protected, eligible; `CheckPlot` reads the grid for water, trees, the ground on top and the slope and answers a PlotCheck: yes or a PlotFault), Plot, Protection (village, camp, road), LandRegister (the pending and the owned plot, and the IBuildRules hook the simulation asks: protected columns refuse any block but a torch, planks come back only on owned land) and LandSave (`systems.land`)
Dialogue/         DialogueModel and its records, the speech buttons, TextWrap, the turn flow (TurnPump, SpeechActionRunner, SupportFrontend,
                  TurnPresenter, GuideGreeting) and DialogueScreen (U06: the wheel scrolls the panel, `PanelScrollbar` computes the bar, `DialogueModel.Pages` keeps one page per NPC id)
                  (U02: the panel's rows, `DialogueModel.PanelRows`: the current exchange from the learner's last line, the one `CoachingLine`
                  in place of the correction, accent and English feedback stack, `Expanded` for the older lines; the lines themselves, and so
                  the book's history, are unchanged. The lesson heading reaches the panel's header as `FrameView.LessonHeading` (beside the NPC's name, which is the panel's title at 32 px, 16 px when compact: `DialogueLayout.Header`, U05); the strip has
                  no heading row, `LessonStripLayout.HeadingRow` = 0.)
Language/         Book/ (the book's model, pages, tables, recordings, speakers, geometry and BookScreen; U07: a page is `BookLine`s of a `BookLineKind` (Section, Entry, Meta, Gap, Tiles, Detail), the list drops the details, which are the right page's block, and the layer reports the right page's speaker buttons to `BookModel.RightButtons` for the mouse), Checks/ (the battery's bank, plan,
                  grader, CheckScreen, CheckBattery and ICheckLog), Learner/, Lessons/ (LessonRunner, LessonFrontend, LessonActions),
                  Phrases/ (phrase progress, the support ladder, PhraseJournalRows), Speech/ (the evaluators, MicCheck, MicCheckModel,
                  MicCheckScreen; Download/: the speech models' folder, catalogue, states and panel, G03), Words/ (the noun catalogue, word progress, JournalRows, VerbReading, GreyscaleWorld)
Mathematics/      Angles, WorldRng, PresentationRng
Navigation/       Beacon, the walk's path search, BeaconDirector, PointLabels, ScenePlaces (the places a word names, village-plan V02)
Npc/              NpcService, WorldFacts, the aim at an NPC, the guide's turns and events, the NPCs' data (NpcRoster: since V01 also the prompt of
                  each state, the opening, the voice and the key words) and HostEventTable
Physics/          the player's body and its collision with the grid
Reporting/        the F8 report (ReportPanel, ReportEntry, ReportWrap, ReportStateBuilder, BuildCommit), FrameStats, BusyFrameStats, the crash
                  report and its source (ICrashSource, CrashGameState, CrashSource)
Save/             the save document, its migrations, SaveService and AutosaveController (its clock injected)
Screens/          IScreen, ScreenStack (the top open screen takes the keys)
Menu/             the menu (the menu issue): MenuScreen (pages, keys and mouse), MenuRow and MenuRows (the settings page's rows, grouped into tabs by `MenuRows.Tabs` as `SettingsTabPage`s, Q06; `MenuRows.Settings` returns them flattened), SettingsTabMemory (the last tab, owned by AppGame), PlayerSettings (the one table of the
                  settings, their ranges and defaults, Resolve over a save and the command line, ToSave), SettingSpec, LaunchSettings, TestingHooks, ControlsListing (the controls
                  page, made from Input/ControlTable), MenuText and the IMenuMetrics the front-end answers
Scripted/         the scripts' steps (ScriptStep, VoxelStep and their kinds), VoxelScript, ScenarioScript, CheckScript, ScreenshotGate, ShotRequest
Session/          VoxelSession, GuideSession, TurnWorker, the objectives (ObjectiveBook reads game/session.json and game/objectives/), PlaytestEnd,
                  GuideApproach, SessionEnding, ObjectiveAnnouncer,
                  WordCardPresenter, PlaytestFlow
Simulation/       VoxelSimulation (the fixed 60 Hz tick: gathering, placing, crafting) and its commands, TickAccumulator, TurnWatchdog, the
                  observer pattern (ITickObserver, DelegateTickObserver), LiveVoxelInput, LookControl, WorldStepper
Sound/            the mixer, the cues and their mapping, the ambient beds, the footsteps, the NPC voice, SoundFrame, SoundTickObserver,
                  SoundSetup with its SoundOptions
Tip/              the tips (TipFeed, TipBook, TipSpec), the controls help's lines (ControlHelp), the objective line's pieces, ToastQueue
Voxel/            the blocks, the chunks and the grid, the block ray and the line of sight. The grid is sparse (B04a): chunks keyed by VoxelChunkCoord, none for
                  air, a read cache; a bounded grid (the valley, the tests) or a streamed one (WorldLimits, y may be negative, IChunkGenerator generates on
                  read, installs and evictions are not edits: ResidencyVersion, IChunkResidencyListener). Readers take IVoxelReader; the dense members
                  (Chunks, ChunksX/Y/Z, BlocksOfKind, ComputeDigest) are bounded-only and DenseGridMembersAllowListTests lists every use in src/
World/            the built Scene; Layout/ (the layout file), Generation/ (the terrain and the scene builder; Procedural/ the height model, B01), Noise/ (integer noise, splines, lattices, B01), Climate/ (the climate fields and the lapse with altitude, B01), Biomes/ (the biome table from game/biomes.json, B01), WorldGenData (game/world.json)
```

**`src/Vocaterra.Game`**, folders by area with feature subfolders: the window, the drawing, the devices and the layers, and the only engine
code. `VoxelGame` is the composition root (its constructor makes the components, MonoGame's `Update` and `Draw` call them in the frame's
order) and `Program` starts it.

```
Startup/          LaunchOptions (the command line, D-p2-3) and MicCheckMode, AssetPaths, SceneLocator, SoundBootstrap
Diagnostics/      SessionLog (it implements Core's ICheckLog), CrashHandler, CrashOutcome, WallClock, FrameClock, FrameTimings
Flow/             SessionStart, SessionEndingFlow (they read the wall clock, D-p2-2)
Input/            InputDevices, InputSnapshot (it implements IInputFrame), KeyMap (Keys to GameKey, one table), MouseLook, WorldInput
Sound/            SoundEffectOutput, DynamicSoundOutput, MicrophoneCapture
Models/           SpeechModelDownloader, ModelInstaller, ArchiveExtractor: the in-game download of the speech models (HttpClient, resume, SHA-256, zip and tar.bz2; G03)
Scripted/         ScriptedRunEnd (it saves the pictures)
Streaming/        JobPool (the streamed world's worker threads: at most eight, the Worker threads setting (B07d), resized while the game runs; the others are the turn worker and the valley underground's two, see "Threads" below; lanes: chunk meshes (B21), residency, tiles, ring), WorkerPlan (Auto and the scripted two), ChunkResidency (plans, makes, installs and drops the voxel chunks of a streamed world), ColumnBandCache, StreamedWorldHost (B07: the pool, the residency and the far view behind SceneDrawer.Streaming)
Graphics/         SceneDrawer, DrawHelpers, QualityPreset, ScreenshotWriter
  Camera/         FirstPersonCamera, PlayerCamera, CameraEase, ViewMath (CameraBasis, EdgeArrow), PlayerView
  Blocks/         BlockArt, BlockArtNature, BlockArtVillage, BlockAtlas, BlockAtlasLayout
  World/          VoxelRenderer, ChunkMesher, ChunkMeshPipeline and ChunkSnapshot (B21: meshing off the game thread), ChunkVersionTracker, ChunkViewSet, ChunkLightIndex, MeshVertex, OverlayMeshes, Greyscale (B04b: the renderer, tracker, view set, light index and
                  rain cover are keyed by VoxelChunkCoord, read by peeking (TryGetChunk, PeekBlock; nothing is generated for the picture) and listen to residency and block changes)
  Gl/             GlChunkPass (B17b: every chunk pass on the game's GLSL, one state scope a frame; B17c: the light as data, the fog by height, the water shader, and the far view's land in a scope of its own), GlLightFrame (the frame's sun, glow and haze for the shader), GlStateSaver (the scope's Capture and Restore), GlProgram, GlChunkBuffer (the vertex stream and the light stream of a mesh), GlFarBuffers, GlCardTimer (the card's time), GlInfo, GlLoader (Silk.NET.OpenGL on MonoGame's context), ShaderSources and Shaders/chunk.vert.glsl, chunk.frag.glsl
  Far/            FarViewSettings, FarTileKey, FarTileSelector (a quadtree of level-of-detail tiles), FarTileMesher (B07c: the faces of a footprint's stack of three-dimensional sections), FarNoise, FarPalette, FarView (tiles cached by key, built on the workers, made again when real chunks change their sections), FarTerrainRenderer (B07: the far land in a pass of its own, drawn after the sky and before the chunks, with its own depth range); Streaming/ holds FileLodPersistence, LodRing and LodEdits (B07c: the far world's sections on disk, the ring of real chunks, the player's edits); the store itself is Core's World/Lod
  Figures/        FigureMesher, FigureFacing, FigureDirector, NpcFigures, HeldArm, ArmPresenter, PlayerGear, GearFigureParts
  Sky/            SkyModel, SkyRenderer, SkyLook (a pure function of a SkyLookInput: the dome, the clouds, the sun, the moon, the stars, the fog), SkyLookInput (`At` takes the snapshot), SkyKeyframe (the five keyframes: noon, golden, twilight, night, deep night), SkyBlend (their weights by the phase, the daylight and the sun's height), SkyArc, SkyWeather (the channels' effect on the look)
  Weather/        PrecipitationField (the drops in a box round the camera), PrecipitationRenderer, PrecipitationStyles (one row per precipitation kind), ColumnCover, PrecipitationState, Streak
UI/
  Common/         UiCanvas, UiTransform, UiPalette, UiScale, FontProvider, FrameView, LayerStack, CountBadge, NounIcons, PixelBox
  Hud/            HudLayers (ObjectiveLayer: the tracker, U01), HudLayout (TrackerRows, TipBlock, ObjectiveBox: the top of the HUD kept apart), HotbarLayer, ToastLayer, TipLayer, BeaconLabel, NeedsHudLayout, NeedsHudLayer, NeedIcons, ViewEffectsLayer, DeathScreenLayer (N05), VoxelLayers, VoxelDebugText
  Overlays/       OverlayLayouts, LoadingLayer, EndingLayer
  Menu/           MenuLayer (the menu's three pages), MenuLayout (their numbers; the settings tab bar from measured label widths, `MenuTabBar`: padding shrinks first, then the bar wraps, and its height comes out of the rows' room, Q06), MenuMetrics (the pointer's answers, Core's IMenuMetrics), ControlsPageLines and ControlsPageCache (the controls table wrapped)
  Dialogue/       DialoguePanel, DialogueLayout, DialogueBubble, DialogueBubbleLayer, ConversationFrame, ConversationLayout, ConversationCards,
                  VoxelTalkLayers, SupportLayer, SupportLayout
  Book/           BookLayer (the page by line kind, the right page by detail role, U07), ConjugationLayout
  Checks/         CheckLayer, CheckCardLayout, MicCheckLayer, MicCheckLayout
  Crafting/       CraftingLayer, CraftingLayout, RecipePanelLayer
  Creative/       CreativeLayer, CreativeLayout (the craft-anything screen, J01)
  Station/        StationLayer, StationLayout, InstructionStripLayer, InstructionStripLayout (the strip's boxes and text lines, for a box the caller gives)
  Inventory/      InventoryLayer (the equipment panel's drawing), InventoryLayout (its geometry), StatIcons and StatLinePlacer (the stats line), HeadingText (a column heading as the room shrinks), HeldPlacement (where the held stack is drawn)
  Lesson/         LessonLayer, LessonStripLayout
  Report/         ReportLayer, ReportLayout, ReportScreen (it reads the frame's pixels)
```

How a screen meets the engine: the screens in Core read the frame as an `IInputFrame` and name keys as `GameKey`; Game's `InputSnapshot`
answers through `KeyMap`. Where a screen hit-tests a click against a layout that needs the font or the canvas, Game gives it the layout as a
delegate (the dialogue's lesson strip and speech buttons, the mic check's buttons, the crafting rows, the book's geometry). A Game type that
names Core's `Inventory` under `UI/` writes `Core.Items.Inventory`: the namespace `Vocaterra.Game.UI.Inventory` hides the type there.

The tests mirror the sources: `tests/Vocaterra.Game.Core.Tests/<folder>/` for Core's classes and `tests/Vocaterra.Game.Tests/<folder>/` for
Game's, with `Component/` in each for the tests that drive several classes together (the `*FrontendTests`, the route and session runs),
`TestSupport/` for the shared helpers (Core's `Repo.cs` and `RouteScene.cs` are compiled into Game's tests too) and `Architecture/` for the
layering rules.

**The NPCs as data** (content-plan 3.6, C08; schema 2 since village-plan V01). `NpcRoster` reads `game/npcs.json` and one `game/npcs/<id>.json` per NPC:
its label, name and figure key, the phrases its prompts practise, and what it does that was code until V01: the prompt it waits on in each state of
its agent (a state not listed waits on the initial state's; the guide's `review` prompt), the host event it opens a talk with and when (`always`,
`first`, `never`), its Kokoro voice (speaker id, name, speed), its key words and the prefix of its dialogue pools. `NpcService` takes the prompts and
the opening from it (`PromptAfter`, the constructor's check of every prompt an NPC file names); `SpeechSpeakers.OfPool` gives a pool to the NPC whose
owner it names (`<npc>.*`; a lesson pool by its lesson's `speakers` table; `small_talk.*` and every other pool are the guide's, CL09); the speech renderer (`tools/Vocaterra.SpeechRender`)
records each speaker with its file's voice and stops on a speaker with none (and, with `--trial <folder>`, renders a voice trial from the folder's `trial.json`,
village-plan V06; the V06 trial was deleted on 2026-11-03 and is in git history); `GuideSession` shows the talking NPC's key words; the phrase sheet answers
an NPC's prompt that no row names with the rows of another NPC's prompt that accepts the same answers (the guide's offer, the stall's offer rows); and
`--talk` accepts any NPC of the roster, checked once it has loaded. `GameDataValidator` reports an NPC with no prompts, a prompt the bundle lacks or
of another agent, a state its agent lacks, an opening event no state takes and a voice with no name. What the data cannot say stays code, by id: the
shopkeeper's fail-forward and later visits, and the guide's review, transfer offer and world lines. Adding an NPC is `content/README.md`'s "Adding
an NPC".

**Content names (CL09).** A dialogue pool is `<owner>.<name>` (an NPC id, a lesson id or `small_talk`); a line is `<poolId>.<n>`; a
recording or gloss key is `<poolId>.<n>[.<slot value>][.<npc>]`: the pool id may hold dots, `n` is the first all-digit segment after it, a
slot value is one `[a-z0-9-]` segment, and an NPC id last marks that NPC's voice copy (`SpeechFiles`; every key parses back to one line,
slot and NPC, `EveryDialogueKeyParsesBackToExactlyOnePoolLineSlotValueAndNpc`). A lesson's `speakers` table names the NPC who says each of
its pools (read by `NpcRoster.Load`); `GameDataValidator.CheckPoolOwners` refuses an owner that is two things at once and a speakers key
outside its lesson or in two lessons. A shared pool is recorded once per NPC whose agent names it; one the guide does not say has its base
recording in the voice of the first NPC in index order, so adding or reordering NPCs can ask for a new recording.

**What the NPCs' host events do** (C08; `game/host-events.json` schema 2 since village-plan V02). The core's agents raise opaque host events; `HostEventTable`
gives each (NPC, event) an action and `VoxelSession.ApplyHostEvents` carries it out on the game's thread, with the slots of the learner's line: `give_item` (a
count, or the number the learner said, `qty`, from 1 to 5; all of the items or none, the bottle once), `point_at_noun` (a noun's nearest block),
`point_at_place` (a named place of the scene, through `Beacon`'s points), `point_at_slot` (the place a slot names, resolved by `Navigation/ScenePlaces`: a
label of the scene, the nearest of the points that share it, the nearest block of a place made of its word's blocks such as the river (of the blocks joined to its point: the village well's water, V04, is not the
river), else a catalogue noun's nearest block), and since V03 `take_item` (all or none, through `VoxelSimulation.TakeItems`) and `sell` (the number asked for, at a price in coins: the coins
go and the items come, or nothing changes hands). What the world of a turn cannot do is decided on the worker, on the turn's own copy of the world and
inventory, because only there may the NPC's conversation move: `NpcService` drops the line of the action that raised the event and raises
`<npc>.unknown_place` (a place the scene does not have) or `<npc>.cant_pay` (too few coins) to the agent as a host turn, whose lines follow the turn's and
which is in the replay record (the shopkeeper's fail-forward is the model). The game's thread then does nothing in the world for it (the place is logged
`place_asked unknown`; the coins and the items stay where they were). The arrival at an arrow is the world event `beacon_reached`, with the place's name (`PointerMarker.Point`): the session logs it when its `Step`
takes the arrow down, and `BeaconDirector` for a beacon it placed itself (the start, `--beacon`); a save keeps the arrow's word and block, and the name is
worked out again from the scene on load. A lesson's `do` step with a `pointPlace` points the beacon there and may wait for that arrival.

**Objectives by session, and orders** (C07; village-plan V03). `ObjectiveBook` reads `game/session.json` and one `game/objectives/<id>.json` per objective. An
objective may name the play `session` it starts in: before it `VoxelSession` neither shows it (`CurrentObjective`, the HUD's line) nor counts world events for
it. An order names the NPC the goods are brought to (`deliverTo`) and the goods (`deliver`); the loader gives it one step, `delivered`, which waits for the
world event `order_delivered` at that NPC with the order's id, so the save keeps it as any step (`<order>.delivered`; no save field is new). The delivery
is checked when the panel opens, in `GuideSession.OpenNow`, never on a line (D-game-8, D-game-9: walking up with the goods is enough): when no turn is on the
worker and the inventory holds an open order's goods (`VoxelSession.OrderReadyAt`), `NpcService.Open` raises `<npc>.delivered` to the agent as the opening
instead of the NPC's own; the goods are taken, the host events of the thanks are applied (the reward is a `give_item`), and `order_delivered` completes the
order. An order with `handOver` (D-game-27, issue #42) is not taken at the opening: `GuideSession.BeginHandOver` raises `<npc>.order_ready` instead, the
agent asks for the goods and waits in its `receiving` state, whose prompt (`<npc>-receive`) takes `hand_over`; the session then judges the learner's lines there
(`HandOverAfter`: a line whose item, or any noun, is one of the order's `handOver` nouns delivers it; «no sé» or `HandOverMisses` missed lines deliver it anyway)
and raises `<npc>.delivered` as a host turn, with the same goods, reward and `order_delivered`. A delivery decided while another turn is on the worker waits for it
(`CompleteHandOver`) and its thanks come as an opening. A class at that NPC is held back at the opening (`OpenTalk`) and comes after the hand-over
(`ReleaseClass`), and while the NPC waits its prompt, card and help buttons take precedence over a lesson step's. Only an order the player has taken on is
delivered or asked for (issue #54, D-game-30, `GuideSession.OrderOffer.cs`): with none ready, `OpenNow` asks `VoxelSession.OrderToOfferAt` for an order of the NPC not
given and not done, and passes `<npc>.offer_order` to `NpcService.Open` as the opening offer (before the bake offer; any state that takes the event may open with it). The
agent asks and waits in `offering_order`, whose prompt (`<npc>-order-offer`) takes confirm and deny beside the open prompt's intents; `OrderOfferAfter` reads the turn's
host events: `<npc>.accept_order` gives the order (`GiveOrder`, the world event `order_accepted`), `<npc>.decline_order` puts it off until the night (`order_declined`).
A talk that opens on an agent left in `offering_order` first raises `<npc>.offer_gone`. A class at the NPC is held back until the answer, as for the hand-over. A lesson
step that tells an order gives it when it starts (`OnLessonStepStarted`, the objective's `lessonStep`), and while the teacher would offer that class
(`LessonRunner.ClassOfferedAt`) the order is not offered on its own. The validator checks every order NPC's offer (`GameDataValidator.CheckOrderOffer`). The session's ending (S17) waits only for the objectives with no session that are not orders, so an order never holds back or brings back the closing
moment. The three items of the economy (the coin, the apple and the axe, V03; only the coin has an `ItemId` member since I01, the others are rows of `game/items.json`) are ordinary items: the axe, held, makes a trunk take a quarter of its gather
ticks (`VoxelSimulation.GatherTicksOf`, which the HUD's bar reads too).

**The camp (Y12, D-game-32).** The camp kit (`camp-kit`, bought with the plot) sets up one piece on the owned plot: the scene layout's `camp` stamp (`game/scene.json`: a fire ring, a free row of ground, the tent's A-frame
and a two-cell bedroll in it, with the anchors `fire`, `bed` and `wake`), turned by `StampSpec.Turn`, the same turning the scene's own build uses (`SceneBuilder.BuildStamp` and the camp share it, so they put blocks down alike). Core's
`Land/CampPlan` names the cells and checks them against the grid without changing it (`Check`: every column owned, the ground at one height, every cell free or undergrowth, the ground plain; `HasWake`: a cell to wake on reached on foot from the bed
and a walk out of the footprint, read with the camp's blocks set and put back); `VoxelSession.UseCampKit` (`Session/VoxelSession.Camp.cs`) adds the player's own check (stand clear of the camp), then sets the blocks directly (never `TryPlace`,
which refuses all but planks and torches on protected ground), takes the kit, rescans the fire rings, adds the sleep places `camp.bed` and `camp.fire` (made in play, saved with their cells and the wake cell) and raises `camp_placed`.
A torch on the ring lights it through the same hook as Luna's (`torch_at_ring` and, the first time, `fire_lit`, both with the detail `camp.fire`); the fire cooks and rests as every ring does (`Fires`), and the fire bed of the sound follows
it (`AmbientBeds.At`'s `campFire`). Holding the gather button on any block of the camp (`IBuildRules.IsCampBlock`, `VoxelSimulation.StepPackCamp`, 45 ticks) raises `CampPackRequested` and the session packs the whole camp back
(`PackCamp`: the kit and the ring's torches into the bag, the places dropped, the last place slept falling back). A load keeps a camp whose blocks all stand and otherwise drops its places and gives the kit back once. Planting works on the plot
as well as at Luna's camp, each with its own count of bushes.

**Land rules (Y09, D-game-32 (c)).** Core's `Land/` holds the rules and the player's plots; the simulation only asks. `game/land.json` names the protected regions by scene site
(the village's disc, Luna's camp), the protected squares round the `path` and `bridge` blocks, the meadows and the plot's size, price and slope; `LandRules.Create` turns them and the scene into one byte per column
when the session starts (`VoxelSession.InitLand`), and `CheckPlot` reads the grid for the rest. `VoxelSimulation.BuildRules` (an `IBuildRules`, set by the session to its `LandRegister`; a host setting like `WalkPermille`, not state, not in the digest)
is asked by `TryPlace` (a protected column refuses every block but a torch: a `PlaceRefused` event, which the session turns into the hint `ui.landVillage`, `landCamp` or `landRoad`), by `PourWater` (the dev aid) and by the gather (a plank block is gatherable
only where the hook exists, for `PlankTakeBackTicks`, and only on owned land; elsewhere a `TakeBackRefused` event says `ui.landTakeBack` once per hold). Every other gather, trees, berries, stone, is as it was. `VoxelSession.SetPendingPlot`, `OwnPlot`,
`IsOwned` and the save entry `systems.land` are what the stake (Y10) and the mayor (Y11) call; a simulation with no hook behaves as before the rules.

**The stake and the plot's outline (Y10).** The item `stake` (`ItemId.Stake`, stack of one, places no block) is used with the right click on a block: `Input/HeldItemUse.Applies` with `ItemId.Stake` (Core, as `PlantingUse` is; the camp kit uses it too) says the frame is
a use (mouse captured, so no talk or panel is open; stake selected; a block aimed at), `WorldInput` then calls the session's `UseStake(BlockPos)`, which marks the pending plot with the aimed column as the plot's **middle**
(`LandRules.PlotAround`: the 10 by 10 plot spans five columns west and north of it and four east and south; the outline lands round the cell the player points at) and says the answer on the hint line: `ui.plotMarked`, or the
refusal's own line (`plotVillage`, `plotCamp`, `plotRoad`, `plotOutside`, `plotWater`, `plotTree`, `plotNotGround`, `plotSteep`), or `plotOwnedHere` / `plotOwnedAlready` once land is owned (the stake then marks nothing). A refusal keeps the
old pending plot; marking again moves it and costs nothing. `PlotHudLine()` is the HUD text (`ui.plotHud` with size and price from `land.json`, or `ui.plotHudOwned`), shown by `PlotHudLayer` under the crosshair while the player is within
24 blocks of a plot or holds the stake. The outline is Game's: `OverlayMeshes.PlotOutline(plot, surface, owned)` builds four corner posts and a low rail round the plot, each at the ground height of its own column (`LandRules.GroundOf`);
the pending plot has bare amber posts and a broken rail (every second column), the owned plot white posts with a green flag each and a solid rail, so the two differ by shape as well as colour. `SceneDrawer.DrawWorld` builds the meshes
for plots within 64 blocks of the eye and `VoxelRenderer.DrawWorld` draws them after the figures in the sun's light (the figures' diffuse colour, so they dim at night). The dev aid `--mark-plot x,z` is `MarkPlotWithHint`.

**Buying the plot (Y11).** The mayor's sale is one exchange that cannot half happen: `VoxelSession.SellPlot` (called by `ApplyHostEvents` for the kind `sell_plot`, the `NpcEffectKind.SellPlot` row of `game/host-events.json`) first asks the exchange's checks
(`NpcEffect.PlotMiss`: owned already, no plot marked or the marked one no longer passes `CheckPlot`, the coins short of `Land.Rules.PlotPrice`, no room for the camp kit once the coins are out: `Inventory.CanExchange`), then `OwnPlot()`, which checks the world once
more and may refuse, and only then takes the coins and the stake (the mayor keeps it, Y15; the room check counts its slot as freed, so a full bag that holds the stake still takes the kit; a stake in a chest stays there) and gives the kit, logs `plot_bought` and puts the arrow on the plot. A refusal at any step leaves coins, bag and land as they were, and the repeated «sí», a reload and a second talk meet
the land owned (`already_owned`). The same `PlotMiss` runs on the worker over the turn's copies (`GuideScene.Land`, a `PlotFacts` taken on the game thread at submit, and the bag's copy), so the mayor never says «El terreno es tuyo» for a sale the
world cannot make; the session asks again of the bag and the land themselves. His offers at the talk's opening are the session's (`GuideSession.LandOffer`: `LandOfferAt`, the stake while the player has none and no plot, the sale once a plot is marked, from the
play session the checklist `my-land` is shown from) and follow the order offer's shape (`offering_stake`, `offering_plot`, `offer_gone`).

How the guide's turn meets the host's duties (see `src/Vocaterra.Game/README.md` for the steps):

- **The stored time** is a fixed start plus `Tick / 60` seconds of game time (`GuideSession.StoredTime`); nothing reads the clock, so a scripted
  run gives the same turns everywhere. The save file will own the start time.
- **`HostStateHash`** is the simulation's state digest (`VoxelSimulation.ComputeStateDigest()`), given to the context's constructor instead of the
  core's default digest and set again before each turn, because `ConversationContext.Next` recomputes the default.
- **Repeat counts.** The pipeline adds the utterance's own repeats to the counts in the context and `Next` carries them to the next utterance
  (CR-012, core M26a). The guide and the console host both evaluate once with the carried counts, so the recast, hint and correction ladder and
  the repair ladder move one step per repeat: a repeated mistake is recast once, then hinted.
- **Host facts in replies** (CR-003 in part, core M26d). The facts of the guide's line go in `hostSlots` of the second evaluation, so the replay
  record holds them. The line itself ("El árbol está a la derecha, a doce bloques.") is still rendered by the game from the bundle's dialogue
  pools with the bundle's template engine, because the core cannot pick one of three templates from a host fact (CR-016, open). The agent's
  reply and the correction come from the core.
- **Words and learner skills** (CR-002, CR-005, core M26c and M26d). The guide's evaluation reads the catalogue nouns of a turn from the core's
  resolved words, and gives each one its `word.<lemma>` skill in the same learner update, through `extraSkills`.
- **Host events.** The guide's state machine raises `guide.point`, `guide.identify` and `guide.help` (opaque strings to the core); the game maps
  them to the nearest block, the cursor block and a hint, and the front-end draws the beacon.
- **Evaluation** never runs inside `VoxelSession.Step`. Since P5 it runs on the turn worker (next section); `GuideSession.Say` is the synchronous
  path that the tests and any headless caller still use.

**The day and the weather (E01 to E06, D-game-31).** Core's `Atmosphere/` holds the clock and the weather; the game draws and hears them. Core blends
the channels of the previous and the current weather kind with the time of day into one `AtmosphereSnapshot` per tick, and every consumer reads that
snapshot: `Graphics/Sky` (the dome, clouds, sun, moon, stars and fog, through `SkyLookInput` and `SkyLook`), the light of `Graphics/World` (`VoxelRenderer.SetAtmosphere`, the light bands),
`Graphics/Weather` (the drops, from the precipitation channel), the sound (`AmbientBeds.At`) and the NPCs' answer (the snapshot's `say` key). No consumer
switches on a weather kind's id. Two tests hold that rule: `NoWeatherKindIdsInSourceTests.NoSourceFileNamesAKindOfTheFirstDataOutsideTheDefaultData`
fails on any quoted kind id under `src/` outside `WeatherData.cs`, and `TheAllowancesCoverOnlyThePrecipitationIdInTheStyleTableAndTheBedNames` allows
exactly two exceptions, the precipitation's row in `PrecipitationStyles.cs` and the ambient bed's name for rain. A new weather that reuses the channels is
a row of `game/weather.json` and no code (`content/README.md`, "Adding a weather kind"). The clock's and the weather's state is in the save's
`systems.atmosphere` entry (`saves.md`).

## The streamed world: threads and render passes (B07)

The game starts in the streamed tall world (`--world valley` keeps the bounded valley). Two things change the picture of the layers.

- **Threads** (the streamed world's in `Vocaterra.Game`, `Streaming/JobPool`): at most eight worker threads in all, the player's **Worker threads** setting (B07d, D-game-34 item 42: Auto is the processor count less four, at least 1 and at most 8, the default for play; `--workers`; a scripted run, the tests and `--prefetch` keep two or none, `WorkerPlan` decides), changed while the game runs (`JobPool.Resize`: new threads start at once, surplus ones end between two jobs, no queued job is lost; the bounded valley's own mesh pool follows it), shared by the residency's column jobs, the far view's tile and ring jobs and, since B21, the chunk meshes, on top of the game loop's own thread, the turn worker that owns Vosk and the valley underground's laying (at most two threads for a few seconds while the bounded valley is built, B24a). A worker runs a pure computation (over `StreamedWorld`: the composite source, the surface bands, the far sampler; or, for a mesh, over a `ChunkSnapshot` the game loop took) and hands the result to a queue; only the game loop touches `VoxelGrid` (`GridResidency.Install` and `TryEvict`), the renderer and the simulation. `Game.Core` starts a thread in two places only, the turn worker and `ValleyUnderground.Lay` (an architecture test, `ArchitectureRulesTests`, bans threads, parallel loops, timers, file IO and environment reads from it except in a list of files with a reason each). A jump bumps the residency's epoch: the jobs of the old place do nothing when a worker reaches them and their packages never free a request slot of the new place; a change of quality changes the same driver's radii (`ChunkResidency.Reconfigure`), so the jobs it has in flight are kept. A read on the game thread of a chunk that is not resident (`GetBlock`, `GetWater`, `IsSolid`, a write) still generates and installs it through the grid's generator; `VoxelGrid.ChunksGeneratedByReads` counts them and `--stream-stats` prints the count (B21 measured about 50 at a start, a few tens at a teleport and a scripted route's planning over unmade land, none while the body walks inside the near zone). `VoxelGrid.HighestBlock` is the exception: for a layer that is not resident it asks the generator without installing, so it no longer fills the grid with chunks of air. Residency never changes a result: a test runs one walk and the same edits under two policies, with workers and without, and gets one state digest and one save.
- **Meshing off the game thread** (B21, `Graphics/World/ChunkMeshPipeline`; the review's P1, P2 and P5): `VoxelRenderer.Remesh` no longer builds a mesh. A chunk is listed to be built when it is wanted and has none (`SetWanted`, once when the wanted list changes), when a block changes (`IBlockChangeListener`: the chunk, each neighbour that reads the cell across a face, an edge or a corner, and the chunk above for the water's depth), when a light or the sky's reach near it changes, or when its mesh is in another light band; each frame walks a bounded window (512) of each list, in the frustum first and nearest first, so a frame with nothing to do looks at nothing and an edit costs a handful of lookups (`ChunkViewSet` is told of block changes too and re-sorts only when the eye changes chunk, the view changes or a chunk gains its first block or loses its last). For a chunk the game thread copies what the mesher reads, in a few slab copies of the resident chunks' arrays, into a `ChunkSnapshot` (the chunk and a layer round it, two layers under it, the blocks the lights near it stand on, the river's currents), the options (lights, sky, band, grey kinds) are read at the same moment, and a job of the mesh lane (`JobLane.Mesh`: before the residency's jobs, with one residency job after every four mesh jobs) builds the meshes from the snapshot and the grass layer likewise (the 16 biome ids of a chunk are read first, since the place query is the game thread's). The game thread takes the results back within the frame's budget (always one) and puts them on the card, the new buffers replacing the old in one step. Every chunk has a **stamp**, bumped by anything that could change its mesh; a job carries the stamp of its snapshot and a result whose chunk has another stamp (an edit came after the snapshot) is refused and the chunk built again, a worker skipping a job already stale when it starts; a change of the grey set or the quality's options moves an epoch that refuses every job in flight. So a mesh is never put on the card from older blocks than the grid's, and the old mesh stays on screen until the new one replaces it (an edit does not flicker). A chunk an edit touched within 40 blocks of the eye is meshed on the game thread in the frame of the edit (at most four a frame; the same function as a worker's, so the same vertices), so a block broken or placed shows at once; the others go to the workers. With no worker (`--prefetch 0`, the tests) the jobs run on the game thread inside the same budget. A scripted run's `Remesh` with no budget waits for the workers, so a picture is taken of a finished view. The far view's hand-off (`FarView.SetNearReady`) reads what the renderer has on the card, and is recomputed only when a chunk gets or loses a mesh or the wanted list changes.
- **The far store's memory and disk** (B07d; the codebase review's P3 and P4, the rendering review's H5 and R1): `LodStore` holds the sections in memory as packed bytes and counts them by kind. Model sections are dropped least recently used first past 192 MB (they are made again from the model); **real sections are dropped the same way past a cap (256 MB, `MaxRealBytes`) once a disk holds them**: `Entry` reads a dropped one back under the key's stripe lock (so no put or drop of the key lands between the read and the keeping), the trim takes one thread at a time and never runs inside a caller's stripe lock, a section with the player's edits is never dropped, and a store with no disk drops nothing; memory is flat over a long walk, the disk is the store. `FileLodPersistence` makes that safe: a saved section is answered by `Load` from a table of the writes the writer has not made yet, so the store may drop it the moment it is saved. The writer syncs the region files on a timer (`SyncIntervalMilliseconds`, 2 s after the first unsynced write, and at shutdown) and not whenever its queue runs dry, flushes once a section (the move of the file position puts the bytes before the slot), and **compacts** region files (`Compact`, run at every start and at the end of a pre-generation, one file a queued job): a file whose dead bytes are a quarter of its sections' bytes is rewritten with the live sections in a new file put in its place under a reader-writer lock that a load takes for its header lookup and read, so a load never sees half a swap. `LodRing` plans on a worker (a job in the ring's lane asks the store about each footprint of the radius, reading the disk where memory has nothing, and hands the plan to the game loop's queue; a pool with no worker plans on the caller's thread, as before) and makes a footprint only from the chunk layers the far view draws (`LowestLayerOf`: two layers under the lowest layer of the generator's surface band in the 4 x 4 chunk columns round it, a region's columns whole; the layers under are stone, `LodWorld.IngestStack(..., solidBelowChunkY)`), because the far view draws nothing deeper than 24 blocks under the ground over it and the underground's caves and ores are what cost most to generate; a test builds the tiles of a rugged footprint from both ways and compares them vertex for vertex. `LodWorld.Stack` keeps what it just put without reading it back and inflating it; `LodSection.Pack` and `Unpack` use pooled plane buffers (96 KB each was large-object garbage on every section kept or read), and a tile's vertex and index arrays are rented from the shared pools and given back when the card has them (`FarTileMesh.Release`). `--pregen` is the ring run alone (`StreamedWorldHost.Pregenerate`): no tile, no drawing, the store's real sections to the disk out to a radius.
- **The chunk passes on the game's own GLSL** (B17a, B17b; `Graphics/Gl`, on by default, the settings page's Shaders row and `--gl-shaders [on|off]`): `GlChunkPass` draws every chunk pass (the opaque faces, the lit pieces, the cut-outs, the grass layer, the lantern glow, the water) through one GLSL 330 program on MonoGame's own context, loaded through the SDL library MonoGame already holds (Silk.NET.OpenGL, MIT; no second window). The passes that meet by depth equality share the program and its position transform (four dot products with the matrix's columns, as MonoGame's translated shaders do). The frame has **one state scope** (`GlStateSaver`: one `Capture` and one `Restore`, `GlChunkPass.Begin` to `End`, no MonoGame call inside it: the figures, the plots' outlines and the block's frame are drawn first); what the scope touches (the program, the vertex array, the unit's texture and sampler, the enables, the depth, cull, blend and colour state, the pixel store, primitive restart, the viewport) is read and written back, so MonoGame's cache of the context stays true. A render target (the scene under water) turns the clip y and the front face over by a uniform. The meshes of a chunk are uploaded on the game thread by `ChunkMeshPipeline`'s install step into buffers of the pass's own (MonoGame gets none); switching the setting in play lets every mesh go and builds the view again. The sky, the figures, the rain and the UI stay on MonoGame. `GlCardTimer` (a `GL_TIME_ELAPSED` query, `--stream-stats`) gives the card's time for the chunk passes with either path.
- **Light as data, fog by height, the water shader, the far view on the same light** (B17c; `Graphics/World/LightData.cs`, `LightModel.cs`, `Graphics/Sky/SunModel.cs`, `Graphics/Gl/Shaders/chunk.vert.glsl`): a chunk mesh built for the program (`MeshOptions.Data`) carries its **material** as the 24-byte vertex's colour (the rock's tint, the biome's green, the water's transparency) and, in a second 4-byte stream, each corner's **light word**: sky light, block light (each a byte, 255 the whole sky or a lantern's face, a light level `L` of B23's 0 to 15 being `L * 17`), corner occlusion, the face (or `Flat`, the sun's colour alone, or `Fixed`, a finished colour: the lantern's glass and a torch's flame) and an extra byte (the water's depth). The vertex stage combines it with the frame's uniforms (`GlLightFrame`: the sun's direction and colour, the glow's strength, the haze) as `material * faceShade(sun) * occlusionKeep * sky * sunColour + amber * glowStrength * block`: the hour, the weather and the darkening by depth change a few uniforms and no mesh, and **there is no light band, no tint and no glow pass any more** in the program's path. `SunModel` turns the sky's look into the sun the faces are shaded by (the afternoon's fixed sun at midday, the real sun low down, the moon at night, along the great circle, so it moves in small steps); `LightModel` is the shader's maths in C#, which the tests hold to the baked mesh of every band. The **effects' path is the fallback**: with Shaders off, no GL 3.3 or a program that does not compile, the mesher (`MeshOptions.Data` false, the default) bakes the colours from the same inputs as it always did (the bands, the glow mesh), so the picture is the effects' as before. The **fog by height** is an exponential density along the ray from the eye to the vertex (closed form, in the vertex stage), mixed with the linear distance fog in the haze's colour, near and far alike. The **water shader** takes the depth tint from the depth byte, moves the surface's top corners with a few sines of the world position and the game's time (the sides' top edges follow; no seam), and brightens a grazing view towards the haze's colour. The **far view's land** is drawn through the same program in a scope of its own (`FarTerrainRenderer.Draw` with a `FarGlDraw`: its own projection and depth range, then a depth clear): its colours stay baked in the Day's sun, and the fragment stage brings each face from the Day's sun to the sun of the moment by the face's own direction (from the screen-space derivatives of its position), so near and far meet in one colour at every hour. Its textures (the atlas to the level where a texel is a whole cell, the noise) are mipped copies in the pass's own textures. Five toggles join the Shaders row in the settings page's Graphics group (`GraphicsEffects`, each on by default, saved only when off): the sun following the hour, the climate colours, the water shader, the fog by height and the far view's light.
- **Render passes** (`SceneDrawer.DrawWorld`): the sky; then the far pass (`FarTerrainRenderer`: level-of-detail land tiles with their own projection, a near plane of 12 blocks and the range as the far plane, the haze shared with the chunks) and a depth clear; then the voxel pass as before (the opaque chunks, the undergrowth, the glow, the figures, the water, the rain, the beacon, the arm), whose far plane now covers the world's height (`FarPlaneFor(view, 384)`). The residency and the far view are updated before `Remesh`, within a small frame budget (a scripted run settles instead).

## The title screen and worlds (Q01)

One MonoGame window, `AppGame` (behind `IGameHost`), hosts the title (`TitleScreen`, its logic in `Vocaterra.Game.Core/Title/`) and then
each world (`VoxelGame`), one after the other, because a second MonoGame window never starts its loop. "Main menu" ends the world, which
saves and disposes everything it held (streaming threads, the far store, audio, the autosave, the session log), and returns to the title.
`GameSetup` loads the bundle, the locale and the layout once; `WorldStart.Build` makes a world (seed, type, terrain options, or a save).
`Vocaterra.Game.Core/Worlds/` (`WorldStore`, `WorldMeta`, `WorldNames`, `SeedText`) holds the worlds on disk; `Save/SettingsFile` the
player's settings, which left the save (version 12).

**Terrain sliders (Q03).** `TitleScreen` takes the bundle's `TerrainOptionData` and holds one value per row (`TerrainValue`,
`IsTerrainChanged`, `StepTerrain`, `SetTerrainFraction`, `ResetTerrain`, `SetTerrain`, `TerrainOptions` through
`TerrainOptionData.Create`, `TerrainScroll`). `TitleScreen.NewOrder` is the keyboard order (fields, world type, sliders, Defaults,
Create, Back); slots: `TitleSlot.Defaults` = 6, slider N = 100+N. `TitleScreen.Create` passes the non-default values to
`WorldStore.Create` (`WorldMeta.Terrain`); `TerrainSummary.Of` makes the Load list's line. `TitleLayout` takes the terrain row count and
works out how many rows fit (`TerrainCapacity`; the rest scroll) and a hint of two or three lines; `TitleDrawer.DrawTerrain` draws them
in the Esc menu's slider look. `Program.StartFromTitle` gives a new world's terrain to `WorldStart` as `--terrain` text
(`TerrainChoices.Format`).

**The title's fixes and scripted steps (Q04).** `TitleScreen` takes the pointer only after it moves (reset on each page), exposes
`TerrainEnabled` (false for Valley), `Press(TitleAction)` and `SelectWorld(index)`. `LoadDetail` picks the cut text of the chosen row for
the Load page's detail box (`TitleLayout.DetailLines` = 4). `SaveException.Detail` and `WorldEntry.ProblemDetail` keep the parser's text
apart from the plain message. `NoPointerInput` hides the mouse from a scripted title. Scripted title steps are `ScriptStepKind.Title` and
`MainMenu`; `LaunchOptions.SegmentEnd` and `ForWorldAt` split the script, `AppGame` runs the title's steps one a frame and gives each world
its own segment (`Program.StartFromTitle` takes it).

**The title on every launch (Q05).** `LaunchOptions.ShowsTitle` is `Title || (!IsScreenshotRun && !HasAutomationFlag)`. `HasAutomationFlag` is `NoTitle`, a session, `--skip-to-session`, an explicit `--check` (`CheckGiven`), `--pregen`, `--session-dir` or `--debug-crash-after`. `AppGame.LoadContent` hands `--seed`, `--world` and `--terrain` to `TitleScreen.SetNewGameDefaults`, which the first New page takes once; `--load` opens the Load page. `WithoutStartFlags` keeps `Playtest` and the strict save, and `Program.StartFromTitle` calls `WithPlaytestCheck(chosen.HasSave)` to restore the check a playtest implies.

## Terrain options per world (Q02)

`game/world-options.json` holds the New game page's sliders as rows (id, label, min, max, step, default, optional hint, unit and labels,
and effects). An effect names a target (a path in `game/world.json`, one of `TerrainTarget`'s six) and a mode: scale, scaleInverse,
offset or set. `TerrainOptionData.Create` turns chosen values into a `WorldOptions`, which holds only the values off their defaults, with
a canonical text, a SHA-256 digest and a key. `TerrainOptionData.Apply` lays the options over `WorldGenData` once, in
`WorldFactory.Create`; the generator stays a pure function of the seed and `WorldGenData`, and the valley region, the vertical range, the
sea level and `regionBlend` are never targets. `Scene.TerrainOptions` carries them. `WorldStateHeader` folds them into the generation
hash only when off their defaults, and `StreamedWorldHost.LodWorldName` adds `-t<key>` to the far store's folder only then.
`SaveDocument.Terrain` stores them (save version 12). `TerrainOptionValidator` checks the rows at load and refuses any row whose values,
at any stop or all together, `WorldGenValidator` or `BiomeValidator` would refuse. The code is in `Vocaterra.Game.Core/World/Options/`.

## Sound by place and the sky's height (B14)

- **Ambient beds from the place.** `IPlaceInfo` (the world's pure model: the seed, the data, the regions and the place; never the edited blocks) is the one query the sound asks. `Sound/PlaceAmbience.At` reads, for the listener's feet, the biome of five columns round them (distinct x and z, about six blocks out, so a border is a slope of twelve blocks) and sums the `ambient` shares of those rows (`BiomeRow.Ambient`: bed ids and weights in thousandths, `game/biomes.json`), and the depth of the head under the natural surface (`CaveFrom` 3 to `CaveFull` 14 blocks). `AmbientBeds.At(..., place)` turns that into the beds' weights: in the procedural land the wind, birds, river, insects and the new `surf` follow the biome's shares (the birds still scale with the daylight and fall in rain, the insects with its rest, the wind adds the weather's channel), under the ground every bed of the surface fades out and the new `cave` bed (a hollow draught and a slow drip, the quietest of the beds) rises, and inside a hand-crafted region (`RegionAt`) the scene's places and the height give the beds exactly as before. `AmbientSound` holds the reading and asks again only when the feet's block changes; the mixer cross-fades (1.5 s). No biome id is named in the source (`NoBiomeIdsInSourceTests`); the beds a row may name are `AmbientBeds.ByPlace`, which the schema repeats. The two new loops are made in code like the others (`AmbientLoops`): no file, no licence.
- **The cloud layer's height is data.** `cloudAltitude` in `game/weather.json` (`WeatherData.CloudAltitude`, 80 to 800, default 320 since 2026-12-01, 168 before) is read by the sky: `SkyLookInput.CloudAltitude` carries it to `SkyLook.CloudAltitude`, `SkyRenderer` passes it to `CloudField.Generate`, so the value the file holds is the value drawn (`CloudAltitudeTests`). The layer floats over the great peaks (the world reaches y 1024 since 2026-12-01); another height is a data change.
- **Scripted steps take negative coordinates** (`VoxelStep.TryParseColumn` and `TryParseBlock` are signed): `--walk-to`, `--interact`, `--place`, `--pour`, `--teleport` and `--teleport-to`.

## The settlement series (Y00 to Y13): where to look

Day one ends at the inn, day two offers land, and the land holds a camp (settlement-plan, D-game-32). Each piece is data in `content/game-v1/game/` plus a small amount of code; this is the map, the details are in the sections named.

| Piece | Data | Code |
| --- | --- | --- |
| **Sleep places** (Y01, Y02, Y08): Luna's fire `guide.fire`, the inn's bed `inn.bed`, and the camp's two places made in play; each has a kind (`fire` or `bed`), a reach, an access (`always` or `lodging`) and optionally a wake cell | `needs.json` `sleepPlaces` and `death.wakeAt` | `Session/SleepPlaces.cs` (the list, `Add` for places made in play), `SleepOffer.cs`, `SleepWalk.cs`, `VoxelSession.Sleep.cs`, `VoxelSession.Death.cs` (the wake) |
| **Lodging** (Y05, Y06, Y07): the innkeeper Rosa gives the room once; the inn's bed is usable only after it | `agents/innkeeper.json`, `game/host-events.json` row `innkeeper.room` with the action `grant_lodging`, `game/session.json` `innBeacon` | `VoxelSession.GrantLodging` (raises `lodging_granted`), `systems.sleep.lodgingGiven` in the save, the dev aid `--lodging` |
| **The inn and the meadows** (Y04): the `inn` house with the `inn_rooms` stamp (two-block beds), the sites `meadow.north` and `meadow.south` where land is sold | `scene.json` | `World/Generation/` (the scene build), the land rules' eligible regions |
| **Land rules** (Y09): where one may build and where a plot may lie | `land.json` | `Land/LandRules.cs`, `LandRegister.cs` (an `IBuildRules` the simulation asks), `LandValidator.cs`; the section "Land rules" above |
| **The stake and the outline** (Y10): the stake marks the pending plot, the outline is drawn round it | item `stake`, `ui.json` plot lines | `Input/HeldItemUse.cs`, `VoxelSession.Land.cs` (`UseStake`, `SetPendingPlot`), `OverlayMeshes.PlotOutline` in Game; the section "The stake" above |
| **The exchange** (Y11): the mayor gives the stake and sells the plot; coins, plot and camp kit change hands in one step that cannot half happen | `host-events.json` kinds `give_item` and `sell_plot` (`mayor.give_stake`, `mayor.sell_plot`), the villager's agent (`offering_stake`, `offering_plot`), `objectives/my-land.json` | `VoxelSession.SellPlot`, `NpcEffect.PlotMiss`, `GuideSession.LandOffer.cs`; the section "Buying the plot" above |
| **The camp** (Y12): the kit sets up a fire ring, a tent and a bedroll on the owned plot, and can be packed back | `scene.json` stamp `camp` with its anchors, item `camp-kit` | `Land/CampPlan.cs`, `VoxelSession.Camp.cs`, `World/Layout/StampSpec.cs` (the turning); the section "The camp" above |

The checklist `my-land` ("Mi terreno", from play session 2: `stake`, `buy`, `camp`, `fire`) never holds a session back; its steps are events (`item_picked_up`, `plot_bought`, `camp_placed`, `fire_lit` with the detail `camp.fire`), and `stake` counts the bag and one more once the plot is owned (`VoxelSession.HeldForSteps`: the mayor keeps the stake at the purchase, so the step stays done, in the run and after a load), and a load reads `buy`, `camp` and `fire` back from the save and the world (the restore hooks `plot-owned`, `camp-placed`, `camp-fire-lit`). The scripted runs that cover the series are r20 and r30 (the sleep), r40 to r43 (`scripted-runs.md`).

## The craft-anything screen (J01)

`Vocaterra.Game.Core/Items/Creative/` holds the logic. `CreativeCatalogue` lists the item catalogue with each item's Spanish label, English
word and key, folded by `SearchText`; it searches and builds the hover pane (`CreativePane`) from the `RecipeBook`. `CreativeScreen` is the
state (box, matches, scroll, pin). `CreativePanel` is an `IScreen` and takes the typing, the keys and the click. The give is a simulation
command: `CreativePanel.TakeGives` adds `VoxelCommand.Give(item, count)` to the tick's commands with the crafts, and `VoxelSimulation`
applies it only while its `CraftAnything` flag, set from the setting, is on, putting what fits in the bag and raising `ItemGiven`, which the
session logs as a pickup (`WorldEvents.ItemPickedUp`, so pickup objectives count it) but never learns from (D-game-40 item 4). The drawing
is `UI/Creative/CreativeLayer`; `CreativeLayout` holds the numbers (cells, scroll, hit test, a pane column that never overlaps the grid).

## Inventory and equipment

How the bag, the worn gear and everything gear changes fit together, and where each part is extended. Every kind in this section (an item, a slot group, a stat, a damage cause, a temperature term, a cause of wear) is a row of data in
`content/game-v1/game/` or one small class with one registry line; `content/README.md` has the author's recipes ("Adding an item", "Adding a slot group"). The decisions are D-game-35 and `docs/game/inventory-plan.md`.

### Items are data

No code holds a table of items. `game/items.json` has one row per item (`name`, `id`, `stack`, `icon`, `held`, `tags`, and optionally `tool`, `wear`, `stats`, `look`, `capacity`, `durability`); `ItemCatalogue` reads it once into
`GameData.Items`, an `IItemCatalogue` (by id, by name, in catalogue order, the largest bag capacity), and `Inventory` (stack limits), `VoxelSimulation` (a held tool's spec, the worn items), `NounCatalog`, `HostEventTable`, the sessions, the validator and the front-end's icons
take it as a constructor or method argument. The loader refuses a malformed row, a duplicate name or id, an unknown held kind, icon material or colour, a stat outside its rule's range and a field on the wrong kind of item (a `capacity` off a bag, a `durability` on a stack of more than one).
The `ItemId` enum keeps only the members that behaviour refers to (the log, the torch, the berry bush's drop, the bottle that fills, the book that opens, the coin that pays, the stake and the camp kit); the catalogue checks each against the row of the same id and name and stops the
load on a mismatch, and an item that is a row alone (`(ItemId)100`) works everywhere: the bag, a noun, a recipe, a shop row, a save. The draw side takes the row's `icon` key (`BlockAtlasLayout.IconForKey`, a fallback tile for a key without art, reported by `GameDataValidator` when the
front-end passes `BlockAtlasLayout.IconKeys`) and its `held` kind (`HeldItems`). A slot is saved by the item's name; the state digest keeps the numeric id. The three economy items (the coin, the apple, the axe) are ordinary rows: the axe, held, makes a trunk take a quarter of its
gather ticks (`VoxelSimulation.GatherTicksOf`, which the HUD's bar reads too).

### The bag and its containers

`Inventory` is an array of `ItemStack(Item, Count, Wear)` sized to `MaxSlots` (the base and the catalogue's largest `capacity`), so it never grows; `BaseSlots` is `bagSlots` of `equipment.json` (30: the hotbar's 10 and 20 more) and `SlotCount` is the active count. `Slots` and every
operation (add, remove, exchange, set, craft, buy) see only the active slots, and a slot past the count is always empty. A bag is an item with a `capacity` (only one tagged `bag` and worn on the `back` may have one); `Equipment.SyncBag` keeps the active count at the base plus the worn
capacity after every equip, unequip and restore, and reads no group id. `BagCapacityRule` refuses to take a bag off, or swap it for a smaller one, while a slot it would drop holds an item (`EquipResult.BagNotEmpty`; a swap for a bag at least as large is always allowed); a bag that comes off
goes into the slots that stay (`BagFull` when none is free). `VoxelSimulationState.Slots` holds the active slots, and the digest hashes them and states the count once a bag has changed it.

`ISlotContainer` gives the bag (`BagContainer`), the worn equipment (`EquipmentContainer`: the flat slots in `equipment.json` order, its `CanPut` is the equip rules, so a refused put returns the `EquipResult`) and the trash (`TrashContainer`, one slot that keeps its last item) one address
(`ContainerIds`: 0 bag, 1 equipment, 2 trash, and a slot index). `InventoryOps` does the moves over any registered container and the `HeldStack` (the cursor, which is itself a container that remembers where it was picked up): left click (pick up, put down, swap, or merge up to the item's limit),
right click (the larger half; with a stack held, one down on an empty slot or a same-item stack), shift-click (a wearable of the bag goes to the slot an `IQuickTarget` claims for it, the old worn item taking its bag slot; a worn or other container's stack goes to the bag; otherwise hotbar to pack and back,
merging first), sort (the pack, slots 10 up: same-item stacks merged, then catalogue order, then count; the hotbar is left alone) and the trash (a put replaces what was there). Every move runs through a `MoveTransaction`: each put is judged by its container against the state the earlier puts
made, and a refusal undoes the puts made, so a move is all or nothing over any containers. It returns a `MoveResult`: a `MoveReason` (Done 0, NoSuchContainer 1, NoSuchSlot 2, NothingToMove 3, DifferentItem 4, SlotFull 5, NoRoom 6, StackTooLarge 7, SlotRefused 8, NoSuchAction 9; codes are
appended, never renumbered) and, for a worn slot that refused, the `EquipResult`. `ItemStack.CanMergeWith` (same item, same wear) is the one test for two stacks sharing a slot, so a move carries the wear and a new item added to the bag never joins a worn stack.

The held stack, the trash and the containers are simulation state (`VoxelSimulation.Held`, `Trash`, `Containers`, `Moves`). The command `VoxelCommandKind.SlotMove` (A the `MoveAction`: 0 left, 1 right, 2 shift, 3 sort, 4 return the held stack; B the container id; C the slot) is applied in the tick
after the crafts and equips; a refusal raises `SimulationEventKind.MoveRefused` (Detail the reason, Amount the equipment reason, X container, Y slot, Z action), and an item that goes on or off raises `ItemEquipped` or `ItemUnequipped` and rebuilds the stats. The digest adds the held stack and the trash only
when they hold something, so a run that moves things and puts them down has the digest of one that never moved them. `InventoryPanel` queues one command per click for the next tick and `ReturnHeld` when it closes (the stack goes back to its origin slot if empty, else the bag; **a full bag leaves it held**,
and a save returns it first and refuses, like a session not at rest, while it cannot). **To add a container** (a chest): implement `ISlotContainer` (and `IQuickTarget` if shift-click should send items to it), give it a new id and `VoxelSimulation.Containers.Add` it; no move changes
(`TestContainerTests` is the proof).

### Equipment, rules and layers

`game/equipment.json` lists the slot groups (clothing, armour, cosmetic, accessories, off-hand, backpack). `Items/Gear/Equipment` holds one stack of one in each slot; the commands `Equip` (bag slot, group, slot) and `Unequip` (group, slot, bag slot or -1) are applied in the tick beside `Place` and `Craft`
and raise `ItemEquipped`, `ItemUnequipped` or `EquipRefused` (the reason an `EquipResult`). The save writes the worn items by group id, slot name and item name. What may be worn where is `EquipRules.Standard()`: `WearMatchesRule` (the item's `wear` is the slot's), `AcceptsTagRule`, `NoDuplicateRule`,
`BagCapacityRule`; a refusal leaves the bag and the body as they were. A group is a row and code never names one: code reads kinds (`AppearanceRoles.BackWear`, `OffHandWear`, the `capacity` of the worn items), never an id. Death keeps what is worn, the worn bag included; `VoxelSession.LeaveBelongings` asks
`DeathSpec.Keeps(item)` (`needs.json`'s `death.keepInBag`, `stacksOfOne`) and moves only the stackables to the belongings chest, so the kept stacks stay in their own slots.
**To add a slot group:** one row at the end of `equipment.json` (the order is part of the bundle: commands and the digest carry indexes) and items with a matching `wear` and tag; the panel and the avatar pick it up from the data (below). **To add an equip rule:** one `IEquipRule` class and one entry in `EquipRules.Standard`.

### Stats and their consumers

Every stat comes through `Stats/StatPipeline`: each `IStatContributor` adds to a `StatBuilder` and the result is a read-only `StatSheet` (sums and factors by open string key), rebuilt at the end of every tick and when the equipment changes (`VoxelSimulation.Stats`). `EquipmentStats` is the first
contributor: it adds each worn item's `stats`, only in groups whose `statsApply` is true and never for a worn-out item. `Stats/StatRules` holds one `StatRule` per key the code reads (sum or factor, the range one item may give, whole or not), so a key has one rule for both the contributors
(`StatRules.Contribute`) and the readers (`StatRules.Read`), and `EquipmentValidator` refuses a value outside the range. The readers: `warmth` (tenths of a degree) in the temperature (`StatWarmth`); `walkSpeed` (a factor) in `VoxelSession.PrepareTick`, multiplied with the needs', the cold's and the sprint's and clamped in
`WalkSpeed.Permille` (10% to 250%), also with `--needs off`; `hungerDrain` and `thirstDrain` (factors) in `PlayerNeeds.Step`, times the shared `RateFactor`; `maxStamina` (a sum) in `PlayerNeeds.Effects`, added to the ceiling where the stage penalties are taken off it (the HUD's bar scales when it is
above 100); `armour` (a sum) in the damage pipeline; `light` (a sum) in the player light. `PlayerNeeds.Stats` reads the simulation's sheet live, so nothing is stored and no digest moves. **To add a stat key:** put it in an item's `stats`; a reader adds a constant to `StatKeys`, a row to `StatRules`
if it has a range, and calls `Stats.Get(key)`. **To add a contributor** (a meal's buff, a spell): implement `IStatContributor` and register it with `VoxelSimulation.StatPipeline.Add`; the sheet and its readers are not edited (`StatContributorTests`).

### Damage

`DamageCause` is a data id (`drowning`). `IPlayerHealth` is decorated by `Damage/ModifiedHealth`, which runs the `IDamageModifier`s that `game/damage.json` names for the cause, in order (`DamageModifiers` registers them by id; `DamageValidator` refuses an unknown modifier or cause). `ArmourDamageModifier` takes
4% off per point of `armour`, at most 80%, a hit never below 1; `WearDamageModifier` (id `wear`) wears the armour by the points of a hit. The shipped drowning row lists none, so nothing is reduced or worn yet. **To make armour apply to a cause:** add `"armour"` (and `"wear"`) to that cause's `modifiers`.
**To add a cause:** a `DamageCause` constant where it is raised and a row. **To add a modifier:** one class and one line in `DamageModifiers.Standard`.

### Temperature

Core's `Temperature/` makes one number for where the player stands, in whole tenths of a degree Celsius, and reads it against the player's warmth. `PlaceTemperature` sums the `ITemperatureTerm`s it is given and knows none of them. A term reads an `ITemperatureContext`: the moment (`AtmosphereSnapshot`,
the feet's block, the share of covered columns from `OverheadCover`, the `FireRings`) and what the place makes of it, worked out the first time a term asks (`TemperatureContext`): `Exposure` (how far the sky and the day reach: 1000 on the surface, falling to 0 below it), `Biome`, `ClimateTemperature`
(the generator's value at the column and height), `Snows` and `GroundTenths`. The surface and the biome of the column come from `IPlaceInfo` through a one-column cache (`PlaceColumns`).
**The terms are data.** `game/temperature.json` `terms` lists a row per term (its `id` and its own parameters); `TemperatureTermRegistry.Standard` maps each id to a factory that reads its row through `TermParameters` (a missing, out-of-range or unknown parameter is an error), `PlaceTemperature.From(data)`
builds the place, and `TemperatureValidator` reports a bad row by building it. The terms: `climate` (the baseline: the generator's climate temperature through a `ClimateCurve`, plus the biome's offset; underground it is read at the natural surface and eases to the steady `ground.tenths`), `day` (plus or minus
the amplitude by the daylight), `weather` (each channel of the sky times its coefficient, and more where precipitation snows), `shelter` (a roof's bonus in proportion to covered columns) and `fire` (a bonus near a lit ring). The day, the weather and the shelter multiply by `Exposure`, so a cave is the same at
noon and at midnight. **Biomes** adjust by id from the data's `biomes` rows, and no source file names a biome (`NoBiomeIdsInSourceTests`).
`PlayerTemperature` closes a share of the gap to the place's value each tick (`lag.secondsToSettle`, whole-number arithmetic, deterministic), adds the warmth (`IWarmthSource`; the session's source is `StatWarmth`, `NoWarmth` stays for tests), picks the **band** (warmest first: `walkFactor`, `chill`, `heat`,
`thirstFactor`) and says the band's line («Tengo frío.», «Tengo calor.») once per entry into the cold or the heat. The session reads it once a tick in `PrepareTick` (`VoxelSession.Temperature.cs`): the band's walk factor multiplies `WalkPermille` and its thirst factor is set on `PlayerNeeds.ThirstFactor`.
The felt value is saved (`systems.temperature`, `saves.md`) so a load continues as the saved game would, and it is outside the digest; the place's own value and the band's line are derived, never saved. `NeedsHud` shows the snowflake and the line, `VoxelDebugText` the F3 line (the felt value, `-> target` while the lag runs, the warmth, the feeling and band, and every term by name). `--temperature` holds the value for a run.
**To add a term** (a season, a cave's pull): one class implementing `ITemperatureTerm` with a static `From(TermParameters)` (add a member to the interface and `TemperatureContext` only if it needs more of the world), one line in `TemperatureTermRegistry.Standard`, and a row in `terms` and in the schema's
alternatives; `PlaceTemperature` and the other terms are not edited (`TemperatureTermRegistryTests`). **To tune a biome:** its row in `biomes`.

### Light round the player

The `light` stat (a sum, 0 to `PlayerLight.MaxLight` = 16 per item, the world's block light levels; the off-hand's and the accessories' alike) is the only input. The world's lighting is baked by the mesher and nothing there moves with the player, so the player's light is a draw-time term: `VoxelGame` hands the
renderer `game/light.json`, the sheet's sum and the eye (`VoxelRenderer.SetPlayerLight`), `LightFrame` turns them into `PlayerLight` (`PlayerLight.Of`, Core, pure) and two uniforms, and `chunk.frag.glsl` adds the texel times the colour times a falloff times a facing term (0 for a face turned away) to every face within
the reach. One branch on the uniform reach skips the whole term with nothing worn or by day; no chunk is meshed again and nothing is saved or digested. **Dark** is the daylight at the eye times the sky's share there (`PlayerLightGlow.Daylight`), so night and depth are one signal, and the light fades in between
`darkAtDaylight` and `offAtDaylight`. **To tune it:** `game/light.json` (reach = `radiusBase` + `radiusPerPoint` x light, strength capped at `maxStrength`, the colour, the two thresholds). A new light item is an item with `wear` and `stats.light`, and no code. Only the GLSL path draws it (the MonoGame effects
fallback for a context below OpenGL 3.3 has none).

### Durability and repair

The wear lives in the stacks. An item has wear only when its row has `durability: {max, source, rate}`. **What wears it** is an `IWearSource` in `Items/Wearing/`, registered by id in `WearSources.Standard()`: `use` (the tool in the selected hotbar slot, one occurrence per block gathered, `VoxelSimulation.StepGather`),
`time` (every worn item, one occurrence per in-game hour: `StepWear` counts a twenty-fourth of the day cycle's ticks, so it is deterministic, and a sleep wears nothing) and `damage` (every worn item, by the points of a hit, through `WearDamageModifier`). The row names its source, not the group. `ItemWear` applies an
occurrence (each stack the source reaches whose durability names it gains `rate x quantity`, clamped), and the engine tells once when a stack reaches the maximum (`WornOutNotice`). **Worn out** (`ItemDefinition.IsWornOut`) never loses the item: a tool works at bare hands' speed (`VoxelSimulation.ToolOn`), worn
gear contributes no stats (so warmth, armour, light and an accessory's effect stop together), and a bag still holds its slots (`Equipment.CapacityOf` does not read wear, since dropping slots would drop items). `ToolWorn` or `GearWornOut` is raised once; the session logs `tool_worn` and queues the HUD line `wear.toolWorn`
(«Necesito arreglar la herramienta.»). **Repair** is a row of `recipes.json` with `"repairs": true`: it uses its one material at the workbench and sets the most worn stack of the item, in the bag or worn, back to no wear (`ItemWear.Repair`, `CraftingRules.CheckRepair`; the event `ItemRepaired`, the world event
`item_repaired`). `CraftingScreen.Rows` leaves a repair row out while nothing of its item is worn, so a row's place on the panel is not its recipe index (`CraftingPanel.Click` maps one to the other). **The wear bar** (`Items/Wearing/WearBar.Of`: the share left and a green to red colour, none at no wear) is placed by
`UI/Common/WearBarLayout` and drawn by `DrawHelpers.WearBar` under the icon in the hotbar, the off-hand cell, the bag and the equipment cells. **To add a cause of wear:** an `IWearSource` class, one line in `WearSources.Standard`, and rows that name it. `--wear item=n` and `--repair item` are the test aids.

### The panel and the HUD's off-hand cell

The inventory screen is the paper doll on the left and the bag on the right. `EquipmentData.Shape` (`EquipmentShape.Of`, made once) reads the doll's grid from `equipment.json` alone: the groups with a `layer` are the columns in layer order, the body rows are the slot names in first-seen order, each row's noun is
its slots' `label`, a layered group's `heading` heads its column, and the groups with no layer flow into the rows below. **A new group is a row of data and gets its cells with no code edit** (`EquipmentShapeTests`, `InventoryEquipmentLayoutTests`). `InventoryLayout(width, height, slots, needsRows, shape)` is the geometry,
plain numbers, in three sizes, each the first that fits the canvas both ways: **regular** (64 x 80 bag cells, 44 px doll cells, a noun column; about 950 x 700 for 40 slots with the needs' list), **compact** (44 x 56 and 36 px, no noun column, the word on hover) and **tight** (36 x 50 and 30 px; the 533 x 400 canvas). `HeadingText` writes
the bare noun, or a three-letter mark where it does not fit. The hotbar row is set apart; the sort button and the trash cell stand under the bag; `InventoryLayout.Hit` is the hit-test (`InventoryHitKind`: cell, equipment, sort, trash, heading), `InventoryLayer` only draws, and a click is the same `SlotMove` command through
`InventoryPanel`. The stats line (`StatDisplay.Chips`) shows only stats not at their default, as a 7 x 7 icon (`StatIcons`) and a number with the Spanish noun where there is room; the layout reserves rows for every stat the panel can show, so it does not change size when gear is put on (`StatLinePlacer` keeps the chips
inside the panel). **A new stat is a row of `StatDisplay.Defaults` and an icon.** The title is «la bolsa» with the English beside it. The footer shows, in this order, the refusal that just happened (`VoxelSession.MoveNotice`, `MoveRefusalText.KeyFor` from the reason to a locale key; the lines are `hudLines` `refuse.*` of
`game/words.json` with English in the locale), else the hover (`InventoryHover.Of`: the noun with its article from `NounCatalog`, the English until the word is known), else the key hints. The held stack with no pointer is drawn beside its origin cell (`HeldPlacement`). Opening the panel marks the label, worn item and stat nouns read.
**The off-hand cell:** while an item with the off-hand `wear` kind is worn, `HotbarLayer.OffHandBoxFor` is one slot left of the hotbar (or above its left end where there is no room), and the hotbar is drawn exactly as before; it is no hotbar slot (no key, no wheel, the bag's indexes do not move). `NeedsHudLayout.Place(..., offHand)` moves
the needs block clear of it.

### Gear on the avatar

`Items/Gear/AppearanceBuilder.Of(equipment)` turns the worn items into an `Appearance`: one `LookColour` per body part, the sleeve colour, the item on the back and the item in the off-hand. **The layer order is data**: the groups that carry a `layer` are asked from the highest number down (cosmetic 3, armour 2, clothing 1), and for
each part key (`head`, `body`, `legs`, `feet`, `sleeve`, an open word) the first worn item whose `look` covers it gives the colour; the sleeves are the `sleeve` part or, without one, the `body` part. `Equipment.Revision` moves on every change, so the front-end rebuilds only then. `Graphics/Figures/PlayerGear` keeps the `Appearance`
and the figure's parts with the gear on them (`GearFigureParts.Dress`: each covered part is a slightly inflated box over the body in its colour, the head piece two boxes so the face stays bare, the bag a fixed pack box with the backpack flap picture tinted by the bag's `back` look, and the off-hand item extruded from its icon and
carried with the left arm by `FigureMesher.AppendAttached`). Nothing worn gives the figure's own parts and no extra mesh; at most ten boxes are added. In first person `ArmMeshes.Arm(sleeve)` keeps one arm mesh per sleeve colour and `ArmFrame` carries the colour and the off-hand item, which `VoxelRenderer.DrawArm` shows as a mirrored
left arm. The player's own figure has no pack unless a bag is worn (the NPCs keep theirs). **To add a layer:** a group row with a `layer` number above the others and items with a matching tag and `look`. **To make a new part visible:** one row in `GearFigureParts.Shapes` and items whose `look` names the key. **To give a bag its own
shape:** replace the fixed pack box by a lookup on the bag's look or id.

### Where the tests are

`tests/Vocaterra.Game.Core.Tests/Items` (`Containers`, `Gear`, `Wearing`, the bag and the catalogue), `Stats`, `Temperature` and `Damage`; `Save/` for the worn items, the wear and the active bag; `tests/Vocaterra.Game.Tests/UI/Inventory` for the layout at every scale and slot count and `Graphics/Figures` for the avatar.

## Building: the state byte and shaped blocks (the K series)

The design is [the building plan](building-plan.md) (D-game-36).

**The per-cell state byte (K01).** Besides its block id and water level, a cell may hold one state byte. It lives in `VoxelChunk` as a
lazily allocated `byte[4096]` that stays null while every state in the chunk is 0 (like the water levels), so the built scene pays
nothing. It is read with `IVoxelReader.GetState` (0 outside the world and where nothing is stored) and written with
`SetBlock(x, y, z, id, state)`; `SetBlock(x, y, z, id)` writes state 0, so a replaced block never inherits the old block's facing, and
air always holds 0. A state means nothing on its own: the block's id says how to read it (the `BlockState` layouts, K02). A state-only
change is an edit: it bumps the chunk version and `BlockChange` carries `OldState` and `NewState`. The chunk digest takes the state
bytes only when the chunk holds a non-zero state, so the digests and the save's `stateDigest` of every world without states are
unchanged. `ChunkSnapshot` copies the states of its 18-cell neighbourhood (and holds no array while none is set) so the mesher can read
them off the main thread. Saves (format 12) write the states of a changed chunk as run-length `StateRun`s, omitted when there are none.

**Shapes (K02).** `BlockShapes.Of(id, state[, reader, x, y, z])` in `Voxel` is the one pure definition of a block's boxes, in sixteenths
of a block (`ShapeBox`; y reaches 24 only for a fence's or a closed gate's collision). A `VoxelShape` holds `Drawn` (the mesher and the
ray), `Collides` (bodies) and the `FaceCover` of each face worked out from the drawn boxes; the mesher hides a neighbour's face only
behind a `Full` cover. Shapes are cached (the full cube shared, the 16 fence arm shapes, a table by oak id and state), so a call
allocates nothing. The state layouts are in `BlockState` (log axis, stairs, slab, gate, door, trapdoor); horizontal directions are
`Facing` (north is -Z, then clockwise); `BlockState.IsValid` says which states a block may hold. A block with no shape of its own is the
full cube when solid and empty otherwise. The orientation rules are in the doc comment of `BlockShapes`.

**Body collision, steps and the ray (K03).** `VoxelCollider` meets the true shapes: a plain solid cell is one full box; a block with a
shape of its own (`BlockShapes.HasShape`) contributes its `Collides` boxes, in units (a sixteenth is 256). A cell is visited together with
the block below it, so the part of a fence or closed gate above 16/16 is met from the cell above; a `Tall` block still blocks the whole
cell above it, and lava still collides with nothing. `PlayerBody.MoveWithStepUp` lifts a grounded, non-rising body onto the top of the
highest box it would overlap at the target that reaches down to its feet, when that top is at most one block up and the body fits
there: a slab, a stair step and a block climb; a ceiling, a top slab or an upside-down stair never does. `BodyCollision` holds the shared
planning rules that `VoxelGrid` and `SleepWalk.WalkView` call: a cell with any collision box blocks planning, only a full-cube
collision can be stood on, and the cell above a fence or a `Tall` block is blocked (NPCs never use the oak pieces). `BlockRay` keeps its
cell walk and, on a shaped cell, runs an exact-integer slab test against the drawn boxes, walking on when it misses;
`BlockRayHit.{HitX, HitY, HitZ}` are 1/4096-block units within the cell, and `Adjacent` is the cell itself when the face hit lies
inside the cell (the top of a bottom slab) and the neighbour when it is on the cell boundary.

**Items (K05).** The seven oak pieces are data-only rows of `items.json` (ids 123 to 129, no `ItemId` members), crafted at the `mesa`
from `madera`; their icons are UI-only atlas cells drawn by `BlockArtBuilding`.

**Drawing (K04).** `ChunkMesher` gives the stairs, slab, fence, gate, door and trapdoor the kind `Shaped`: each is drawn as the boxes of
its `BlockShapes` shape, every box face cropped from the block's picture to the face's extent (half a face shows half the picture), the
faces two boxes share left out, and a face on the cell's boundary hidden only by a neighbour whose cover toward it is `Full`. A cube's face
against a shaped block is hidden on the same rule, never behind a half block's open side. The log is a cube with an axis: cut ends on the
two faces the axis runs through, the bark turned a quarter on its side faces. The mesher copies the state bytes into its neighbourhood only
when the source holds any (`HasStates`), so a world without them pays nothing; its body rules call `BodyCollision`. `SkyExposure` lets a
closed trapdoor shut out the sky and an open one or a door not. The far view (`FarTileMesher`) draws slabs and stairs as planks, the log as
a trunk, and leaves out the thin pieces. The oak art cells come after every existing atlas cell (none moved; 19 colour rows).
`DeveloperEdits` writes a block and state for developer options only (no land, reach or bag checks); `--showcase building[@x,z]` uses it.

**Placing and taking back (K06).** `VoxelSimulation.Building` places an oak piece as its block with a state worked out from the player's
yaw and the target ray's hit, never from the command (it stays `Place(item, x, y, z)`), so a scripted run is deterministic: a scripted
placement, or a cell not aimed at, takes the click a player would make on the first block next to the cell, the one below first. The yaw's
four exact diagonals belong to the facing clockwise of them. A slab on a slab of its kind becomes a double slab when the click goes to the
open half; a door needs a block a body stands on, or a shaped block whose top is covered in full, and fills two cells; a piece is refused
when its true shape overlaps the player's box. The land rules treat the oak pieces as planks in the valley (refused on protected columns,
the village, the roads and Luna's camp) and allow them anywhere outside the valley in a streamed world; holding the use key on a piece
takes it back on unprotected ground, wider than the planks' owned-land rule, and the bag gets the item. `SaveMigration` and
`VoxelGridDiff` carry each cell's state, so a built house comes back with its facings when a save is applied to another bundle's scene;
a state the block may not hold is written as 0.

**Opening (K07).** `VoxelCommandKind.Toggle` (A, B, C = the cell) opens or closes an oak door, fence gate or trapdoor: it flips only the
open bit, a door both its cells from either half. A gate that opens turns its facing round when the player stands on the side the facing
points to, so it swings away. Refused, with `ToggleRefused` (`ToggleRefusal.OutOfReach`, `WouldTrapPlayer`), when the piece is out of
reach or its new shape would overlap the player's box; no land rule applies (opening is not building). `PieceToggled` drives the
`DoorOpen` and `DoorClose` cues (Kenney wood impacts, CC0; not positional, as no world cue is yet); a refusal is silent. The right click
(`place`) sends it through `LiveVoxelInput.ToggleFor` whatever is held, and places nothing. `BlocksBody` reads the open shape, so walking
and NPC planning follow it; NPCs never toggle.

**Place refusals (K08).** A refused placement says why: `PlaceRefusal` (out of reach, no item in the bag, the item makes no block, cell
occupied, no block next to it, a door needs air above and a block below, overlaps the player) travels on `SimulationEventKind.BuildRefused`;
the land rules' refusal stays `PlaceRefused` with its protection.

**The table (K09).** The `table` item (id 130, data-only, the noun `mesa`) places `BlockId.Table` through `BlockDefinition`'s `PlacedBy` and
`ItemFor`. Its recipe has no station, so the C panel offers it anywhere; any placed table is a workbench. The land rules tell the scene's
tables (`Scene.Template.Of`, the builder's template index) from the player's: the player's come back under the oak rule, the scene's never.

## Needs (N01)

The player's hunger, thirst, sleep, health and stamina (adaptation design section 9, D-game-24). Engine-free, in `Vocaterra.Game.Core`:

- **The data** is `content/game-v1/game/needs.json` (schema `content/schema/needs.schema.json`): per drive its seconds per point, its effort factors and its four
  stages (their effects, the key of their line); health's recovery and warnings; stamina's costs and refill; rest at a lit fire; a night's and a collapse's changes;
  the foods; the death rules. `GameData.Needs` holds it (`NeedsData`) and `GameDataValidator` runs `NeedsValidator` on it (every food an item, every rate positive,
  the stages in order). The stage lines' text is the HUD's (N05); the file holds their keys only.
- **The model** is `Needs/PlayerNeeds`: plain state for the five meters and two timers, with `Step(ticks, activity)`, `Eat`, `Drink`, `Sleep` (a night), `Collapse`, `Die`
  and `Wake`. `StageOf`, `HealthStage` and `Effects()` (stamina's maximum and refill, the walking factor, sprint allowed, health's change, the view effects) are worked out
  from the meters and the data on every call and never stored. No clock and no random numbers: time arrives as ticks.
- **The wiring** is the partial `Session/VoxelSession.Needs.cs`: the session owns the `PlayerNeeds` and steps it on its world tick, once a tick, only while play is active
  (`PlayPauses` is `PlayPause.None`). The game sets `PlayPauses` each frame from what it has open (`VoxelGame.PlayPausesNow`): the conversation and lesson panels, the
  book, the inventory, crafting, a station, the report (F8), a menu, the check battery, and speech being recorded or processed. The world's ticks go on under most of
  these and the stored time counts them all, so the needs count active ticks themselves. The activity of a tick is read from the simulation (a gather tick, the body
  moved, standing still within the rest radius of a lit fire). `need_stage` is raised when a stage changes. What the stages do to the player: N02 below; sleep, the collapse
  and death are N03 and N04's. Sleeping, the prompt, the closing card, the arrow to bed and the waking after a death ask `SleepPlaces` (Y01: `needs.json`'s `sleepPlaces`, Luna's fire `guide.fire` and the inn's bed since Y08, a fire usable while its ring is lit, a bed by its access; `death.wakeAt` names the place the player wakes at), not a scene point.
- **Eating, drinking, sprinting (N02)** are the partial `Session/VoxelSession.Eat.cs`. `EatSelected`/`EatItem` use a food of `needs.json` through `PlayerNeeds.Eat` (the bottle
  comes back empty; at full hunger or thirst the food is kept and the ui line `foodKept` or `drinkKept` is a hint), `DrinkByHand` drinks at the water under the crosshair
  (`AimedAtWater`), and they raise `meal_eaten` (the food's noun) and `water_drunk` (`botella`, or `pozo`, `lago`, the river's noun). The game binds the right click to
  `FoodItemUse` (`WorldInput`) and E at water to `GameCommands.DrinkByHand`, and passes the sprint key (`InputKeys` `sprint`, Left Shift) as `SprintHeld`. Before each tick
  `PrepareTick` sets the simulation's `WalkPermille` (a stage's walk factor, times the data's `sprintSpeedFactor` while the sprint counts: held, moving, allowed by the needs and
  stamina above 0) and `GatherPermille` (the data's `gatherSlowFactor` at zero stamina: gathering slows and never stops); neither is state or in the digest. The tick's activity
  is Sprinting, Gathering (a gathered block; filling the bottle is no labour), Walking, Resting (still within the radius of a lit ring of `FireRings`) or Idle. With the needs
  off the sprint is free and the speed factors are 1.
- **The save** (version 8, the oldest and only one read: the needs', the water's and the sleep places' fields together): the optional `systems` map, with `systems.needs` holding the five meters and the two timers (a save without it starts with full needs) and `systems.sleep` the lodging, the last place slept and the places made in play (Y02). Water adds the player's `air` and the `flow` of the scene diff; the underwater blur is an optional field of the settings. The needs
  are not in the world's digest; a load clamps a value out of range and refuses one that is not a number.
- **Drowning (water-plan H11):** `Breath` reports `OutOfAir` once a second at zero air; `DrowningDamage` takes 10 health through `IPlayerHealth`, which `NeedsHealth` joins to `PlayerNeeds.Hurt`. While the air is gone `PlayerNeeds.RecoveryHeld` stops health's recovery. The session runs the death flow after the damage (`DieIfDead`): the death names `player_drowned` (the `diedDrowned` / `faintedDrowned` line). With the needs off (or while play is paused) the adapter takes nothing, as hunger and thirst take nothing then. The underwater blur level (`Off`, `Low`, `Medium`, `High`) is a setting (row 4 of the F8 panel, `SaveSettings.UnderwaterBlur`, `--underwater-blur` for a run) and is forced off with the view effects. The bubble row (`BreathHudLayout.RaiseAbove`) lifts above the stage line or the needs block where they would overlap.
- **Test aids:** `--needs off` freezes the needs (every scripted run passes it), `--set-need <need> <value>` sets one at launch.

## Spoken input, the worker thread and the models folder (P5)

A turn is either typed (the line is the transcript, the core's scripted recognizer) or spoken (a 16 kHz clip decoded by Vosk). Both go through
the same `NpcService` turn, and each turn records how it arrived (`GuideTurn.Input`) so that word progress applies the credit of that kind
(`CreditRules`: typed input half, spoken full, D-game-6; `--typed-credit full` switches typed back to full).

- **One worker thread owns the recognizer.** `TurnWorker` (in `Vocaterra.Game.Core`, no engine type) is the only thread that loads the Vosk model
  (`VoskWordRecognizer`, one instance), decodes with it, runs the guide's evaluations and disposes it, as the core's thread rules require
  (API document section 8: Vosk is not safe for concurrent calls and must not be disposed while a call may run). The pipeline is built with
  `RunRecognizersConcurrently = false`, so Vosk is never called from a pool thread. The game thread never calls the recognizer or the guide.
- **Submit, then apply.** The frame calls `GuideSession.SubmitTyped / SubmitClip / SubmitWav / SubmitSpeak` between ticks and goes on. Every
  input of the evaluation is fixed at that moment: the stored time, the simulation's state digest, a copy of the inventory and a copy of the
  blocks around the player (`WorldFacts.Snapshot`), so the worker never reads a world that keeps changing and a turn does not depend on when
  the worker gets to it. `GuideSession.Collect` (called at the start of each frame through `TurnPump`) takes the finished turns in submission
  order and applies them on the game thread: the arrow, the review question, the word counts and the panel. The panel shows "Thinking…"
  while a turn is out and "Listening…" while the key is held. A scripted (`--screenshot`) run freezes the world while a turn is out, so its
  ticks and output do not depend on how fast the worker is.
- **The double evaluation recognizes once** (CR-017). The guide evaluates a line twice (the first finds the verdict, the words and the host
  events; the facts and skills they give go into the second, whose result is the one kept). For a spoken line the first evaluation is
  `UtterancePipeline.Trace` with Vosk, whose `PipelineTrace.Asr` is kept; the second is `TypedUtteranceEvaluator.EvaluateRecognized`, the core's
  scripted recognizer over that `AsrResult` with the real clip (so the replay record names the audio), so both verdicts see the same transcript,
  hypotheses and confidence and the clip is decoded once.
- **Free talk adds a second, open decode (V31, core M80).** `SpokenUtteranceEvaluator` holds two pipelines. The second has
  `OpenRecognitionFallback` on and is used only for a turn that is free talk (`GuideScene.PromptOverride` null and not `Review`) at one of
  `SpokenUtteranceEvaluator.FreeTalkPrompts` (baker.open, smith.open, farmer.open, fisher.open, shopkeeper.need, shopkeeper.offer, guide.offer; the mayor's and the
  guide's open prompts decode once anyway). When the constrained decode's reading is not taken, the core decodes the clip again freely and keeps that
  reading if it is taken and its weakest word is at least the core's floor (`OpenPassWordFloor`, 0.5; the game adds no floor of its own). `LineReading` then
  reads `UtteranceAnalysis.OtherPass` the way it reads the first recognition (the vocative out, the greeting's rest) when the chosen reading is not taken, and
  holds a free recognition it re-reads to the same floor. A line so heard is understood and answered as the typed line is («Te entiendo…» off the prompt), is
  `GuideTurn.HeardOpen`, and is credited as typed (`GuideTurn.CreditKind`, half; the phrase use carries it) though `Input` stays `Spoken`. Lesson steps (a
  `PromptOverride`), reviews, the mic check and the check battery decode once, as before. `TimedRecognizer` sums the decodes of a turn
  (`SpeechEngine.BeginTurn`, `RecognizeCount`); `TurnTimings.Decodes` shows the count, the session log's turn record has `heard_open` and (above one)
  `decodes`, and a `VoiceEvent` of kind `HeardOpen` marks the line. A scripted (clockless) run keeps its timings at 0.0 ms.
- **Vosk runs single-best.** With the pipeline's default of five n-best hypotheses `AsrResult.Confidence` is a softmax over near-identical
  hypotheses and measured 0.34 to 0.66 for clean, correct speech, under the verdict's communicated threshold of 0.6 (CR-022). The spoken
  pipeline asks for one hypothesis (`SpokenUtteranceEvaluator.SingleBest`), the result's confidence is then 1.0, and the turn line shows the mean
  of Vosk's per-word confidences instead (`GuideTurn.Confidence`). The intent stage decides whether the words were understood.
- **Loading screen.** The bundle loads before the window opens (about 0.6 s). The worker then warms up the guide with a typed evaluation, loads
  Vosk (about 0.25 s) and runs one spoken evaluation of half a second of silence, while the window shows "Cargando la voz…" and the world does
  not step and reads no key. Kokoro is not loaded at start: it loads an engine for every line it speaks (about 1.5 to 2.5 s), so it is only
  used for the scripted `--speak` lines, through the core's `CachedSynthesizer` over a directory cache (`~/.cache/vocaterra/tts`).
- **The models folder.** `VOCATERRA_MODELS_DIR` names a folder with `vosk-model-small-es-0.42` and `kokoro-multi-lang-v1_0` (fetched outside the
  repository with the core's `scripts/fetch-models.sh`, never committed). The core's `ModelStore` reads `manifest.json` from that folder, and
  the fetch script does not copy it there (CR-019), so `SpeechEngine` falls back to `VOCATERRA_MODELS_MANIFEST` and then to the core's
  `models/manifest.json` found above the executable. With no folder, no model or no manifest the game says so in English ("Speech off...") and typing
  works as before; the model tests are skipped with the reason.
- **Native libraries.** `libvosk.so` is copied by Vosk's `build/Vosk.targets`, which NuGet imports only into a project that references `Vosk`
  directly, so the executable and the test projects that run the recognizer name `Vosk` 0.3.38 (the core's own version, Apache-2.0) in
  `Directory.Packages.props`. The same projects name `Microsoft.ML.OnnxRuntime` 1.31.0 with `ExcludeAssets="native"` because its
  `libonnxruntime.so` would overwrite sherpa-onnx's in the same folder and Kokoro would fail to load (CR-021); the game uses the core's fake
  embeddings, so it never needs that copy.
- **Push-to-talk and the microphone** (the device in `src/Vocaterra.Game/Sound/`, the session in Core's `Input/ListenSession`). MonoGame's `Microphone` (OpenAL capture) records at the device's own rate
  (44.1 kHz mono on the development machine) and `AudioClips.Prepare` converts to 16 kHz, trims the silence at both ends and cuts at 8 seconds.
  Hold **V** or **Space** while the dialogue is open (S7: **Tab** now opens the text box), or hold **V** with the crosshair on an NPC to open it and listen; letting go sends the clip. No PortAudio was
  needed. MonoGame 3.8.6 only fills the buffer `GetData` reads while something subscribes to `BufferReady`, so `MicrophoneCapture` subscribes an
  empty handler. With no microphone the panel says "No microphone: type your answer." and the keyboard keeps working.
- **Speech UX (S7).** The uncertainty rule (`UncertaintyRule`, D-game-9) works on the per-word confidences the core already returns in
  `AsrResult.Words` (the result's own confidence is 1.0 for the single-best decode, CR-022), leaving out `[unk]`; a line the core understood on words
  under the threshold is held back by `NpcService` before phase 2, so nothing moves in the conversation, the learner model or the world. A turn the player
  cancels is rolled back on the worker (`NpcService.Checkpoint` and `Rollback`) and its outcome dropped by `GuideSession.Collect`. The NPC prompts at the stall
  and the guide's offer are Constrained in the bundle: `UtterancePipeline.Analyze` builds the Vosk grammar from the prompt's answer set, so the game only
  evaluates on the prompt. The expected phrase of the panel's heard-versus-expected line and the labels of the offered choices come from `game/phrases.json`
  (`PhraseSheet`), the machine-readable copy of `content/PHRASES.md` that a test holds row by row.
- **Scripted speech for demos and tests.** `--wav <file>` feeds a 16-bit PCM WAV (any rate), `--speak "<text>"` synthesizes the line with
  Kokoro speaker 28 (`ef_dora`), converts 24 kHz to 16 kHz and recognizes it, and `--listen <seconds>` records the real microphone; all are
  ordered script steps like `--say`, and the turn line prints the transcript, the confidence and the stage timings.

## Where the rules are checked

- `tests/Vocaterra.Host.Tests` runs the two demo utterances through the host's evaluation path on `content/game-v1`, checks the bundle hash in
  the manifest against the loader's, and checks that the conversation carries its counts and learner from one utterance to the next. It
  checks that a count at `int.MaxValue` stays there, and that the prompt's line is written under its header (`PromptReportTests`).
- `tests/Vocaterra.Game.Core.Tests` runs the guide's turns on a fixed seed and a fixed stored time with the scripted recognizer (the verdict, the
  guide's state, the host event, the target tile and the world line; an unaccented line; the repair path; determinism), `WorldFacts` on the
  route, the guide's content in the bundle, the layering rules of `Vocaterra.Game.Core` (no clock, no `System.Random`, no engine type, no package),
  the audio handling (`AudioClips`), the turn worker (order, fixed inputs, the snapshot), and the model tests: Kokoro speaks a line, Vosk
  recognizes it once, the guide answers it like the typed line. Those are skipped with a reason when `VOCATERRA_MODELS_DIR` is unset or a model
  is missing.
- `tests/Vocaterra.Game.Tests` runs what needs Game's types without a GPU: the meshers, the layouts, the device input, the session log and the
  `Component/` tests; its `ArchitectureRulesTests` keep `System.Random` and `Guid` out, the wall clock in `WallClock.cs` and the `Stopwatch` in
  `FrameClock.cs`.
- The core's own suites (fuzzing, goldens, replay) test the core; the game's tests cover only what the game does with it.
- Continuous integration is `.github/workflows/ci.yml` (`build-and-test` without the speech models, and `languagetool`; `docs/game/building-and-testing.md`, "Continuous integration").
