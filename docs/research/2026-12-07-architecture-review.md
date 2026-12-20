# General architectural review of Vocaterra (2026-12-07)

Asked for by the owner on `main` at `0ecd58ac` (2026-12-07): a general, repository-wide architectural review identifying Critical and High issues across overall code structure, assembly/module boundaries, `Vocaterra.Game.Core`, `Vocaterra.Game` (rendering, OpenGL interop, streaming/LOD, UI), `Vocaterra.Nlp` and `Vocaterra.Nlp.Es`, `Vocaterra.Host`, `content/game-v1`, build/packaging/CI, and `docs/` governance. It builds on — without duplicating — the two narrower prior reviews: [the 2026-11-16 codebase review](2026-11-16-codebase-review.md) (`feature/biomes` world/LOD/rendering slice) and [the 2026-12-04 NLP architecture review](2026-12-04-nlp-architecture-review.md) (`Vocaterra.Nlp` / `Vocaterra.Nlp.Es` internals).

Every finding below was verified directly against `main` at `0ecd58ac`. Section 7 records the owner's architectural decisions confirmed on 2026-12-07 and updated on 2026-12-08, and Section 8 preserves the OpenGL 4.5/4.6 Core migration analysis as parked reference.

> **Status update (2026-12-08, `main` at `f29f036f`):** Since `0ecd58ac`, **C2** (182 MiB WAV RAM pinning) was **resolved** in PR #99 (M112, `24b4d88d`), **H2**'s active runtime bugs and pipeline/linter drift were **resolved** in PR #98 (`94a4e77d`, `feature/nlp-tightening`), and **H1** was **partially addressed** in PR #91 (`f29f036f`, `feature/content-layers` — `IBundleSource`/`LayoutSource` seam and `-p:VocaterraLexiconSeed` merged; physical layer split CL12–CL18 parked). On **2026-12-08**, the owner also revised **Decision 1 (Rendering)**: **keep MonoGame**, retire only the duplicate MonoGame chunk/far-terrain fallback so Silk.NET OpenGL is the single terrain backend, and park Section 8's wholesale migration off MonoGame.

---

## 1. Executive Summary & Architectural Verdict

**Repository scale at `0ecd58ac`:**

- **Production code (`src/`):** 5 projects, **1,268 `.cs` files / ~173.9k LOC** (`Vocaterra.Game.Core` 93.0k, `Vocaterra.Game` 46.1k, `Vocaterra.Nlp` 26.8k, `Vocaterra.Nlp.Es` 7.0k, `Vocaterra.Host` 0.9k).
- **Tools (`tools/`):** 5 C# tools (**8.6k LOC**) + 1 Python `.docx` patcher (`tools/adaptation-design/`).
- **Tests (`tests/`):** 9 test projects (**~190.1k LOC**).
- **Content & Docs:** `content/game-v1` is **2,185 files / 188.04 MiB** (96.85% pre-rendered WAV audio); `docs/` is **179 files / ~59 MB** (4.1 MB Markdown + ~55 MB binary `.docx`/`.odt`/PNGs); `.claude/briefs/` has **431 git-tracked files** despite being gitignored.

### Strengths Worth Preserving

- **Determinism discipline & pure world generation:** Integer-based terrain, noise, biome, and climate generation under `Vocaterra.Game.Core/World` is pure and thoroughly tested; core replay and determinism primitives (`SeededRng`, `CanonicalJson`, `DeterministicHash`) are sound.
- **Data-driven vertical subsystems:** Recent systems (`Atmosphere`, `Temperature`, `Items`, `Stats`, `Damage`, `Equipment`, `World/Options`) show strong data-driven extensibility backed by JSON Schemas and guard tests (`NoWeatherKindIdsInSourceTests`, `NoBiomeIdsInSourceTests`, `NoOreIdsInSourceTests`).
- **Enforced NLP internal DAG & strong test culture:** `Vocaterra.Nlp` enforces its 11-folder internal layering via `LayeringTests`, supported by ~190k LOC of unit, golden, contract, and CsCheck fuzz tests.

### Overall Verdict: High Structural Strain Across Four Seams

Rapid growth (~373k total LOC) across ~15 feature series without structural refactoring had accumulated **5 Critical** and **7 High** architectural issues at `0ecd58ac` (**4 Critical** and **7 High** remain open or partial at `f29f036f`) across four seams:

1. **Packaging & Licensing Architecture:** `Vocaterra.Nlp` directly bundles ~1.18 GB of native ML/ASR/TTS runtimes (including statically linked **GPL-3.0 `espeak-ng`**) inside an Apache-2.0 library, forcing 6-project DLL-collision hacks. *(The companion memory issue — `ContentLoader` pinning 182.12 MiB of unused `speech/*.wav` files in RAM — was resolved in PR #99 / M112.)*
2. **Monolithic Collapse & God Classes in Game Core:** `Vocaterra.Game.Core` (93k LOC) has **no internal layering tests**; **29 of 33 top-level folders form a single cyclic Strongly Connected Component (SCC)**, anchored by a **6,010-LOC `VoxelSession : GuideSession` partial-class hierarchy** (30 files, 65 fields).
3. **Runtime Reliability, Concurrency & UI/Rendering Fragility:** Real concurrency races in `TurnWorker`/`NpcService`, GPU texture and world-graph memory leaks across Title ↔ World transitions, silent worker-thread exception swallowing, unprotected dual-backend Silk.NET OpenGL state sharing, and split immediate-mode UI layout math causing a **verified live unclickable-button bug** in `StationLayer`.
4. **Documentation & Governance Breakdown:** Authoritative agent and developer docs (`README.md`, `CLAUDE.md`, `.claude/agents/orchestrator.md`, `docs/game/architecture.md`, `docs/process/code-guidelines.md`) directly contradict each other and the codebase; the active specification is trapped inside a **32.3 MB binary `.docx`**; and structural Spanish leaks plus the disambiguation decision from the 2026-12-04 NLP review remain open on `main` (runtime bugs were fixed in PR #98).

```mermaid
flowchart TD
    subgraph ACTUAL["Current Dependency & Coupling Reality (f29f036f)"]
        Game["Vocaterra.Game (46k LOC)<br/>MonoGame 3.8.6 + Silk.NET GL + Vosk/ORT/Sherpa hacks"]
        Host["Vocaterra.Host (1k LOC)<br/>CLI + CI Validator + Grammar Extractor"]
        WP["Vocaterra.WorldPreview (3.4k LOC)<br/>Read-only PNG heightmap tool"]
        GCore["Vocaterra.Game.Core (93k LOC)<br/>29/33 folders in 1 cycle + 6k-LOC Session"]
        NlpEs["Vocaterra.Nlp.Es (7k LOC)<br/>Embeds content/game-v1/lexicon/seed.json (default)"]
        Nlp["Vocaterra.Nlp (27k LOC)<br/>Apache-2.0 engine + Vosk + OnnxRuntime +<br/>sherpa-onnx (GPL-3.0 espeak-ng)"]
        Bundle[("content/game-v1 (188 MiB)<br/>Core NLP + Game Data + 182 MiB WAVs<br/>(WAVs stream-hashed since M112)")]
    end

    Game --> GCore
    Host --> GCore
    Host --> Nlp
    WP --> GCore
    GCore --> Nlp
    GCore --> NlpEs
    NlpEs --> Nlp
    NlpEs -.->|compile-time embed| Bundle
    GCore -.->|loads bundle| Bundle
    Nlp -.->|tests/goldens/fuzz| Bundle
```

---

## 2. Severity-Ranked Summary Matrix

| ID | Severity | Status (2026-12-08) | Area | Finding |
| --- | --- | --- | --- | --- |
| **C1** | **CRITICAL** | **Open** | Build / Licensing / NLP | `Vocaterra.Nlp` directly bundles ~1.18 GB of native ML runtimes including GPL-3.0 `espeak-ng`, forcing 6-project DLL-collision hacks |
| **C2** | **CRITICAL** | **Resolved** (PR #99 / M112) | Content / Memory | `ContentLoader` eagerly read, hashed, and permanently pinned **182.12 MiB** of unused `speech/*.wav` files in RAM |
| **C3** | **CRITICAL** | **Open** | Game Core Structure | `Vocaterra.Game.Core` (93k LOC) has 29/33 folders in a single cycle (SCC) and a 6,010-LOC `VoxelSession : GuideSession` monolith |
| **C4** | **CRITICAL** | **Open** | Concurrency / Lifecycle | `TurnWorker`/`NpcService` thread-safety races, GPU/world-graph memory leaks on Title ↔ World reload, and silent worker exception swallowing |
| **C5** | **CRITICAL** | **Open** | Docs & Governance | Contradictory onboarding/agent rules, factually wrong entry docs, nonexistent files cited, and active spec trapped in a 32.3 MB `.docx` |
| **H1** | **HIGH** | **Partial** (PR #91 seam merged; split parked) | Core/Game Boundary | R02 single-bundle coupling (`content/game-v1`) breaks core independence (`Vocaterra.Nlp.Es` default compile dep, 45% identity churn, 238 manifest commits) |
| **H2** | **HIGH** | **Partial** (PR #98 fixed runtime bugs) | NLP Core | Structural Spanish leaks in `Vocaterra.Nlp` and disambiguation strategy from the 2026-12-04 NLP review remain open (active runtime bugs fixed in PR #98) |
| **H3** | **HIGH** | **Implemented on `fix/gl-terrain`** | Rendering / GL | Dual MonoGame + Silk.NET GLSL terrain backend with feature/order divergence, ~52 `glGet*`/frame, missing `try/finally`, 3× VRAM atlas duplication |
| **H4** | **HIGH** | **Open** | UI Architecture | Split immediate-mode layout/hit-test architecture causes a **live unclickable-button bug** (`StationLayer` vs `StationHitAt`) and render-phase state mutation |
| **H5** | **HIGH** | **Open** | Persistence / Scaling | Zero save-schema migration (`v14` only), 47-param `SaveDocument`, `SaveGame.Sleep` full-diff/double-hash hack, per-turn full-world `StateDigest` |
| **H6** | **HIGH** | **Open** | CI & Architecture Guards | Linux-x64-only CI, 61 model/GL tests permanently skipped, un-isolated NLP timing tests, partial license scan, 49-LOC frontend guard with dead code |
| **H7** | **HIGH** | **Open** | Docs Structure / Git | Severe living-doc bloat (`architecture.md` 116 KB, `decisions.md` corrupted), 11 fragmented series plans (600 KB), stale handovers, 55+ MB binary/ignored git bloat |

---

## 3. Critical Findings

### C1. `Vocaterra.Nlp` Directly Bundles Heavy Native ML Runtimes (~1.18 GB) Including GPL-3.0 `espeak-ng`

- **Where:** [`src/Vocaterra.Nlp/Vocaterra.Nlp.csproj`](../../src/Vocaterra.Nlp/Vocaterra.Nlp.csproj) (lines 11–15), [`Directory.Build.props`](../../Directory.Build.props) (lines 54–72), [`src/Vocaterra.Game/Vocaterra.Game.csproj`](../../src/Vocaterra.Game/Vocaterra.Game.csproj) (lines 21–49), [`tests/Vocaterra.Nlp.Tests/NativeOnnxRuntimes.cs`](../../tests/Vocaterra.Nlp.Tests/NativeOnnxRuntimes.cs) (lines 13–30), [`models/manifest.json`](../../models/manifest.json).
- **Evidence & Impact:**
  - Only **5 of 231 files** in `src/Vocaterra.Nlp` use native ML/speech packages (`VoskWordRecognizer`, `SherpaOnnxOfflineRecognizer`, `KokoroSynthesizer`, `OnnxEmbeddingModel`, `Wav2Vec2PhonemeRecognizer`), yet the core engine assembly directly references `Vosk` (105 MB), `org.k2fsa.sherpa.onnx` + 9 RID runtimes (678.5 MB), and `Microsoft.ML.OnnxRuntime` (395.8 MB) — **~1.18 GB total**.
  - **GPL-3.0 contamination:** `Vocaterra.Nlp` is packed (`IsPackable=true`) under `Apache-2.0`, yet `libsherpa-onnx-c-api.so` statically links GPL-3.0 `espeak-ng` (confirmed via binary symbols), and `models/manifest.json` still lists **355** `espeak-ng-data/*` entries ([ADR 0007](../nlp/adr/0007-kokoro-phonemizer-licensing.md)'s gate is not enforced in `scripts/license-scan.sh`).
  - **Systemic DLL-collision workarounds (CR-021):** Because `sherpa-onnx` and `Microsoft.ML.OnnxRuntime` ship conflicting `libonnxruntime.so` binaries, **6 projects** carry fragile MSBuild hacks (`ExcludeAssets="native"`, direct `Vosk` re-references, Linux-x64-only `VocaterraPlaytestWithoutSherpaNatives` publish strip target, and a Linux-only `[ModuleInitializer]` `DllImportResolver` in `NativeOnnxRuntimes.cs`).
  - Pure-text consumers (`Vocaterra.Nlp.ContentBuilder`, `Vocaterra.Nlp.Cli`, `Vocaterra.Host`, `Vocaterra.Game.Core`, and even the read-only PNG map tool `Vocaterra.WorldPreview`) inherit all three native graphs.
- **Fix:** Extract the 5 native adapters into optional adapter assemblies (`Vocaterra.Nlp.Asr.Vosk`, `Vocaterra.Nlp.Onnx`, `Vocaterra.Nlp.SherpaOnnx`), keeping `Vocaterra.Nlp` 100% pure managed Apache-2.0, and enforce binary/model GPL checks in `scripts/license-scan.sh`.

### C2. [RESOLVED] `ContentLoader` Eagerly Reads, SHA-256 Hashes, and Permanently Pins 182.12 MiB of Unused Speech WAVs in RAM

- **Status (2026-12-08):** **Resolved in PR #99 (M112, commit `24b4d88d`).** `ContentLoader` now stream-hashes binary host files (`StreamedHostFiles`) without retaining them in `ContentBundle._hostFiles`, reading them on demand from the bundle source instead of pinning 182+ MiB in RAM.
- **Where (original finding):** [`src/Vocaterra.Nlp/Content/ContentLoader.cs`](../../src/Vocaterra.Nlp/Content/ContentLoader.cs) (lines 96–120), [`src/Vocaterra.Nlp/Content/ContentBundle.cs`](../../src/Vocaterra.Nlp/Content/ContentBundle.cs), [`src/Vocaterra.Game.Core/Sound/NpcVoice.cs`](../../src/Vocaterra.Game.Core/Sound/NpcVoice.cs) (lines 59–63), [`tests/Vocaterra.Nlp.Tests/Content/GeneratedLexiconTests.cs`](../../tests/Vocaterra.Nlp.Tests/Content/GeneratedLexiconTests.cs).
- **Original Evidence & Impact:** `content/game-v1/manifest.json` tracked 2,185 files = 188.04 MiB, of which 2,016 `speech/*.wav` files accounted for 182.12 MiB (96.85%). `BundleFiles` read all bytes up front and `HostFiles()` pinned all 2,016 WAVs in `ContentBundle._hostFiles` permanently even though zero callers read WAVs through `TryReadHostFile`.

### C3. `Vocaterra.Game.Core` Monolithic Collapse: 29 of 33 Folders in One Cycle + 6,010-LOC Session God-Hierarchy

- **Where:** [`src/Vocaterra.Game.Core/`](../../src/Vocaterra.Game.Core/) (755 files, 92,969 LOC), [`src/Vocaterra.Game.Core/Session/VoxelSession.cs`](../../src/Vocaterra.Game.Core/Session/VoxelSession.cs) (line 34), [`src/Vocaterra.Game.Core/Session/GuideSession.cs`](../../src/Vocaterra.Game.Core/Session/GuideSession.cs), [`src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs`](../../src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs) (line 195), [`src/Vocaterra.Game.Core/Content/GameData.cs`](../../src/Vocaterra.Game.Core/Content/GameData.cs) (lines 51–80), [`src/Vocaterra.Game.Core/Content/GameDataValidator.cs`](../../src/Vocaterra.Game.Core/Content/GameDataValidator.cs).
- **Evidence & Impact:**
  - **Zero internal layering enforcement:** Unlike `Vocaterra.Nlp`, `Vocaterra.Game.Core` has no folder-dependency tests. Static namespace analysis shows **29 of 33 top-level folders form one Strongly Connected Component (SCC)** with **39 bidirectional 2-cycles** (only `Mathematics`, `Menu`, `Reporting`, and `Title` stay outside the cycle). Even low-level `Voxel` leaks upward into `World`, `Simulation`, `Items`, and `Physics`.
  - **Root causes:** (1) UI screen/panel models (`InventoryPanel`, `CraftingPanel`, `CreativePanel`, `BookScreen`, `DialogueScreen`, `MicCheckScreen`, `NeedsHud`) live inside domain folders and pull `Session`/`Simulation`/`Screens`/`Scripted` downward; (2) domain services (`NpcService.Save.cs`, `LessonRunner.cs`, `LearnerRecord.cs`) directly depend on `Save`; (3) `GameData` (29 constructor parameters, 33 properties) forces tools like `Vocaterra.WorldPreview` to load and validate Spanish NLP, lessons, NPCs, recipes, and locales just to draw a heightmap.
  - **Severe God-Class / Partial-Class Sprawl:**
    - `VoxelSession : GuideSession` spans **6,010 LOC across 30 partial files** (18 `VoxelSession*.cs` + 12 `GuideSession*.cs`), **65 fields, 124 properties, 325 methods**. `VoxelSession` is the **only subclass** of `abstract class GuideSession` in the repo, making the inheritance hierarchy and ~20 `virtual`/`abstract` hooks pure ceremony.
    - Other monoliths: `VoxelSimulation` (1,900 LOC / 9 partials), `LessonRunner` (1,627 LOC; takes `GuideSession` directly in its ctor), `NpcService` (1,501 LOC / 3 partials), `GameDataValidator` (1,456 LOC), `SceneBuilder` (1,441 LOC), `TitleScreen` (1,037 LOC).
  - `Vocaterra.Game.Core` directly references `Vocaterra.Nlp.Es` ([`GameLanguages.cs`](../../src/Vocaterra.Game.Core/Session/GameLanguages.cs), line 14) instead of accepting injected `ILanguagePack` instances from the composition root.
- **Fix:** Add `Vocaterra.Game.Core` internal `LayeringTests` immediately to stop new cycles; then split along natural boundaries — `Vocaterra.World` (pure integer `Mathematics`/`Voxel`/`World`, zero NLP deps), `Vocaterra.Game.Simulation`, `Vocaterra.Game.Language` (`Vocaterra.Nlp` abstractions only), `Vocaterra.Game.UI.Models` (extract `*Screen`/`*Panel`/`*Hud`), and `Vocaterra.Game.Persistence` — and flatten `VoxelSession : GuideSession` into composed collaborators (`TalkCoordinator`, `LandSystem`, `CampSystem`, `SurvivalSystem`, `SleepSystem`).

### C4. Active Concurrency, Lifecycle & Resource-Leak Hazards

- **Where:** [`src/Vocaterra.Game.Core/Session/TurnWorker.cs`](../../src/Vocaterra.Game.Core/Session/TurnWorker.cs) (lines 247–260, 352–436), [`src/Vocaterra.Game.Core/Npc/NpcService.cs`](../../src/Vocaterra.Game.Core/Npc/NpcService.cs) (lines 196–230), [`src/Vocaterra.Game/UI/Common/FontProvider.cs`](../../src/Vocaterra.Game/UI/Common/FontProvider.cs) (lines 22–91), [`src/Vocaterra.Game/Diagnostics/CrashHandler.cs`](../../src/Vocaterra.Game/Diagnostics/CrashHandler.cs) (lines 29–55), [`src/Vocaterra.Game/Sound/MicrophoneCapture.cs`](../../src/Vocaterra.Game/Sound/MicrophoneCapture.cs) (line 27), [`src/Vocaterra.Game/VoxelGame.cs`](../../src/Vocaterra.Game/VoxelGame.cs) (lines 505–662), [`src/Vocaterra.Game/Graphics/World/ChunkMeshPipeline.cs`](../../src/Vocaterra.Game/Graphics/World/ChunkMeshPipeline.cs) (line 215), [`src/Vocaterra.Game/Streaming/JobPool.cs`](../../src/Vocaterra.Game/Streaming/JobPool.cs) (lines 137–146), [`src/Vocaterra.Game/Streaming/FileLodPersistence.cs`](../../src/Vocaterra.Game/Streaming/FileLodPersistence.cs) (lines 98–133, 626–643), [`src/Vocaterra.Game/Graphics/Far/FarView.cs`](../../src/Vocaterra.Game/Graphics/Far/FarView.cs) (lines 454–456, 796–799).
- **Evidence & Impact:**
  1. **`TurnWorker` / `NpcService` thread-safety bugs:**
     - `NpcService` mutates unsynchronized state (`Agent.Visits/Unproductive/Helped/Offered/Uncertain`, `_facts`, shared `_typed` evaluator) under a convention ("do not touch `_npcs` while `PendingTurns > 0`").
     - **`ReloadSpeech()` breaks that invariant** (`TurnWorker.cs:247–260, 352–373`): enqueues `default` without incrementing `_submitted`, so while the worker runs `_guide.AttachSpeech` + `_guide.WarmUpSpeech()`, `PendingTurns == 0` and `CanSave == true`, permitting concurrent main-thread mutations. The same race exists during startup `LoadModels()` before `IsReady`.
     - **Uncaught exceptions permanently wedge the session** (`TurnWorker.cs:375–402, 544, 606`): only an 8-type catch allow-list exists; any other exception (`FormatException`, `JsonException`, `NullReferenceException`, etc.) terminates `Run()` without enqueuing an outcome or pulsing `_gate`, leaving `Pending > 0` forever (`CanSave` permanently `false`).
     - `GuideSession.EndTalk()` ([`GuideSession.Talk.cs`](../../src/Vocaterra.Game.Core/Session/GuideSession.Talk.cs), lines 466–483) clears `_handOver` but not `_handOverDue`, so a later `Collect()` can remove inventory items outside an open conversation.
  2. **GPU & World-Graph Leaks on Title ↔ World Reload:**
     - `FontProvider` is **not `IDisposable`** (`FontProvider.cs:22–91`); every world load creates a fresh `FontProvider` (`VoxelGame.cs:620`) owning `FontStashSharp.FontSystem` GPU glyph atlases that are never disposed.
     - `CrashHandler` has **no `Detach()`** (`CrashHandler.cs:51–55`); returning to the title screen retains the entire closed world graph (`VoxelSession`, `VoxelGrid`, `SaveService`, etc.) in memory, and a title-screen crash invokes `LastChanceSave()` against a disposed world.
     - `MicrophoneCapture.TryOpen()` appends a new `BufferReady` handler to static `Microphone.Default` on every world load without unsubscribing, and `VoxelGame.Unload()` never stops active capture.
     - `Window.TextInput += OnTextInput` happens in the ctor (`VoxelGame.cs:505`) while `-=` is only in `Unload()`, leaking `VoxelGame` if `Load()` throws; and `SaveAndExit()`/`SaveAndMainMenu()` double-saves because `Unload()` immediately runs a second `DrainForSave()` + `_saves.Write()` (`VoxelGame.cs:658–662`).
  3. **Silent Worker Exception Swallowing & Streaming/LOD Hazards:**
     - `ChunkMeshPipeline.Failure` is **never read anywhere**; `JobPool.Failure` is **never read during gameplay**; `FarView` catches and silently discards worker exceptions (`FarView.cs:796–799, 942–945`) while permanently blacklisting tiles.
     - `FileLodPersistence` has an unbounded `_queue`/`_unwritten`, performs synchronous disk I/O (`File.Exists`/`FileStream`/`ReadExactly`) **inside global `lock (_headers)`** (`lines 98–133`), never disposes `_swap` (`ReaderWriterLockSlim`), and on shutdown timeout leaves `_writer` running concurrently with a newly reopened world on the same `.lodr` files.
     - `FarView.DropAll` discards `_done` entries without calling `FarTileMesh.Release()`, leaking `ArrayPool` buffers on quality/shader toggles; non-volatile `_epoch`/`_disposed` writes and unlocked 16-byte `_warmedFor` tuple reads create cross-thread data races.
- **Fix:** Establish a single serialized ownership boundary for `NpcService`, track reload/warmup in busy state, catch all non-fatal worker exceptions in `TurnWorker.Run`; make `FontProvider` `IDisposable`, add `CrashHandler.Detach()`, fix `MicrophoneCapture`/`TextInput`/double-save; poll and log/surface `JobPool.Failure` and `ChunkMeshPipeline.Failure`; move disk I/O out of `FileLodPersistence`'s lock and bound the write queue.

### C5. Broken Documentation Governance, Direct Contradictions & 32.3 MB Binary Active Specification

- **Where:** [`README.md`](../../README.md) (lines 9, 40), [`CLAUDE.md`](../../CLAUDE.md) (lines 28–52), [`.claude/agents/orchestrator.md`](../../.claude/agents/orchestrator.md) (lines 34–152), [`docs/game/architecture.md`](../game/architecture.md) (lines 28–71, 351–630), [`docs/process/code-guidelines.md`](../process/code-guidelines.md), [`docs/process/documentation.md`](../process/documentation.md) (lines 21–52), [`docs/process/milestone-briefs.md`](../process/milestone-briefs.md) (lines 43–100), [`docs/README.md`](../README.md) (line 76).
- **Evidence & Impact:**
  - **Direct governance contradictions in agent control files:**
    - `CLAUDE.md:28` requires updating handovers *"after every gate, launch and owner decision"*, while `orchestrator.md:64–65, 127–128` and [`docs/handovers/README.md`](../handovers/README.md) (lines 4–5) forbid updating on every launch/gate (session end / pause / PR only).
    - `orchestrator.md:59–60` mandates updating milestone status in *one* place, contradicted by `orchestrator.md:34, 151–152`, `documentation.md:28`, and [`docs/nlp/implementation-plan.md`](../nlp/implementation-plan.md) (line 7, which also contradicts the ban on subagents editing implementation plans).
    - `milestone-briefs.md:100` claims fuzzing never runs in the gate or agent runs, contradicted by lines `26, 48, 52` of the same file and `CLAUDE.md:50`.
    - `orchestrator.md:117`, `docs/nlp/architecture.md:93`, `docs/game/architecture.md:717`, and `building-and-testing.md:66, 95` describe a single `build-and-test` CI job, whereas [`.github/workflows/ci.yml`](../../.github/workflows/ci.yml) runs **6 parallel jobs**.
  - **Factually wrong entry-point & architecture docs:**
    - `README.md:9` names retired nonexistent projects (`Vocaterra.Simulation`, `Vocaterra.MonoGame`), contradicting its own line 41; [`docs/game/implementation-plan.md`](../game/implementation-plan.md) (lines 773–777) still runs `src/Vocaterra.MonoGame` in Definition of Done commands.
    - `docs/game/architecture.md:28–29` claims `Vocaterra.Host` uses NuGet packages with *"no project references to the core"*, contradicting its own line 5 and `Vocaterra.Host.csproj`; lines `351, 543, 630` cite save versions 8 and 12 (actual: `14`); `CLAUDE.md:46` cites nonexistent `save-v10.json`.
    - Four root/architecture docs (`README.md:40`, `CLAUDE.md:37`, `architecture.md:73`, `implementation-plan.md:30`) assert a root `nuget.config` exists — **no `nuget.config` exists in the repo**.
    - `docs/process/code-guidelines.md` mandates `*.Unit.Tests` / `*.Component.Tests` splits (0% adoption) and `Given_When_Then` naming for all tests (35.7% adoption).
  - **Active specification trapped in a 32.3 MB binary `.docx`:** `docs/README.md:76` declares [`Vocaterra_Adaptation_Design_Document.docx`](../game/design/sources/Vocaterra_Adaptation_Design_Document.docx) (30.83 MiB, 15 embedded images) to be *"Word only; current specification"*, making it opaque to `git diff`, PR review, `MarkdownLinkTests`, and agents, while [`docs/game/specification.md`](../game/specification.md) (14 lines) still describes only the October 2026 3-NPC prototype.
- **Fix:** Reconcile `CLAUDE.md`, `orchestrator.md`, `documentation.md`, `milestone-briefs.md`, and `README.md` into one non-contradictory rule set; remove dead references (`Vocaterra.Simulation`, `Vocaterra.MonoGame`, `nuget.config`, `save-v10.json`, Godot); rewrite or archive `code-guidelines.md`; and migrate the active specification into versioned Markdown under `docs/game/design/` (confirmed by owner, Section 7).

---

## 4. High Findings

### H1. [PARTIAL] R02 Single-Bundle Coupling (`content/game-v1`) Breaks Core Independence

- **Where:** [`src/Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj`](../../src/Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj) (lines 30–34), [`tests/Vocaterra.Nlp.Golden.Tests/Data/identity/baseline.jsonl`](../../tests/Vocaterra.Nlp.Golden.Tests/Data/identity/baseline.jsonl), [`content/game-v1/manifest.json`](../../content/game-v1/manifest.json).
- **Evidence:** `Vocaterra.Nlp.Es.csproj:31` still defaults `VocaterraLexiconSeed` to `../../content/game-v1/lexicon/seed.json` at compile time (now overridable via `-p:VocaterraLexiconSeed=<path>`), preventing a standalone Spanish pack build without an override. **45% (41 of 91)** of commits touching the NLP `identity/baseline.jsonl` are game/lesson edits; **35** NLP test files hardcode game prompt/agent IDs (`villager-open`, `lesson-*`, `baker-*`); `manifest.json` (311 KB) and `provenance.json` (522 KB) churn on every game/lesson edit.
- **Status / Fix (2026-12-08):** **Partially addressed in PR #91 (`feature/content-layers`, merged at `f29f036f`)**, which introduced the `IBundleSource`/`LayoutSource` seam ([ADR 0013](../nlp/adr/0013-bundle-source-and-layout.md)), `<owner>.<name>` naming, and the `-p:VocaterraLexiconSeed` property. However, the physical file split (CL12–CL18, CL22) was intentionally parked to keep PR #91 scoped, so `content/game-v1` remains one physical tree and core tests still couple to game content until the physical split and `seed.json` relocation into `src/Vocaterra.Nlp.Es/Data/` are resumed.

### H2. [PARTIAL] Unresolved NLP Core Structural Leaks & Disambiguation Strategy (Runtime Bugs Fixed in PR #98)

- **Where:** [2026-12-04 NLP architecture review](2026-12-04-nlp-architecture-review.md), [`src/Vocaterra.Nlp/Language/Analysis/ReadingResolver.cs`](../../src/Vocaterra.Nlp/Language/Analysis/ReadingResolver.cs) (line 623), [`src/Vocaterra.Nlp/Language/Analysis/IAnalysisRules.cs`](../../src/Vocaterra.Nlp/Language/Analysis/IAnalysisRules.cs) (lines 20–188).
- **Status / Evidence (2026-12-08):**
  - **Resolved in PR #98 (`94a4e77d`, `feature/nlp-tightening`):** Passes 1–2 fixed all active runtime bugs and linter/pipeline drift flagged in the Dec 4 review — complete `WordClasses.Clitics` (`se/os/la/los/las`), `ApplyActions` insertion offset, active-`AnswerSet` `CanonicalOf` lookup, open-ASR fallback on answer-only prompts, unified `NormalizationOptions.Analysis` across pipeline/grader/linter, `AnswerAlignment`/`AnswerCorrections` parity, `AccentRestoration` reuse, clause-scoped `CheckTense`, opt-in `AnalysisTrace`, and `ResolvedWord.InQuestion` replacing `LessonRunner`'s string scanner.
  - **Still open on `main`:** Structural Spanish leaks inside `Vocaterra.Nlp` (`IAnalysisRules`'s 26+ Spanish-specific predicates, `ReadingResolver.cs:623` `"y" or "e" or "o" or "u"`, `ErrorTags.SerEstar`, `DefaultLanguage = "es"`, `PackageTags` `"spanish"`) and the disambiguation architecture decision (Dec 4 **D**), which remains tracked inside [2026-12-04-nlp-architecture-review.md](2026-12-04-nlp-architecture-review.md) until agreed (Section 7).

### H3. Fragile Dual Rendering Architecture & Unprotected MonoGame/Silk.NET GL State Sharing

> **Branch update (2026-12-20).** `fix/gl-terrain` implements Decision 1. [Terrain rendering](../game/architecture.md) now uses one GL 3.3 program and one GL atlas for nearby and distant terrain. MonoGame retains its atlas for figures, the held arm and icons. Both terrain scopes restore state on exceptions. State queries remain at the boundaries with MonoGame. The evidence below describes the original review commit.

- **Where:** [`src/Vocaterra.Game/Graphics/Gl/GlChunkPass.cs`](../../src/Vocaterra.Game/Graphics/Gl/GlChunkPass.cs) (lines 174–598), [`src/Vocaterra.Game/Graphics/Gl/GlStateSaver.cs`](../../src/Vocaterra.Game/Graphics/Gl/GlStateSaver.cs) (lines 72–111), [`src/Vocaterra.Game/Graphics/Gl/GlLoader.cs`](../../src/Vocaterra.Game/Graphics/Gl/GlLoader.cs) (lines 14–62), [`src/Vocaterra.Game/Graphics/World/VoxelRenderer.Draw.cs`](../../src/Vocaterra.Game/Graphics/World/VoxelRenderer.Draw.cs) (lines 148–437), [`src/Vocaterra.Game/Graphics/World/VoxelRenderer.Meshing.cs`](../../src/Vocaterra.Game/Graphics/World/VoxelRenderer.Meshing.cs) (lines 602–676), [`src/Vocaterra.Game/Graphics/Far/FarTerrainRenderer.cs`](../../src/Vocaterra.Game/Graphics/Far/FarTerrainRenderer.cs) (lines 180–326).
- **Evidence:** Two full chunk/far-terrain rendering backends (MonoGame `BasicEffect`/`AlphaTestEffect` vs. raw Silk.NET GLSL 330) coexist across `ChunkGpu` (11 GPU buffer fields per chunk), `FarTile`, `VoxelRenderer.Draw`, and `FarTerrainRenderer` — with divergent features and **divergent render order** (`DrawChunksGl` draws figures *before* opaque chunks; `DrawChunksEffects` draws them *after*). `GlStateSaver` issues ~52 synchronous `glGet*`/`glIsEnabled` calls/frame across two scopes with **no `try`/`finally`** protection; `TryAddFarTextures` (`GlChunkPass.cs:534–539`) checks cumulative `ClearedErrors` and returns `false` *after* mutating `_farAtlas`/`_noise`; `Texture2D.GetData()` duplicates the block atlas **3× in VRAM** and water/noise textures **2×**; `GlLoader.TryLoad` runs 3× when `--stream-stats` is on; and per-chunk draws re-bind `VertexAttribPointer` 3–4× on a single shared VAO.
- **Fix (updated 2026-12-08):** **Keep MonoGame** (windowing, input, audio, 2D UI, sky/figures/overlays) and **retire the legacy MonoGame `BasicEffect`/`AlphaTestEffect` chunk & far-terrain fallback** so `Silk.NET.OpenGL` (`GlChunkPass`) is the single terrain rendering backend. Harden the MonoGame ↔ Silk.NET GL interop (`try/finally` around `GlStateSaver`, fix `TryAddFarTextures`, share one `GL` instance, upload terrain textures directly to GL where MonoGame `SpriteBatch` doesn't need them to remove redundant VRAM copies, cache uniforms, and reduce per-chunk VAO/attrib churn). Wholesale replacement of MonoGame (Section 8) is parked.

### H4. Immediate-Mode UI Coupling Causing a Verified Live Hit-Test Bug & Render-Phase State Mutation

- **Where:** [`src/Vocaterra.Game/VoxelGame.Input.cs`](../../src/Vocaterra.Game/VoxelGame.Input.cs) (lines 56–60), [`src/Vocaterra.Game/UI/Station/StationLayer.cs`](../../src/Vocaterra.Game/UI/Station/StationLayer.cs) (line 39), [`src/Vocaterra.Game/UI/Book/BookLayer.cs`](../../src/Vocaterra.Game/UI/Book/BookLayer.cs) (lines 100–135), [`src/Vocaterra.Game/UI/Common/FrameView.cs`](../../src/Vocaterra.Game/UI/Common/FrameView.cs) (lines 29–184), [`src/Vocaterra.Game/UI/Common/UiTransform.cs`](../../src/Vocaterra.Game/UI/Common/UiTransform.cs) (lines 10–45), [`src/Vocaterra.Game/VoxelGame.cs`](../../src/Vocaterra.Game/VoxelGame.cs) (lines 210–586).
- **Evidence:**
  - **Verified live bug:** `StationLayer.Draw()` (`StationLayer.cs:39`) constructs `StationLayout` with `model.Offer is not null, model.Offer?.GuidedFirst ?? true`, whereas `VoxelGame.StationHitAt()` (`VoxelGame.Input.cs:59`) **omits both parameters**. When an offer is visible, `OfferGuided`/`OfferOneClick` remain `0×0` (completely unclickable by mouse) and `Middle` shifts by **28 px**, misaligning fixture/target clicks.
  - **Render-phase state mutation:** `BookLayer.Draw()` (`BookLayer.cs:100–101, 135`) mutates `view.Book` (`OpenAtNext`, `ClampTo`, `SetRightButtons`), violating `FrameView`'s read-only contract.
  - **Structural friction:** `UiTransform` uses global mutable static `ScaleX`/`ScaleY` read implicitly by `FontProvider.Get()`; `FrameView` is a 47-property mutable bag shared across 32–33 layers; `VoxelGame` (1,874 LOC / 98 fields, 377-line constructor) wires dozens of raw `Func<int,int,...>` delegates across 82 UI files (11,896 LOC).
- **Fix:** Immediately fix `VoxelGame.StationHitAt()` with a parity test; architecturally compute each screen's immutable layout snapshot once per frame (shared by input hit-testing and drawing), pass explicit `UiTransform` context instead of static globals, and stop mutating state during `Draw()`.

### H5. Brittle Save Format (`v14` Zero-Migration), Heavyweight `SaveGame.Sleep`, and Scaling `StateDigest` Cost

- **Where:** [`src/Vocaterra.Game.Core/Save/SaveGame.cs`](../../src/Vocaterra.Game.Core/Save/SaveGame.cs) (lines 68–71, 401–429), [`src/Vocaterra.Game.Core/Save/SaveDocument.cs`](../../src/Vocaterra.Game.Core/Save/SaveDocument.cs) (lines 71–326), [`src/Vocaterra.Game.Core/Save/SaveMigration.cs`](../../src/Vocaterra.Game.Core/Save/SaveMigration.cs) (line 174), [`src/Vocaterra.Game.Core/World/WorldStateDigest.cs`](../../src/Vocaterra.Game.Core/World/WorldStateDigest.cs) (lines 19–44).
- **Evidence:** `CurrentVersion = OldestReadableVersion = 14` (zero backward-compatible migration; versions 10–13 were all breaking), yet `SaveDocument` is a **47-parameter positional record** carrying obsolete fields (`BookGranted` hardcoded `true`, `KeyWordsTaught` alongside `KeyWordsTaughtBy`) plus an unrelated 31-parameter `SaveSettings` record (moved to `SettingsFile` in Q01). `SaveMigration.cs:174` hardcodes a placeable-block whitelist (`Planks`, `Torch`, `Table`, `IsOakPiece`). `SaveGame.Sleep()` captures a full `SaveDocument` (full `VoxelGridDiff` RLE + double SHA-256) and calls `RestoreParts` on the live session just to reset transient state. `WorldStateDigest.Compute` re-hashes every changed chunk on the game thread on every `OpenTalk`, turn submission, and `HostTurn`.
- **Fix:** Separate `SaveSettings` from `SaveDocument`, adopt versioned DTO sections with real upcasters before public playtests, derive placeable migration rules from `BlockDefinition`, replace `SaveGame.Sleep()` with an explicit transient reset, and cache per-chunk digests keyed by chunk version.

### H6. CI & Architecture-Guard Blind Spots

- **Where:** [`.github/workflows/ci.yml`](../../.github/workflows/ci.yml), [`scripts/license-scan.sh`](../../scripts/license-scan.sh), [`tests/Vocaterra.Game.Tests/Architecture/ArchitectureRulesTests.cs`](../../tests/Vocaterra.Game.Tests/Architecture/ArchitectureRulesTests.cs) (lines 13–48), [`tests/Vocaterra.Game.Core.Tests/Architecture/ArchitectureRulesTests.cs`](../../tests/Vocaterra.Game.Core.Tests/Architecture/ArchitectureRulesTests.cs).
- **Evidence:**
  - **Linux-x64-only CI:** All 6 jobs run solely on `ubuntu-latest`; Windows determinism, native-library layouts, and RID trimming are untested in CI.
  - **61 model/GL tests permanently skipped in CI:** 55 model-gated tests (`[ModelFact]`, `[VoskModelFact]`, etc.) and 6 `[GlFact]` shader tests never run in CI — none of the 5 native adapters or GLSL shaders is exercised.
  - **Un-isolated NLP timing tests in CI:** `test-nlp-and-fuzz` (`ci.yml:107`) runs `Vocaterra.Nlp.Tests` with `Category!=Benchmark` only, executing `Category=Timing` tests concurrently with parallel suites (diverging from `test-game-core-world`, `test-game-core-app`, `scripts/test.sh`, and `merge-gate.sh`).
  - **Incomplete license scan:** `ci.yml:60–66` skips 5 solution projects (`WorldPreview`, `Game.Tests`, `Host.Tests`, `WorldPreview.Tests`, `World.Tests`) and checks NuGet metadata only (passing `sherpa-onnx` despite bundled GPL-3.0 `espeak-ng`).
  - **Weak frontend architecture guard:** `Vocaterra.Game.Tests/Architecture/ArchitectureRulesTests.cs` is 49 LOC (2 tests), declares a dead unused `EngineNamespaces` field (`line 13`), allows `Environment.TickCount64` (`FileLodPersistence.cs:232`), allows direct `Vocaterra.Nlp.*` imports in `Vocaterra.Game`, and puts zero containment on `unsafe`, P/Invoke, or `Silk.NET.OpenGL`.
- **Fix:** Isolate NLP `Category=Timing` in CI, scan `Vocaterra.sln` in `license-scan.sh` with GPL binary/data checks, add a Windows determinism check and headless Mesa GL test job, and strengthen both `Game.Core` and `Game` architecture guards.

### H7. Living-Doc Bloat, 11 Fragmented Series Plans, Stale Handovers & 55+ MB Binary/Ignored Git Bloat

- **Where:** [`docs/game/architecture.md`](../game/architecture.md) (116 KB), [`docs/game/implementation-plan.md`](../game/implementation-plan.md) (lines 780–949, 167 KB), [`docs/game/decisions.md`](../game/decisions.md) (135 KB), [`docs/open-items.md`](../open-items.md), [`docs/handovers/`](../handovers/README.md), [`docs/game/screenshots/`](../game/screenshots/), `.claude/briefs/`.
- **Evidence:**
  - `docs/game/architecture.md` (116 KB, single-line paragraphs up to 3 KB) duplicates [`src/Vocaterra.Game.Core/README.md`](../../src/Vocaterra.Game.Core/README.md) (122.8 KB) and [`src/Vocaterra.Game/README.md`](../../src/Vocaterra.Game/README.md) (69.6 KB); `docs/game/implementation-plan.md` has ~170 orphaned V21–V30 findings lines stuck past `## 6. Definition of done`; `docs/game/decisions.md` omits `D-game-26` and `D-game-28` from its top summary table, strands `## Already decided` mid-file at line 1129, and embeds a 34 KB chat-log in `D-game-34`; `docs/open-items.md` hasn't been synced since PR #66 (2026-11-15) and lists 6 already-merged PRs/series as open.
  - **11 parallel `docs/game/*-plan.md` files (600 KB / 6,005 lines):** Completed series plans remain permanently in `docs/game/` with stale "in progress / planned" headers and heavily overlapping ownership (`activities-plan` cannibalized by `inventory-plan` and `settlement-plan`; `biomes-plan` overlapping `inventory-plan` and `settlement-plan`).
  - **All open handovers are stale:** All 4 handovers at the top of `docs/handovers/` refer to already-merged PRs (#59, #72, #82, #96), and `2026-12-04-2338-lessons.md` contradicts itself on lines 5 vs. 7–9.
  - **55+ MB of binary/ephemeral git bloat:** `docs/` is 93% binary by size (33.6 MB `.docx`/`.odt` + 22 MB of 27 PNGs in `docs/game/screenshots/`, 21 of which are unreferenced); 431 files (3.14 MB) in gitignored `.claude/briefs/` remain tracked in git.
  - **Missing index entries:** `docs/README.md` omits `docs/process/milestone-briefs.md`; `docs/research/README.md` omits `2026-11-19-lod-transitions-review.md` and has stray bullets below the table; `docs/archive/README.md` omits both archived findings files (574 KB).
- **Fix:** Split `docs/game/architecture.md` into focused per-subsystem docs (and trim duplicated `src/*/README.md`); archive completed series plans into `docs/archive/game/plans/`; repair `decisions.md`, `implementation-plan.md`, `open-items.md`, and handovers; remove unreferenced milestone PNGs and `git rm --cached` `.claude/briefs/`; expand `MarkdownLinkTests` into a `DocsGovernanceTests` suite checking indices, kebab-case, and banned retired names.

---

## 5. Notable Medium Findings (Condensed)

- **`Vocaterra.Host` 4-role bloat & duplicated turn orchestration:** [`src/Vocaterra.Host/Program.cs`](../../src/Vocaterra.Host/Program.cs) acts simultaneously as a typed CLI runner (overlapping `Vocaterra.Nlp.Cli` while duplicating `NpcService` turn logic in [`ConversationSession.cs`](../../src/Vocaterra.Host/ConversationSession.cs), lines 116–181), CI `--validate-content` runner, and Markdown/JSON `--grammar-strings` extractor ([`GrammarStringsExtractor.cs`](../../src/Vocaterra.Host/GrammarStringsExtractor.cs)), while pulling in all 93k LOC of `Game.Core` + native ML packages.
- **`Vocaterra.sln` & `Directory.Build.props` hygiene:** [`Vocaterra.sln`](../../Vocaterra.sln) (lines 299–303) mis-nests all 3 NLP tools (`ContentBuilder`, `Bench`, `Cli`) under the `tests` solution folder. `Vocaterra.Game.Core.csproj:7` and `Vocaterra.Game.csproj:8` unconditionally set `<GenerateDocumentationFile>true</GenerateDocumentationFile>`, defeating `-p:VocaterraFastBuild=true`. `Directory.Build.props:94` RID trimming activates only on Linux x64.
- **Hardcoded Spanish & content assumptions in `Game.Core`:** Spanish-only regex in [`EquipmentValidator.cs`](../../src/Vocaterra.Game.Core/Items/Gear/EquipmentValidator.cs) (line 131), hardcoded `¿`/`?` and English auxiliaries in [`BookVerbLabels.cs`](../../src/Vocaterra.Game.Core/Language/Book/BookVerbLabels.cs) (lines 21–143), Spanish-named sign blocks in [`SceneBuilder.cs`](../../src/Vocaterra.Game.Core/World/Generation/SceneBuilder.cs) (lines 608–624), hardcoded `FreeTalkPrompts` in [`SpokenUtteranceEvaluator.cs`](../../src/Vocaterra.Game.Core/Language/Speech/SpokenUtteranceEvaluator.cs) (lines 43–46), and hardcoded NPC/phrase/event switches in [`NpcService.cs`](../../src/Vocaterra.Game.Core/Npc/NpcService.cs) (lines 125–158) & [`NpcHostEvents.cs`](../../src/Vocaterra.Game.Core/Npc/NpcHostEvents.cs) (lines 405–664).
- **Per-frame GC & dual bounded/streamed branching:** `ChunkMesher.Build` allocates 5 `MeshBuffer`s + `.ToArray()` per chunk; `DialoguePanel.DrawLines` re-wraps all dialogue history with LINQ on every draw frame; `FarView.Assemble` allocates lists every frame; `grid.IsStreamed`/`_streaming is null` branches across 25+ sites in 10+ files; `LaunchOptions*.cs` has grown to 2,284 LOC mixing production flags with test-harness scripting flags.
- **Tooling duplication:** 5–6 hand-rolled CLI parsers across `tools/` and `Host`; `Vocaterra.Nlp.ContentBuilder` hardcodes `SpanishContent.Load` in 7 places (breaking ADR 0011 multi-language packing); `scripts/content.sh refresh` still spawns 7 processes instead of using `gate-check`; `tools/adaptation-design/` is a commit-pinned one-off `.docx` patcher sitting alongside active C# tools.

---

## 6. Prioritized Remediation Roadmap

### Phase 1 — Immediate Safety, Correctness & Legal Hygiene (1–2 Weeks)

1. **Fix live bugs & concurrency/leak hazards (C4, H3, H4):**
   - Fix `VoxelGame.StationHitAt` (H4), `TurnWorker` reload/warmup busy tracking & catch-all exception handling, `EndTalk()` `_handOverDue`, `FontProvider` disposal, `CrashHandler.Detach()`, `MicrophoneCapture` unsubscribe, double-save on exit, `FileLodPersistence`/`JobPool.Failure`/`ChunkMeshPipeline.Failure`, and `GlStateSaver` `try/finally` + `TryAddFarTextures`.
   - ~~Land Dec 4 recommendation **F** (I10 runtime bugs: `ApplyActions`, `CanonicalOf`, `WordClasses.Clitics`, normalization/linter/identity parity).~~ *(Done in PR #98, `94a4e77d`.)*
2. ~~**Stop 182 MiB WAV RAM pinning (C2):** Exclude `speech/*.wav` from `ContentBundle._hostFiles` (stream-hash during validation instead of holding 182 MiB in RAM).~~ *(Done in PR #99 / M112, `24b4d88d`.)*
3. **Extract native ML adapters out of `Vocaterra.Nlp` (C1):** Split the 5 native adapter files into optional adapter assemblies; delete the 6-project `ExcludeAssets="native"` / `NativeOnnxRuntimes.cs` hacks; add GPL binary & `espeak-ng-data` checks to `scripts/license-scan.sh` and scan `Vocaterra.sln`.
4. **Fix CI & solution nits (H6, M):** Isolate NLP `Category=Timing` in `ci.yml`, fix `Vocaterra.sln` tool nesting, remove unconditional `GenerateDocumentationFile` in `Game`/`Game.Core` csprojs.

### Phase 2 — Structural Decoupling & Governance Reset (2–4 Weeks)

5. **Reconcile documentation & governance (C5, H7):**
   - Align `CLAUDE.md`, `orchestrator.md`, `documentation.md`, `milestone-briefs.md`, and `README.md`; remove Godot references (`D-game-1`, `open-items.md`, architecture/plan docs); archive stale handovers and completed series plans; repair `decisions.md`, `implementation-plan.md`, and `open-items.md`; untrack `.claude/briefs/` and remove unreferenced PNGs; migrate the active `.docx` spec to Markdown.
   - Add automated `DocsGovernanceTests` (indices, banned retired identifiers, kebab-case, no tracked `.claude/briefs/`).
6. **Break the `Vocaterra.Game.Core` monolith (C3):**
   - Add `Vocaterra.Game.Core` internal `LayeringTests` immediately to stop new cycles.
   - Extract `Vocaterra.World` (pure integer `Mathematics`/`Voxel`/`World`, zero NLP deps — decoupling `WorldPreview`), move `*Screen`/`*Panel`/`*Hud` out of domain folders, inject `ILanguagePack` at entrypoints instead of referencing `Vocaterra.Nlp.Es` in `Game.Core`, and decompose `VoxelSession : GuideSession` (6,010 LOC) into cohesive services.
7. **Consolidate terrain rendering onto one backend while keeping MonoGame (H3):** Retire the legacy MonoGame `BasicEffect`/`AlphaTestEffect` chunk & far-terrain fallback and keep `Silk.NET.OpenGL` (`GlChunkPass`) as the single terrain renderer inside MonoGame (cleaning up `ChunkGpu`/atlas duplication, per-chunk VAO churn, and GL state interop).

### Phase 3 — Medium-Term Architectural Evolvability

8. **Save & UI convergence (H4, H5):** Single-pass immutable screen layout snapshots (shared by draw and hit-test); real versioned `SaveDocument` migrations, incremental chunk digests, and an explicit `Sleep` transient reset.
9. **NLP Core & content boundary evolution (H1, H2):** Resume physical content-layer separation (CL12–CL18, `seed.json` move) when ready; handle remaining Spanish core leaks and disambiguation strategy under the [2026-12-04 NLP architecture review](2026-12-04-nlp-architecture-review.md) track once owner decisions are agreed.
10. ~~**OpenGL 4.5/4.6 Core migration off MonoGame (Section 8):**~~ **Parked (2026-12-08).** MonoGame is retained; revisit Section 8 only if future rendering work requires OpenGL 4.5/4.6 Core features unavailable under MonoGame's GL context.

---

## 7. Confirmed Owner Architectural Decisions (2026-12-07, updated 2026-12-08)

1. **Target platforms & rendering backend (D-game-1 + H3, updated 2026-12-08):** **Linux + Windows desktop** are the two main target platforms for now; **Godot is dropped** (remove from all docs, `D-game-1`, and `open-items.md`). **Keep MonoGame** for the application shell, windowing, input, audio, and 2D UI (`SpriteBatch` / `FontStashSharp.MonoGame`), while consolidating terrain rendering onto **one backend**:
   - Retire MonoGame's legacy `BasicEffect`/`AlphaTestEffect` chunk & far-terrain fallback and keep the existing `Silk.NET.OpenGL` (`GlChunkPass`) path as the single terrain backend, hardened for clean MonoGame interop (`try/finally`, single `GL` instance, reduced VRAM duplication and state churn).
   - **Wholesale migration off MonoGame to pure Silk.NET (`Silk.NET.SDL` + `Silk.NET.OpenAL` + custom 2D batcher) is parked** (Section 8 kept as future reference only).
2. **NLP disambiguation strategy (Dec 4 D + H2):** Remains tracked inside [2026-12-04-nlp-architecture-review.md](2026-12-04-nlp-architecture-review.md) until agreed; concrete runtime bugs (Dec 4 **F**) landed in PR #98 (`94a4e77d`).
3. **Active specification format (C5):** **Markdown is the source of truth.** Migrate the active specification out of `docs/game/design/sources/Vocaterra_Adaptation_Design_Document.docx` (32.3 MB) into versioned Markdown under `docs/game/design/`.
4. **Core/Game content split (H1 / R02, updated 2026-12-08):** PR #91 (`feature/content-layers`) merged at `f29f036f` with the `IBundleSource`/`LayoutSource` seam (ADR 0013) and `-p:VocaterraLexiconSeed` override; physical file splitting (CL12–CL18, CL22) is parked. `C2`'s 182 MiB `speech/*.wav` RAM retention was resolved separately in PR #99 (M112, `24b4d88d`).

---

## 8. Rendering Backend Analysis & OpenGL 4.5/4.6 Core Migration Scope *(Parked Reference)*

> **Status (2026-12-08): Parked / Reference Only.** The owner decided to **keep MonoGame** and consolidate only terrain rendering onto the existing `Silk.NET.OpenGL` path (retiring MonoGame's `BasicEffect`/`AlphaTestEffect` chunk & far-terrain fallback). The analysis below is preserved in case Vocaterra later needs OpenGL 4.5/4.6 Core features (compute shaders, SSBOs, MDI, DSA) that MonoGame's GL context cannot provide.

### Why MonoGame 3.8.6 (`DesktopGL` or `DesktopGL4`) Does Not Reach OpenGL 4.6 Core

- Vocaterra currently pins `MonoGame.Framework.DesktopGL` `3.8.6` ([`Directory.Packages.props`](../../Directory.Packages.props), line 35) — the classic managed OpenGL backend (compatibility profile; NVIDIA returns 4.6 compatibility, while Mesa/Intel/AMD drivers vary).
- MonoGame 3.8.6's new native `DesktopGL4` backend targets **OpenGL 4.1** (Apple's ceiling, with fallback to 3.1), which still lacks **OpenGL 4.3+** voxel features: compute shaders, SSBOs, `glMultiDrawElementsIndirect` (4.3), persistent mapped buffers `glBufferStorage` (4.4), Direct State Access (DSA) and `glClipControl` reversed-Z depth (4.5), and core `glMultiDrawElementsIndirectCount` (4.6).
- Keeping `Silk.NET.OpenGL` injected inside MonoGame's context also perpetuates `GlStateSaver` overhead (~52 `glGet*`/frame) and 2×–3× texture VRAM duplication.
- **Target baseline recommendation:** Request **OpenGL 4.5 Core** as the guaranteed baseline (supported across modern Linux/Windows NVIDIA, AMD `radeonsi`, Intel `iris`, *and* headless Mesa `llvmpipe` software rendering in GitHub Actions CI) with optional **OpenGL 4.6** features (`glMultiDrawElementsIndirectCount`, core anisotropy) enabled via `GlInfo`.

### Measured Migration Footprint (Medium Scope — ~5–6 Milestones for Platform Swap)

Because `Vocaterra.Game.Core` isolates ~93k LOC of engine-free logic and `Graphics/Gl/` already renders chunks and far terrain via `Silk.NET.OpenGL`, **~300k+ LOC are untouched**. Only **81 files** in `src/Vocaterra.Game` and **26 files** in `tests/Vocaterra.Game.Tests` (16 of which only reference `Vector3`/`Color`/`Matrix`) touch MonoGame or `FontStashSharp.MonoGame`:

| Subsystem | Files / LOC in `src/Vocaterra.Game` | Migration Work |
| --- | --- | --- |
| **Window, GL 4.5/4.6 Core context & loop** | ~4 files (`AppGame.cs`, `VoxelGame*.cs`, `ScreenshotWriter.cs`) | `Silk.NET.SDL` window + `SDL_GL_SetAttribute` (4.5/4.6 Core) + event pump + `glReadPixels` screenshots |
| **Input** | 6 files / 490 LOC (`InputDevices`, `InputSnapshot`, `KeyMap`, `MouseLook`, `WorldInput`, `UiCanvas`) | Map SDL keyboard/mouse/wheel/`SDL_TEXTINPUT` events to existing `GameKey` |
| **Audio & microphone** | 3 files / 447 LOC (`SoundEffectOutput`, `DynamicSoundOutput`, `MicrophoneCapture`) | Replace MonoGame OpenAL wrapper with `Silk.NET.OpenAL` directly (removes the `Microphone.BufferReady` empty-lambda workaround) |
| **3D passes & textures** | 4 small passes + net deletion (`SkyRenderer` 482 LOC, `PrecipitationRenderer` 162 LOC, `UnderwaterPass` 189 LOC, figures/arm/outlines ~150 LOC) | Delete MonoGame chunk/far fallback + `LightBands` + `GlStateSaver` (~1,500+ LOC removed); port 4 small passes to simple GLSL shaders; upload `BlockAtlas`/`WaterTextures`/`FarNoise` directly to GL (eliminates 3× atlas VRAM duplication) |
| **2D UI (no UI rewrite)** | 41 files / 6,677 LOC (`UI/`) | Swap `FontStashSharp.MonoGame` → engine-agnostic `FontStashSharp`, add one ~250-line GL 2D quad batcher implementing `IFontStashRenderer2` + the handful of `SpriteBatch.Draw` signatures used by `UI/` |
| **Math / value types** | 8 math-only files (plus imports across UI/3D) | Replace `Microsoft.Xna.Framework.Vector2/3/Matrix` with built-in `System.Numerics` (row-major, SIMD) + tiny `Color`/`Rect` structs |

### Safe Two-Stage Execution & Key Verification Points

1. **Stage 1 — Platform swap off MonoGame (~5–6 milestones):** Move onto `Silk.NET.SDL` + `Silk.NET.OpenGL` 4.5/4.6 Core + `Silk.NET.OpenAL` while keeping existing GLSL 330 chunk/far shaders unchanged; verify pixel parity at each step with `scripts/gl-compare.sh` and scripted runs.
2. **Stage 2 — Incremental GL 4.5/4.6 upgrades (as needed):** Adopt DSA, reversed-Z depth (`glClipControl`), persistent mapped buffers, and `glMultiDrawElementsIndirect` / compute culling independently, each benchmarked via `--stream-stats`.
3. **Key gotchas to test explicitly during Stage 1:**
   - Premultiplied vs. `NonPremultiplied` alpha blending in the 2D GL batcher (`FontStashSharp` + UI overlays).
   - `System.Numerics.Matrix4x4` `CreateLookAt` / `CreatePerspectiveFieldOfView` parity tests against previous matrices.
   - Real microphone capture via `Silk.NET.OpenAL` on both Linux (PipeWire/PulseAudio) and Windows (WASAPI).
