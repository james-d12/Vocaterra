# GlossaKit design review

20 December 2026 · Review of the initial [Language Learning Engine Design](Language_Learning_Engine_Design.md) draft · Vocaterra at `d78eca2c` with local changes

Design line numbers and examples in this review refer to the initial draft. The linked proposal incorporates the subsequent revisions.

**Recommendation — keep the architecture, revise the contracts before implementation.** A second game can already use Vocaterra’s Spanish analysis with its own vocabulary, prompts and goals. The missing piece is a shared way to decide what a player demonstrated. Build that first under `GlossaKit.Learning`. Introduce the proposed namespace for existing NLP code separately, once a second client protects its public API.

The most useful first demonstration is **asking for water**. Let a player practise the request with a hint, then type an alternative to the shopkeeper. A small café game should understand the alternative using its own intent and produce the same evidence for *agua* under equivalent conditions. Only Vocaterra can give the player a bottle. Change the café to a different writing system and a choice task. It should still track reading without acquiring a speech dependency or changing the Spanish record.

I would keep the design’s independent libraries, optional bridge, distinct skills, conservative treatment of uncertainty, and host-owned gameplay and Director. I would also keep independent saves per game. Sharing code, sharing course material and moving a player’s progress between games are three separate commitments. The first two are valuable now.

| Priority | Change to the proposal | Consequence if left open |
| --- | --- | --- |
| Before building the core | Define the authority for each existing learning decision and the evidence accepted from each input path. | A player can get credit for a word they never used, or conflicting advice from two schedulers. |
| Before writing the adapter | Separate a delivered prompt, a submitted attempt, a final host decision and a closed encounter. | Previews, cancelled speech, late hints and retries can change the learner’s history. |
| Before calling it portable | Test a second host from raw input and a second course from a choice. Split course data from both the provider and the game. | Replaying the same JSON twice tests the reducer while bypassing the hard integration work. |
| Before enabling adaptation | Specify clock ownership, recovery from repeated help, deterministic ranking and save boundaries. | The Director can keep offering a model answer that prevents the learner from ever escaping support. |

## 1. What the current code demonstrates

### A second game can already process Spanish

I compiled a temporary .NET client referencing only the existing `Vocaterra.Nlp` and `Vocaterra.Nlp.Es` Release assemblies plus the framework. It ran in a separate directory with a new café bundle, no game assembly, no Vocaterra content directory, no speech models and no learner store. I used [SpanishContent.Load](../../src/Vocaterra.Nlp.Es/SpanishContent.cs), [TextGrader.Grade](../../src/Vocaterra.Nlp/Content/TextGrader.cs) and [UtterancePipeline.Analyze](../../src/Vocaterra.Nlp/Pipeline/UtterancePipeline.cs).

The entire lexicon was *quiero*, *necesito*, *agua*. Prompt `counter` allowed `order_drink`, required the slot `drink` on that intent and had two verb-plus-noun grammars. The answer `water` accepted *necesito agua* as an alias for *quiero agua*. There were no NPCs or agent definitions.

| Typed input | Observed result | Implication for a learning adapter |
| --- | --- | --- |
| *Quiero agua.* | Exact match, `order_drink`, `drink=agua`, lemmas `querer, agua` | A reviewed binding can identify the noun and verb separately. |
| *Necesito agua.* | Alias, same intent and slot, lemmas `necesitar, agua` | Same request, different verb. The answer ID cannot establish *querer*. |
| *Quiero pan.* | No answer, no drink slot, `Communicated=false`. With embeddings off the intent was unknown. With the game’s `FakeEmbeddingModel` it was `order_drink` via `Embedding`. | Even a named intent can be an unsuccessful guess. Require the accepted meaning and explicit slot evidence. |
| *Agua.* | Unknown intent, no answer, recognised noun | A word can be observed without demonstrating the request. |

The two entry points agreed on intent, slots and communication for all four inputs when embeddings were off. [TextGrader](../../src/Vocaterra.Nlp/Content/TextGrader.cs) returns a verdict and disables embeddings. The [game’s typed evaluator](../../src/Vocaterra.Game.Core/Language/Speech/TypedUtteranceEvaluator.cs) supplies a [surface similarity model](../../src/Vocaterra.Nlp/Language/Embeddings/FakeEmbeddingModel.cs). Record the chosen configuration. Use the analysis already produced by the active path when words or answer details matter.

This verifies **runtime reuse of compiled NLP**. It leaves a build dependency on the Spanish seed, normal package dependencies, and course authoring to address. It establishes no speech accuracy or equivalence of learner results. Those need separate tests.

### The shopkeeper shows where existing credit loses meaning

I ran fresh, headless `VoxelSession` instances using `content/game-v1`, English help, seed 42, the [clearing test scene](../../tests/Vocaterra.Game.Tests/Fixtures/clearing-route.json), default typed credit and an empty lesson list to isolate free talk. Each run opened `shopkeeper` and called `Say` once. I compared support state, the NPC learner in `SaveGame.Capture`, the returned turn and the phrase event. These are typed inputs. No microphone or rendered UI was involved.

| Point in the interaction | Observed in Vocaterra | Defensible portable claim |
| --- | --- | --- |
| Open `shopkeeper.need`, before typing | Support offered `pedir-agua`. The NPC’s `phrase.pedir-agua` already had one attempt and estimated mastery 0.693. | Zero production attempts. Only record exposure if presentation is confirmed. |
| *Quiero agua, por favor.* | `request_item`, `item=agua`, `stall.give_water`, supported phrase use. The NPC skill now had two attempts and mastery 0.919. | One typed response. With the answer displayed it is supported writing. Without delivery evidence, assistance is unknown. |
| *Necesito agua.* | Same request, slot, event and supported phrase. The verb was `necesitar`. | Assess the actual variant. Check the question *¿Qué necesitas?* for a cue to the verb, independently of the water hint. |
| *Quiero dos manzanas.* | `item=manzana`, `qty=2`, no host event, `BottleGiven=false`. The phrase event still said `pedir-agua`, `Supported`, `Correct=true`. | No production of *agua*. Distinguish a well-formed request from satisfying the water objective. |
| *Quiero dos manzana.* | Same slots, `Communicated=true`, `noun.number` expecting *manzanas*. No host event. | A specific diagnostic is available. A plural miss still requires a reliable test of that contrast. |

The cause is visible in [card and phrase handling](../../src/Vocaterra.Game.Core/Session/GuideSession.AfterTurn.cs). `CardAppeared` queues a correct skill step. `PhraseOf` considers the NPC’s [focus](../../content/game-v1/game/npcs/shopkeeper.json) and [phrase matching](../../src/Vocaterra.Game.Core/Language/Phrases/PhraseSheet.cs). The game uses some phrase IDs for a family of requests. **Never expand a credited phrase into successes for every word in its model answer.** The apple case deserves a separate regression test if Vocaterra intends the player-facing phrase count to mean literal use.

This is a recurring ambiguity. Of 180 [phrase rows](../../content/game-v1/game/phrases.json), 109 have `says` equal to `says` or `both`. Grouping those by the exact pair `(prompt, intent)` puts 39 rows in 12 groups with multiple rows. Four rows include the exact string `quiero agua` among their canonical forms or variants. This measures identifier overlap. It does not establish an error rate.

### Three more cases the bridge must preserve

- Two fresh calls to [PractisePhrase](../../src/Vocaterra.Game.Core/Session/GuideSession.Practice.cs) with the same request and opposite `assisted` values gave identical [InputEntry](../../src/Vocaterra.Game.Core/Language/Learner/InputEntry.cs) values. The practice outcome and phrase classification know the difference. History alone cannot reconstruct it.
- *Ayer compre pan.* was accepted for `ayer-compre-pan`. Analysis retained `compre` and an accent note. [GuideWord.From](../../src/Vocaterra.Game.Core/Npc/GuideTurn.cs) reported `compré`. *Compré tres manzanas* yielded `3` for *tres*. Preserve submitted text separately when allowed. Token spans refer to normalised text and cannot safely slice the original. A corrected reading cannot prove spelling.
- *¿Dónde está la panadería?* resolved to `ask_directions` with `place=panadería`. Practice for `donde-esta-la-herreria` rejected it. An ability to ask directions and correct identification of the requested destination are separate claims.

## 2. What should move under GlossaKit

### Give each decision one owner

Sections 1, 6 and 10 describe “basic learning history”. There are several independent systems. Their meanings differ enough that importing any one of them as the new profile would change the product.

| Existing system | What it does today | Recommended transition |
| --- | --- | --- |
| [NLP decision](../../src/Vocaterra.Nlp/Pipeline/UtterancePipeline.Response.cs) and [LearnerModel](../../src/Vocaterra.Nlp/Decision/Learning/LearnerModel.cs) | Bayesian Knowledge Tracing (BKT) updates intent, host-supplied skills and error families. A skill without a corresponding error family gets a correct step. [NPC saves](../../src/Vocaterra.Game.Core/Npc/NpcService.Save.cs) retain separate models per agent. | Preserve the existing conversation and [replay contract](../nlp/replay.md) during the trial. Give BKT no authority over the new profile. Decide on retirement at a versioned API boundary once consumers have migrated. |
| [RatingMapper](../../src/Vocaterra.Nlp/Decision/Scheduling/RatingMapper.cs), [FSRS](../../src/Vocaterra.Nlp/Decision/Scheduling/Fsrs.cs), [ContentPicker](../../src/Vocaterra.Nlp/Decision/Learning/ContentPicker.cs) | The pipeline emits an utterance rating. The library also provides elapsed-day card scheduling and content selection. I found no game call to `Fsrs.Review` or `ContentPicker.Next`. | Retain the API. Do not feed a whole-turn rating to every target. Evaluate alternative scheduling policies later against the same resolved evidence. |
| [LearnerRecord](../../src/Vocaterra.Game.Core/Language/Learner/LearnerRecord.cs) and [LearnerWords](../../src/Vocaterra.Game.Core/Language/Learner/LearnerWords.cs) | Recent input history and cumulative word/form counts. Includes context and display examples. | Keep this as the host’s journal history. Link new observations by entry ID where available. The portable model owns skill history and readiness. |
| [WordProgress](../../src/Vocaterra.Game.Core/Language/Words/WordProgress.cs), [PhraseProgress](../../src/Vocaterra.Game.Core/Language/Phrases/PhraseProgress.cs), [ReviewDeck](../../src/Vocaterra.Game.Core/Language/Phrases/ReviewDeck.cs) | Catalogue discovery, earned colour, support fading, timed credit and review. Normal gaps are 10 minutes then an hour of stored time, with sitting changes and a special rule for the first support level. Typed credit defaults to half. | Keep current behaviour during observation. Then switch one mapped review decision to the new ranking. Retain old behaviour for unbound content. Never enqueue the same request from both systems. Preserve earned game rewards. |
| [LessonRunner](../../src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs), [ProcedureProgress](../../src/Vocaterra.Game.Core/Activities/ProcedureProgress.cs) and [BookPages](../../src/Vocaterra.Game.Core/Language/Book/BookPages.cs) | Control lesson steps, successful bakes, shortcuts and what the player sees. | Stay in Vocaterra. Display one portable estimate per mapped skill alongside clearly labelled game accomplishments. |

The new reducer should be the sole source of portable attainment, readiness and practice need. During a trial it can record and rank without changing a single hint or award. When a decision moves over, switch both the journal explanation and the selecting code together. For example, [LessonRunner.ChooseReview](../../src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs) queries `DuePhrases` directly. Replacing `ReviewDeck` alone misses that caller. Old lists also exclude fully faded phrases, exactly the ones a long-term retention policy may want to revisit. Offer all eligible authored candidates to the new scheduler.

### Dependencies and distribution

Use the proposed casing `GlossaKit` consistently. Keep [ADR 0009](../nlp/adr/0009-core-and-game-boundary.md) and [ADR 0012](../nlp/adr/0012-one-engine-assembly-and-language-packs.md) as the starting points. Two new assemblies suffice for the first experiment. Arrows mean a project reference.

```text
GlossaKit.Learning                      → framework only
GlossaKit.Learning.Adapters.Nlp         → GlossaKit.Learning + Vocaterra.Nlp
Vocaterra.Nlp.Es                        → Vocaterra.Nlp
Vocaterra.Game.Core                     → existing NLP + Spanish, Learning + adapter
Vocaterra.Game and Vocaterra.Host       → Vocaterra.Game.Core (separate executables)
Other game, choices only                → GlossaKit.Learning
Other game, typed Spanish               → Learning + adapter + NLP + Spanish
```

- [Vocaterra.Host](../../src/Vocaterra.Host/Vocaterra.Host.csproj) is a console application. The [playable game](../../src/Vocaterra.Game/Vocaterra.Game.csproj) has its own [startup](../../src/Vocaterra.Game/Startup/GameSetup.cs). Wire shared behaviour at the session boundary. External clients should never need `Vocaterra.Game.Core` to run the adapter.
- Keep the Spanish NLP implementation separate from a **data-only course**. Under the proposed `GlossaKit.Languages.Spanish` name, referencing a single assembly that also registers the NLP pack would bring speech packages into a choice-only game. Supply plain course data independently. Keep reviewed NLP mappings optional. No additional loader framework is needed.
- The [engine project](../../src/Vocaterra.Nlp/Vocaterra.Nlp.csproj) references Vosk, sherpa-onnx and ONNX Runtime. A choice client can avoid them. A typed NLP client can run without loading them in the tested case, but normal project/package references still carry dependencies. Test the published output separately. Split native providers only if lightweight typed distribution becomes a requirement.
- The [Spanish project](../../src/Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj) embeds `content/game-v1/lexicon/seed.json` by default. A source build outside that tree must supply `VocaterraLexiconSeed` or move the reusable seed under pack ownership. Preserve its logical resource name and one source of truth. Keep the current game bundle as an integration fixture.
- Adding the first project reference already requires updating [ArchitectureRulesTests](../../tests/Vocaterra.Game.Core.Tests/Architecture/ArchitectureRulesTests.cs#L111). Explicitly allow the two projects and enforce the forbidden reverse dependencies. Include the new tests in [CI’s explicit project lists](../../.github/workflows/ci.yml). Revisit [build classification](../../Directory.Build.props), [layer rules](../../tests/Vocaterra.Nlp.Tests/Architecture/LayerRules.cs), [solution filter](../../Vocaterra.Nlp.slnf), scripts, package metadata and resources when renaming. A public namespace rename changes type names for callers. Coordinate the rebuild or provide a compatibility surface for any external consumers. Keep the change separate from behaviour and save changes.

## 3. A course must survive a change of game

Section 3 needs a concrete example connecting **four different identities**. The game owns its objects and events. The language provider owns how it analyses forms. The course owns reusable senses and abilities. A binding says how a particular exercise elicits them.

| Example identity | Vocaterra | Café |
| --- | --- | --- |
| Host opportunity and requested meaning | `shopkeeper.need`, request water | `counter`, order water |
| Provider result on *Necesito agua* | `request_item`, `item=agua` | `order_drink`, `drink=agua` |
| Shared course data, illustrative | `es.foundation`, unit `es.lex.agua.water`, skill `writing` | Same descriptor and unit |
| Host consequence | Possibly `stall.give_water`, subject to game rules | Add a drink to a local order |

A binding should specify the allowed input mode, required meaning and slots, accepted alternatives, unit and skill, which cues reveal each unit, and the minimum evidence for each claim. A request may demonstrate a general ability even if the shop has no stock. A grant after repeated failed attempts demonstrates nothing by itself. Do not manufacture quantity knowledge from [the game’s default count](../../src/Vocaterra.Game.Core/Npc/NpcHostEvents.cs#L183). An explicit spoken number, an article interpreted as one and a default of one have different origins.

**Distinguish these IDs in the API and fixtures.** `es` is an NLP language tag. Two Spanish courses may have unrelated targets, denominators and progression. Give each course a stable ID and a separate revision. Keep provider version, binding revision, host bundle revision, delivery locale, interface locale and course help locale distinct. A translation change may alter cue exposure without invalidating prior Spanish history. Use a shared unit ID only for reviewed equivalents, and distinct IDs for local senses. Keep skill applicability and context groups in course data. Two NPC IDs in the same shop do not by themselves establish transfer.

[LanguagePacks](../../src/Vocaterra.Nlp/Language/Packs/LanguagePacks.cs) resolves regional tags by primary subtag. The [manifest](../../src/Vocaterra.Nlp/Content/ContentManifest.cs) defaults a missing language to `es`. Validate the resolved language against the selected course before opening a session. The proposal’s Spain example is illustrative. Vocaterra’s documented default is [Latin American neutral](../nlp/adr/0005-dialect-default.md). Choosing a voice should not narrow accepted answers automatically.

### What a second language still costs

The existing [pack interface](../../src/Vocaterra.Nlp/Language/Packs/ILanguagePack.cs) and [toy language tests](../../tests/Vocaterra.Nlp.Fuzzing.Tests/Languages/Xx) are valuable. A second script in a choice fixture tests the learner. It does not exercise segmentation, the [reading resolver](../../src/Vocaterra.Nlp/Language/Analysis/ReadingResolver.cs), grammar, input, voice or fonts. In particular, the [analysis interface](../../src/Vocaterra.Nlp/Language/Analysis/IAnalysisRules.cs) asks about clitics, copulas and near-future constructions. Test the next language’s actual needs before claiming full analysis portability.

In Vocaterra, [GameLanguages](../../src/Vocaterra.Game.Core/Session/GameLanguages.cs) registers Spanish, [SpeechEngine](../../src/Vocaterra.Game.Core/Language/Speech/SpeechEngine.cs) selects a Spanish model, [PhraseSheet.Plain](../../src/Vocaterra.Game.Core/Language/Phrases/PhraseSheet.cs#L390) strips accents and splits words, [ConjugationTable](../../src/Vocaterra.Game.Core/Language/Book/ConjugationTable.cs) assumes particular person and tense rows, and [bread steps](../../content/game-v1/game/procedures/pan.json) use Spanish verbs and nouns as action keys. Keep these assumptions out of the new libraries. When adding a real course, map neutral game actions to course expressions and give the course control over matching and form display.

Use the [existing layout abstraction](../nlp/adr/0013-bundle-source-and-layout.md) when needed. [D-game-41](../game/decisions.md#d-game-41-content-in-layers-the-languages-pluggable-an-authoring-cli-first-decided-2026-12-02) and the [content plan](../game/content-layers-plan.md) already address this split and park the physical migration. A fixture can live in test data today. For real content, link a small binding table to existing prompt, step, phrase, line and answer IDs. Validate those links and fallback behaviour against the loaded bundle. Avoid copying the workshop JSON’s prompt text into a second dialogue catalogue.

## 4. Close the evidence contract before implementing it

Sections 2, 5 and 9 say to store what the player could demonstrate. The sample `Observation` records a conclusion, a cue and an isolation flag. Its free-text `Source` could distinguish a typed answer from a button press, but the contract permits both to count as writing. It also leaves the delivered language and unattempted targets implicit. The response-only JSON is a good reducer fixture. Add the following minimum contract around it.

| Stage | Owner and required facts | Example failure prevented |
| --- | --- | --- |
| Open and present | Host pins profile, course revision, encounter ID, variant, eligible targets, intended skill, permitted sources and context. Record actual text/audio delivery, alternatives and answer-revealing aids separately from availability. | A model answer in a collapsed list, a missing recording or an unshown line earns no exposure. |
| Submit | Freeze attempt ID, order, input source, relevant prompt, help already delivered per target and the opportunity being answered. Keep a reference to any journal entry. | A hint opened while speech is being evaluated cannot change the earlier attempt. A revealed solution still counts on retries. |
| Interpret | Adapter maps the chosen result plus reviewed bindings to candidate claims. Host supplies its final interpretation, constraints and action outcomes. The learning library checks admissibility. | Rejecting an unavailable item, granting one after a timeout and accepting a synonym all have distinct effects on evidence. |
| Close | Host closes on completion, abandonment, fallback that changes the assessment, or course switch. Submit one ordered, immutable event with all attempts, presentations, effective cues, revision references and an optional qualifying practice index. | No second delivery when audio ends, no duplicate score for a retry, and exposure survives a skipped response. |

Use a stable encounter ID as the close event ID if there is exactly one event per encounter. Otherwise specify separate identities. Each attempt can contribute several targets, as `42.1` does in the design. Deduplicate delivery of the attempt as a whole. Resolve collisions on `(attempt, unit, skill)` explicitly, for example by marking incompatible evidence inconclusive. A repeated target in *por favor* with two tokens remains one expression assessment. Preserve the first conclusive result per target and skill across retries, with all attempts visible in history.

**Make invalid evidence fail safely.** Use typed input origins and a validated opportunity description. Keep the reason code explanatory. A complete-sentence button cannot demonstrate writing or speaking. A heard instruction needs an actual audio presentation and a meaningful contrast for isolated listening credit. With matching subtitles or a highlighted solution, record the actual exposures and any supported task result separately. Do not choose a comprehension skill arbitrarily. Unknown assistance gives an inconclusive independence assessment. A typed or spoken expression may be credited incidentally with a reviewed positive binding. Record a miss only when the task required that target, isolated the contrast and gave no answer cue. Missing optional words never count against the learner.

### Where to collect these facts in Vocaterra

1. [PhraseSupport.Snapshot](../../src/Vocaterra.Game.Core/Language/Phrases/PhraseSupport.cs#L234) already captures support at submission. `Scaffolded` describes help **on offer**. [DialoguePanel](../../src/Vocaterra.Game/UI/Dialogue/DialoguePanel.cs#L107) has additional visibility conditions and [SupportFrontend](../../src/Vocaterra.Game.Core/Dialogue/SupportFrontend.cs) queues playback. Add delivery facts from presentation. Include model text, feedback, choices and the [heard/expected text](../../src/Vocaterra.Game.Core/Language/Speech/SpeechRules.cs) before a retry. A queue request is insufficient.
2. Read final [analysis](../../src/Vocaterra.Nlp/Pipeline/UtteranceAnalysis.cs) or [trace](../../src/Vocaterra.Nlp/Pipeline/PipelineResult.cs) once. Keep selected answer type, resolution method, errors/spans, words and notes, negation, provider version and chosen recognition mode where applicable. [NpcService](../../src/Vocaterra.Game.Core/Npc/NpcService.cs#L725) can complete an analysis provisionally for world facts, complete again, restore learner state on uncertainty and alter host events. The [worker](../../src/Vocaterra.Game.Core/Session/TurnWorker.cs) can roll a cancelled turn back. Never persist from either completion.
3. Carry small immutable facts to [GuideSession.Apply and Say](../../src/Vocaterra.Game.Core/Session/GuideSession.Turns.cs). Capture the original lesson step before it advances. Use the settled result after [AfterTurn](../../src/Vocaterra.Game.Core/Session/GuideSession.AfterTurn.cs), including `AnswerAccepted` and fail-forward. Route both sync and worker paths through the same encounter handling. Guard duplicate requests **before world effects**. Deduplicating inside the reducer alone is too late.
4. Give [practice](../../src/Vocaterra.Game.Core/Session/GuideSession.Practice.cs#L140), diary, [checks](../../src/Vocaterra.Game.Core/Language/Checks/CheckGrader.cs) and [station actions](../../src/Vocaterra.Game.Core/Activities/StationPanel.cs#L386) explicit policies. Preserve assessment-only checks for measurement. Exclude mic tests, diagnostic WAVs and synthetic speech from live profiles. For diary answers distinguish language correctness from truth about the world. For procedures retain the actual alternatives, help, highlights and delivery flags. The default `ActInProcedure` parameters and cumulative act counts cannot prove audio-only comprehension.
5. Keep raw input origin separate from game credit weight. [GuideTurn.CreditKind](../../src/Vocaterra.Game.Core/Npc/GuideTurn.cs) discounts a free decode like typed input. It remains speech. [InputEntry](../../src/Vocaterra.Game.Core/Language/Learner/InputEntry.cs) stores `Taken` as communicated and `Unsure` as held on the dialogue path, losing distinctions such as off-prompt acceptance and some uncertainty. The [spoken evaluator](../../src/Vocaterra.Game.Core/Language/Speech/SpokenUtteranceEvaluator.cs) supplies no phoneme recogniser. Single-best confidence can be 1.0, and mean word confidence cannot establish an inflection. Leave pronunciation and negative speech scoring disabled. Require reviewed examples by model and mode before enabling independent speech claims.

## 5. Progression and selection need a few precise rules

### One real failure in the daily policy

I transcribed the section 6 pseudocode and replayed both traces below. The published *cortar* example is internally consistent and ends at step 2, due day 22. The second trace uses separate encounters, with no answer leakage into the later task assumed.

| Practice day | Events for the same unit and skill | Step, due day, miss streak under the draft |
| --- | --- | --- |
| 1 | Clear miss | −1, 2, 1 |
| 2 | Clear miss | −1, 3, 2 |
| 3 | Supported warm-up, later independent success in context A | −1, 3, 2 |
| 4 | Supported warm-up, later independent success in context B | −1, 3, 2 |
| 5 | Supported warm-up, later independent success in context A | −1, 3, 2 |

The player is now **Established**, still **Needs support**, and independent scheduling has never started. The draft anticipates delayed intervals. The more serious issue is that `lastPolicyDay` also blocks clearing the miss streak. Priority 1 may prompt the very warm-up that keeps it stuck.

**Recommended revision for playtesting.** Within one encounter keep the first conclusive result. Across encounters count consecutive clear misses, ignoring supported and inconclusive responses. Any independent success clears that count. Supported responses may initialise an absent due date. Reserve the daily interval decision for the first independent success or clear miss. Apply the draft’s existing rules for early successes and cap interval changes at one per day.

With that change the independent success on day 3 clears the support flag and starts step 0, due day 4. Day 4 advances to step 1, due day 7. Day 5 is early and leaves day 7 intact. Keep the original trace and this revised expectation as separate, versioned tests. Include a wrong answer followed by a revealed solution in the **same** encounter to check that the retry cannot clear the miss.

### Other rules to pin down

- **Clock.** [Day, Sitting and StoredTime](../../src/Vocaterra.Game.Core/Session/GuideSession.cs#L284) already have distinct meanings. Sleep and load can change a sitting. None implements the proposed calendar. Inject a date from [the host clock](../../src/Vocaterra.Game/Diagnostics/WallClock.cs) and use fixed dates in scripted tests. Store the last qualifying local date as well as its assigned index. Preview selection on a provisional day, commit once at the qualifying response, and specify a midnight crossing. Presentation-only events can have no assigned day. Define whether a failed recording qualifies. I would exclude technical failures. One week away advances **one** index under this policy. Label seven active practice days accordingly.
- **Ranking.** Section 7 ranks by unit ID last. Reading and speaking for the same unit can still tie. Add stable skill ID and an ordinal final variant tie-break. Test permutations of the offered list. Pass eligible `(variant, target, skill, elicitation, available cues)` to the host’s filter before projecting to `Rank`. A model line can support speaking practice but cannot discharge an independent recall goal. A transfer candidate must offer a different context.
- **Pacing.** Count a completed ordinary interaction once, including all its retries. An optional exchange cannot earn its own replacement. Test four interactions, a save and reload, then one more. The Director should have exactly one extra exchange available. Cancelling before presentation preserves that budget. Persist the three-encounter cooldown and define when a dismissal expires. Offer recall with help on demand before showing an answer, subject to accessibility settings.
- **Coverage.** The section 6 shopping example leaves two assessed-but-never-demonstrated items out of its headline. Report 4 current, 2 demonstrated but due or needing support, 2 assessed without independent success and 2 untested. “Untested” here includes supported-only items. Name that distinction in the UI. Fix the ability denominator by version and skill, count distinct days by union across the set and distinguish an ability roll-up from any directly assessed communicative target. Otherwise one request can count twice.
- **Read model.** The proposed `Inspect` cannot answer the journal’s last-use, exposure, last independent success or example queries. Add a summary with these fields and stable references to host examples. Keep separate counts for occurrences, assessed encounters and scheduled changes. Define structural comparison for replay tests, including sorted collections. Keep the 80% threshold and review intervals configurable until tested on delayed, first unaided attempts.

## 6. Fit persistence to the existing save

Sections 6 and 10 describe both a shared clock across worlds and a profile scoped to a save. Choose **one profile per save and course for v1**. A separate durable profile service would be needed for coordinated cross-world writes. Give each profile a generation ID so reset cannot revive old events. Keep IDs independent of the world seed. Reject a mismatched course before any general content reconciliation.

- **Commit at a save boundary.** [SaveGame.Capture](../../src/Vocaterra.Game.Core/Save/SaveGame.cs#L164) requires a settled session. [SaveFile.Write](../../src/Vocaterra.Game.Core/Save/SaveFile.cs#L20) flushes a temporary file and replaces the save. Store the profile, sequence, clock, pending encounter facts and Director state together with the world. An open retry can span saves even when no worker is pending. Restore its previous cues and first conclusive results or explicitly close it before saving. Test restoring after a reveal. Recovery should yield either the old world and learner or the new pair. A crash before saving can lose recent play in both. Test S01’s separate durable event write only if that store exists.
- **Specify replay limits.** The current [record](../../src/Vocaterra.Game.Core/Language/Learner/LearnerRecord.cs#L70) saves 500 recent entries plus cumulative rows. Refolding the tail loses older uses. Adding it to saved totals counts recent uses twice. For v1, keep a checkpoint and a bounded tail of compact events, with a sequence and payload identity for deduplication. Accept the next sequence, ignore verified duplicates, flag conflicts and gaps, and reject stale callbacks outside the retained window. Replay the tail only into the learner. Arbitrary historical corrections or rescoring from day one require the complete evidence log and old descriptors. Retain complete logs in test fixtures and defer that promise for players unless storage growth has been measured.
- **Separate format compatibility from course updates.** [SaveGame](../../src/Vocaterra.Game.Core/Save/SaveGame.cs#L67) reads and writes format 16 only. [SaveMigration](../../src/Vocaterra.Game.Core/Save/SaveMigration.cs#L239) reconciles changed content within a readable format. [D-game-44](../game/decisions.md#d-game-44-the-first-journey-and-village-life) lets prototypes break save compatibility. Make the draft’s legacy import a separate decision. If adopted, preserve aggregates and ambiguous rows as historical facts, with a stable source ID. Neither legacy phrase totals nor BKT probabilities prove unaided recall. Test same-version save/load and changed bindings regardless.
- **Define deletion scope.** [BookRecordings](../../src/Vocaterra.Game.Core/Language/Book/BookRecordings.cs) plays authored speech. “Hear your example” would require separate player recording support. [SessionLog](../../src/Vocaterra.Game/Diagnostics/SessionLog.cs#L349) writes transcripts and replay data outside [world folders](../../src/Vocaterra.Game.Core/Worlds/WorldStore.cs). The save also contains sentence examples, dialogue pages and diary entries. A learning reset and deletion of personal history need different behaviour. Keep raw text and audio out of the portable events, give optional examples revocable links, and handle the other copies before promising full deletion.

## 7. A smaller delivery plan with stronger proof

Replace the late portability check in section 12 with two tests up front. **Hold the course constant while changing the host. Then hold the host constant while changing the course.** The first catches accidental dependencies on Vocaterra. The second catches assumptions about Spanish. Keep the draft’s *cortar* example as a synthetic regression fixture.

| Order | Deliverable | Pass condition |
| --- | --- | --- |
| 1 | Plain course descriptor for *agua*, *querer*, *necesitar* and a request ability. A choice-only client with the Spanish fixture and a second, unsegmented script fixture. | No game or NLP dependencies in the client output. A valid reading contrast changes reading alone. Switching course isolates identical local IDs. Switching help language preserves history. |
| 2 | Reducer, queries and versioned policy. Use the design’s E01–E07 and P01–P03 plus the two-miss case. | Deterministic output across save/load and input list permutations where order is immaterial. A second skill on the same unit breaks ties predictably. A late retry cannot erase a miss. |
| 3 | Optional bridge in observation mode. Run both Spanish requests through the café and Vocaterra from typed text. | Same controlled cues, date, course and equivalent context give the same target results despite different slot names. Different cues deliberately produce different results. The apple request never credits water. No probe, cancellation, duplicate callback or denied transaction causes an extra award. |
| 4 | One existing lesson or practice fixture, the shopkeeper and the bread station. Compare actual player-facing results with the bridge enabled and disabled. | Verify the same inventory, agent state, lesson transitions and old journal counts. Preserve the bottle grant exactly once. The station’s highlighted water action cannot create independent listening credit. A one-click bake has no language effect. |
| 5 | Activate one optional review choice, then trial calibrated speech separately. | The reviewer can explain the selected variant, cues, rejected alternatives and resulting credit. Measure false positives, repeated targeting and first unaided recall after a delay. No progression requires a microphone. |

**Playable route.** In [the guide’s lesson](../../content/game-v1/game/lessons/tengo-y-necesito.json), step `t3-need` targets `necesito-agua` with intent `state_want`. In [the shopkeeper’s next lesson](../../content/game-v1/game/lessons/una-botella.json), step `water` targets `pedir-agua` with intent `request_item`. Both [phrase rows](../../content/game-v1/game/phrases.json) list *Necesito agua*. Bind the same sense of *agua* in both places. Keep the two task outcomes distinct. A hint in the first lesson should count as support there. Verify what the second lesson actually displays before claiming independent use.

Use the [practice tests](../../tests/Vocaterra.Game.Core.Tests/Language/Phrases/On02PracticeTests.cs) and [bread pilot](../../tests/Vocaterra.Game.Core.Tests/Activities/BreadPilotTests.cs) for controlled comparisons. Direct phrase practice exists as a session API. The book tests explicitly cover the absence of a phrase answer box, and [ON02](../game/onboarding-plan.md#on02--one-way-to-practise) keeps speaking in conversations. Use the API for controlled tests and a live lesson for the playable route. [StationScreen](../../src/Vocaterra.Game.Core/Activities/StationScreen.cs#L274) already prefers a guided bake when the goal is due and [BakeMastered](../../src/Vocaterra.Game.Core/Session/GuideSession.Activities.cs#L82) preserves one-click crafting. There is no need to introduce a parallel `RecipeProgress` or build the omelette and workshop to prove the architecture.

**Scope of verification.** I ran the two temporary clients described above, counted the authored phrase rows, replayed the draft policy and ran 169 focused checks against existing Release builds. The checks covered 101 NLP layering, learning and scheduling cases, 13 toy-language cases, and 55 game history, practice, review, worker and bread cases. These verify the current foundations. They do not test a GlossaKit implementation, live recognition, a production second language or learning effectiveness. The design’s line 36 should point to [the lowercase NLP API guide](../nlp/api.md). I could not locate the November Director document cited on line 34 in this checkout.
