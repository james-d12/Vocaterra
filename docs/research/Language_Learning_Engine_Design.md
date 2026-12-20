# GlossaKit Language Engine

**Language processing and adaptive learning for games and applications**

GlossaKit is a modular language engine for .NET. It analyses what players say, tracks what they can understand and express, and recommends what to practise next. Each game controls its own world, rules and presentation. Vocaterra is the first game to use this design.

**Technical design · Proposed v1 · 20 December 2026**
**Audience** Game, NLP, content and learning-design contributors
**Scope** Offline, single-player learning across dialogue, professions, companions and exploration

> **Decision** Keep `GlossaKit.Nlp` and `GlossaKit.Learning` independent. Connect them through an optional adapter. Vocaterra supplies the opportunities for practice and owns all world decisions. Store what the player had the opportunity to demonstrate, what they actually did and how much help they received. The Language Director uses that evidence to choose the next appropriate interaction. Language packs define what counts as a meaningful unit of knowledge in each language.

A player makes an omelette, later explains a job to the carpenter and returns to the kitchen a week later. Vocaterra should remember that they used *cortar* independently in the workshop, recognise that they have only repeated *batir* from a prompt and offer help with the eggs. The player keeps their earned cooking shortcut. That is the first end-to-end behaviour this design aims to deliver.

## Contents

1. [Decisions and boundaries](#1-decisions-and-boundaries)
2. [One interaction from start to finish](#2-one-interaction-from-start-to-finish)
3. [Language packs and modularity](#3-language-packs-and-modularity)
4. [What the player knows](#4-what-the-player-knows)
5. [From NLP and actions to evidence](#5-from-nlp-and-actions-to-evidence)
6. [Progression, retention and player level](#6-progression-retention-and-player-level)
7. [Practice selection and the Language Director](#7-practice-selection-and-the-language-director)
8. [Applying the system to game activities](#8-applying-the-system-to-game-activities)
9. [Implementation contracts and content](#9-implementation-contracts-and-content)
10. [Persistence, migration and the journal](#10-persistence-migration-and-the-journal)
11. [Verification and playtesting](#11-verification-and-playtesting)
12. [Delivery plan and open decisions](#12-delivery-plan-and-open-decisions)

## 1. Decisions and boundaries

### What exists and what is proposed

The starting point is the existing NLP pipeline, the simulation and game projects, basic learning history, journal and authored content. The November 2026 *Language Director & Adaptive Language Progression* design already describes intent-preserving variants, assistance and evidence. This document expands the learner model behind that design. It does not assume all Director features have shipped.

The GlossaKit namespace is the agreed target. No live source checkout was available to verify the proposed C# types, example IDs, events, schemas or numeric policies against the implementation. Before implementation, compare them with the repository's `docs/nlp/API.md`, `docs/nlp/adr/0009-core-and-game-boundary.md`, the current game save format and the actual Director and journal entry points. Reuse equivalent types and stores.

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

**Keep two independent decisions.** A spoken request can successfully buy eggs while containing an agreement error. The game completes the purchase. The learner model credits the request and records the specific error only if the evidence supports it. An uncertain recognition result can trigger clarification without lowering the player's estimate.

**Implementation constraint.** Keep the existing NLP projects. Add a deterministic learning library and a narrow integration boundary in the existing .NET solution. Use existing dependency injection or composition. Avoid a network service, a second speech pipeline, a database server, runtime-generated dialogue and a general plug-in loader.

### Names and dependency direction

Use `GlossaKit` as the root namespace for reusable libraries. Reserve `Vocaterra` for the game and its integration code.

| Namespace | Responsibility |
|---|---|
| `GlossaKit.Nlp` | Language processing, with specialised namespaces such as `GlossaKit.Nlp.Audio`, `GlossaKit.Nlp.Phonology` and `GlossaKit.Nlp.Evaluation` |
| `GlossaKit.Learning` | Evidence, learner profiles, retention and practice scheduling |
| `GlossaKit.Learning.Adapters.Nlp` | Optional bridge between the independent cores |
| `GlossaKit.Languages.Spanish` | Spanish-specific resources and bindings, following the `GlossaKit.Languages.<Language>` convention |
| `Vocaterra.Host` | Wires the libraries into the game and selects resources at startup |

Keep the two cores and the optional bridge in independently buildable assemblies. Within each core, related namespaces can share an assembly until separate dependencies or distribution needs justify a split.

```mermaid
flowchart TD
    H["Vocaterra.Host"] --> G["Vocaterra game integration"]
    H --> B["GlossaKit.Learning.Adapters.Nlp"]
    G --> L["GlossaKit.Learning"]
    B --> L
    B --> N["GlossaKit.Nlp"]
    X["Second host with text choices"] --> L
    Y["Speech tool"] --> N
```

Arrows mean **depends on**. The diagram shows the learning path. Existing speech features may continue to reference the NLP core. There is no reference in either direction between the two cores.

| Boundary | Input | Output |
|---|---|---|
| `GlossaKit.Nlp` | Audio or text, locale resources and evaluation context as supported by its API | Analysis, recognition, evaluation and response signals |
| `GlossaKit.Learning.Adapters.Nlp` | Evaluated results and reviewed target bindings | Target observations with reliability and reason codes when available |
| `GlossaKit.Learning` | Course descriptors, observations, explicit time, policy and candidate targets | Portable learner state, summaries, ordered practice needs and reasons |
| `Vocaterra` | Intents, world state, cues, player actions, available assets and the ranked needs | Actual dialogue, hint UI, quest outcomes, save integration and journal |

**Keep the Language Director in Vocaterra.** Choosing which villager can ask a question depends on the game. Ranking which requested unit needs practice belongs in the reusable library. A second game can write an entirely different Director. If both games later duplicate the same selection algorithm, extract only that proven common behaviour.

**Migration to GlossaKit.** Introduce `GlossaKit.Learning` independently. The bridge can reference the existing NLP projects during the transition to `GlossaKit.Nlp.*`. Validate public API compatibility and update project references as a separate change. Keep save keys, course IDs and asset paths stable during the rename.

## 2. One interaction from start to finish

The carpenter asks what the player needs to do with the boards. The goal is to agree on cutting them. The conversation accepts several meaningful answers. The player has previously heard the verb while cooking.

```mermaid
sequenceDiagram
    participant G as Game
    participant D as Director
    participant L as Learner and scheduler
    participant P as Player
    participant N as NLP and bridge
    G->>D: Offer valid workshop interaction
    D->>L: Rank eligible practice targets
    L-->>D: Cutting verb due for spoken recall
    D-->>G: Reviewed question and help policy
    G->>P: ¿Qué tienes que hacer con las tablas?
    P->>N: Tengo que cortar las tablas.
    N-->>G: Understood intent and supported evidence
    G->>G: Resolve the conversation once
    G->>L: Commit observed prompt, help and answer
    L-->>D: Updated snapshot for the next turn
```

| Step | Record | Consequence |
|---|---|---|
| Offer | Game permits this question at this point in the job. | The Director can select an existing variant. No knowledge changes. |
| Present | Actual audio/text delivered, variant ID, visible hints, available actions and target IDs. | Record exposure only to content actually presented. |
| Respond | Anchored attempt ID, final recognition result and actual assistance shown by then. | A recogniser's interim hypotheses never count as separate attempts. |
| Evaluate | The answer expresses cutting. The verb is supported by the analysis. The question itself supplied the obligation frame. | Credit independent use of *cortar*. Treat *tener que* as cued in this exchange. |
| Resolve | The game accepts the job decision under its existing rules. | Apply the world effect at most once. |
| Learn | Commit one encounter with one resolved result per assessed target and skill. | The next kitchen interaction can reuse the new evidence. |

A valid alternative such as *Hay que serrarlas* may communicate the same action if the authored contract allows sawing. Credit the accepted meaning and any reliably identified language. Leave *cortar* unassessed. The player had no obligation to choose that particular verb.

## 3. Language packs and modularity

### Three independent choices

| Choice | Example | Controls |
|---|---|---|
| Target course | `es`, with a Spain-oriented pack | Profile partition, curriculum and target-language content |
| Delivery locale | `es-ES` | Voices, preferred terms, regional variants and pronunciation resources |
| Interface and help locale | `en-GB` | Menus, explanatory text, translations and journal labels |

A user can learn Spanish with English assistance and later switch the interface to another supported language. That must leave Spanish history intact. Moving to a new course creates or resumes a separate profile. A locale preference within a course shares only IDs explicitly declared equivalent by the pack. Do not assume every regional sense, sound or form transfers.

### What a pack contains

A “pack” here is a logical bundle selected by the host. Its parts can ship independently. A game using one part must not acquire dependencies on the others.

- **NLP resources** belong to the provider. Examples include a recogniser model, vocabulary alignments and pronunciation rules.
- **Learning course** supplies stable targets, relationships, skill applicability, prerequisites, ability sets and bands. It can be reused across games.
- **Host content** maps the game's intents to reviewed variants, NPC audio and learning opportunities. Another host replaces this part.
- **Bridge bindings** translate specific provider findings into course targets. A choice-only host can omit them entirely.

The host resolves compatible versions and passes plain descriptors into the cores. Neither core loads the other, discovers the game, reads game directories or opens a save file. All locale and provider selection happens outside the learning reducer.

### Division of responsibilities

| Common responsibility and owner | Pack data | Optional language-specific code or model |
|---|---|---|
| Learning core · Stable IDs, typed observations, assistance, time and revision history | Units, meanings, relationships, prerequisites, examples and review sets | Segmentation, lemmatisation, inflection and sense resolution |
| Host · Intent parameters and invariant checks | Authored utterances, slot mappings, accepted alternatives and cue annotations | Mapping natural speech to intent and slots where existing NLP needs an extension |
| Learning core · Evidence reduction and practice priority | Difficulty bands, teaching sequence, register, scripts and locale metadata | Recognition models, phoneme alignment, pronunciation diagnostics |
| Host · Fallback selection and journal presentation | Audio references, optional hints, glosses and feedback strings | Rendering helpers for script-specific input or display |

**Stable meanings live above language.** The simulation can refer to `action.cut` and `item.board`. The Spanish pack can map that situation to multiple expressions. A target-language unit can also have several senses. Use many-to-many links and explicit sense IDs. Avoid using an English word, a translated display string or a recogniser token as the database key.

**Use data before code.** A reviewed text-and-choice pack can support reading and bounded comprehension with no speech analyser. Add a compiled provider only when the pack requires a capability that the existing NLP layer cannot provide. The shared engine must never split text on spaces, remove accents, infer gender, append a plural suffix or assume that one word equals one learning unit.

### Concrete portability test

| Same gameplay outcome | Spanish example | Japanese example |
|---|---|---|
| Request two apples | *Quiero dos manzanas.* | りんごを二つください。 |
| Shared slots | `item=apple`, `quantity=2` | `item=apple`, `quantity=2` |
| Pack-defined targets | Request with *quiero*, *manzana*, number and plural form | Request with ください, りんご, counter expression 二つ |
| What can be shared | Objective, quantity checks, evidence categories, hint policy | The same |
| What needs local authoring | Inflection, word order, accepted alternatives and audio | Segmentation, script, counter usage, accepted alternatives and audio |

The Japanese line is a design fixture for testing the boundary, pending linguistic review. Shipping a second language still requires authored and reviewed material, appropriate fonts and input, voice assets and compatible recognition models for speech. A translation file alone cannot deliver those capabilities.

### Pack lifecycle

1. Resolve the selected course, delivery locale and help locale. Bind a versioned pack and declared capabilities for this session.
2. Validate unique IDs, compatible schema, references, intent invariants, cue annotations, help resources and required fallback paths. Reject a broken variant before it can be selected.
3. Intersect declared features with the host's available devices, installed models and player settings. A pack cannot grant a capability the host lacks.
4. Prefer an eligible same-language variant. If audio is unavailable, offer a reviewed reading route where the game permits it. If no compatible target content exists, return a specific unavailable reason. Never silently deliver Spanish in a different course.
5. Pin the current pack revision until the encounter ends. A course switch closes the old encounter before the next one begins. Never apply a late recognition callback to the new profile.

## 4. What the player knows

### Knowledge is multidimensional

The primary key is **learner profile × target course × learning unit × skill**. A context such as cooking supplies evidence about use. All contexts update the same vocabulary record. Track only combinations encountered by the player.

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

If the adapter can resolve a word but cannot reliably classify the tense, credit the lexical sense alone. If it cannot resolve the sense, preserve an unclassified occurrence for the journal where allowed. Never turn an ambiguous transcript automatically into a new curriculum item. Distinguish “recognised in speech”, “repeated with help” and “used independently” in every count shown to the player.

## 5. From NLP and actions to evidence

### Adapter mapping

Start at the existing evaluated result. Do not re-run recognition or reimplement the core's decision logic. The adapter should consume the strongest public output actually available. This table is an integration checklist, subject to verification against the code.

| Input, where exposed | Bridge or host interpretation | If unavailable |
|---|---|---|
| Final transcript, locale and recognition quality | Observed utterance and reliability for the capabilities actually supported | Preserve an attempt without lexical assessment. |
| Resolved intent and semantic slots | Compare meaning with the authored interaction contract. | Preserve the existing game decision. Skip unsupported ability claims. |
| Matched vocabulary, forms or aligned spans | Map to reviewed unit IDs and distinguish forms from meanings. | Use reviewed whole-response mappings for unambiguous cases. Leave unmatched features unassessed. |
| Specific diagnostic | Record a targeted miss if reliable and genuinely tested. | Do not infer which word caused a wrong answer. |
| Pronunciation alignment or score | Use only for a validated pronunciation target and locale. | Leave pronunciation unassessed. |
| Decision and response feedback | Preserve current accept, clarify, retry and feedback behaviour. | Let the game use its existing fallback. |
| Game action or selected response | Compare with plausible alternatives and cues shown. | Record exposure if nothing sufficiently distinguishes understanding. |

An adapter can report **reliable**, **uncertain** or **unavailable** separately for meaning and each target. A clear purchase intent may coexist with an uncertain inflection. Validate reliability policy for each provider, locale and input mode against reviewed examples. A universal speech-confidence cutoff would imply comparability that the design cannot guarantee.

### Resolving a target

The smallest unit of assessment is one target and one skill in one encounter. An encounter is one opportunity with a stable prompt and its retries, including any hints. A new instructional step can open another encounter. A replay cannot.

1. Check profile, course, content revision, encounter and final attempt identity. Reject duplicates and callbacks for a closed or mismatched turn.
2. Identify what the interaction could actually test. Did the player have a choice? Was the word itself required? Was the correct item highlighted? Is the relevant audio or text known to have been presented?
3. Combine the pack's cue annotations with the help actually shown **before** the response. A hint opened afterwards cannot retroactively make an earlier answer assisted.
4. Require reliable evidence for a positive or negative assessment. An uncertain output, invalid microphone input, skip, timeout or unsupported alternative yields no scored result.
5. Record the observed evidence and its reason. Resolve one progression result per target and skill at encounter close.

| Result | Meaning | Effect |
|---|---|---|
| Exposure | Player saw or heard the material | Presentation history only |
| Supported success | Completed the target with a model answer, translation or relevant cue | Assisted history and an invitation to try independently |
| Independent success | Valid, reliable use or comprehension without answer-revealing assistance | Advance the relevant skill under section 6 rules |
| Clear miss | A reliable response directly contradicts a target that the encounter actually isolated | Bring forward review of that target |
| Inconclusive | Ambiguity, technical failure, valid bypass or no measurable response | No change to proficiency or review step |

**Retry policy.** For progression use the first conclusive result for each target and skill. A clear miss followed by a successful prompted retry records both attempts in history and one miss for scheduling. An uncertain attempt followed by a reliable unaided answer can count as independent. A revealed answer remains a cue for the rest of that encounter. Repeating a response after seeing the solution cannot erase the earlier evidence.

**Negative evidence deserves particular caution.** Selecting one apple instead of two after a number-only contrast can support a quantity miss. Choosing the wrong basket when colour, object and quantity all differ cannot identify three forgotten words. A player may intentionally walk away, choose another recipe or answer with a synonym. These are poor grounds for a penalty.

### Examples that should survive review

| Observation | Credit | Withhold |
|---|---|---|
| Player reads *Bate los huevos* aloud from the recipe. | Exposure and supported speech if recognised | Independent recall of *batir* |
| Player hears *Dame la cuchara* and chooses the spoon among fork, spoon and knife with no visual hints. | Listening evidence for the spoon contrast | Spoken recall or full command grammar |
| Player says *Quiero dos manzana* and the merchant correctly resolves two apples. | Request ability, quantity and lexical meaning where reliably identified | Plural accuracy. Record a miss only with a reliable, targeted form assessment. |
| Player says a valid synonym for *cortar*. | Intended action and any observed alternative | A miss on the unused preferred verb |
| Player repeats *cortar* ten times while testing a microphone. | Diagnostic log only | Ten independent practice results |
| Player quickly crafts 30 axes. | Game production history | Evidence of understanding or speaking any Spanish |

## 6. Progression, retention and player level

The following is a deliberately inspectable starting policy for playtests. Its numbers are provisional tuning parameters. They have not been validated as estimates of human memory. Version the policy with each decision trace.

### Which clock to use

The reusable core accepts an ordered integer practice index. The host chooses its clock policy. The following calendar convention is a Vocaterra default. A different host may use lesson sessions without changing the learner model. Never mix clock policies in the same profile without a migration.

A **practice day** advances once on the first eligible learning interaction on a later local calendar date for the active profile. Count at most one step per date, even across restarts or multiple worlds using the same profile. A new date after a month away advances one step. In-game sleep, accelerated seasons, changing the UI language and repeated logins cannot age the profile. Persist the assigned index on each event and use it during replay.

For v1, define an eligible interaction as a presented learning encounter with an attempted response or an assessed game action. Passive ambience, microphone tests and automated crafting do not advance the clock. Before selection, use a provisional next index for a later date. Commit it only with a qualifying encounter. A clock moving backwards cannot reduce or advance the stored date. Offer an optional warm-up after a long absence without applying mass demotions.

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

Use review intervals of **1, 3, 7, 14 and 30 practice days**. A step of `-1` means independent scheduling has not started. Keep the history of all resolved attempts, but take at most one progression decision per unit, skill and practice day. In v1 the first conclusive encounter that day wins. An inconclusive encounter consumes no opportunity. A later independent success still appears in history and contributes to breadth and attainment.

```text
applyDailyResult(state, result, day):
    if result is exposure or inconclusive: return
    if state.lastPolicyDay == day: return
    state.lastPolicyDay = day

    if result is independent:
        if state.step == -1 or day >= state.dueDay:
            state.step = min(state.step + 1, 4)
            state.dueDay = day + intervals[state.step]
        state.missStreak = 0

    if result is supported:
        if state.dueDay is unset: state.dueDay = day + 1

    if result is clearMiss:
        state.step = max(-1, state.step - 1)
        state.dueDay = day + 1
        state.missStreak += 1
```

Apply attainment history updates **before** this policy. A supported reply never resets an existing due date. An early independent use can clear recent difficulty but cannot repeatedly push a due date forward. After two consecutive clear misses, mark “needs support” until independent success and offer an easier route. Supported or inconclusive replies do not increase the streak. If no due day exists, mark readiness unassessed. Otherwise compare it with today's index, unless the support flag takes precedence.

The one-decision rule is intentionally conservative. A prompted warm-up can prevent later success from affecting that day's interval. Log how often this happens. If it systematically delays learners, test a policy that promotes a later genuinely independent response in a different encounter. Keep that experiment separate from v1.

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

Day 4 assumes another activity already qualified that date. Quick-cook alone does not advance the clock. All rows refer to spoken production. Listening, reading and related forms have independent histories.

### Estimating the player's level

Start new players with a self-selected support preference and a few low-pressure encounters. Confident speakers may skip introductions. A preference changes initial presentation without creating fictitious successes. Preserve explicit accessibility settings even after repeated success.

Build a profile by **ability × skill × curriculum band**. The pack lists the required targets for each ability in each band, with a fixed versioned denominator. Derive three counts from that set.

- **Assessed** counts targets with a reliable independent success or clear miss in the specified skill.
- **Demonstrated** counts targets with at least one independent success.
- **Ready** counts demonstrated targets with current readiness.

For example, if a shopping band has ten spoken targets, eight assessed, six demonstrated and four current, show “6 of 10 used independently · 2 ready for review · 2 still untested”. The two assessed without success remain visible as practice candidates. No unknown item is silently counted as failed.

A first selection heuristic allows the next **content band** when at least 80% of required targets have been independently demonstrated across the set, on at least three distinct practice days in total. Use the highest contiguous qualifying band for that ability and skill. For small sets use the ceiling of the count threshold. An empty set yields insufficient evidence. Offer local extra help for weak targets instead of repeatedly changing the whole band. Never average reading and speech into a single gate or claim a certified CEFR level.

## 7. Practice selection and the Language Director

### Two decisions at different times

**Before a turn**, the Director asks which eligible version would help most. **After the turn**, the learner model updates from what actually happened. Selection itself awards nothing. A session may contain many ordinary turns with no optional review.

1. The game supplies an intent, exact slots, outcome reference, allowed modalities, context and whether an extra exchange is acceptable.
2. The catalogue filters candidates by course, locale, resources, prerequisites and gameplay equivalence. Reject mismatched quantities, new time limits, changed destinations and unsupported reply modes.
3. Use the player's chosen help settings and the local ability profile to limit difficulty. For ordinary beginner turns, prefer one new target at most. If the required line has more, supply help and avoid adding a separate challenge.
4. The scheduler ranks only targets the remaining variants can actually elicit. Hearing a line containing *cortar* cannot satisfy an overdue spoken-recall goal.
5. Choose the strongest matching candidate, then the least recently presented variant, then stable ordinal ID. A variant receives the score of its best eligible target only. Long lines cannot win by carrying more tags.
6. Present the selection and record a trace. If no practice fits, use the normal reviewed variant with the appropriate assistance.

### First scheduling policy

Use the following ordered categories. Within each category rank by oldest due day, then fewest independent contexts, then stable unit ID. Treat an absent due day as later than any scheduled day.

| Priority | Situation | Director response |
|---|---|---|
| 1 | Needs support | Offer a model, a simpler clue or a meaningful choice. |
| 2 | Due and independent | Elicit recall without giving away the target. |
| 3 | Due with only supported success or a previous miss | Offer a short attempt with help available. |
| 4 | Independent in just one setting | Try a different setting when the activity allows. |
| 5 | New curriculum target with prerequisites met | Introduce it through a natural interaction. |
| Default | No suitable candidate | Continue normal play. |

Use priorities to choose among compatible candidates. A due verb in a private practice list cannot cause an NPC to replace an important story line with an unrelated exercise.

### Assistance, pacing and failure

- Start unfamiliar structures with fuller hints. After independent success offer a lighter prompt. After establishment default to the natural variant with help on demand. A player-selected minimum level of support always wins.
- Use one planned focus target per turn. Additional verified language may be recorded incidentally. Do not interrupt routine movement, harvesting, repeated block placement or danger.
- As a starting budget, allow at most one optional extra exchange per five completed ordinary interactions. Start with no budget, cap it at one, and consume it only on presentation. Adapting an existing line costs no additional turn.
- Avoid proactively targeting the same unit and skill during the next three completed encounters. Player-requested practice and an immediate clarification are exempt. Respect a dismissal for the rest of the session.
- If no microphone is available, switch to an allowed reading or selection route and credit only what it demonstrates. For a deliberately speech-specific lesson, offer retry or defer and keep the spoken goal pending.
- If the model, pack or scheduler fails, return the game's approved default interaction where available. Preserve the quest or recipe state and log an actionable reason.

### Decision trace example

> Workshop, turn 42. The player has independently understood *cortar* but spoken it only with help. Spoken recall is due. Three variants passed gameplay checks. One included the answer and one required an unavailable voice clip. The Director chose “¿Qué tienes que hacer con las tablas?” with a hint available. The player said “Tengo que cortar las tablas.” The adapter identified the verb reliably. The journal recorded independent speech for the verb and cued use of the obligation frame.

A developer should be able to inspect the candidate IDs, exclusion reasons, current policy and content revisions, winning target, cues and resulting evidence without opening raw audio.

## 8. Applying the system to game activities

### Vocaterra

| Host activity | What the player wants | Opportunity supplied by the host | Guard against false evidence |
|---|---|---|---|
| Cooking | Make an omelette | Hear the recipe, explain the next step, use a quick recipe or choose guided practice | Reading the full step counts as assisted. Quick production gives no language credit. |
| Blacksmithing | Complete a tool order | Confirm the metal, quantity or deadline with a customer | A successful hammering minigame says nothing about grammar. |
| Farming | Prepare before rain | Interpret a time condition or explain a plan for tomorrow | Repeated watering does not multiply recall credit. |
| Carpentry | Build a table | Explain what to cut or follow a placement instruction | A marked destination removes the spatial contrast. |
| Herbalism | Locate a fictional ingredient | Distinguish plant descriptions using colour and location | A unique glowing plant makes the answer obvious. |
| Companion | Direct a dog | Give a command without the complete sentence on screen | A radial menu supports recognition only where choices test meaning. |
| Trading | Buy two apples | Ask for goods, quantity and preferences | Successful trade and accurate grammar can diverge. |

### Recipe mastery and the seven-day proposal

Keep `RecipeProgress` in the game. It owns discovery, successful preparations, unlocked shortcuts and workshop requirements. A host-authored recipe links steps to course units, for example `beat_eggs → es.lex.batir.beat`. On opening the recipe, ask the scheduler for relevant due targets. A review should be possible without consuming ingredients twice.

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

**Architectural test.** Reuse the same assemblies and Spanish course in both games. Feed equivalent normalised observations with the same time, policy and baseline state. Expect the same learning result. Different presentation, different goals and different save implementations are legitimate host differences. Sharing a library does not automatically share player data.

## 9. Implementation contracts and content

### Proposed .NET surface

The following is a small illustrative API for `GlossaKit.Learning`. Concrete storage types, pack loaders and adapters remain outside it. Keep the public dependency surface to .NET types and types owned by this library. In production, validate input and take immutable copies at boundaries.

```csharp
using System.Collections.Generic;

namespace GlossaKit.Learning;

public enum Skill { Listening, Reading, Speaking, Writing, Pronunciation }
public enum Signal { Presented, Demonstrated, Contradicted, Unresolved }
public enum Reliability { Reliable, Uncertain, Unavailable }
public enum Cue { None, Partial, AnswerShown, Unknown }

public sealed record Target(string UnitId, Skill Skill);

public sealed record Observation(
    string AttemptId, int Order, Target Target, Signal Signal,
    Reliability Reliability, Cue Cue, bool IsolatedContrast,
    string Source, string Reason);

public sealed record Encounter(
    string EventId, string ProfileId, string CourseId,
    string CourseVersion, string ContextId, int PracticeDay,
    long Sequence, IReadOnlyList<Observation> Observations);

public sealed record SkillState(
    int Step, int? DueDay, int? LastPolicyDay, int MissStreak,
    int SupportedCount, int IndependentCount, int ClearMissCount,
    int IndependentDays, IReadOnlyList<string> IndependentContexts);

public sealed record PracticeNeed(
    Target Target, int Priority, int? DueDay, string Reason);

public interface ILearnerModel<TSnapshot>
{
    TSnapshot Apply(TSnapshot previous, Encounter encounter);
    SkillState Inspect(TSnapshot snapshot, Target target);
}

public interface IPracticeScheduler<TSnapshot>
{
    IReadOnlyList<PracticeNeed> Rank(
        TSnapshot snapshot, int practiceDay,
        IReadOnlyList<Target> eligibleTargets, string contextId);
}
```

The snapshot owns full histories or the counters and indices required to project them. `SkillState` is a read view. Construct the model with a validated course descriptor and versioned policy. Keep event ordering, time, policy and content explicit. No service locator, global active player or clock read inside the reducer.

**Normalisation contract.** `Presented` updates exposure only. A reliable `Demonstrated` result with no answer cue is independent if the assessment actually measures the target. A partial or complete answer cue yields supported success. An unknown cue cannot prove independence. A reliable `Contradicted` result requires an isolated, uncued contrast for a clear miss. Otherwise return inconclusive. A comprehension response with no isolated contrast cannot establish a specific word. An independently produced expression can be positive evidence even if other phrasings were possible.

**The bridge is replaceable.** Its public implementation may accept concrete NLP output, a list of relevant course targets and pack-specific mappings. It emits observations without performing progression updates. Host code adds action evidence, presentation facts and actual cue state. Bindings must preserve attribution by attempt and target. Never supply a provider DTO, an NPC object or a callback into the world inside a learner snapshot.

### Host interaction contract

One reviewed Spanish variant for the workshop might be represented as follows. The example uses the same verb in the kitchen and workshop, with the obligation frame cued by the question.

```json
{
  "intentId": "workshop.confirm_next_action",
  "contract": {
    "action": "cut",
    "object": "boards",
    "outcomeId": "workshop.action_confirmed"
  },
  "variantId": "es.workshop.next_action.open.1",
  "courseId": "es",
  "locale": "es-ES",
  "prompt": "¿Qué tienes que hacer con las tablas?",
  "responseMode": "speaking",
  "targets": [
    { "unitId": "es.lex.cortar.cut", "role": "opportunity", "cue": "none" },
    { "unitId": "es.pattern.tener_que", "role": "opportunity", "cue": "partial" }
  ],
  "hints": [
    { "id": "verb", "text": "cortar", "reveals": ["es.lex.cortar.cut"] }
  ],
  "fallbackVariantId": "es.workshop.next_action.choice.1"
}
```

The contract represents a conversational confirmation. It does not itself consume boards or apply cutting. A target marked `opportunity` is optional evidence. The game evaluates the accepted meaning independently. The authored fallback must implement the same outcome and annotate the different input mode.

### Portable evidence record

This example shows the normalised **response** portion of turn 42 after the bridge and host have merged their observations. The prompt and audio history can be linked by the same stable event ID. Use explicit enum strings and camel-case fields in serialised fixtures.

```json
{
  "eventId": "profile-a.es.42",
  "profileId": "profile-a",
  "courseId": "es",
  "courseVersion": "1.0",
  "contextId": "workshop",
  "practiceDay": 3,
  "sequence": 42,
  "observations": [
    {
      "attemptId": "42.1",
      "order": 1,
      "target": { "unitId": "es.lex.cortar.cut", "skill": "speaking" },
      "signal": "demonstrated",
      "reliability": "reliable",
      "cue": "none",
      "isolatedContrast": false,
      "source": "speech",
      "reason": "reviewed_lexical_match"
    },
    {
      "attemptId": "42.1",
      "order": 2,
      "target": { "unitId": "es.pattern.tener_que", "skill": "speaking" },
      "signal": "demonstrated",
      "reliability": "reliable",
      "cue": "partial",
      "isolatedContrast": false,
      "source": "speech",
      "reason": "frame_in_question"
    }
  ]
}
```

**Expected projection.** Given the day 2 state in section 6, the first observation moves the verb from step 0 to step 1, due on day 6. The second adds a supported use of the construction. With no earlier record for that construction its first due day is 4. An accidental duplicate delivery changes neither record.

### Authoring and validation

- Create one canonical gameplay contract and link all variants to it. CI compares invariant parameters and outcomes. A language reviewer verifies naturalness, ambiguity, accepted alternatives, register, cues and audio. Static slot checks alone cannot detect a mistranslation.
- Ask content authors to tag only learning targets they can meaningfully assess. Most ordinary lines can remain plain dialogue. If a unit lacks a binding, degrade to exposure or unassessed interaction.
- Build indices by intent, locale, modality and unit ID at load time. Rank the small offered set on demand. Never scan the entire course or event log every frame.
- Validate conflicting IDs, broken references, prerequisite cycles, invalid skill mappings, stale assets, silent answer leakage and fallback loops. Treat unsupported provider features as explicit capability failures.
- Create reviewed positive, alternate, uncertain and negative response fixtures. A new pack should pass the same portable contract tests plus its language-specific tests.

## 10. Persistence, migration and the journal

### Ownership and recovery

The host owns files, accounts, clock assignment and persistence transactions. The learning library owns the definition of the portable snapshot, its projection rules and policy version. Start with a profile scoped to the current game save and course. Keep the profile ID separate from the world ID so a future import is possible.

| Record | Required contents | Purpose |
|---|---|---|
| Profile header | Profile and course IDs, schema and policy versions, course revision, clock policy and last assigned day | Reject incompatible input and reproduce scheduling |
| Encounter log | Immutable normalised observations, event ID, sequence, assigned practice day, provider and binding revisions, source metadata | Replay evidence and explain what changed |
| Snapshot | Per-target estimates, independent-day indices, counts, due dates, revision and applied sequence | Fast load and selection |
| Host interaction history | Presented variant, help timeline, attempt IDs, recognised forms where allowed, links to the existing journal | Explain cues and show the player's actual words |
| Director state | Recent targets and variants, pacing budget, current encounter identity | Restore a consistent experience without repeating challenges |

Use the existing game save mechanism where feasible. Store a learning event or pending-delivery record together with the resolved game interaction. Apply it once by a unique event ID and ordered sequence. Save the snapshot and applied sequence together. If storage cannot commit these in one operation, resume from the last good snapshot and replay the durable pending entries. Do not repeat purchases, rewards or world actions during learning replay.

A duplicate with the same ID and payload is a no-op. A conflicting payload for the same ID is a data error. Hold gaps for recovery. A late transcript cannot revise a closed interaction silently. If correction is required, persist an explicit correction reference and rebuild the affected projection.

### Migration and privacy

1. Import existing word sightings and listen counts as legacy exposure. Preserve them even where no stable target mapping exists. Import supported or independent evidence only when the old data proves the distinction.
2. Map legacy entries through reviewed aliases. Make the import idempotent by source revision and stable row ID. Keep a pre-migration backup and compare totals before committing.
3. Use explicit mappings for renamed IDs. For a split into multiple senses, retain the historical record as ambiguous unless evidence disambiguates it. Never copy full mastery into every new sense.
4. Preserve the original projection version for reproducibility. Test revised scoring against a copy before migrating a save. Historical events without the needed signal remain unknown. Replay cannot reconstruct an inflection the adapter never recorded.
5. Avoid storing raw audio in the learning log. Link to existing journal recordings only when enabled. Keep transcript and audio retention optional and separate from compact learning facts. Deleting a recording must not break the model.
6. Support course reset, profile deletion and local export. Remove linked personal history on full deletion and prevent an old snapshot from repopulating it. Keep diagnostic traces free of raw utterances by default.

**Cross-game transfer is optional.** Start with independent saves. A later explicit export can carry course and policy revisions, a compatible clock basis, provenance and portable unit histories. Import only confirmed equivalent course targets. Never import quest state, shortcuts or relationship levels. For v1, do not merge concurrent progress from two games. Reusing code and synchronising people’s progress are separate product decisions.

### What the player sees

The journal should answer three questions in plain language.

| Player question | Example display |
|---|---|
| What have I said? | “You used *corté* yesterday. Hear your example.” Show audio only if available. |
| What can I do? | “You have used *cortar* independently in the kitchen and workshop.” |
| What would help next? | “Try explaining how to beat the eggs without the recipe. You last used *batir* with a hint.” |

Let players filter by situation, vocabulary, expressions, ability and modality. Offer replay, supported practice and independent practice. Keep hints available even when automatic assistance fades. Do not display recognition uncertainty as a personal failure. The developer view may additionally show decisions and rejected candidates.

## 11. Verification and playtesting

### Automated acceptance cases

| ID | Test | Required result |
|---|---|---|
| A01 | Build the two cores independently and inspect transitive references. | Neither depends on the other, Vocaterra, MonoGame or host assets. Only the optional adapter needs both. |
| A02 | Run a 2D text-choice fixture without speech binaries, models or microphone. | Reading evidence and scheduling work. Speaking remains unassessed. |
| A03 | Run an NLP-only tool without learner storage. | Existing language analysis remains usable. |
| A04 | Replay the same ordered observations with the same clock, course and policy in two hosts. | Equivalent snapshots and ordered practice needs. |
| A05 | Load a second course with different script and unit mappings. | No learner code changes, whitespace assumptions or cross-course credit. |
| E01 | Replay a prompt ten times, then read the answer aloud. | Exposure and supported speech only. |
| E02 | Confirm the workshop turn in section 9. | Independent verb, cued construction, unchanged task semantics. |
| E03 | Accept a valid synonym. | Goal succeeds. Preferred unused term receives no miss. |
| E04 | Submit uncertain speech, a clear retry, then duplicate callbacks. | One conclusive assessment and one gameplay outcome. |
| E05 | Give a wrong answer, reveal the solution and repeat correctly. | One clear miss if isolated, prompted retry retained, no unaided success. |
| E06 | Deliver the correct item using a map marker or matching subtitles. | No unsupported audio-only credit. |
| E07 | Record a recognised lexical sense with an uncertain form. | Word history updates without a conjugation claim. |
| P01 | Replay the day-by-day example in section 6. | Final step 2 and due day 22 for spoken *cortar*. |
| P02 | Reopen a save several times, advance the game season, then return a month later. | One additional practice day on a qualifying later date. No mass demotions. |
| P03 | Offer an overdue speaking target only through a listening line. | Scheduler cannot treat the line as spoken practice. |
| P04 | Apply the same quantity and reward through every approved variant and fallback. | Exact same outcome. No duplicated inventory effects. |
| P05 | Hold an overdue target while the player builds continuously. | No unsolicited interruption or block-placement penalty. |
| S01 | Interrupt a save after durable event write and before snapshot commit. | Load recovers once with no repeated world effect. |
| S02 | Import the same old journal twice. | Counts are unchanged on the second import. No invented recall. |
| S03 | Switch course during a pending audio turn. | Late callbacks never update the new course. |
| S04 | Remove recorded audio and rebuild from compact observations. | Equivalent learning state and no broken replay control. |

Use ordinary unit tests for policy transitions, generated sequences for invariants, reviewed golden fixtures for adapter behaviour and host integration tests for world effects. Tests must run without live speech models except for a separate provider-specific suite. Validate against anonymised or purpose-recorded samples before enabling negative speech assessments.

### What to learn from players

| Question | Compare | Warning sign |
|---|---|---|
| Is recall transferring? | First unaided attempts on familiar items in a different activity after a delay | High repetition counts but little success outside the original prompt |
| Is adaptation useful? | Hint requests, voluntary replays and independent success on matched tasks | Players repeatedly reopen hints the Director just removed |
| Do shortcut restrictions help? | Optional refresher versus seven-day suspension, with comparable opportunities | Abandoned recipes or lower return rates without better recall |
| Is assessment trustworthy? | Human-reviewed sample of accepted, rejected and uncertain attempts by input mode | Accents or equipment consistently trigger false misses |
| Is the game still enjoyable? | Voluntary conversations, continued play and brief player interviews | Players avoid NPCs, rush through voice prompts or abandon self-directed goals |

Keep counts and denominators together. Exclude technical failures from language accuracy and report them separately. Compare the same targets and assistance levels. Early playtests should guide design changes, not be presented as proof of measured language proficiency.

## 12. Delivery plan and open decisions

| Phase | Deliverable | Exit condition |
|---|---|---|
| 0 · Boundary audit | Map current NLP output, content IDs, journal, Director and save schema to this design. | One recorded interaction annotated with available, missing and unreliable signals. Existing public APIs preserved. |
| 1 · Portable core | Pure reducer, profile queries, explicit clock, policy, replay and small Spanish fixture. | Run a text-only host without NLP or game assemblies. Reproduce section 6. |
| 2 · Optional bridge | Map current public NLP results using reviewed examples. Enable observation-only logging. | Distinguish supported from independent speech, alternative answers and uncertainty before adapting anything. |
| 3 · Vocaterra integration | Connect a kitchen step, a carpenter conversation and a market request. Add journal views and reviewed fallbacks. | Cross-activity evidence updates the same target. Variant changes preserve gameplay. |
| 4 · Adaptive selection | Turn on ranking, hint fading, optional refreshers and decision traces. | Playtest transfer, false assessments, pacing and shortcut policies. |
| 5 · Portability check | Run the same core in a tiny 2D or console host and a different-script fixture. | No game-specific branch in either core. No language-specific branch in the learner model. |

### First playable scope

Begin with three recurring situations, a dozen shared lexical senses, two constructions and one communicative ability. Include an ambiguous outcome, an alternate response, a hint and a no-microphone path in every applicable scenario. Expand towards 50 lexical targets, ten constructions and five abilities only once the core distinguishes the evidence correctly.

**First demonstration.** A beginner reads *cortar* aloud while cooking. The carpenter later gives them an opportunity to supply it unaided. Back in the kitchen, the guide reduces help for *cortar* while retaining help for *batir*. Load the same normalised observations into a second host and inspect the same learner result. Neither host has to know how the other works.

### Decisions to keep open

- Decide whether the shipping profile belongs to a save or a player across multiple worlds after testing the first host. Keep cross-game import explicit.
- Verify which current NLP outputs support reliable lexical, grammatical and pronunciation claims. Ship fewer estimates if the provider cannot justify them.
- Compare seven-day shortcut suspension with optional review before committing the mechanic across professions.
- Revisit review intervals, learner bands and hint pacing using actual play data. Keep the initial values configurable rather than spreading constants through gameplay.

The most important implementation milestone is a complete round trip across two activities and a second host. It establishes that learning travels with the player’s demonstrated ability while the rules of each game stay local.
