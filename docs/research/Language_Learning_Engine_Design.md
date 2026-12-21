# GlossaKit Language Engine

**Language processing and adaptive learning for games and applications**

**Revised proposal for v1 · 20 December 2026** · Offline, single-player .NET applications

GlossaKit will let different games share language processing, course data and learner tracking. Vocaterra is the first integration. The [design review](2026-12-20-glossakit-design-review.md) tested the existing Spanish analyser in a standalone café client and traced the game’s current scoring. The learning API, bindings and policies below are proposed work.

> **First milestone** — A player types *Necesito agua* with a hint in a lesson, later asks a shopkeeper for water and encounters the same word in a different game. Each game can explain which words the player used, what they saw before answering and which skill they demonstrated. Vocaterra alone decides whether the shopkeeper awards a bottle.

**Dialogue difficulty.** Give each conversation turn [several ways to say the same thing](#dialogue-difficulty-from-a1-to-c2). A beginner and an experienced speaker can follow the same story with different wording, reply practice and help.

Share the libraries and reviewed course definitions. Keep a separate profile for each save and course. Test these decisions in two ways. Change the host while keeping Spanish fixed. Then keep the host and change the course and script. Transferring a player’s history across games is a separate, later decision.

## Contents

1. [Decisions and boundaries](#1-decisions-and-boundaries)
2. [One interaction from start to finish](#2-one-interaction-from-start-to-finish)
3. [Language packs and modularity](#3-language-packs-and-modularity)
4. [What the player knows](#4-what-the-player-knows)
5. [From NLP and actions to evidence](#5-from-nlp-and-actions-to-evidence)
6. [Progression, retention and player level](#6-progression-retention-and-player-level)
7. [Practice selection and the Language Director](#7-practice-selection-and-the-language-director) · [Dialogue difficulty from A1 to C2](#dialogue-difficulty-from-a1-to-c2)
8. [Applying the system to game activities](#8-applying-the-system-to-game-activities)
9. [Implementation contracts and content](#9-implementation-contracts-and-content)
10. [Persistence, migration and the journal](#10-persistence-migration-and-the-journal)
11. [Verification and playtesting](#11-verification-and-playtesting)
12. [Delivery plan and open decisions](#12-delivery-plan-and-open-decisions)

## 1. Decisions and boundaries

### What exists and what is proposed

Start from the [current NLP API](../nlp/api.md), [game boundary](../nlp/adr/0009-core-and-game-boundary.md) and [language pack architecture](../nlp/adr/0012-one-engine-assembly-and-language-packs.md). The game and NLP already track several kinds of progress. In the reviewed build, opening a support card could advance an NPC’s phrase estimate before any answer. Asking for two apples could earn supported use of the shopkeeper’s water phrase. Neither fact establishes independent use of *agua*.

**Keep four questions separate.** What did the provider recognise? Did the answer meet the exercise’s requirements? What happened in the world? What did the player demonstrate? A shop can understand a request and run out of stock. A lesson can also advance after a failed attempt.

| Owner | Owns | Boundary |
|---|---|---|
| Game simulation | Goals, inventory, required actions, recipes, NPC state, rewards, time | A higher Spanish estimate cannot add an ingredient, change a deadline or undo a learned recipe. |
| Language Director | Picks eligible wording, modality, assistance and optional practice opportunities | Can decline extra practice. Cannot invent objectives or mutate the world. |
| Course pack and host content | Course authors define units and progression bands. Host authors define reviewed dialogue, accepted realisations, cue annotations and audio. | The shared course never needs an NPC or quest ID. |
| Existing NLP core | Recognition, analysis, evaluation and response signals where supported | Remains independent of game professions, saves and scheduling. |
| Optional NLP adapter | Maps available NLP results to limited, auditable claims | Missing or unreliable signals stay unknown. |
| Learner model | Interprets observations, maintains history and produces estimates by skill | Has no renderer, microphone, NPC or item dependencies. |
| Practice scheduler | Ranks relevant opportunities using the current learner snapshot | Cannot start a conversation or force a task. |
| Journal | Presents evidence, examples, progress and optional review | Reads the same model as the Director. |

### Authority during migration

Run GlossaKit in observation mode first. The game behaves exactly as before. Compare the proposed results with existing decisions, including cases where their meanings differ.

| Existing owner | What survives | What changes |
|---|---|---|
| [NPC learner models](../../src/Vocaterra.Nlp/Decision/Learning/LearnerModel.cs) and [NPC saves](../../src/Vocaterra.Game.Core/Npc/NpcService.Save.cs) | Per-agent Bayesian Knowledge Tracing, existing conversation API and [replay behaviour](../nlp/replay.md). | Never seed portable attainment from NPC probabilities, queued card events or the absence of an error. Retire compatibility behaviour only at a versioned boundary. |
| NLP utterance rating, [FSRS](../../src/Vocaterra.Nlp/Decision/Scheduling/Fsrs.cs) and [ContentPicker](../../src/Vocaterra.Nlp/Decision/Learning/ContentPicker.cs) | Keep the existing public helpers available to clients. | A turn rating cannot grade every target. GlossaKit applies one versioned policy per profile. Do not run two schedules for one decision. |
| [LearnerRecord](../../src/Vocaterra.Game.Core/Language/Learner/LearnerRecord.cs) and LearnerWords | Raw input history, examples and cumulative word and form counts in Vocaterra. | Link examples by opaque ID. GlossaKit alone derives portable skill estimates, readiness and practice needs. |
| WordProgress, PhraseProgress and [ReviewDeck](../../src/Vocaterra.Game.Core/Language/Phrases/ReviewDeck.cs) | Discovery, earned colours, rewards and existing support and timing rules for unbound content. | For a migrated decision, switch the selector and journal explanation together. Include [LessonRunner.ChooseReview](../../src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs). Offer all eligible variants, including faded phrases, and suppress duplicate legacy prompts. |
| LessonRunner, [ProcedureProgress](../../src/Vocaterra.Game.Core/Activities/ProcedureProgress.cs) and BookPages | Lesson flow, recipes, shortcuts and presentation stay in the game. | Display the portable estimate alongside the relevant game accomplishment. Existing typed credit weights never change the recorded input mode. |

**Implementation constraint.** Keep the existing NLP projects. Add a deterministic learning library and a narrow integration boundary in the existing .NET solution. Use existing dependency injection or composition. Avoid a network service, a second speech pipeline, a database server, runtime-generated dialogue and a general plug-in loader.

### Names and dependency direction

Use `GlossaKit` as the root namespace for reusable libraries. Reserve `Vocaterra` for the game and its integration code.

| Namespace | Responsibility |
|---|---|
| `GlossaKit.Nlp` | Language processing, with specialised namespaces such as `GlossaKit.Nlp.Audio`, `GlossaKit.Nlp.Phonology` and `GlossaKit.Nlp.Evaluation` |
| `GlossaKit.Learning` | Evidence, learner profiles, retention and practice scheduling |
| `GlossaKit.Learning.Adapters.Nlp` | Optional bridge between the independent cores |
| `GlossaKit.Languages.Spanish` | Proposed name for Spanish provider code. Distribute plain course data separately from this assembly. |
| `Vocaterra.Game.Core` | Session integration, game-specific mappings, Director and save boundary. |
| `Vocaterra.Game` and `Vocaterra.Host` | The [playable game](../../src/Vocaterra.Game/Startup/GameSetup.cs) and [console client](../../src/Vocaterra.Host/Vocaterra.Host.csproj) have separate start-up paths. Each selects its resources. |

### First buildable dependency graph

Arrows show project references during the transition. Only the learning library and bridge are new assemblies. The course is data that a host validates and supplies.

```mermaid
flowchart TD
    G["Vocaterra.Game"] --> V["Vocaterra.Game.Core"]
    H["Vocaterra.Host"] --> V
    H --> N["Vocaterra.Nlp"]
    V --> L["GlossaKit.Learning"]
    V --> B["GlossaKit.Learning.Adapters.Nlp"]
    V --> S["Vocaterra.Nlp.Es"]
    V --> N
    S --> N
    B --> L
    B --> N
    X["Choice-only host"] --> L
    C["Typed café host"] --> B
    C --> S
    C --> N
    C --> L
```

- **Learning** takes a course descriptor, a versioned policy, explicit time and encounters. It requires only the framework. The scheduler ranks the supplied candidates. Each game decides which people, actions and assets can satisfy them.
- **NLP** keeps its independent text and speech entry points. The bridge accepts evaluated results and mappings and emits candidate evidence. It never calls back into a game, runs recognition again or updates a profile. Clients can use either core alone.
- **Distribution** needs two checks. The [Spanish project](../../src/Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj) embeds a seed from `content/game-v1`. Test a clean build with an explicit `VocaterraLexiconSeed` outside the game tree and preserve the resource name when relocating the canonical seed. The [NLP project](../../src/Vocaterra.Nlp/Vocaterra.Nlp.csproj) brings native runtime dependencies even if a typed run never loads a model. Inspect the published choice client for these dependencies. Split providers later if a lightweight typed package is needed.
- **Integration** must allow just the new project references in [ArchitectureRulesTests](../../tests/Vocaterra.Game.Core.Tests/Architecture/ArchitectureRulesTests.cs), reject references between the two cores in either direction and include the test projects in [CI](../../.github/workflows/ci.yml). Retain the single-engine layering checks.
- **Rename separately** once both clients exercise the public API. Moving public types to `GlossaKit.Nlp.*` affects callers. Test a coordinated rebuild or a versioned compatibility layer, project classification in [Directory.Build.props](../../Directory.Build.props), [solution filter](../../Vocaterra.Nlp.slnf), packaging, scripts and resources. Keep learning behaviour, save keys, course IDs and asset paths stable.

## 2. One interaction from start to finish

### The same answer in three settings

The first two rows are existing Vocaterra lessons. The third is a standalone test client with a different intent catalogue. All can recognise *Necesito agua*. The shared course is `es.foundation`, and the illustrative sense is `es.lex.agua.water`.

| Host and opportunity | Local meaning | What to observe |
|---|---|---|
| [Guide lesson](../../content/game-v1/game/lessons/tengo-y-necesito.json), `t3-need` | `necesito-agua`, `state_want` | Show the answer before typing in the test. Count supported writing for *agua*. |
| [Shopkeeper lesson](../../content/game-v1/game/lessons/una-botella.json), `water` | `pedir-agua`, `request_item`, `item=agua` | Test with and without an actual model answer. The question *¿Qué necesitas?* can cue *necesitar* while leaving *agua* uncued. The game decides whether to emit `stall.give_water`. |
| Café, `counter` | `order_drink`, `drink=agua` | Record the same writing result for equivalent cues and meaning. The café can add a drink to its own order. It needs no NPC or bottle code. |

```mermaid
sequenceDiagram
    participant G as Host session
    participant D as Director
    participant L as Learning
    participant P as Player
    participant N as NLP
    participant B as Bridge
    G->>D: Offer valid variants and game constraints
    D->>L: Rank eligible targets for this context
    L-->>D: Ordered needs with reasons
    D-->>G: Pick a variant or use the default
    G->>P: Present question and optional help
    P->>G: Submit Necesito agua
    G->>G: Freeze delivered cues and attempt identity
    G->>N: Evaluate once in the active context
    N-->>G: Selected analysis and verdict
    G->>B: Map the selected result with reviewed bindings
    B-->>G: Candidate evidence by target
    G->>G: Settle the task and apply game effects once
    G->>L: Close with presentations and ordered attempts
    L-->>G: Updated snapshot and reasons
```

**Counterexamples belong in the first fixture.** *Quiero agua* and *Necesito agua* can meet the same water request. Credit only the verb supplied. *Quiero dos manzanas* can demonstrate a request and the apple sense, even where it does not satisfy the water task. Never award water from the [phrase family](../../content/game-v1/game/phrases.json). Never penalise a valid alternative for omitting the preferred verb.

**Longer-term example.** A cook reads *cortar* aloud and later answers *¿Qué tienes que hacer con las tablas?* with *Tengo que cortar las tablas*. With a validated speech provider the verb can be independent while *tener que* is cued. If sawing is allowed, *Hay que serrarlas* can also succeed without demonstrating *cortar*. Sections 6 and 9 use this synthetic fixture to test progression and evidence without requiring a new workshop.

## 3. Language packs and modularity

### Identity and locale

| Independent choice | Example | Controls |
|---|---|---|
| Course ID and revision | `es.foundation`, `1.0` | Profile partition by stable ID, curriculum and compatible target definitions by revision |
| Provider language | `es` | Analysis rules, vocabulary and model selection |
| Delivery locale | `es-419` | Preferred terms and voices for this variant |
| Interface locale | `en-GB` | Menus and controls |
| Help locale | `en` | Hints, translations, journal explanations and potential cues |

Two Spanish courses can have different targets. A new course selects a separate profile even when local unit IDs match. Changing menus, help or voice leaves learning history intact. Re-evaluate the cues in translated help. Share a regional sense, sound or form only through an explicit equivalence. A voice choice alone cannot narrow accepted answers.

Vocaterra’s [default dialect](../nlp/adr/0005-dialect-default.md) is neutral Latin American Spanish. [LanguagePacks](../../src/Vocaterra.Nlp/Language/Packs/LanguagePacks.cs) can resolve a regional tag by its primary subtag and the [manifest](../../src/Vocaterra.Nlp/Content/ContentManifest.cs) defaults a missing language to Spanish. Validate an explicitly declared language and the resolved provider against the course before starting. Record actual delivery separately from the requested preference.

### What a pack contains

A “pack” here is a logical bundle selected by the host. Its parts can ship independently. A game using one part must not acquire dependencies on the others.

- **NLP resources** belong to the provider. Examples include a recogniser model, vocabulary alignments and pronunciation rules.
- **Learning course** supplies stable targets, relationships, skill applicability, prerequisites, ability sets and bands. It can be reused across games.
- **Host content** maps the game's intents to reviewed variants, NPC audio and learning opportunities. Another host replaces this part.
- **Bridge bindings** translate specific provider findings into course targets. A choice-only host can omit them entirely.

The host resolves compatible versions and passes plain descriptors into the cores. Keep provider, course, host content, bindings and scoring policy independently versioned. No game directory lookup, save access or model discovery belongs in the learning library.

### From a local task to a shared target

The game owns the opportunity and consequence. The provider owns its analysed forms and slots. A course owns stable senses, skills, context groups and prerequisites. A reviewed binding connects the three for a particular variant. Both `item=agua` and `drink=agua` can identify *water*. For writing credit also require the player’s own accepted expression and reliable evidence that they supplied it. A slot filled from a default cannot do this.

Keep a small binding table keyed to the existing prompt, step, phrase, answer and line IDs. Resolve these links against the loaded bundle. Reuse the [existing layout abstraction](../nlp/adr/0013-bundle-source-and-layout.md) and [content plan](../game/content-layers-plan.md). Test fixtures need no physical reorganisation of game content. The game can map a local station action to a language-neutral meaning before binding it to a course.

**Stable meanings live above language.** The simulation can refer to `action.cut` and `item.board`. The Spanish pack can map that situation to multiple expressions. A target-language unit can also have several senses. Use many-to-many links and explicit sense IDs. Avoid using an English word, a translated display string or a recogniser token as the database key.

**Use data before code.** A reviewed text-and-choice pack can support reading and bounded comprehension with no speech analyser. Add a compiled provider only when the pack requires a capability that the existing NLP layer cannot provide. The learning library must never split text on spaces, remove accents, infer gender, append a plural suffix or assume that one word equals one learning unit.

### Concrete portability test

| Same gameplay outcome | Spanish example | Japanese example |
|---|---|---|
| Request two apples | *Quiero dos manzanas.* | りんごを二つください。 |
| Shared slots | `item=apple`, `quantity=2` | `item=apple`, `quantity=2` |
| Pack-defined targets | Request with *quiero*, *manzana*, number and plural form | Request with ください, りんご, counter expression 二つ |
| What can be shared | Objective, quantity checks, evidence categories, hint policy | The same |
| What needs local authoring | Inflection, word order, accepted alternatives and audio | Segmentation, script, counter usage, accepted alternatives and audio |

The Japanese line is a design fixture for testing the boundary, pending linguistic review. Shipping a second language still requires authored and reviewed material, appropriate fonts and input, voice assets and compatible recognition models for speech. A translation file alone cannot deliver those capabilities.

**Test two boundaries separately.** A choice fixture with Japanese text checks that learning handles opaque units without whitespace or Spanish rules. It says nothing about Japanese NLP. The [toy pack tests](../../tests/Vocaterra.Nlp.Fuzzing.Tests/Languages/Xx) cover the provider interface. Before supporting new free text, test real segmentation, morphology and the assumptions about clitics and other constructions in [IAnalysisRules](../../src/Vocaterra.Nlp/Language/Analysis/IAnalysisRules.cs). In Vocaterra isolate Spanish registration, accent folding, conjugation display, model selection and [station action names](../../content/game-v1/game/procedures/pan.json) behind course-specific mappings.

### Pack lifecycle

1. Resolve the selected course, provider language, delivery, interface and help locales. Bind a versioned pack and declared capabilities for this session.
2. Validate unique IDs, compatible schema, references, intent invariants, cue annotations, help resources and required fallback paths. Reject a broken variant before it can be selected.
3. Intersect declared features with the host's available devices, installed models and player settings. A pack cannot grant a capability the host lacks.
4. Prefer an eligible same-language variant. If audio is unavailable, offer a reviewed reading route where the game permits it. If no compatible target content exists, return a specific unavailable reason. Never silently deliver Spanish in a different course.
5. Pin the current pack revision until the encounter ends. A course switch closes the old encounter before the next one begins. Never apply a late recognition callback to the new profile.

## 4. What the player knows

### Knowledge is multidimensional

The primary key is **profile generation × course × learning unit × skill**. Contexts update the same unit record. Count transfer by course-defined groups such as cooking and workshop. Two NPCs in the same shop can share a context. Track only combinations encountered by the player.

| Unit | Example | What the distinction protects |
|---|---|---|
| Lexical sense | `es.lex.cortar.cut` | Cutting wood and cutting vegetables may reinforce one sense. An unrelated sense needs its own evidence. |
| Form in context | `es.form.cortar.preterite.1sg` for *corté* | Knowing the infinitive does not establish past-tense production. |
| Construction | `es.pattern.antes_de_infinitive` | Understanding sequence differs from knowing each individual word. |
| Multiword expression | `es.expr.lo_de_siempre` | A familiar expression can be learned as a whole. |
| Communicative ability | `ability.request_goods`, scoped to the course | Several valid phrasings can demonstrate one practical ability. |
| Sound or contrast | Pack-defined diagnostic target | Track only with a validated signal for that sound. |

The shared engine treats the above IDs as opaque. Relations such as *form of*, *requires*, *often confused with* and *expresses* support retrieval and authoring. They do not automatically award success to connected units.

| Skill dimension | Stronger observation | Common false positive |
|---|---|---|
| Listening comprehension | Correctly distinguishes an audio-only instruction among plausible alternatives | Follows a glowing marker |
| Reading comprehension | Acts on written information that distinguishes the correct choice | Merely opens a recipe |
| Spoken production | Supplies the relevant expression without seeing or hearing the answer | Reads the full line aloud |
| Written production | Enters an accepted answer without supplied text | Clicks a complete sentence |
| Pronunciation | Supported diagnostic aligned to the relevant utterance span | General transcript confidence |

Assistance is recorded per target. A hint for *tablas* need not invalidate independent use of *cortar*. If only turn-level aid is known, conservatively apply it to all possibly affected targets. Mixed audio and matching text can demonstrate supported understanding of the task. Never award two independent comprehension successes for one ambiguous cue.

### Three views of the same evidence

- **History** answers “What have I heard, read or said?” Preserve the observed form, its origin, assistance, time and reference to the encounter when available.
- **Current estimate** answers “What can I do independently, and how strong is the evidence?” Keep separate skill histories, last successful recall, recent misses and breadth of contexts.
- **Practice need** answers “What would be useful to try next?” Derive this on demand from the estimate, time and available activities. A due item is a reason to offer practice, never proof of forgetting.

For each skill record keep attempt counts by result, last observed time, last independently successful time, last assessed practice day, review step, next due day, consecutive clear misses, distinct independent days, recent independent contexts and last contributing encounter ID. Store presentation and replay counts separately so listening ten times cannot increment spoken attempts.

### Tracking words the player has said

Keep the recogniser's final observed form and the canonical unit link separate. For *Ayer corté madera*, the journal can show *corté* under *cortar* and link the past-tense example. Preserve accent marks and the submitted form. Only the pack may decide whether alternatives are equivalent.

Keep observed, normalised and corrected forms distinct. In the reviewed build *Ayer compre pan* could produce a journal word *compré*, and *tres* could become `3`. A corrected reading cannot establish spelling. Only use spans with their declared text representation. Store the submitted form, if permitted, with the host example. Count a multiword expression such as *por favor* once per occurrence even when several tokens point to it.

If the adapter can resolve a word but cannot reliably classify the tense, credit the lexical sense alone. If it cannot resolve the sense, preserve an unclassified occurrence for the journal where allowed. Never turn an ambiguous transcript automatically into a new curriculum item. Distinguish “recognised in speech”, “repeated with help” and “used independently” in every count shown to the player.

## 5. From NLP and actions to evidence

### Adapter mapping

Use the result the active route selected. [TextGrader](../../src/Vocaterra.Nlp/Content/TextGrader.cs) disables embeddings, while the [game’s typed evaluator](../../src/Vocaterra.Game.Core/Language/Speech/TypedUtteranceEvaluator.cs) can use surface similarity. In the café fixture *Quiero pan* could get an inferred drink intent with no drink slot and `Communicated=false`. Save the provider mode and keep that claim unresolved. Never regrade with different settings to fill in missing fields.

| Final signal | Permitted use | Limit |
|---|---|---|
| [UtteranceAnalysis](../../src/Vocaterra.Nlp/Pipeline/UtteranceAnalysis.cs) or selected [PipelineResult](../../src/Vocaterra.Nlp/Pipeline/PipelineResult.cs) | Bind accepted meaning, explicit slots, selected readings, actual variant, negation and resolution method. | A phrase ID, alias, inferred intent, host default count or grant cannot establish unobserved words. |
| Reliable lexical or form match, note or diagnostic with a known span | Record a sense, form or isolated contrast separately. | A valid request with `noun.number` can demonstrate the noun while plural accuracy remains unresolved. |
| Speech result | Preserve observed origin, transcript reference, provider, model, locale, recognition mode and uncertainty. | A free decode discounted like typing is still speech. A single-best result or mean confidence cannot establish a sound or inflection. |
| Game action or selected response | Use actual alternatives, highlights, text, audio and assistance to test a specific contrast. | Following a marker, pressing a full-sentence button or using a shortcut supplies no production evidence. |

Assign reliability independently per target. Start with reviewed typed and choice bindings. Treat real speech as observation only until human-reviewed examples support a positive claim for that model, locale, mode and target. Disable negative speech scoring and pronunciation in the initial integration. The [current evaluator](../../src/Vocaterra.Game.Core/Language/Speech/SpokenUtteranceEvaluator.cs) provides no validated phoneme alignment. Synthetic speech fixtures exercise policy only.

### One encounter, one close

| Stage | Host responsibilities | Durable learning facts |
|---|---|---|
| Open | Pin profile generation, course, revisions, context, variant and original lesson step. Define possible tests, required contrasts and permitted sources. | Selection alone produces no evidence. |
| Present | Confirm each rendered text, heard clip, model, alternative, translation, marker and feedback item. Record the actual language, channel and affected targets in sequence. | A hidden card, missing clip or queued playback earns no exposure. Record partial or unknown delivery conservatively. |
| Submit | Assign a unique attempt ID and order. Freeze origin, presented alternatives, effective cues per target and the last delivery seen by this attempt before asynchronous work starts. | Later feedback cannot change this attempt. A revealed answer remains available as evidence of help on retries even after it disappears. |
| Settle | Match the final result to the active request. Retain the language verdict, task verdict and consequence separately. Apply world effects once, with a duplicate guard **before** any effect. | No interim hypothesis, provisional completion, stale callback or rolled-back attempt can score. |
| Close | Complete, abandon or close before a materially different fallback or course switch. Submit one immutable event. | Keep ordered presentations and attempts, including unresolved ones. A skipped prompt can retain exposure. A fallback cannot erase a prior reveal on a retry of the same task. |

### Vocaterra collection points

1. [PhraseSupport.Snapshot](../../src/Vocaterra.Game.Core/Language/Phrases/PhraseSupport.cs) records available support at submission. Add actual delivery facts from [DialoguePanel](../../src/Vocaterra.Game/UI/Dialogue/DialoguePanel.cs) and playback, including repair lines and expected answers shown before retries. `Scaffolded` alone cannot establish delivery or independence.
2. [NpcService](../../src/Vocaterra.Game.Core/Npc/NpcService.cs) can complete an analysis twice while resolving world facts. [TurnWorker](../../src/Vocaterra.Game.Core/Session/TurnWorker.cs) can roll back cancellation. Capture candidate facts without persisting them. Converge synchronous `Say` and worker `Apply` in [GuideSession](../../src/Vocaterra.Game.Core/Session/GuideSession.Turns.cs) after settlement. For normal dialogue retain the result of [AfterTurn](../../src/Vocaterra.Game.Core/Session/GuideSession.AfterTurn.cs), including `AnswerAccepted` and any progression despite a failed answer.
3. [LessonCheck](../../src/Vocaterra.Game.Core/Language/Lessons/LessonCheck.cs) recaps use `ApplyCheckAnswer` separately from NPC conversation. Bind the actual accepted variant and help explicitly. Do not trigger trade, NPC progression or another phrase award. [Phrase practice](../../src/Vocaterra.Game.Core/Session/GuideSession.Practice.cs) also needs its own assistance flag. Identical journal rows can conceal different help.
4. For diary entries separate language from truth about the world. Keep assessment-only checks out of training. For [station actions](../../src/Vocaterra.Game.Core/Activities/StationPanel.cs) capture delivered instruction, alternatives and highlights before the action. Exclude automatic crafting, mic tests, test WAVs, scripted diagnostics and synthetic voices from live profiles.

### Resolving a target

The smallest unit of assessment is one target and one skill in one encounter. An encounter is one opportunity with a stable meaning and response task. It includes equivalent rephrasings, hints and retries. A new instructional step can open another encounter. A replay cannot.

1. Validate the event and ordered attempts. Reject mismatched versions, impossible origins and references to closed encounters. Deduplicate whole attempts before grouping by unit and skill. One attempt can support several different targets.
2. Require an applicable opportunity and reliable evidence. Production needs the player’s own expression. A reviewed positive match can be incidental. If a valid alternative omits the preferred word, leave that word unassessed. Conflicting claims about one target in an attempt are inconclusive.
3. For reading or listening require a delivered channel and an isolated, meaningful contrast. Matching subtitles or a highlighted correct item can make the channel or contrast unknowable. Record actual exposures and the task result, leaving the ambiguous skill unassessed.
4. Combine the prompt’s inherent cues with all relevant aids delivered by submission. An answer-revealing partial or full cue makes a valid response supported. If help is unknown and no confirmed cue already establishes support, return inconclusive. Only a reliable contradiction of a required, isolated, uncued target qualifies as a clear miss.
5. Preserve every attempt for the retained history. At close, project one progression result per target and skill. Exposure can coexist with a scored result.

| Result | Meaning | Effect |
|---|---|---|
| Exposure | Player saw or heard the material | Presentation history only |
| Supported success | Completed the target with a model answer, translation or relevant cue | Assisted history and an invitation to try independently |
| Independent success | Valid, reliable use or comprehension without answer-revealing assistance | Advance the relevant skill under section 6 rules |
| Clear miss | Reliable contradiction of a required, isolated, uncued target | Update difficulty and apply the daily interval rule |
| Inconclusive | Ambiguity, technical failure, valid bypass or no measurable response | No change to proficiency or review step |

**Retry policy.** For progression use the first conclusive result for each target and skill. A clear miss followed by a successful prompted retry records both attempts in history and one miss for scheduling. An uncertain attempt followed by a reliable unaided answer can count as independent. A revealed answer remains a cue for the rest of that encounter. Repeating a response after seeing the solution cannot erase the earlier evidence.

**Negative evidence deserves particular caution.** Selecting one apple instead of two after a number-only contrast can support a quantity miss. Choosing the wrong basket when colour, object and quantity all differ cannot identify three forgotten words. A player may intentionally walk away, choose another recipe or answer with a synonym. These are poor grounds for a penalty.

### Examples for reviewed bindings

The production examples assume a provider validated for the specific claim. Use synthetic evidence for speech in the first trial.

| Observation | Credit | Withhold |
|---|---|---|
| Player reads *Bate los huevos* aloud from the recipe. | Exposure and supported speech with a reliable match | Independent recall of *batir* |
| Player hears *Dame la cuchara* and chooses the spoon among fork, spoon and knife with no visual hints. | Listening evidence for the spoon contrast | Spoken recall or full command grammar |
| Player says *Quiero dos manzana* and the merchant correctly resolves two apples. | Request ability, quantity and lexical meaning where reliably identified | Plural accuracy. Record a miss only with a reliable, targeted form assessment. |
| Player says a valid synonym for *cortar*. | Intended action and any observed alternative | A miss on the unused preferred verb |
| Player repeats *cortar* ten times while testing a microphone. | Diagnostic log only | Ten independent practice results |
| Player quickly crafts 30 axes. | Game production history | Evidence of understanding or speaking any Spanish |

## 6. Progression, retention and player level

The following is a deliberately inspectable starting policy for playtests. Its numbers are provisional tuning parameters. They have not been validated as estimates of human memory. Version the policy with each decision trace.

### Which clock to use

The learning library accepts an ordered integer practice index. The host injects its clock and uses fixed dates in tests. For Vocaterra use a local calendar date per save and course. In-game sleep, sitting changes, stored simulation time and logins never age the profile. Other games may choose a session clock. Changing clock policy requires a migration.

1. Start at index 0 with no qualifying date. Before selecting an activity, preview the next index if the local date exceeds the last qualifying date or there is no recorded date. Selection never advances the clock.
2. Assign the encounter the date **at submission of its first qualifying response** once that attempt settles. A presented exercise with a genuine attempt, even if the linguistic evidence is inconclusive, or an assessed player action qualifies. Exclude technical failures, cancelled attempts, passive exposure, diagnostics and automatic crafting.
3. If the date is later, or this is the first response, advance by exactly one and save that date. An equal or earlier date reuses the stored index without changing the date. A month away advances just one practice day. A warm-up on return is optional.
4. Serialise encounters per profile. Pin the assigned index for all retries, including after midnight or save/load. An encounter opened before midnight with its first qualifying submission afterwards uses the later date. A delivery-only close has a null practice day. Replay uses the stored assignments.

### Demonstrated attainment and readiness

Show two separate properties per unit and skill.

| Attainment | Rule |
|---|---|
| Unseen | No presentation and no relevant attempt |
| Encountered | Exposure or an assessed attempt, with no success |
| Supported | One or more supported successes without independent success |
| Independent | At least one independent success |
| Established | Independent successes across at least three practice days and at least two distinct contexts |

Use the highest achieved description. For inherently context-specific units the pack may declare a single applicable context and require three independent days there. Record the exception explicitly. Attainment is historical. A separate **readiness** label can be unassessed, current, due or needs support. “Established · needs support” means the player has previously demonstrated the skill and recently struggled.

### Deterministic review rule

Use policy `practice-days-v2` for the trial. The draft’s first-result-per-day rule could block recovery indefinitely. Keep three decisions separate.

- **History** retains the first conclusive result per target and skill in each encounter, alongside all observed attempts. Update attainment, counts and breadth for every such result, including later encounters that day.
- **Recent difficulty** counts consecutive clear misses across distinct encounters, even within a day. Ignore assistance and uncertainty. Any independent success in a new encounter clears the streak. A retry within the same encounter cannot replace its first conclusive result.
- **Intervals** start at step `-1`, with no due date. A supported success can initialise a missing due date. Only the first independent success or clear miss of the day consumes the interval decision. An early success consumes it without extending the interval. Intervals are **1, 3, 7, 14 and 30 practice days**.

```python
def apply_result(state, result, day):
    intervals = (1, 3, 7, 14, 30)
    if result in ("exposure", "inconclusive"):
        return
    assert day is not None and day >= 1
    if result == "supported":
        if state.due_day is None:
            state.due_day = day + 1
        return

    assert result in ("independent", "clearMiss")
    state.miss_streak = 0 if result == "independent" else state.miss_streak + 1
    if state.last_interval_day == day:
        return
    state.last_interval_day = day

    if result == "clearMiss":
        state.step = max(-1, state.step - 1)
        state.due_day = day + 1
    elif state.step == -1 or day >= state.due_day:
        state.step = min(state.step + 1, len(intervals) - 1)
        state.due_day = day + intervals[state.step]
```

Apply the function to the resolved result after updating history. A streak of two or more takes precedence and means **needs support**. Otherwise a missing due date means **unassessed**, a date at or before today means **due**, and a later date means **current**. These labels describe review timing. Supported-only history still cannot demonstrate independence.

### Regression case for recovery

Each warm-up below is followed by a separate, genuinely uncued task. If the answer is still cued, classify the later response as supported.

| Day | Encounters in order | Step | Due | Miss streak | Readiness |
|---:|---|---:|---:|---:|---|
| 1 | Clear miss | −1 | 2 | 1 | Current |
| 2 | Clear miss | −1 | 3 | 2 | Needs support |
| 3 | Supported, then independent in A | 0 | 4 | 0 | Current |
| 4 | Supported, then independent in B | 1 | 7 | 0 | Current |
| 5 | Supported, then independent in A | 1 | 7 | 0 | Current |

The unit is now established. Under the original policy it would still be at step −1, due on day 3, with two misses despite three subsequent independent successes.

### Worked trace for spoken production of *cortar*

| Practice day | Encounter | Step after | Due day | Journal interpretation |
|---:|---|---:|---:|---|
| 1 | Reads the kitchen guide aloud with help | −1 | 2 | Supported |
| 2 | Recalls the verb in the kitchen | 0 | 3 | Independent |
| 3 | Describes the next step to the carpenter unaided | 1 | 6 | Independent in two contexts |
| 4 | Uses quick-cook | 1 | 6 | No speech evidence |
| 6 | Explains a kitchen task without the verb in the prompt | 2 | 13 | Established |
| 13 | Recognition is uncertain | 2 | 13 | Due, unchanged |
| 14 | Clear error on a tightly constrained verb task | 1 | 15 | Established, review brought forward |
| 15 | Recalls the verb correctly without help | 2 | 22 | Established and current |

This is a synthetic policy test with reliable speech signals supplied explicitly, including the day 14 miss. Day 4 and the omitted practice days assume other activities qualified those dates. Quick-cook alone does not advance the clock. All rows refer to spoken production. Listening, reading and related forms have independent histories.

### Estimating the player's level

Start new players with a self-selected support preference and a few low-pressure encounters. Confident speakers may skip introductions. A preference changes initial presentation without creating fictitious successes. Preserve explicit accessibility settings even after repeated success.

Build a profile by **ability × skill × curriculum band**. The pack lists the required targets for each ability in each band, with a fixed versioned denominator. Derive three counts from that set.

- **Assessed** counts targets with a reliable independent success or clear miss in the specified skill.
- **Demonstrated** counts targets with at least one independent success.
- **Ready** counts demonstrated targets with current readiness.

For ten spoken shopping targets with eight assessed, six demonstrated and four current, show four disjoint groups. **4 current · 2 demonstrated and due or needing help · 2 assessed without independent success · 2 without an independent assessment.** The last group includes supported-only practice. It counts as neither a failure nor a demonstration.

Count each target once and take the union of independent practice days across the set. Store the versioned membership and enough distinct-day information to reproduce the gate after compaction. A directly assessed request and a summary computed over its component skills are separate measures. Never add the summary back into its denominator.

A first selection heuristic allows the next **content band** when at least 80% of required targets have been independently demonstrated across the set, on at least three distinct practice days in total. Use the highest contiguous qualifying band for that ability and skill. For small sets use the ceiling of the count threshold. An empty set yields insufficient evidence. Offer local extra help for weak targets instead of repeatedly changing the whole band. Never average reading and speech into a single gate or claim a certified CEFR level.

## 7. Practice selection and the Language Director

### Dialogue difficulty from A1 to C2

**Author the story once.** Give each meaningful turn a stable ID and a family of reviewed versions. The host owns the speaker, speech act, facts, required slots, consequences and outgoing branches. Versions can change vocabulary, syntax, idiom, explicitness, rhythm and how information is split across lines. Preserve the speaker’s personality, relationship, urgency and all clues the player needs. Apply this to ambient conversation, quest offers, follow-up questions, refusals, reminders and completion lines.

Use the [Council of Europe’s CEFR descriptors](https://www.coe.int/en/web/common-european-framework-reference-languages/level-descriptions) as a reference for authoring and review. The course defines an ordered scale, such as `a1 → a2 → b1 → b2 → c1 → c2`. GlossaKit treats band IDs as data so a course can use finer steps or a different scale. A label describes the intended challenge of an activity. Completing one line gives no CEFR placement or blanket mastery, consistent with [D-game-10](../game/decisions.md#d-game-10-learning-measurement-decided-from-the-brief).

#### One delivery quest, six possible versions

The baker has two loaves on the counter. She asks the player to take them to the inn **today before 18:00**. The player can accept, decline or ask for clarification. Only acceptance starts the delivery quest. The same reward is paid on successful delivery. These are illustrative Spanish drafts for language review and playtesting. The labels are provisional.

| Intended band | Baker’s offer | What changes for the listener |
|---|---|---|
| A1 | ¿Puedes llevar dos panes a la posada? Hoy, antes de las seis de la tarde. | Direct question. The deadline comes separately. |
| A2 | Tengo dos panes para la posada. ¿Puedes llevarlos hoy antes de las seis de la tarde? | Connect *los* to the loaves in the first sentence. |
| B1 | ¿Te viene bien llevar estos dos panes a la posada antes de las seis de esta tarde? | Recognise a request phrased as a question about availability. |
| B2 | ¿Me harías el favor de llevar estos dos panes a la posada antes de que den las seis esta tarde? | Follow a conditional request and a time clause. |
| C1 | Te agradecería que, antes de las seis de esta tarde, te encargaras de llevar estos dos panes a la posada. | Retain the deadline across an embedded, indirect request. |
| C2 | ¿Me llevas hoy estos dos panes a la posada? Eso sí, que no te den las seis de la tarde por el camino. | Recover the strict deadline from an idiomatic aside. |

Keep the same conversation graph after this offer. *Sí, claro* and *Cuenta conmigo* can accept at any band. *¿A qué hora?* repeats the deadline and returns to the outstanding offer. A refusal never starts the quest. If reviewers find a version softens the deadline, changes the relationship or adds a promise, reject it. Short everyday lines can serve several bands. A single *Hola* may fit them all.

The same rule applies to a full exchange. On the clarification branch the baker might say *Antes de las seis de la tarde. Hoy.* or *Con tal de que lleguen hoy antes de las seis de la tarde, me vale.* Both return to the pending offer. Asking again cannot restart the clock or quietly accept the job.

#### Three controls for the player

| Control | Example | Effect |
|---|---|---|
| Language received | B1 reading, A2 listening | Select wording for the channel used. With matching voice and captions pick one version safe for both. |
| Reply practice | A1 speaking, B1 writing | Offer an appropriate optional model or follow-up. Keep all valid ways to resolve the game task. |
| Assistance | Slower replay, translation, model answer | Change help independently. Record only what reached the player and which targets it revealed. |

A player can use **Adaptive** or **Fixed** for each channel. With no history, start at the course entry band or the player’s selected starting point. A choice changes presentation only. In Adaptive, use section 6’s local ability and skill evidence to offer the next band at a new turn boundary. Keep any player ceiling. A single miss can trigger help for this turn without dropping the whole course. In Fixed, prefer the requested band until the player changes it. Neither mode changes quest difficulty, price, rewards, time limits or valid answers.

**Replay**, **Say it more simply** and **Try a harder version** operate on the current turn. Replay keeps the line and voice. Rephrasing selects the closest eligible version in the requested direction. If none exists, leave the current turn intact and offer available help. Keep the same encounter, quest parameters, attempt history and previous reveals. Confirmed extra wording adds exposure and may supply a cue. It cannot award a second outcome or erase an earlier miss. A permanent setting change takes effect on the next turn.

#### Choosing a version

1. Bind the story facts once. Resolve dynamic names, quantity, destination, tense and deadline from the same data for every version. Filter by contract, language, reviewed assets, capabilities, accessibility and lesson limits.
2. Resolve the desired band per channel. For ordinary selection take the requested band if available, otherwise the nearest lower compatible band. Never silently go higher. If none qualifies, use a reviewed accessible equivalent or the host’s safe task fallback. An essential quest must remain playable. A missing advanced clip cannot cause another language to play.
3. Within the selected band, rank eligible practice needs and use the deterministic ties below. An overdue word cannot force a harder version. Pin the wording for replay and use a consistent band through connected lines of the same turn.
4. Log desired and delivered bands, channel, variant, decision reason, exclusions and any simplification. The learner sees evidence only for what happened. A correct A1 reply to a B2 prompt proves neither B2 speaking nor comprehension of every construction in the prompt.

**Example.** A learner prefers B1 reading, A2 listening and A1 speaking. With captions and audio on, the baker uses the linked A2 version with its matching subtitles. A short *Sí, claro* accepts. If the player asks for the simpler offer first, keep both deliveries and their cues. Successful delivery of bread later cannot establish that the learner understood the A2 pronoun *los*.

### How difficulty and practice selection fit together

**Before a turn**, the Director asks which eligible version would help most. **After the turn**, the learner model updates from what actually happened. Selection itself awards nothing. A session may contain many ordinary turns with no optional review.

1. The Director passes the eligible versions for the selected band to the practice selector. Respect the player’s preferred help. For beginners prefer at most one new target. When required dialogue introduces more, supply help and omit the extra challenge.
2. Build candidates by variant, target, skill, context, elicitation and guaranteed cue. Hearing *cortar* alone cannot elicit speech. A guaranteed model can support speaking practice but cannot satisfy an unaided recall need.
3. The scheduler ranks eligible needs. The Director uses each variant’s highest-ranked target only. Among ties, prefer unseen variants, then the least recently presented, then ordinal variant ID. Long lines gain no advantage from extra tags.
4. Present the selection and record a trace. If no practice fits, use the normal reviewed variant at the selected difficulty with the appropriate assistance.

### First scheduling policy

Use the following ordered categories. For each candidate apply the first compatible category. For each target keep only the variants in its highest compatible category. Within a category sort by oldest due day (missing last), fewest independent contexts, then ordinal unit ID and ordinal skill name. Return one need per eligible target with the matching variant IDs in ordinal order. Resolve final presentation ties in the Director. Reject conflicting duplicate IDs. Input enumeration order cannot break a tie.

| Priority | Situation | Director response |
|---|---|---|
| 1 | Needs support | Offer a simpler attempt with help available. Respect required assistance and allow a model on demand. |
| 2 | Due and independent | Elicit recall without giving away the target. |
| 3 | Due without independent success | Offer a short attempt with help available. |
| 4 | Independent in just one setting, new context available | Require a distinct applicable context group. |
| 5 | New curriculum target with prerequisites met | Introduce it through a natural interaction. |
| Default | No suitable candidate | Continue normal play. |

Use priorities to choose among compatible candidates. A due verb in a private practice list cannot cause an NPC to replace an important story line with an unrelated exercise.

### Assistance, pacing and failure

- Start unfamiliar structures with fuller hints. After independent success offer a lighter prompt. After establishment default to the natural variant with help on demand. A player-selected minimum level of support always wins.
- Use one planned focus target per turn. Additional verified language may be recorded incidentally. Do not interrupt routine movement, harvesting, repeated block placement or danger.
- Start at zero. Each completed ordinary interaction, including all its retries as one, adds one up to five. At five allow one optional extra exchange. Reset to zero only when it is presented. Cancellation before delivery preserves the budget. An extra exchange cannot replenish itself. Adapting an existing line costs nothing.
- Suppress proactive selection of the same unit and skill for the next three completed encounters after presentation. Immediate clarification and player-requested practice are exempt. Persist the budget, recent targets and variant order. A dismissal suppresses that target for the rest of the play session, ending on return to the title screen or exit. Reloading during the same session cannot clear it.
- If no microphone is available, switch to an allowed reading or selection route and credit only what it demonstrates. For a deliberately speech-specific lesson, offer retry or defer and keep the spoken goal pending.
- If the model, pack or scheduler fails, return the game's approved default interaction where available. Preserve the quest or recipe state and log an actionable reason.

### Decision trace example

> Synthetic workshop, turn 42. The player spoke *cortar* independently in the kitchen on day 2. Spoken recall is due. Three variants met the same gameplay contract before checking assets and difficulty. One included the answer and one required an unavailable voice clip. The Director chose “¿Qué tienes que hacer con las tablas?” with a hint available. The player said “Tengo que cortar las tablas.” The adapter identified the verb reliably. The journal recorded independent speech for the verb and cued use of the obligation frame.

A developer should be able to inspect the candidate IDs, exclusion reasons, current policy and content revisions, winning target, cues and resulting evidence without opening raw audio.

## 8. Applying the system to game activities

### Vocaterra

| Host activity | What the player wants | Opportunity supplied by the host | Guard against false evidence |
|---|---|---|---|
| Bread station | Bake bread | Follow an instruction involving water or use the earned shortcut | A highlighted action cannot establish listening. Automatic baking supplies no language evidence. |
| Cooking | Make an omelette | Hear the recipe, explain the next step, use a quick recipe or choose guided practice | Reading the full step counts as assisted. Quick production gives no language credit. |
| Blacksmithing | Complete a tool order | Confirm the metal, quantity or deadline with a customer | A successful hammering minigame says nothing about grammar. |
| Farming | Prepare before rain | Interpret a time condition or explain a plan for tomorrow | Repeated watering does not multiply recall credit. |
| Carpentry | Build a table | Explain what to cut or follow a placement instruction | A marked destination removes the spatial contrast. |
| Herbalism | Locate a fictional ingredient | Distinguish plant descriptions using colour and location | A unique glowing plant makes the answer obvious. |
| Companion | Direct a dog | Give a command without the complete sentence on screen | A radial menu supports recognition only where choices test meaning. |
| Trading | Buy two apples | Ask for goods, quantity and preferences | Successful trade and accurate grammar can diverge. |

### Recipe mastery and the seven-day proposal

Start with the existing [bread procedure](../../content/game-v1/game/procedures/pan.json). Keep discovery, successful preparations and shortcuts in Vocaterra’s `ProcedureProgress`. [StationScreen](../../src/Vocaterra.Game.Core/Activities/StationScreen.cs) already supports a guided offer and [BakeMastered](../../src/Vocaterra.Game.Core/Session/GuideSession.Activities.cs) permits quick crafting. Reuse both. The omelette and other professions are future examples. A host-authored recipe links steps to course units, for example `beat_eggs → es.lex.batir.beat`. On opening the recipe, ask the scheduler for relevant due targets. A review should be possible without consuming ingredients twice.

| Situation | Default behaviour |
|---|---|
| First preparation | Offer an interactive guide with audio, model lines and step-by-step actions. |
| Repeated preparation | Fade familiar cues and ask for a meaningful next action. |
| Shortcut earned | Offer quick-cook and full practice side by side. |
| Seven practice days later, *batir* is overdue but *cortar* was used elsewhere | Offer one refresher about the eggs. Preserve cutting progress and the shortcut. |
| Player wants additional practice | Open the full guide or selected steps at any time. |

**Playtest alternative.** Compare the default with a recipe-specific rule that suspends quick-cook after seven active practice days without manual preparation. Restore it after one relevant successful refresher, with an accessible fallback. The host may call this “partially known”. Do not lower a language estimate because a recipe timer expired. Record which policy the save uses. If the restriction produces avoidance or repetitive busywork without better delayed recall, discard it.

### Two other hosts

**A 2D market game.** A customer requests two apples in a text bubble. The player can hand over one or two identical apples. The host supplies a reading observation that isolates quantity. The same scheduler can later favour a different number contrast. No microphone, 3D scene, crafting or NLP package is required. Changing the interaction to drag-and-drop cannot change a reading observation into a speech observation.

**An audio-only detective game.** A witness gives directions. The player reports a location aloud. A different host-specific Director chooses the next witness. The NLP bridge supplies semantic results and target matches while the learning library tracks listening and production independently. No component in either core needs to understand suspects or case progression.

**Architectural test.** Replay the same events to verify the reducer. Also run the full typed path from raw input in Vocaterra and the café, then run two scripts in one choice client. Compare the shared target results under equivalent conditions. Different modalities, cues and contexts should change the corresponding evidence.

## 9. Implementation contracts and content

### Proposed .NET surface

These are proposed public contracts. Build the model with an immutable course descriptor, approved bindings and policy. Construct a snapshot for one profile generation and course. Use only framework and learning types across this boundary. Storage, provider objects, raw text, NPCs and file access stay outside it.

```csharp
using System;
using System.Collections.Generic;

namespace GlossaKit.Learning;

public enum Skill { Listening, Reading, Speaking, Writing, Pronunciation }
public enum Origin { Typed, Speech, Choice, Button, Action }
public enum Channel { Text, Audio, Visual }
public enum Signal { Demonstrated, Contradicted, Unresolved }
public enum Reliability { Reliable, Uncertain, Unavailable }
public enum Cue { None, Partial, AnswerShown, Unknown }
public enum Decision { Accepted, Rejected, Unknown, Inapplicable }
public enum Effect { Applied, Denied, AdvancedWithHelp, None }
public enum CloseReason { Completed, Abandoned, Fallback, CourseSwitch }
public enum Elicitation { Recall, Guided, Contrast }

public sealed record Target(string UnitId, Skill Skill);
public sealed record Revisions(
    string Schema, string Course, string Policy, string Clock,
    string Content, string Binding, string? Provider);

public sealed record Opportunity(
    Target Target, bool Required, IReadOnlyList<Origin> AllowedOrigins);
public sealed record Aid(Target Target, Cue Cue);
public sealed record Presentation(
    int Order, DateTimeOffset At, string ResourceId, Channel Channel,
    string? Locale, string? VariantId, string? DeliveredBand,
    IReadOnlyList<string> ExposedUnits, IReadOnlyList<Aid> Aids);
public sealed record Observation(
    Target Target, Signal Signal, Reliability Reliability, Cue EffectiveCue,
    bool IsolatedContrast, int Occurrences, string Reason);
public sealed record Attempt(
    string AttemptId, int Order, DateTimeOffset SubmittedAt, Origin Origin,
    string? ProviderMode, bool TechnicalFailure,
    IReadOnlyList<string> AlternativeIds, string? SelectionId,
    Decision Meaning, Decision Task, Effect Effect, string? ExampleId,
    IReadOnlyList<Observation> Observations);

public sealed record Encounter(
    string EventId, long Sequence, string ProfileId, string GenerationId,
    string CourseId, Revisions Revisions, string ContextId, string VariantId,
    string DeliveryLocale, string HelpLocale, int? PracticeDay, CloseReason Close,
    IReadOnlyList<Opportunity> Opportunities,
    IReadOnlyList<Presentation> Presentations, IReadOnlyList<Attempt> Attempts);

public sealed record SkillState(
    string Attainment, string Readiness, int Step, int? DueDay,
    int? LastIntervalDay, int MissStreak, int Exposures, int Occurrences,
    int Attempts, int AssessedEncounters, int IntervalDecisions,
    int SupportedCount, int IndependentCount, int ClearMissCount,
    int IndependentDays, IReadOnlyList<string> IndependentContexts,
    DateTimeOffset? LastObserved, DateTimeOffset? LastIndependent,
    int? LastAssessedDay, string? LastEventId, string? ExampleId);
public sealed record Candidate(
    string VariantId, Target Target, string ContextId,
    Elicitation Elicitation, Cue PlannedCue);
public sealed record PracticeNeed(
    Target Target, int Priority, int? DueDay, string Reason,
    IReadOnlyList<string> VariantIds);

public interface ILearnerModel<TSnapshot>
{
    TSnapshot Apply(TSnapshot previous, Encounter encounter);
    SkillState Inspect(TSnapshot snapshot, Target target, int practiceDay);
}

public interface IPracticeScheduler<TSnapshot>
{
    IReadOnlyList<PracticeNeed> Rank(
        TSnapshot snapshot, int practiceDay, IReadOnlyList<Candidate> candidates);
}
```

### Validation before projection

- Take immutable copies. Validate IDs, versions, allowed modes, skill applicability and sequence before applying the whole event. Fail atomically on invalid structure. An unavailable or ambiguous signal in a valid record is inconclusive for that target. Use reason codes only for explanations. Never infer a score from their text.
- Use one event ID per encounter. Within it, deliveries and submissions share one strictly ordered timeline. A presentation records confirmed delivery only. Retain resource IDs for prompts, alternatives and feedback. Unverified aids require `unknown` wherever they might have helped. Exposure counts come from `ExposedUnits` by channel. Use timestamps for journal display and sequence for replay.
- Keep the requested band and selection policy in the host. `Encounter.VariantId` identifies the opening version. Log the actual variant and band on each delivery, including a simpler rephrasing. Leave these null for ungraded resources. Neither a high band nor a replay changes a score directly. `Rank` sees only candidates the host has already filtered for difficulty.
- Pin the provider version for the encounter and record the actual mode per attempt. Never relabel a free decode as constrained. A technical failure carries no scored observations. A conclusive result requires an assigned practice day.
- Resolve observations against opportunities and the pinned binding. Include any reviewed incidental target as optional. A choice or action can never prove speech or writing. Verify each effective cue against presentations earlier than that submission, including inherited reveals. Group by attempt, unit and skill, then apply section 5. Count a multiword occurrence once. Multiple observations in an attempt must not duplicate delivery, counts or effects.
- `Inspect` returns a projection at the requested day. Track attempts, assessed encounters, independent days, interval decisions and occurrence counts separately. Keep channel-specific exposures and per-result history in the snapshot or its summary indices. Use explicit structural comparisons of ordered values in replay tests. C# record equality alone cannot compare list contents reliably.
- The optional adapter produces observations from selected NLP facts. The host adds decisions, presentation and action evidence. A choice client constructs the same event without creating an NLP object. Neither client passes a callback into the learner.

### Host interaction contract

An illustrative binding for the shopkeeper links to existing assets. This is proposed companion data. It does not change the current lesson schema. The same prompt can have other variants, including a choice fallback with a different skill.

```json
{
  "courseId": "es.foundation",
  "turnId": "shop.water.request",
  "variantId": "shop.water.typed",
  "bands": { "reading": ["a1"], "listening": ["a1"], "replyPractice": ["a1"] },
  "lessonId": "una-botella",
  "stepId": "water",
  "promptId": "shopkeeper.need",
  "lineId": "shopkeeper.need.1",
  "phraseId": "pedir-agua",
  "origin": "typed",
  "meaning": { "intent": "request_item", "slots": { "item": "agua" } },
  "targets": [
    { "unitId": "es.lex.agua.water", "skill": "writing", "match": "explicit_water_sense", "promptCue": "none" },
    { "unitId": "es.lex.necesitar.need", "skill": "writing", "match": "accepted_necesitar_form", "promptCue": "partial" }
  ],
  "aids": [
    { "lineId": "shopkeeper.help_ask.1", "reveals": ["es.lex.agua.water"] }
  ]
}
```

`explicit_water_sense` requires an explicit accepted expression for water. `accepted_necesitar_form` requires the corresponding analysed verb. The task requires a water request but neither particular lexical choice is mandatory. Check the actual accepted alternative and all delivered aids. The shopkeeper owns the transaction. The café substitutes its own slot and response mappings.

### Authoring a dialogue at multiple levels

Store the quest parameters and branches once. The family below illustrates the baker’s offer in section 7. Two versions are shown. Each references separately reviewed lines, voice assets and cue annotations. Reuse a line across bands when it sounds natural. Additional languages bind their own versions to the same turn and outcome IDs.

```json
{
  "turnId": "baker.delivery.offer",
  "contract": {
    "speaker": "baker", "intent": "offer_delivery",
    "item": "bread", "quantity": 2, "destination": "inn",
    "day": "offer_day", "beforeLocalTime": "18:00",
    "accept": "delivery.start", "decline": "delivery.decline",
    "clarify": "delivery.repeat_terms", "rewardRule": "delivery.on_completion"
  },
  "courseId": "es.foundation",
  "defaultVariantId": "baker.delivery.direct",
  "variants": [
    {
      "variantId": "baker.delivery.direct", "lineIds": ["baker.delivery.direct.1"],
      "bands": { "reading": ["a1"], "listening": ["a1"], "replyPractice": ["a1"] }
    },
    {
      "variantId": "baker.delivery.linked", "lineIds": ["baker.delivery.linked.1"],
      "bands": { "reading": ["a2"], "listening": ["a2"], "replyPractice": ["a1", "a2"] }
    }
  ]
}
```

These IDs describe a test fixture. In Vocaterra extend the existing [dialogue catalogue](../../src/Vocaterra.Nlp/Response/Templates/DialogueCatalog.cs) through host-owned metadata keyed by stable, explicit line IDs. A [variant pool](../../src/Vocaterra.Nlp/Response/Templates/VariantPool.cs) currently allows seeded variation. For a levelled turn, select the exact eligible version once. Do not let a later unrestricted pool draw replace it. Use the same lines for speech, subtitles and replay. Leave unbound pools alone.

Keep the current [A1 and A2 lesson schema](../../content/schema/lesson.schema.json), [lesson limits](../../src/Vocaterra.Game.Core/Language/Lessons/LessonBook.cs) and [bundle ceiling](../game/decisions.md#d-game-22-the-village-and-the-lessons-decided-for-phase-a-2026-10-30) in force. An A1 lesson can still use only its approved A1 material. Start with an A1/A2 pair in an eligible context. Test B1–C2 in separate design fixtures until the corresponding resources, course lists, schema, validators, audio and review coverage exist. [Lemma checks](../../src/Vocaterra.Nlp/Content/CefrChecker.cs) help catch vocabulary issues. Human review must also check grammar, discourse, register, inference, pronunciation, pacing and the meaning of rendered slot values.

### Portable evidence record

This is the complete close event for the synthetic workshop example on day 3. Use camel-case properties and enum strings. The text question cues the obligation frame. The verb hint was available but never delivered. The provider and revision IDs here are illustrative.

```json
{
  "eventId": "g1.42", "sequence": 42, "profileId": "profile-a", "generationId": "g1",
  "courseId": "es.foundation",
  "revisions": {
    "schema": "1", "course": "1.0", "policy": "practice-days-v2",
    "clock": "local-date-v1", "content": "fixture-1", "binding": "workshop-1",
    "provider": "test-es-1"
  },
  "contextId": "workshop", "variantId": "workshop.next-action.open",
  "deliveryLocale": "es-419", "helpLocale": "en", "practiceDay": 3, "close": "completed",
  "opportunities": [
    { "target": { "unitId": "es.lex.cortar.cut", "skill": "speaking" },
      "required": false, "allowedOrigins": ["speech"] },
    { "target": { "unitId": "es.pattern.tener_que", "skill": "speaking" },
      "required": false, "allowedOrigins": ["speech"] }
  ],
  "presentations": [
    {
      "order": 1, "at": "2026-12-03T10:00:00Z", "resourceId": "workshop.question.1",
      "channel": "text", "locale": "es-419", "variantId": "workshop.next-action.open",
      "deliveredBand": "a2", "exposedUnits": ["es.pattern.tener_que"],
      "aids": [
        { "target": { "unitId": "es.pattern.tener_que", "skill": "speaking" }, "cue": "partial" }
      ]
    }
  ],
  "attempts": [
    {
      "attemptId": "42.1", "order": 2, "submittedAt": "2026-12-03T10:00:09Z",
      "origin": "speech", "providerMode": "reviewed-speech-fixture", "technicalFailure": false,
      "alternativeIds": [], "selectionId": null,
      "meaning": "accepted", "task": "accepted", "effect": "none", "exampleId": "entry-74",
      "observations": [
        {
          "target": { "unitId": "es.lex.cortar.cut", "skill": "speaking" },
          "signal": "demonstrated", "reliability": "reliable", "effectiveCue": "none",
          "isolatedContrast": false, "occurrences": 1, "reason": "reviewed_lexical_match"
        },
        {
          "target": { "unitId": "es.pattern.tener_que", "skill": "speaking" },
          "signal": "demonstrated", "reliability": "reliable", "effectiveCue": "partial",
          "isolatedContrast": false, "occurrences": 1, "reason": "frame_in_question"
        }
      ]
    }
  ]
}
```

**Expected projection.** Given the day 2 state in section 6, the first observation moves the verb from step 0 to step 1, due on day 6. The second adds a supported use of the construction. With no earlier record for that construction its first due day is 4. An accidental duplicate delivery changes neither record.

### Authoring and validation

- Create one canonical gameplay contract and link all variants to it. CI compares invariant parameters and outcomes. A language reviewer verifies naturalness, ambiguity, accepted alternatives, register, cues and audio. Static slot checks alone cannot detect a mistranslation.
- Ask content authors to tag only learning targets they can meaningfully assess. Most ordinary lines can remain plain dialogue. If a unit lacks a binding, degrade to exposure or unassessed interaction.
- Build indices by turn, intent, locale, modality, band and unit ID at load time. Rank the small offered set on demand. Never scan the entire course or event log every frame.
- Validate conflicting IDs, broken references, unknown or unordered bands, unreachable branches, missing fallback coverage, prerequisite cycles, invalid skill mappings, stale assets, silent answer leakage and fallback loops. Treat unsupported provider features as explicit capability failures.
- Create reviewed positive, alternate, uncertain and negative response fixtures. A new pack should pass the same portable contract tests plus its language-specific tests.

## 10. Persistence, migration and the journal

### Ownership and recovery

Use **one profile per save and course** in v1. Allocate a profile ID independently of the world seed and a new generation ID on reset. One host writes each profile. The host owns files and the clock. GlossaKit owns the snapshot format and projections. Validate the generation and course before content reconciliation. Reject incompatible schema, clock or policy versions without partially loading the learner.

| Saved together | Required contents |
|---|---|
| World and host state | Inventory, task state, settled request IDs needed for deduplication, journal references, per-channel difficulty settings, recent variants, pacing budget and cooldowns |
| Profile header | Profile and generation, course ID and revision, schema, policy and clock revisions, last qualifying date and assigned index |
| Checkpoint | Per-target summary, day and context indices for gates, checkpoint sequence and revisions |
| Bounded event history | Ordered compact events after the checkpoint, their identities and payloads, last applied sequence and next event number |
| Open encounter, if any | Turn and branch, pinned versions, delivered wording and band, timeline, assigned day, attempted responses, first conclusive results and aids already revealed |

Use [SaveGame.Capture](../../src/Vocaterra.Game.Core/Save/SaveGame.cs) at a settled boundary. No worker may still be mutating the turn. A settled retry can remain open. Save its facts or explicitly close it before capture. [SaveFile.Write](../../src/Vocaterra.Game.Core/Save/SaveFile.cs) flushes a temporary file and replaces the save. Use the same replacement for world and learner. Recovery loads the old pair or the new pair. A crash before a save can lose recent play in both.

### Replay and compaction

1. Derive one stable close ID from generation and sequence. Accept only the next sequence. Within the retained history, identical ID, sequence and canonical payload mean a no-op. Reject conflicting reuse, stop on gaps and reject callbacks from earlier generations or before the retained window. Keep host request deduplication separate from learner deduplication.
2. Rebuild from the checkpoint through the last applied sequence exactly once. Verify the range and revision references. Apply only the learner projection. Never replay purchases, inventory, dialogue, rewards or Director choices.
3. Bound recent history by a configured event limit. When exceeded, fold the oldest contiguous prefix into a new checkpoint and save it with the remaining events in one replacement. Keep aggregate counts and the indices needed to reproduce attainment and bands. Test at the limit and one beyond it.
4. Keep complete evidence and old descriptors for regression fixtures. A bounded save cannot rescore from day one or correct arbitrary history. Rebuild a retained suffix only with a compatible checkpoint and explicit revision policy. Otherwise preserve the old estimate as historical and start a new projection.

### Compatibility and personal history

- **Format and content are separate.** The reviewed game reads format 16 only. [SaveMigration](../../src/Vocaterra.Game.Core/Save/SaveMigration.cs) reconciles content within a readable format. Choose an explicit new save version for persisted learning. [D-game-44](../game/decisions.md#d-game-44-the-first-journey-and-village-life) allows prototype breaks. Legacy import is optional. Keep same-version round trips and changed-binding tests mandatory.
- **Preserve known totals.** [LearnerRecord](../../src/Vocaterra.Game.Core/Language/Learner/LearnerRecord.cs) keeps 500 recent inputs alongside cumulative rows. The tail alone loses older uses. Adding it to the totals counts recent uses twice. If importing, back up first, deduplicate by source revision and row ID, and preserve ambiguous rows as legacy facts. Never infer independence from raw totals, per-agent probabilities or an absent assistance field. Use reviewed aliases for renames and retain ambiguity on sense splits.
- **Keep personal examples revocable.** Portable records store opaque optional references. Keep raw audio, transcripts and player names out of them and out of default decision traces. [BookRecordings](../../src/Vocaterra.Game.Core/Language/Book/BookRecordings.cs) plays authored clips. Player recordings require separate opt-in storage. Deleting an example disables its UI link without changing the event or estimate.
- **Separate reset from deletion.** Reset creates a new generation and invalidates pending callbacks. Full deletion must cover checkpoints, linked examples, dialogue pages, diary entries and transcript copies in [SessionLog](../../src/Vocaterra.Game/Diagnostics/SessionLog.cs) outside world folders. Define the scope for backups and exports before promising deletion.
- **Defer shared profiles.** A player-wide store would need coordination across saves. Any later export requires explicit consent, provenance, compatible clocks and policies and reviewed target equivalence. Keep world state and game rewards local. V1 never merges concurrent profiles.

### What the player sees

The journal should answer three questions in plain language.

| Player question | Example display |
|---|---|
| What have I said? | “You used *corté* yesterday.” Link to the example if retained. Label authored audio as a model. |
| What can I do? | “You have used *cortar* independently in the kitchen and workshop.” |
| What would help next? | “Try explaining how to beat the eggs without the recipe. You last used *batir* with a hint.” |

Let players filter by situation, vocabulary, expressions, ability and modality. Offer replay, supported practice and independent practice. Keep hints available even when automatic assistance fades. Do not display recognition uncertainty as a personal failure. The developer view may additionally show decisions and rejected candidates.

## 11. Verification and playtesting

### Automated acceptance cases

These tests are requirements for implementation. Speech cases use controlled provider fixtures unless explicitly testing a live provider.

| ID | Test | Required result |
|---|---|---|
| A01 | Build the cores independently. Build the Spanish pack from an external seed. | No dependency between cores, on game assemblies, MonoGame or bundled host assets. Only the bridge library references both cores. |
| A02 | Run a text-choice fixture without speech binaries, models or microphone. | Reading evidence and scheduling work. Speaking remains unassessed. |
| A03 | Run an NLP-only tool without learner storage. | Existing language analysis remains usable. |
| A04 | Replay the same ordered observations with the same clock, course and policy in two hosts. | Equivalent snapshots and ordered practice needs. |
| A05 | Switch scripts and courses in one client, reusing a local ID. Change only the help locale. | No whitespace assumptions or credit across courses. Help changes preserve history. |
| A06 | Submit both Spanish water requests as raw typed input in the café and Vocaterra. Control baseline, date, cues and context. | Equivalent shared targets despite different slots. Change a cue and only the affected result changes. Different verbs stay separate. |
| A07 | Publish the choice client and inspect its files and dependency graph. | Learning and course data work without game, NLP, native recognition packages or models. |
| E01 | Replay a prompt ten times, then read the answer aloud. | Exposure and supported speech only. |
| E02 | Confirm the workshop turn in section 9. | Independent verb, cued construction, unchanged task semantics. |
| E03 | Accept a valid synonym. | Goal succeeds. Preferred unused term receives no miss. |
| E04 | Submit uncertain speech, a clear retry, then duplicate callbacks. | One conclusive assessment and one gameplay outcome. |
| E05 | Give a wrong answer, reveal the solution and repeat correctly. | One clear miss if isolated, prompted retry retained, no unaided success. |
| E06 | Deliver the correct item using a map marker or matching subtitles. | No unsupported audio-only credit. |
| E07 | Record a recognised lexical sense with an uncertain form. | Word history updates without a conjugation claim. |
| E08 | Open the card, then ask for two apples while water is in focus. | No production before input, no water production for apples and no bottle. |
| E09 | Hide, queue, actually show or reveal a model after submission. Then retry. | Only confirmed presentations produce exposure. Late help affects retries alone. Unknown assistance never proves independence. |
| E10 | Compare typed, button, spoken, recap, diary, station, cancelled worker and provisional paths. | Preserve origin and final task decision. No probe scores. Recaps grant no trades. Highlighted actions give no isolated listening credit. |
| E11 | Enter *Ayer compre pan*, *tres* and *por favor*. | Preserve submitted forms where permitted, withhold corrected spelling credit and count the expression once. |
| P01 | Replay the synthetic *cortar* trace in section 6. | Final step 2 and due day 22 for spoken *cortar*. |
| P02 | Reopen a save several times, advance the game season, then return a month later. | One additional practice day on a qualifying later date. No mass demotions. |
| P03 | Offer an overdue speaking target only through a listening line. | Scheduler cannot treat the line as spoken practice. |
| P04 | Apply the same quantity and reward through every approved variant and fallback. | Exact same outcome. No duplicated inventory effects. |
| P05 | Hold an overdue target while the player builds continuously. | No unsolicited interruption or block-placement penalty. |
| P06 | Replay two misses then supported warm-ups and separate independent successes on days 3–5. | Streak clears on day 3. Final step 1, due day 7 and established. Contrast a same-encounter retry. |
| P07 | Permute tied variants and skills. Offer transfer in the same context only. | Same ordering and selection. No false transfer. |
| P08 | Save after four ordinary interactions, finish one more, cancel before presenting, then deliver the extra. | Budget survives cancellation, spends once and observes the three-encounter cooldown. |
| P09 | Cross midnight before submission and during retries. Roll the clock back and simulate a broken recording. | First eligible submission sets the date. No extra or negative advance. Technical failure alone assigns no day. |
| P10 | Reuse practice dates across a band and split ten shopping targets as in section 6. | Count dates by union and show all four groups. Direct ability scores never add a duplicate target. |
| D01 | Play each baker version with acceptance, clarification and refusal. Mutate the quantity, time or destination in one fixture. | Same branches, inventory and reward. Delivery at 17:59 qualifies and 18:00 is late. Reject the altered fixture. |
| D02 | Request B1 reading, A2 listening and A1 replies. Enable captions and voice together. | One approved version meets both channel limits. A simple valid answer works at every level. |
| D03 | Replay, simplify and resume from a save after revealing an answer. | Stable original task, retained cues and first result, no second effect. No independent credit from a revealed answer. |
| D04 | Remove the requested band or its voice asset. Try an advanced setting in an A1 lesson. | Use a lower approved version or safe fallback. No silent increase, lesson violation or language change. |
| D05 | Advance one ability in Adaptive, pin another in Fixed, then miss one item. | Only the eligible ability and channel change at a turn boundary. No automatic change to the fixed setting, quest rules or unrelated skills. |
| S01 | Interrupt the save before and after replacing the world file. | Restore a consistent pair with no repeated world effect. |
| S02 | If legacy import is enabled, import the same journal twice with more than 500 historical uses. | Preserve totals and ambiguity exactly once. No invented recall. |
| S03 | Switch course during a pending audio turn or reset the profile. | Late callbacks never update the new course or generation. |
| S04 | Remove an example, then perform a full deletion. | A revoked link cannot break replay. Deletion includes external transcript copies within the declared scope. |
| S05 | Save after revealing a solution and resume the retry. | Preserve the initial miss, cue, task, practice day and world state. |
| S06 | Compact and restore. Try a duplicate, conflicting payload, gap and stale event. | Same projection as full fixture replay. Only a verified duplicate is ignored. No world effects replay. |
| S07 | Change a binding or split a sense. Attempt to load the wrong course. | Use only reviewed compatible mappings. Preserve ambiguous history. Reject the wrong course before migration. |

Use ordinary unit tests for policy transitions, generated sequences for invariants, reviewed golden fixtures for adapter behaviour and host integration tests for world effects. Tests must run without live speech models except for a separate provider-specific suite. Validate against anonymised or purpose-recorded samples before enabling negative speech assessments.

### What to learn from players

| Question | Compare | Warning sign |
|---|---|---|
| Is recall transferring? | First unaided attempts on familiar items in a different activity after a delay | High repetition counts but little success outside the original prompt |
| Does the wording fit? | Compare understanding of facts, simplification requests and delayed unaided answers for the same quest across bands. | Players lose track of a deadline, infer a different objective or avoid a character. |
| Is adaptation useful? | Hint requests, voluntary replays and independent success on matched tasks | Players repeatedly reopen hints the Director just removed |
| Do shortcut restrictions help? | Optional refresher versus seven-day suspension, with comparable opportunities | Abandoned recipes or lower return rates without better recall |
| Is assessment trustworthy? | Human-reviewed sample of accepted, rejected and uncertain attempts by input mode | Accents or equipment consistently trigger false misses |
| Is the game still enjoyable? | Voluntary conversations, continued play and brief player interviews | Players avoid NPCs, rush through voice prompts or abandon self-directed goals |

Keep counts and denominators together. Exclude technical failures from language accuracy and report them separately. Compare the same targets and assistance levels. Use early playtests to improve the design. They cannot establish measured language proficiency.

## 12. Delivery plan and open decisions

Start with two independent portability checks. One compares real typed inputs in two hosts. The other exercises two scripts in a single client that has no NLP reference. Replaying a common event is an additional determinism test.

| Phase | Deliverable | Exit condition |
|---|---|---|
| 0 · Baseline | Preserve the [review](2026-12-20-glossakit-design-review.md) cases as repeatable fixtures for the shopkeeper and café. Pin input route, course, available signals and unknowns. | The old API still works. Tests distinguish a premature card update, an apple request, both water variants and an inferred intent without the required slot. |
| 1 · Portable learning | Implement the reducer, policy, queries, save contract and choice client with a small Spanish course and a different-script fixture. | A01–A05 and A07 pass. Both section 6 traces reproduce. Save/load preserves the projection. No Spanish or game branches in Learning. |
| 2 · Typed bridge | Add reviewed bindings. Run Vocaterra and the café from raw text with the same course in observation mode. | A06 and the evidence cases pass with synthetic speech where needed. Both clients explain credit from the actual response and cues. No existing hint, reward or lesson changes. |
| 3 · Playable comparison | Connect the guide, shopkeeper and bread station. Test saves, retries and journal projections against the baseline with the bridge disabled. | Same inventory, agent state, lesson transitions and legacy journal counts. One bottle grant at most. An automatic bake cannot change language progress. |
| 4 · Dialogue difficulty and review | Trial a reviewed A1/A2 pair for one quest in Fixed and Adaptive modes. Switch one optional review decision and its journal explanation together. Retain the default and a switch back to legacy selection. | D01–D05 pass. Reproduce the difficulty decision, ranking, cues and resulting credit. No duplicate reviews. Measure first unaided attempts after a delay. |
| 5 · Expansion | Validate speech by provider and mode. Plan the namespace migration as a separate compatibility change. | No speech requirement for ordinary progression. Public clients build independently and game saves retain their IDs. |

### First playable scope

Use *agua*, *querer*, *necesitar* and a request ability. Start with the two lesson steps in section 2. Include an alternate answer, a hint, an ambiguous result and a no-microphone route. The [practice API](../../tests/Vocaterra.Game.Core.Tests/Language/Phrases/On02PracticeTests.cs) gives controlled comparisons. Keep playable practice in conversations as [ON02](../game/onboarding-plan.md#on02--one-way-to-practise) specifies. Extend to the [bread pilot](../../tests/Vocaterra.Game.Core.Tests/Activities/BreadPilotTests.cs) to check that hearing, reading and acting do not automatically award writing or speaking.

Keep the kitchen and carpenter trace as a regression fixture. Expand to a dozen shared senses, two constructions and more activities once the small course produces defensible evidence. More targets, a production second language and free speech each need their own reviewed fixtures.

### Decisions to keep open

- Which additional languages need new analysis capabilities after real content trials?
- Does the distribution cost of a typed NLP client justify splitting native providers?
- Which model and mode combinations support positive speech evidence? What evidence would justify pronunciation or negative speech scoring?
- Do delayed recall and player comfort justify changing the provisional intervals, curriculum thresholds or hint pacing?
- Does optional guided review work better than temporarily suspending a shortcut? Keep earned shortcuts by default.
