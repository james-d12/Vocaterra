# Open items

One page for what is not finished: the decisions only the owner can make, the things only the owner can do, the work that is planned but
not built, and the known gaps. It is an index, not a source: each row points to the document that holds the detail, and that document
wins if the two disagree. The orchestrator updates this page in the same change that opens or closes an item (a decision answered, a
milestone gated, a pull request merged).

Last checked against `main`: 2026-11-15 (after pull requests #64, #65 and #66). Work on open pull requests is named but not described.

## 1. Decisions for the owner

| Id | Decision | What waits on it | Detail |
| --- | --- | --- | --- |
| Core D8 | Online or offline core | M25 (the tutor), the shape of M23 | [nlp/decisions](nlp/decisions.md) |
| Core D9 | Determinism strictness ("replay-exact", ADR 0010) | M20 onward, the tutor | [nlp/decisions](nlp/decisions.md) |
| Core D10 | MPL-2.0 for unmodified libraries (the GPL and LGPL half is decided) | M20's tagger choice | [nlp/decisions](nlp/decisions.md) |
| Core D11 | Cloud cost cap for a tutor | M25 | [nlp/decisions](nlp/decisions.md) |
| Core D13 | Pronunciation ambition | Follows M24's speech check | [nlp/decisions](nlp/decisions.md) |
| Core D14 | German: the variety, the tagger route, content trust | M36 to M48 | [nlp/decisions](nlp/decisions.md) |
| M79 | The typo slip: a new `vocab.spelling` tag or `vocab.unknown`; a suggestion list on `ErrorTag`; the typo's weight | M79 | [core plan](nlp/implementation-plan.md) §5 |
| M67b | Answer-set verb forms: parked, because it fails 32 game tests that pin V14's design | QA-language-5 and 10 | [core plan](nlp/implementation-plan.md) §5, [QA triage](qa-reports/README.md) |
| D-game-1 | The final engine (MonoGame or Godot .NET) | The optional P10 spike | [game/decisions](game/decisions.md) |
| D-game-22 | The review of village phase B; the four provisional village voices | Recording a rejected voice again | [game/decisions](game/decisions.md), [village plan](game/village-plan.md) section 5 |
| D-game-23 | Confirm or change the adaptation design's section 18.2 recommendations 1 to 20 (adopted provisionally) | The adaptation's final shape | [game/decisions](game/decisions.md) |
| D-game-23 | Decision 19 (heard and read evidence), decision 20 (grant values), and the items of activities-plan section 12 still proposed | The provisional values of W06 and W08 | [game/decisions](game/decisions.md), [activities plan](game/activities-plan.md) section 12 |
| D-game-23 | W09 (imperatives in lessons) and W30 (the recipe book): authorise or not | Both milestones | [activities plan](game/activities-plan.md) |
| D-game-24 | The cost of death; design decisions 13, 15 and 17 (conditions, expansion, relaxed needs) | The needs' tuning; the owner's settings page | [game/decisions](game/decisions.md) |
| D-game-26 | Should a dammed river drain? (Sources never drain today.) Not yet recorded as a decision | Nothing | [water plan](game/water-plan.md) section 8 |
| D-game-30 | Orders are offered and taken on (issue #54, PR #57, proposed): confirm the design, the wording of the eight new lines, and whether a declined order returns the next day (built) or at the next talk | Nothing; built on `fix/quest-giving` | [game/decisions](game/decisions.md) |
| Backlog | R05, R11, R12, R14, R15, R18: the pre-check stopping early, a title screen (now Q01, D-game-37), adaptive pacing, a numbers lesson, more NPCs, an orders loop; before or after the first pilot | The X series' follow-ups | [improvement backlog](research/2026-10-23-improvement-backlog.md) section 5 |
| German | Whether to add German as a course, and the German report's decisions 1 and 4 to 7 (variety and register, content trust, voices, scope); decisions 2 (bundle shape) and 3 (saves) are settled by D-game-41 | A German course, after CL15 | [German in the game](research/2026-11-04-german-in-the-game.md) section 8, [content-layers plan](game/content-layers-plan.md) |
| Mobile | Six questions, in no decision register | Nothing planned | [mobile feasibility](research/2026-10-30-mobile-feasibility.md) section 6 |
| Core systems | Items as data, instructions as content, the learner signal; the cast's size; specialist words against the A2 gate | W12 onward | [core systems review](research/2026-11-01-core-systems-review.md) section 5 |
| Settlement, after the first slice | The larger village with more interiors (the proposal's phase 6): register it or not, after a playtest of the first slice. Phase 7, the larger valley, is taken over by the B series (D-game-34). The first slice's own choices were answered on 2026-11-10 (D-game-32) | Those phases' milestones | [settlement plan](game/settlement-plan.md) sections 7 and 8.6 |
| Playtest | Sessions 7 to 10: a late-start profile, the battery's size, testers with A1 Spanish | "Not planned" | [playtest](game/playtest.md) section 14 |

Deferred by the owner and not to be raised: core D1's remainder and D4, and D-game-12 (a competent Spanish reviewer).

## 2. Waiting on the owner's action

| Item | What | Detail |
| --- | --- | --- |
| Pull requests | None open on 2026-12-02; #51 (`feature/german`) was closed unmerged on 2026-11-30 | GitHub |
| Content layers | Trimmed and parked (2026-12-07): CL12 to CL18 and CL22 wait for a second language; CL19, CL20 standalone; the layout seam is frozen with two `LayoutSource` bugs to fix before it is used (plan, status section); PR #91 in review | [content-layers plan](game/content-layers-plan.md) section 4 |
| Listening | Every speech file, none marked (the count is the checklist's "To hear" line) | [speech checklist](game/speech-checklist.md) |
| Pre-flight | The owner's pre-flight, steps 1 to 7; the next-day recall has never been run | [playtest](game/playtest.md) section 12 |
| W11 | The bread pilot: three tester sittings, delayed recall, the go or no-go | [activities plan](game/activities-plan.md) |
| X07 | The mic lab and the real-GPU bench: only the owner can run them (the tools are still planned) | [game plan](game/implementation-plan.md) section 4.5 |
| M24 | 100 to 200 recordings of real learners (declined for now, 2026-11-06) | [core plan](nlp/implementation-plan.md) §9 |
| Housekeeping | The merged milestone branches on the remote; old worktrees | [village plan](game/village-plan.md) section 5 |

## 3. Planned, not built

| Series | Items | State | Detail |
| --- | --- | --- | --- |
| After the B series | On `feature/world-next` (cut from `main` 2026-11-18, D-game-34 item 61): the chunk-speed series B35 to B40 first, then B32 to B34, B23 (propagated light), B16 (regions), B19 (documented only; the owner's go), the caching ideas, and the open findings (cave mouths rare near the start, far-view seams on water, spruce leaf seams, the taiga's trees, and more) | after PR #72 | [handover](handovers/2026-11-19-2035-lod-lifecycle.md) |
| Core | M86, O9's double silent h (fuzz seed `8HYgz_I9Ysn1`; a silent-h failure of `PronunciationFuzzTests` on "oh hundan", seed `9MOxzRBVGLK4`, was seen once on 2026-11-10 and may be the same family; the same day `PipelineFuzzTests.OpenFallback...` once had `fallback:second-chosen` at 4 against its minimum of 5, a thin margin) | open: launched 2026-11-08, nothing landed | [core plan](nlp/implementation-plan.md) §5 |
| Core | M120 to M129: the CL series' core part (the agent shorthand, defaults and several files per kind, the layout source; `Convert()` removed by M126); the block M120 to M139 is the series' | done to M129 (2026-12-08, D-game-41) | [core plan](nlp/implementation-plan.md) §5 |
| Core | M27a2, M28b, M28c, M28d, M29a, M29b, M29d, M29i | proposed | [core plan](nlp/implementation-plan.md) §5 |
| Core | M20 to M25: tagger, LLM drafting, oracles, intent classifier, speech check, tutor | unscheduled, behind D8 to D13 | [core plan](nlp/implementation-plan.md) §9 |
| Core | M36 to M48, German | recorded on `main`; M36 to M39 and M43 begun on `feature/german`, whose PR #51 was closed unmerged on 2026-11-30 | [core plan](nlp/implementation-plan.md) §11 |
| Core | M68, CI timing budgets | only if a timed test fails on CI | [core plan](nlp/implementation-plan.md) §5 |
| Game W | W12 to W21: items as data, durability, the axe handle, dishes, the beacon, farming, the notice board, prices | planned | [activities plan](game/activities-plan.md) |
| Game W | W22 to W29 | held until the pilot's data; the first bought plot and the stake moved to the Y series (D-game-32) | [activities plan](game/activities-plan.md) |
| Game B | B00 to B16: a tall procedural world round hand-crafted regions (biomes, ranges, rivers, lakes and sea; caves, lava, rock layers and ores; the pass out of the valley, opened by the lessons) | registered 2026-11-15 (D-game-34); in progress on `feature/biomes` | [biomes plan](game/biomes-plan.md) section 4 |
| Game I | I00 to I10: items as data, the bag and its backpack slot, clothing, armour, cosmetic, accessory and off-hand slots, temperature and warmth, gear on the player, durability, sort and trash | accepted 2026-11-15 (D-game-35); I00 done 2026-11-15 (section 4.15 of the game plan); I01 and I06 wait for the owner's word; overlaps the biomes series on temperature (both describe `PlaceTemperature`) | [inventory plan](game/inventory-plan.md) |
| Game K | K01 to K08: building, the oak set (log, planks, stairs, slab, fence, gate, door, trapdoor), a per-cell state byte, shaped collision and drawing, half-block steps; the land rules in the valley only | decided 2026-11-27 (D-game-36); K00 to K07 done; K08 done (2026-11-29); K09 (a table the player can make) done (2026-11-29); QA world (2026-11-30) found two bugs, fixed by K11 and K12, and K10 fixed a CI flake (2026-11-30); QA ui (2026-11-30) found three, fixed by K13 and K14 (2026-12-01); K15 (wood places as a log, planks crafted; 2026-12-01); PR #82 ready for review | [building plan](game/building-plan.md) |
| Game C | C09 (assessed); C10, the authoring CLI, is replaced by CL05 and CL17 (D-game-41) | C09 not to start unless the owner asks | [content plan](game/content-plan.md) |
| Game CL | Content in layers: CL00 to CL11, CL21, CL23 to CL25 on `feature/content-layers` (PR #91); the authoring CLI removed (CL23); CL12 to CL18, CL22 parked; CL19, CL20 standalone | trimmed 2026-12-07 (D-game-41) | [content-layers plan](game/content-layers-plan.md) section 4 |
| Game Z | Z01 to Z14: lessons that build on each other (a recycled spine, after Paul Noble's courses), the player's name, the new first lesson and Luna's classes, then the village lessons re-cut; the core's M102 for the opening | paused by the owner 2026-12-04 (D-game-38): lessons 1 to 9 built (1 to 7 on `main`, 8 and 9 in PR #93); next the Z11b fix, then Z12 to Z14 (lessons 10 to 13); [handover](handovers/2026-12-04-2338-lessons.md) | [curriculum plan](game/curriculum-plan.md) |
| Game ON | The first journey with Luna, journal practice and village expansion | [Milestones and dependencies](game/implementation-plan.md#423-the-first-journey-and-village-life) | [Onboarding plan](game/onboarding-plan.md) |
| Game X | X07 the owner's tools, X09 playtest tooling | planned | [game plan](game/implementation-plan.md) section 4.5 |
| Game P | P10, the Godot spike | optional | [game plan](game/implementation-plan.md) section 4 |
| Game U | U03, U04; any visual redesign | after the pilot; a redesign is not planned | [game plan](game/implementation-plan.md) section 4.9 |
| Tests | T6's follow-ups (a) to (h) | open, judged on the numbers | [test performance](process/test-performance-plan.md) |
| CI | SonarCloud, speech models in CI, the scripted runs as CI tests, the cross-platform matrix | not planned | [game plan](game/implementation-plan.md) section 4.6, [known gaps](nlp/known-gaps.md) |
| Release | The GPL-free sherpa-onnx pin (D2, ADR 0007), an app-local ICU (ADR 0006), the wav2vec2 and e5 ONNX pins | blocks any distribution | [known gaps](nlp/known-gaps.md) |

## 4. Open bugs and known gaps

| Source | Items | Detail |
| --- | --- | --- |
| GitHub issues | Bugs #52, #53, #54, #55; features #14, #23, #49 | GitHub |
| QA triage | QA-language-5 and 10 parked (M67b); QA-2026-11-06-ui-3 partly fixed; QA-2026-11-12-progression-3 (the scripted walker gives up at a tree on one long leg) open; whether «quiero …» at the baker or the mayor should count as a transfer of `pedir-agua` (the phrase mapping, Y14) is the owner's; the class offer's shown verdict is rewritten, not graded at its own prompt (Y14) | [QA reports](qa-reports/README.md) |
| Orders (from main, issue #54) | Domingo offers the session-6 axe order (`axe-handle`) on day one: `VoxelSession.OrderToOfferAt` never checks `Spec.ShownIn(Day)` (QA-2026-11-19-progression-2); the owner (2026-11-19): leave it for a fix on main, not the inventory series | [QA report](qa-reports/2026-11-19-progression.md) |
| Settlement (the Y series) | «mi campamento» unanswered in directions (the placed camp has no point or label) and the camp is no destination for the dialogue worker or navigation; one plot and one camp; no meals, comfort or warmth at the camp, no meals at the inn; planting needs the needs on; the take-back hint on scene planks; no plural key for the price; the outline's size limit (about 36 × 36) and its light; no reach limit for the stake beyond the aim; `patience` at the inn counts every line; the mayor says «Toma la estaca» and gives nothing while one is held, has no `no_room` at the stake's offer, and a miss ends his offer; the tent's steps can be climbed; a repeated "bag full" hint while packing; no scripted step uses the stake; `--sleep` sleeps anywhere while a fire is lit; the stepped tent's look; Rosa's and the mayor's speech wait for the owner's listening | [settlement plan](game/settlement-plan.md) §8.3 (the as-built notes), [game findings](game/findings.md) (Y04 to Y13) |
| Core intents (settlement) | «Quiero dormir aquí», «¿Puedo dormir aquí?», «Quiero comprar un terreno», «Quiero este terreno» are unread; «¿Tiene(s) una habitación?» reads as `state_have` | [settlement plan](game/settlement-plan.md) §9.4 |
| Core intents | «¿Tienes manzanas?» reads as `state_have`; «quiero algo de beber», «¿me enseñas a hacer pan?» and «Gracias, adiós.» are unknown (`soy Pedro` reads as `ask_name` since M102); «eso es grande» and «esto es bueno» read as `ask_what` (the keyword rule on `esto`/`eso`, left by M102); `guide-open` reads «no gracias» as `thank`; since M113 an NPC answers a negated description or future («No es caro», «No haré pan», now read with `Negated`) as if it were plain (needs `negated: true` transitions in the game), and a name the lexicon lacks is not read as a vocative before a clause; negation (M103) does not read `nadie`, `nada`, `ni` or a negation word with an adverb before the verb | [game findings](game/findings.md) (W04b, W08), [core findings](nlp/findings.md) (M78) |
| Core analysis | `fue` (ir or ser) not told apart; `nos veo`; `[WORD]` takes a mis-conjugated verb; recasts drop ¿ ? | [known gaps](nlp/known-gaps.md), [core findings](nlp/findings.md) |
| Core robustness | The replay envelope's copies are not cross-checked; the WAV sample-rate range; silent content defaults; the ONNX Runtime native collision | [known gaps](nlp/known-gaps.md) |
| Fuzz | The seed `0ybc3kyw33r3`: the correct «nosotras vemos» gets `vocab.wrong` (expected `nos`) at `farmer-open`; it replays every time and can fail a gate at random; a core milestone is proposed, none is registered | [core findings](nlp/findings.md) (the last entry) |
| Fuzz | `PipelineFuzzTests.OpenFallback…` asks for each fallback path 5 times in 300 random samples; `forced-same-intent` comes about ten times and fell to 4 once (the gate of Y04, 2026-11-11) and failed the first gate run of Y12 (2026-11-12) and one of Y07's agent's runs; a gate that fails on that message alone is run again; a core milestone is proposed, none is registered | [core findings](nlp/findings.md) (the last entry) |
| Fuzz | The seed `2zwDo8nRB_f7`: `ContentSchemaFuzzTests` (O15) calls removing the optional `supportLanguage` from the manifest undocumented; met once in three runs (Y06, 2026-11-11); a core milestone is proposed, none is registered | [core findings](nlp/findings.md) (the last entry) |
| Fuzz | The seed family `2tpLGUOSqj41`, kept recorded by the owner's choice; it can fail a gate | [village plan](game/village-plan.md) section 5 |
| Game, "not fixed" | The session card on an early quit; saves on the game loop; no `crash.save` inside a dialogue; colour-only signals; the unread `controls.json` | [game findings](game/findings.md) (X04, X05, X08, Menu) |
| Scripted runs | `r20-sleep` and `r30-no-classes` stop before the sleep (the camp checklist's wood step falls back when the torch is crafted, so no spare torch is given); captured again for the new opening in Y08 | [game findings](game/findings.md) (the Y series' first two milestones) |
| Village | The open points after the follow-ups | [village plan](game/village-plan.md) section 5 |
| Water | The open points after H12 | [water plan](game/water-plan.md) section 8 |
