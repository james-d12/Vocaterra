# The core's findings log

Section 5b of the [core implementation plan](implementation-plan.md) (decisions made during implementation), in its own file since
2026-11-09 so that the plan stays short enough to read at the start of a session. A reference elsewhere to "§5b" or "section 5b" means
this file. What is still open is collected in [open-items](../open-items.md).

> **Archive:** Earlier findings (October–November 2026) were moved to [docs/archive/nlp/findings-2026-10-to-11.md](../archive/nlp/findings-2026-10-to-11.md).

- **M98, the fuzz suite's health: three items (2026-11-17; seed `7q7l8dSNG6n6`, the entries above).** Core only, no engine or pack change, goldens unchanged.
  (1) *A realisation-rate gate (the codebase review's T3).* `RealisationRateTests` draws 2 000 recipes of O3's stream, one case per fixed seed (`M98R<i>`), counts the recipes
  realised and the skips and rejected draws by reason for each pattern family (`catalog`, `skeleton`, `random`: the recipe's source), prints them, and pins two floors per
  family and for all: the share of recipes that gave a sentence, and the share of the realiser's draws that were kept (the re-roll rules show in the second first, since a
  later attempt usually makes a rejected draw good). Measured on `content/game-v1`: recipes realised catalog 99.57 %, skeleton 100 %, random 97.38 %, all 98.95 % (floors
  0.95, 0.95, 0.92, 0.95); draws kept catalog 95.12 %, skeleton 98.62 %, random 86.48 %, all 92.87 % (floors 0.90, 0.93, 0.80, 0.88: about five points under). The only
  skips are `numeral-next-to-article` and `adjacent-numerals`; the random family's largest rejected reason is `accent-variant-homograph`. `SkipBudgetTests` bounds each
  reason; this bounds the sum and the recipes lost for good. (2) *The fixed-seed coverage test varied.* Cause: CsCheck seeds only the first case of a run (the
  later ones draw from its own, freshly seeded state; the same fact `SkipBudgetTests` and `FuzzLanguageStreamTests` already work around), so `OpenFallback_TheGeneratorReachesEveryPath_OnAFixedSeed`
  ("seed `0M97OpenFall3`", M97) fixed one case in 300; the other 299 were random, the counts moved from run to run, and one dipped under the floor in B18's full run. Not the
  load, the environment, test order or shared state (`threads: 1`, no static state, nothing reads a clock). Fix: the fixed-seed run draws one case per seed
  (`M98Open<i>`, 300 cases), so its counts are the same on every run and inside a full run: three full runs of the project gave identical counts (first-trusted 65,
  forced-rejected 113, forced-replaced 9, forced-same-intent 13, loose-match 129, open-prompt 18, second-chosen 12, second-rejected 70, second-under-floor 115,
  sparse-coverage 65) while the random-seed run's counts differed each time (second-chosen 9, 14, 8); the floor `min(5, iterations / 60)` is unchanged and the lowest count is 9.
  (3) *`7q7l8dSNG6n6`, «alrededor».* Cause: `alrededor` is, in the lexicon, a masculine singular noun («los alrededores») and an adverb, both right. The pattern
  `[ADV]? [NOUN:item]? [VERB:aclarar] [VERB]` has an optional `[ADV]`; the realiser drew `alrededor` for `[NOUN:item]` and left the adverb out, and the matcher, which
  takes the first of the parses that tie, gave the word to `[ADV]`, so no item slot (the sentence is clean either way). A generator fault, like M73's `alternative-homograph`,
  not the engine's or the pack's: a noun that is also an adverb is now re-rolled in a pattern that has an optional or grouped `[ADV]` (`skip:noun-reads-as-adverb`); the
  oracle's relaxation for competing optional tokens is not widened. The seed passes; the stream digests of `FuzzLanguageStreamTests` did not move. Regression:
  `HomographRerollTests` section 7 (the analyzer's two readings, 5 000 draws of the pattern analyzed clean with their slots, the neighbour pattern with no `[ADV]` still draws
  `alrededor`). The silent-h seed `a2RKk5N6Ibt4` is untouched. Plan row text proposed: "M98 done: a realisation-rate gate (floors per pattern family), the fixed-seed
  coverage test truly fixed (one case per seed), and seed `7q7l8dSNG6n6` fixed in the realiser (a noun that is also an adverb is re-rolled beside an optional adverb)."
- **M99, two silent h's in a row (2026-11-17; seed `a2RKk5N6Ibt4`, the entry above).** Core only, goldens unchanged. *Cause:* «ah hambrientos» holds a silent h at the end of
  «ah» and another at the start of «hambrientos», and both insert an [h] at the same phone index (1, between the two a's), so the predicted-error generator makes two variants
  with identical phones and different spans. The learner's one extra [h] aligns at that index, and `PredictedErrorMatcher` tested each variant against the heard insertions
  without using one up, so both matched and both tagged. *Fix* (`PredictedErrorMatcher`): each heard insertion is claimed once; variants are taken in text order, so one extra [h]
  is one `pron.silent_h`, at the first word (the audio cannot say which of the two words the [h] belongs to; the rule is the first in the text, here «ah», the injected one). Two
  extra [h]s at the site give two tags, one per word. *Fuzz oracle:* an [h] injected at «hambrientos» is the same heard phones, so the oracle now expects the first site among the
  injectable variants with identical phones (still exactly one tag, with the tag, phones and span of that site); no check was relaxed otherwise. Regression: four facts in
  `GreedyPhoneScorerTests` (one h, two h's, an h at a lone second word, a silent h before a vowel word and a lone silent-h word). Plan row text proposed: "M99 done: one heard
  extra phone is one tag (a silent h ending a word and one starting the next no longer double-tag; the first word in the text gets it), seed `a2RKk5N6Ibt4` fixed."
- **M100, the lexicon load test on CPU time (2026-11-17).** Tests only (`tests/Vocaterra.Nlp.Tests`), no core or pack change, goldens unchanged. *Cause:*
  `GeneratedLexiconTests.LoadingTheBundleIsFastEnough` took the median of three wall-clock loads against 3 000 ms, so a busy machine (other agents' builds) made the gate
  fail (B24's report; the codebase review's T2). *Fix:* the test now measures the CPU time of this process (any thread) while `SpanishContent.Load` runs with hash
  verification, the fastest of three attempts, the same method as the game's `CpuTime` helper (B24). It sits in its own class, `GeneratedLexiconLoadTimeTests`, in a
  new non-parallel `Timing` collection (`tests/Vocaterra.Nlp.Tests/TimingCollection.cs`, the game's `TimingCollection` in the core's assembly), so it runs alone. *Measured*
  (sample bundle, machine at load about 10): attempts 582, 711 and 541 ms of CPU time, fastest 541 ms. *Budget:* 1 082 ms, twice the measured cost, so a doubling of the
  load's cost fails the test. The budget is strict (`<`), so a run at exactly a doubling fails too. Full suite: 12 643 passed, 0 failed, 8 skipped (unchanged from the base).
- **A fuzz seed on an adjective's gender (found 2026-11-17 by the B11c gate on `feature/biomes`; not changed, given to M101).** O3,
  `CorrectSentenceFuzzTests.CorrectSentences_AnalyzeClean_MatchTheirGrammar_AndYieldTheirSlots`, seed `3gcdMpDLcrQ4`: the pattern
  `[[NOUN:item]? [WORD:qty]? [ADJ] [PRON] ([PRON] [DET]|[DET]|[ART] [ART])?]` realised «Laná doloroso les» as a correct sentence; the
  analyser reports `gender.agree@5+8`, expected «dolorosa». It replays (`CsCheck_Seed=3gcdMpDLcrQ4`, fails the same), and the gate's two
  branches touched no core code (a game test file, a game test constant), so it is the core's: either the realiser paired a feminine
  item noun with a masculine adjective it should have agreed, or the analyser misreads «Laná»'s gender. To triage in M101.
- **M101, a fuzz seed on an adjective's gender (2026-11-17; seed `3gcdMpDLcrQ4`, the entry above).** Tests only (`tests/Vocaterra.Nlp.Fuzzing.Tests`), no core or pack change, goldens unchanged.
  *Cause:* «Laná» is not an item noun: it is a drawn name (`[WORD:qty]`, an invented syllable string), and its accents folded it onto the lexicon noun «lana» (feminine). The pattern
  `[NOUN:item]? [WORD:qty]? [ADJ] [PRON] ...` left the noun out, so the adjective had no head and the realiser gave it its default masculine; the analyser reads «laná» as «lana» (the lexicon
  folds accents, as the realiser's own `IsClosedClassOnly` knows) and agrees the adjective with it, hence `gender.agree` «dolorosa». Both readings of the analyser are right; the realiser's
  M62b re-roll (`name-read-as-noun`) covered a name that is a noun only after a determiner or a loose adjective, not before one. *Fix* (the realiser, `SentenceRealizer`): a drawn name that is
  a lexicon noun (accents ignored) right before an adjective that belongs to no noun is re-rolled (the same skip reason); the oracle is unchanged. Regression: `NameReadAsNounTests` (the analyser's
  reading of «laná doloroso les», the failing recipe, 3 000 draws of the pattern analysed clean). Plan row text proposed: "M101 done: seed `3gcdMpDLcrQ4` fixed in the realiser (a name that is a noun
  once its accents are ignored is re-rolled before a loose adjective)."
- **M102, the opening's Spanish for the game's Z series (2026-11-30; game Z01, D-game-38).** Readings in `content/game-v1/intents/intents.json` and one engine element.
  *Article-less naming:* an optional article before any noun made `ella es alta`, `él es médico` and `luz es alta` read as `name_object` (many adjectives also have a noun reading; 12 line
  tests broke), so the article-less alternatives take a literal list of mass nouns (agua, madera, fruta, pan, piedra, tierra, hierba, arena, hielo, carbón, cobre, cuero, harina, tela,
  hierro, sal, carne, leche, comida); the articled grammars still take any noun, and a mass noun missing from the list stays unknown until a lesson adds it. `esto es madera` no longer
  reads as `ask_what`; `eso es grande` and `esto es bueno` still do (the keyword rule on `esto`/`eso`, which `y esto` needs; not changed). *Negation:* the core has no polarity: `no es agua`
  reads as `name_object` with the `no` ignored, as `no tengo pan` reads as `state_have`; M103 adds it. *Names:* `[NAME:slot]` takes only a word with no reading or noun-only readings, so `soy
  james` and `soy siobhan` read as `ask_name` while `soy alto` stays `describe`; `soy el herrero` is unchanged; `soy maría` reads as `ask_name` (a noun-only reading counts as a name). The fuzz
  suite's pattern parser reads `[NAME]`; no oracle changed. *Greetings:* `mucho gusto`, `encantado`, `encantada` (and with a name) read as `greet`, so an NPC answers «Hola» to «mucho gusto»;
  a `nice_to_meet` intent is a one-intent change if the game wants another answer. `encantada de conocerte` stays unknown (`conocerte` is not in the lexicon). `y tú` and `y usted` read as
  `ask_wellbeing`, with the harmless side effect that `yo y tú` does too. *Host phrases:* the pipeline's entry points take extra phrases for a constrained recognition's grammar (normalised and
  merged with the answer set's, ignored in Open mode, not in the replay record; the repair step's retry grammar is the answer set's only, so the host passes them again on a retry).
- **M103, negation in the verdict (2026-11-30; game Z01b, D-game-38).** A line is negated when a negation word stands right before a finite verb (clitics between), per clause:
  `Negated` is "a clause is negated", and `ClauseNegation` lists the clauses of a line of several that has a negated one (`tengo madera pero no tengo agua`: false, true). A first
  version listed every multi-clause line and moved lines with no negation (`como` is also a verb: `nosotros comemos como siempre` was `[false,false]`), so the list is kept only when a
  clause denies. *Answer particles:* a bare `no` and `no gracias` have no verb and report nothing; `no sé` and `no entiendo` are the intent `dont_know`, which the catalog marks
  `inherentNegation`, so they report no negation. *Speech and typing:* the pipeline passes the raw transcript, so typed commas reach the normalizer; `CaptureBreaks` records them, and a
  break between `no` and its verb makes `no` an answer (`No, tengo madera.` is not negated). A spoken transcript has no punctuation, so `no tengo madera` is negated, the usual reading
  without a pause. *Identity baseline:* re-recorded, 155 inputs, all negated lines. *Not read:* `nadie`, `nada`, `ni` (`no tengo ni pan ni agua` is one negated clause); a negation word
  with an adverb before the verb (`no siempre tengo pan`); a question is read like a statement (`¿no tienes pan?` is negated). *Seen, not changed:* `guide-open` reads `no gracias` as `thank`.
- **M106, negation an agent can answer (2026-12-02, for game Z07b).** A transition's condition may name `negated` (matched against
  `Verdict.Negated`; on a host-event transition it is a load problem; a `negated: true` transition after a plain one for the same intent
  is the lint warning `reach.transition`). Two causes of the stall's readings, fixed at the source: at a prompt allowing `deny`, a negated
  verb clause read `unknown` because deny's bare `no` rule tied the verb's rule on lemma count and the rules rung skips ties (now the rule
  that fills more slots wins, in a negated line only); «no quiero pan» read `unknown` at `stall-need` because the verb-first `request_item`
  grammars had no place for `no` (five now begin with `(no)?`). Gated (merge `2cebd849`): 15,888 passed, 9 skipped; timing 24; no flaky.
  Spot-check (CLI): «no quiero pan» at `stall-need` and `baker-open` is `request_item {pan}`, negated; greetings, «me llamo Ana» and «no» at
  `lesson-yesno` unchanged. **Until game Z07b adds `negated: true` transitions, an NPC acts on a negated request as on a plain one: at
  `baker-open` «no quiero pan» gets «Toma tu pan. ¡Gracias!»** (before M106 it was `unknown`). Z07b must land before `feature/lessons` goes
  to a pull request.
- **M105, the person of each clause (2026-12-02, for game Z07b).** The person check ran only on a subject pronoun before the verb
  (`CheckSubjectVerb`), so a subjectless second-person verb beside a first-person clause was never checked («quieres comprar pan, pero no
  tengo monedas», Z07). `SpanishClausePerson` (through `IAnalysisRules.ClausePersonErrors`) flags a 2sg declarative verb when a 1sg clause
  is joined to it by a typed break or a conjunction; a clause ended by a typed `?`, with its own subject, a question word or an `o`
  alternative is left alone (`NormalizedText.Questions`). Gated (merge `36f5663a`): 15,951 passed, 9 skipped; timing 24; no flaky; the
  identity baseline did not move. Spot-check (CLI): «quieres comprar pan, pero no tengo monedas» at `lesson-want` quieres>quiero; the
  correct line, «tengo pan, ¿tienes agua?», «bien, gracias, ¿y tú?», «buenos días, ¿cómo está usted?» clean. Known: spoken lines carry no
  `?`, so a spoken «tienes agua y quiero pan» is flagged; 3sg and vosotros are not checked. Seen, already so before: «hola, me llamo Ana,
  ¿y tú?» is `unknown` at `villager-open` (the kept gap «hola me llamo»).
- **M107, the core stops flagging correct Spanish; the fuzz suite passes again (2026-12-02).** CI on PR #89 failed 6 fuzz tests after
  M105 and M106 (the merge gate leaves the fuzz suite to CI). M105's clause-person error is removed: no rule on the line alone tells a
  slip from an unstated «tú» («no necesito comprar … pero no tienes cantidad», «les cargo un bailarín y nos archivas unas penas»); only
  pronoun subjects («yo quieres») are checked, and the game's lesson step judges the person (game Z07c). `NormalizedText.Questions` and
  `TokenizedWord.EndsQuestion` stay. The decision fuzz's reference model now knows `negated` (the machine was right); the pipeline fuzz's
  by-hand composition now passes `InherentNegation` (the pipeline was right: «no sabe por favor» reads `dont_know`, which carries its own
  negation). Gated (merge `4dcd740b`): 16,278 passed, 9 skipped; timing 24; no flaky; the agent's fuzz run 143 passed in 2 m 30 s. Core
  briefs now run the fuzz suite before reporting (`docs/process/milestone-briefs.md`).
- **M108, «y tú» off the prompt is no near miss (2026-12-02).** CI's re-run after M107 (run 46955961356) failed one fuzz test (seed
  `chQrXCoqiBH1`): at `lesson-what`, whose alias is «y esto», the correct «y tú» (M104's `ask_wellbeing`) was one pronoun from the alias, so
  M75's near-miss rule derived `vocab.wrong` («tú», expected «esto»); «y usted» the same. `DeriveVocabWrong` now skips the near-miss branch
  when the catalog reads the line as another intent; «cuál es esto» keeps its `vocab.wrong`. The agent's fuzz run found two more, fixed
  without weakening an oracle: the O10 reference model followed the old rule, and the generator drew a [NAME] («désé») that folds to a form
  of `dar`. Known: the second branch (the first content word at a one-answer prompt) could tag an off-prompt line with a lexicon content
  word; none found at `lesson-*` prompts. Gated (merge `d65b396a`): 16,285 passed, 9 skipped; timing 24; no flaky.
- **M120, the agent shorthand (2026-12-02; the game's CL02, D-game-41).** Core and tests only; the bundle, its hash (`b1cbcda4…`) and the
  goldens unchanged. The loader reads transition modules from a new folder `behaviours/` (`{ "moduleId", "transitions" }`), a positional
  `{ "include": "<id>", "with": { ... } }` in a state's or a module's transitions, with `{npc}` (default: the agent's id) and `{agent}`
  (always the agent's id, not settable), `anyState` (`start`, `end`, `except`), an action written as a bare pool id, and `variantPools`
  derived from the dialogue when left out. `AgentShorthand.Convert`, `Expand` and `CheckModules` are public (`docs/nlp/api.md`); CL07
  calls `Convert`. Proof (`AgentShorthandProofTests`): for all 8 agents `Expand(Convert(agent, modules))` equals the loaded definition as
  canonical JSON, with no modules and with `weather`, `thanks` and `not-understood` modules built from the baker's transitions (130 to 123
  for the baker, 7 fewer for each agent, since only the weather run collapses). *Findings:* (1) the long form's `variantPools` order is
  neither first use nor sorted; the derived list is ordinal and the proof compares the lists sorted; the machine looks pools up by id, so
  the order reaches no behaviour. (2) The shopkeeper's pools are `shop_*` but its host events are `shopkeeper.*`, hence `{agent}`. (3) A
  given `variantPools` count must now equal its dialogue pool's size; a smaller count used to pass (none in the bundle). (4) The 270
  repeats within agents are left for CL07 (`anyState` and larger modules). The fuzz tolerance is one entry, `agents/` `variantPools`
  optional; dropping a listed pool's `count` is still refused. Not done, by design: `AgentStateMachine.FromJson` reads the long form only;
  `ContentBundle` does not expose the modules (CL05's `graph` may want them); unknown keys in an agent file are still ignored. 70 new
  tests; gated with CL01 on `feature/content-layers` (merge `60aa1a10`): 15,385 passed.
- **M121, the catalog defaults (2026-12-02; the game's CL03, D-game-41).** Core and tests only; the bundle, its hash and the goldens
  unchanged. Dialogue: `poolId` defaults to its key and `lineId` to `<poolId>.<n>`; an object action without `variantPoolId` takes its
  `dialogueIntent` when a dialogue pool of that id exists (`"variantPoolId": null` for none). Answer sets: `dialects` once per set, inherited;
  `{ "include": "<listId>" }` of `answer-sets/shared/<listId>.json`. Prompts: `{ "defaults": {...}, "prompts": [...] }`, file-local, lists
  added to (own entries first), `"defaults": false` to opt out. Every `*.json` under `intents/`, `prompts/` and `dialogue/` is read in ordinal
  path order; a duplicate id across files is refused naming both files; the catalogs are keyed by id, so file order reaches only the order
  of reported problems. Converters `DialogueShorthand`, `AnswerSetShorthand` and `PromptShorthand` (`docs/nlp/api.md`). Proof
  (`CatalogProofTests`): canonical equality after `Convert` and expansion, with nothing shared and with a shared «ayuda»/«no sé» list and
  prompt defaults: 497 `lineId`, 413 `poolId`, 64 includes (128 answers written once), 294 dialect lists, and 86 `difficulty`, 83 `mode`, 86
  `slotGrammarIds` and 100 intent entries saved; a split copy (3 dialogue, 2 prompt, 3 intent files) loads to the same catalogs. *Findings:*
  (1) only 50 of 86 prompts end their intent list with `ask_help, dont_know`; the rest hold them mid-list, so CL08 drops the pair from all
  of them only by reordering, which canonical equality counts. (2) An absent `variantPoolId` used to mean no pool; it now means the
  intent's pool when one exists. One `HostTurnTests` fixture and two shorthand tests relied on the old meaning (fixed with an explicit
  `null`); game-v1 has no such action. Not done: prompt defaults are per file (a split repeats them); the validator's prompt problems still
  name `prompts/prompts.json`; a shared list's answer cannot tell an absent `dialects` from `[]`. Fuzz tolerances: `poolId` and `lineId`
  optional, nothing else. About 90 new tests; gated (merge `eb66df64`): 15,471 passed.
- **M123, the bundle source and the layout (2026-12-02; the game's CL10, ADR 0013).** `IBundleSource` (virtual paths in ordinal order, bytes,
  the manifest, the physical name of a file) with `DirectorySource` (today's behaviour exactly) and `LayoutSource` (`layout.json`: file,
  folder and `{name}` pattern mappings, `optional` ones). `ContentLoader.Load`, `ContentManifest.Compute` and `SpanishContent.Load` take a
  source, the string overloads meaning a directory; ContentBuilder's `validate`, `hash`, `pack`, `lint` and `cefr-check` take `--layout`.
  A prompts file may be an overlay (`"overlay": true`), merged by `promptId` in the catalog reader; a member given twice is refused.
  *Decisions (ADR 0013):* the layout sits at the content root outside the virtual tree and is not hashed (a move changes the layout, never
  the hash; a wrong layout fails as a manifest or file-hash mismatch); the manifest keeps virtual paths; problems read `physical (as
  virtual)`; a composed prompt is hashed as its parts, so a pure move changes no hash and a split (CL14) changes it once. Proof: identity
  layouts (one mapping per file, and one per folder) over game-v1 give the same files, bytes, manifest, hash and catalogs; a layered copy
  keeps the hash; a dialogue split by NPC keeps the catalogs; split prompts compose to identical prompts; `hash --layout` reproduces the
  manifest byte for byte. *Fixed in the milestone:* `LeavesRoot` threw on a missing folder (an optional mapping); a link problem was also
  reported as "matches no file". Not done: `grammar` and `lexicon-report` take no `--layout` (they write a cache beside the bundle); the
  link check could misjudge a symlinked parent of the root; the loader still reads every file into memory. 96 new tests, plus the schema
  fixtures. Also found by CL04: `AgentShorthand.cs`'s class summary names an `npc` key on an include, which the loader refuses (`npc` goes
  in `with`); the comment is to be corrected with the next core change there. Gated (merge `028955aa`): 15,685 passed.
- **M122, the optional effects file (2026-12-02; inside the game's CL06).** The loader reads `effects/effects.json` through the bundle source
  when present and otherwise uses an empty effect table; a present file is validated as before. game-v1's empty file and its provenance
  item are deleted; `docs/nlp/api.md` and `changing-the-core.md` say the table is optional. The fuzz schema test passed with no new
  tolerance. A CL10 test that damaged the effects file failed on the merge and was pointed at `game/items.json`. Gated with CL06 (merge
  `97b999ed`): 15,842 passed.
- **M124, `grammar --layout` (2026-12-04; the game's CL21, D-game-41).** `grammar <dir> --layout <file>` opens a `LayoutSource` and
  loads through it, as `validate` and `hash` do; without `--layout` the old path runs. The cache and waivers stay in `<parent of
  dir>/grammar/`, so a layout over the same content finds the same files. Findings keep the virtual order and name a layered file as
  `physical (as virtual)` (ADR 0013). On `content/game-v1` with and without a layout that maps it whole, the offline reports are byte
  for byte the same. Three new `GrammarTests`. `AgentShorthand`'s class summary now says when a `with` may give `npc` (only for a module
  that uses `{npc}` or nests includes) and that an unused `with` key is refused. Gated (merge `dcd371a0`): 16,833 passed; timing 24.
- **M109, fuzz seed `61TTfeS9PpZ1` (CI on PR #90, 2026-12-04).** The postverbal ConjPerson mutation (estar or an experiencer verb after a
  dative pronoun) built «gustamos» from the preterite «gustó»; that form is also the present 1pl, so no single correction exists, and the
  analyzer rightly answers `gusta` without a time word and `gustó` after «ayer». Fix in the generator: its form guard rejects any form with
  a reading of another tense, as the main ConjPerson path and `PreverbalSubject` already did; oracle O4 unchanged; regression test
  `NarrowedMutationGuardTests.M109_…`. Gated (`f264ee2e`): 16,442 passed, no flaky.
- **M110, fuzz seed `3imj5mpVHiN4` (CI on PR #90, 2026-12-04).** The content fuzz's `KnownTolerances` list lacked two optional fields
  the loader accepts without them: an agent transition's `on/negated` (M106) and an intent's `inherentNegation` (M103). Both added as
  Optional; a sweep removing every schema path of the loader-owned bundle files once (3,267 candidates) found no other undocumented
  removal; oracle O15 unchanged; regression theory `ContentSchemaFuzzTests.OptionalFieldRemovals`. Open: the seeded run at ten times its
  iterations once hit an OutOfMemoryException in the loader's `File.ReadAllBytes`; the same mutation alone rejects correctly 20 of 20
  times and the repeated run passed, so it is the long four-thread run's memory (182 MB of speech bytes per verified load), not a loader
  defect. Gated (`5e7fdc2c`): 16,442 passed, no flaky.
- **A greeting before a request drops the request (2026-12-07, found in CLm3's spot-check; the same on `main`).** At `villager-open`,
  `hola, quiero pan por favor` resolves to `greet` (Rules, confidence 0.9) with no slots, and the reply is `¡Hola! ¿Qué buscas?`;
  `quiero pan por favor` alone resolves to `request_item` with `item: pan`. A learner who greets first, as natural speech does, has to
  repeat the request. The same for two social intents: `gracias, adiós` resolves to `unknown`, while `gracias` and `adiós` alone
  resolve. Not planned; for the owner.
- **M125, the core's tests reach agents through the long form (2026-12-07; the game's CL07).** `TempBundle.ExpandAgents` (`tests/Shared`)
  loads the temporary copy and writes each agent's expanded definition back as long-form JSON, whichever form the file is in; the tests and
  `PipelineHarness` call it before editing. The content fuzz catalog (`ContentMutationGen`) walks the long-form agents without the behaviour
  modules (a mutation of a module no agent includes is accepted by design), so `Shared.BaseHash` is no longer the repository bundle's and
  its assert was dropped. **Gap:** the content fuzz no longer mutates the agent files as shipped (the shorthand and `behaviours/`); the
  shorthand's parsing keeps its own tests (M120). Also fixed CL08's 3 `ContentSchemaFuzzTests` failures (game findings). The OOM flake
  of M110 hit `ContentSchemaFuzzTests` in 3 of about 8 runs while M125 was in progress, then 0 of 4 after (peak 1.8 GB against the 1.5 GB
  managed heap limit); still intermittent. No oracle weakened, no loader defect. Gated with CL07 (merge `f525ce88`).


- **M111 (2026-12-07): O12's `plural-if` coverage depended on the seed; not a bug.** CI on PR #96 (run 47829180675) failed the final coverage assertion of `TemplateFuzzTests.EveryTemplate_RendersCleanText_ForSlotMapsThatHoldItsPlaceholders` (`plural-if:plural = 24`, singular 0). The engine's `IsPluralQuantity` and the test's `IsOne` agree on what is one, and no agreement was wrong: the random pass draws a quantity of one about one time in five, and an unlucky seed drew none in 24 renders (Z12's nine templates thinned the share). A deterministic pass now renders every `plural-if` template with `1`, `01`, `uno`, `2`, `0` and `dos` through the same checks, and a new fact asserts the bundle still has such templates; the random pass and the assertion are unchanged. Also found: `scripts/test.sh project <dir> --filter ...` excludes the Fuzz category unless the filter names `Category=Fuzz`.
- **M126, `Convert()` and `anyState` out of the core (2026-12-07, the game's CL23, D-game-41).** `AgentShorthand.Convert.cs` and the
  `Convert` methods of the dialogue, answer-set and prompt shorthands removed with their tests (1,404 lines out); `anyState` (never used
  by content) removed, and an agent file holding it is now refused ("unknown key 'anyState' (anyState is not part of the agent
  shorthand: write the transitions in each state)"); the schema marks it `"not": {}`. The proof tests keep the half that needs no
  converter: every committed agent, dialogue, answer set and prompt file expands to the loaded definition. Gated `--pr` (merge
  `ddefed4f`): 17,198 passed, 9 skipped; fuzz 150/150; hash unchanged. The gate's timing step failed 2 world-streaming budgets under
  load (about 11, other sessions building; 1.0 ms against 0.8, then 3.46 ms against 2.6, different measurements each run) and flagged
  `ChunkIndexTests` FLAKY again; M126 touches no world code, and a re-run of the timing tests alone passed 24/24.
- **M112 (2026-12-07): the content schema fuzz (O15) ran out of heap as the bundle grew; the loader held every speech clip.** Z13's gate failed O15 with `OutOfMemoryException` under the fuzz project's 1.5 GiB heap limit once `content/game-v1` reached 193 MB (187 MB speech). Measured: one verified load allocated 216 MB and the bundle held 186 MB (every host file's bytes); each of the two `ContentMutationGen` catalogs held another 187 MB, and four mutations loaded at once. Fix: a binary host file is hashed as a stream and not held (one load now 34 MB allocated, 4 MB held; the game's own load benefits the same); `TryReadHostFile` re-reads such a file and checks it against the load's digest; the generator keeps only clip lengths. Oracle, mutation catalogue, iterations, threads and `HeapHardLimit` unchanged; the fuzz process peaks at 0.5 to 0.9 GB RSS. `docs/nlp/api.md` updated. Merge `6c020661`.
- **M112 merged with the bundle source (2026-12-07, the game's CLm5).** Main's streamed hashing of binary host files runs through
  `IBundleSource`: a folder source streams; a layout source reads each clip once while hashing and frees it, because `IBundleSource` has no
  `OpenRead` (adding one is an ADR 0013 change, not made; the layout seam is frozen, D-game-41). `StreamedHostFile` holds the source and
  virtual path and re-checks length and SHA-256 when read. M112's 6 `StreamedHostFileTests` pass.
- **M127, the content loader after M126 (2026-12-08, PR #91's second review).** `PromptShorthand.ListNode` and `SharedAnswerList` had no
  caller and are gone. A second shared answer list, answer set, behaviour module or agent with the same id in a nested folder was silently
  overwritten (shared lists) or threw `ArgumentException` (the others); each is now a content problem naming both files (three tests in
  `CatalogLoaderTests`). Merge `90faa081`.
- **M128, the content fuzz's tolerance gaps closed (2026-12-08, the game's D-game-41).** CI on PR #91 failed at random (run 47942413302,
  seed `cLhDCMR4PtW6`): the content fuzz draws 500 new mutations per run, and the series' shorter content let it reach fields it rarely hit,
  one gap per run (CLm5 had added the prompt rows after seed `fce9K_0fXa58`). A deterministic sweep test, `ContentSweepTests`, now removes
  one representative of every property pattern of the bundle (1,474 patterns plus 8 in the effects fixture; about 50 s; `RemoveProperty`
  only, `ChangeKind` would be about six times the loads) and fails on any accepted removal `KnownTolerances` does not list. It found 5 gaps,
  all optional by design (`agents/ states/*/fallback/to`; the prompt file's `defaults/mode`, `defaults/difficulty`, `defaults/allowedIntentIds`;
  the manifest's `supportLanguage`); no loader finding. A 20,000-iteration content fuzz run was clean (35 min). The first gate failed only
  on `WallClockRulesTests` (the sweep printed its time with a `Stopwatch`); fixed. Gated `--pr` (merge `2c8ff3e9`): 17,364 passed, 9
  skipped; timing 24; fuzz 151.
- **M129, the shorthand's variant default kept out of the long form (2026-12-08, PR #91's third review, the game's D-game-41).** An outside
  review found that `AgentShorthand.NormalizeActions` filled in `variantPoolId = dialogueIntent` for any object action that left it out,
  even in an agent listing its own `variantPools`: a long-form file could then be refused (pool not in the list) or draw a variant it never
  drew (pool in the list), shifting every later seeded draw. No committed agent had the pattern, so no test caught it; lesson content
  written on `main` would have. The default now applies only when the agent leaves `variantPools` out (missing or null); included modules
  follow the agent's case. `CatalogLoaderTests.AnAgentWhoseActionsLeaveOutVariantPoolIdLoadsToTheSameAgentWhenThePoolsExist` had pinned the
  old behaviour (it stripped `variantPoolId` under an explicit list) and now strips `variantPools` too. Five new tests. Gated `--pr` with the
  game's CL25 (merges `362e4fee`, `efd9b031`): 17,372 passed, 9 skipped; fuzz 151; one timing test
  (`StreamedWorldTimeTests`, CPU per chunk) failed under other sessions' load (suite time +35 %) and passed in a re-run alone, 24/24.
- **M114 (2026-12-07): the identity corpus lost 1,115 inputs when a lesson's prompts were deleted.** Z14 part A deleted 1,115 of the 6,349 lines of `corpus.jsonl` (639 fuzz-correct, 416 fuzz-mutation, 59 intent examples, 1 CLI example) with `ayer-y-manana`'s six prompts; the draw is one-off, so only git held them (found by the review of PR #100). Restored from `a39e2c94^` with ids, texts and sources unchanged, each moved to a live prompt (future lines to `lesson-will-buy`, past lines to `lesson-ayer-went`/`-ate`/`-bought`/`-day`, the rest, mostly tenseless fuzz, to `villager-open`); 66 hand-written inputs (source `hand-m114`) for `lesson-ayer-more`, `lesson-loaves`, `lesson-dear`, `lesson-wood-plan`; baseline +1,181, 0 moved. Guard: `SpanishIdentityTests.NoInputIsDeletedAndEveryInputNamesALivePrompt` fails below 6,415 lines or on an input whose prompt is gone: move inputs, never delete them (`tests/golden/README.md`). Merge `d1943d86`.
- **M113, the readings lessons 11 to 13 met (2026-12-07).** `GrammarDefaults.LeadingGreetings` / `SubjectConjunctions` (Spanish pack): every grammar takes an implicit leading greeting and, after it, a vocative name with a noun reading (`VocativeNode`: one explicit element naming its word, so a literal subject name does not beat the clause), and an implicit compound subject («Luz y Mar», «Mar y yo»; pronoun or name each side). So «Hola, quiero pan», «Buenos días, Luz, quiero pan» read as the request, «Luz y Mar comieron pan» has item `pan`. The verdict holds one intent: the greeting is not kept as a second act. greet takes a vocative after `hola`, `buenos días`, `buenas tardes/noches`, `buen día`; bare `buenas` stays bare (the fuzz suite drew «buenas saeta»). `state_action` and `describe` grammars take `(no)?` before the verb: «No haré pan», «No es caro» read with `Negated`. «Me llamo X» at open prompts stays `ask_name`, the name exchange; every NPC answers with its own name. Limits: a name the lexicon lacks stays an unknown word (not a vocative; the host removes names); NPCs treat a negated describe as plain (game follow-up: `negated: true` transitions); the identity baseline moved on the grammar ids (143 inputs). Merge `f889310e` (gated: 16,750 passed, timing 24, no flaky).
- **M115 (2026-12-08): the leading greeting is longest-match.** Z16's `--pr` gate drew `IntentResolverFuzzTests` O7 seed `9b58SDMSLkA1`: with M113's leading greeting, «buenas» alone also opened «buenas tardes amor por favor», so «tardes» could be the vocative and request_item matched in the analyzer while the resolver read greet. Only the longest greeting phrase at the line start now opens it (`SlotGrammarMatcher`), so both read greet; one identity entry moved («¡Buenas Noches Por Favor!»). The gate labelled it FLAKY because the re-run drew other cases; a seeded fuzz failure is real until its seed passes. Merge `fb121e59`.
- **M116 (2026-12-08): a greeting before words another intent reads.** The second review of PR #100 compared the demo CLI on `main` and the PR: M113's `[NOUN]?` in greet's two-word grammars took any noun, so «buenos días, gracias» read greet (thank on `main`) and «buenos días, pan por favor» greet; «hola, gracias» always had. The lexicon cannot tell «gracias», «pan» from «Luz», «señor», so the slot could not be narrowed. `SlotGrammarMatch.Beats` (shared by the analyzer and the resolver) now compares a clause token count first: the explicit tokens after a leading greeting and before «por favor», without the one vocative greet's slotless `[NOUN]`/`[WORD]` takes; `IntentResolver`'s pruning (`MatchScore.Clause`, `CanBeBeatenBy`) widened to match. Greet keeps a greeting with a name or form of address; «buenas tardes amor por favor» now reads request_item where a request is allowed (as «amor por favor» alone does), and M115's unit test was changed to expect that. 42 identity inputs (`hand-m116`), no entry moved. The same review's second point, «No es caro» answered «Sí, es verdad.», needs no change: every `*_true` pool is that one line, which agrees with a negated description too. Merge `865a5cdf`.
- **M117 (2026-12-08): two fuzz findings of PR #100's CI.** (1) O3 seed `bh8U80lzaDF4`: «nosotros vemos» (with or without a comma) at a prompt that takes none of its intents got `vocab.wrong` «nos», as a Pronoun near miss of the farewell alias «nos vemos»; a subject pronoun and a clitic play different parts in a clause, so `AnswerNearMisses.PairOf` no longer pairs them («me vemos» still names «nos»), and the fuzz model of the rule (O6, `SlipPairModel`) follows. The pair rule dates from M97; `main` passed the seed, so a PR #100 pattern made it reachable (not bisected). (2) O14 seed `8pUnXjYEO3T4`: O14's by-hand stages normalized without clause breaks, so «no, ¿sé» was negated by hand and an answer in the pipeline (M103's `SpanishNegation`); they now use `NormalizationOptions.Analysis`; the pipeline was right, and `main` fails the seed too (reachable since M103). `PipelineHarness.Normalization` keeps no breaks (giving it breaks broke O4 seeds). Both seeds were drawn by CI, not by the local `--pr` gates: a gate's fuzz pass is a sample. No identity entry moved. Merge `f22ee561`.
- **M118 (2026-12-08): O7's model after M116.** M117's `--pr` gate drew O7 seed `3tUKeoyI3DI7` («hola ronda serpientes por favor» at `lesson-we-have`) and its re-run alone drew `a4PbH_ugJk_1` («buen día desaparecido por favor»), both from a stale oracle: its `Outranks` did not start with M116's clause count, and its re-match over `analysis.Tokens` cannot see a name after a leading greeting (the analysis keeps no reading for a name), so it now also counts the analyzer's own match. The product was right in both. Pinned as `GreetingClauseOracleTests` (in the fuzz assembly, `Category=Fuzz`). Merge `ed80b7b0`.
- **M140 (2026-12-08): answer sets graded in their prompts; a fuzzy answer label over an understood line.** The NLP review's T10 parity fixes had already landed on `main` with `0b6c71ec` (`NormalizationOptions.Analysis` shared by the pipeline, the grader, the linter and the identity guard; the identity recast on the bundle's lexicon; `LintConfusion` on the bundle's rules), so M140 added only tests: `GradingParityTests` (lint, the identity guard's analysis and `TextGrader` agree on every intent example; nothing differed) and `AnswerSetPromptTests` (every canonical and alias graded at its own prompts: 0 failures, the «me llamo»/«soy» fragments and unaccented «si» included; and 14 869 foreign canonicals graded at each constrained prompt). The cross-prompt test found one core gap, waived in `tests/Vocaterra.Nlp.Tests/Content/Data/answer-set-waivers.json` (358 entries, 81 strings, 94 prompts, all `fuzzy`/`core-gap`): a correct line meant for another prompt is fuzzy-matched to one of this prompt's answers («dónde está el campo» to «dónde está el pozo», «necesito agua» to «necesito ayuda» in `yes-no`), and `VerdictAssembler`'s `ResolvedBy` lets that answer match outrank the intent rung. The verdict keeps the right intent, slots and no errors, and stays communicated; only `resolvedBy` reads `Fuzzy` and the confidence drops (0.76 and 0.86 at baker-offer). 257 entries are lines a grammar understands; 101 are lines no intent of the prompt allows (72 of them «necesito agua»), which only the fuzzy take communicates. Not fixed (the brief kept the engine as it was); a later core milestone can let an intent resolved by a grammar outrank the fuzzy label, or tighten the fuzzy budget, and shrink the waiver list. Merge `61b22289`.

- **M150 to M154 (2026-12-15): the nightly fuzz soak's first week.** The seven runs of `.github/workflows/fuzz-soak.yml` (2026-12-08 to
  2026-12-14) all failed: 10 failures, 6 bugs. One (O3, `soy [NAME:name]`) failed five nights of six, and while it did CsCheck skipped every
  larger sample of `CorrectSentenceFuzzTests` after «soy Moro», so the test hid two more bugs (`bdh2bD_Aaao1`, `djv7NcK9Yke1`) that M151's
  fresh pass found once it was fixed: a recurring known failure blinds the soak, so fix it first. The sixth (O14 seed `82JV07Y4rw84`, «no¡ es
  agu,a», run on `b33dd3a3`) predates M117's O14 fix reaching `main` and passes there at `--depth deep`. GitHub created the 02:17 UTC runs 12
  to 16 hours late.
  - **M150, the soak itself:** each night stopped at its first failing pass (11 passes of about 28 the budget holds), and its replay hint had no
    `--filter`, so a replay ran the whole suite (20 to 80 minutes) for one test. The nightly run now keeps going (`keep_going`, true by
    default); each failed test of each pass, read from the pass's TRX (`scripts/lib/fuzz-failures.py`), is listed with its seed, its oracle
    line and a replay command filtered to it, in the console and the job summary.
  - **M151, a name read as a verb slip:** a word the lexicon lacks that is an irregular form without its stem change (dole, more, neva, moro)
    had only the slip reading, which `[NAME]` (noun or no reading) refuses, so «soy Moro» lost its grammar and got `conj.irregular` 'muero'
    (seeds `aAu-OotmHrma`, `9Qg5-IjKvq66`, `0l5PeV81S6h6`, `6aeBpu318Jk3`, `525DSFTpB1c4`). The analyzer's `Match` retries with such a token
    read as unknown and keeps the match only when a name element binds it; the name fallback («soy moro», the spoken path) does the same.
    Real slips (podo, move, dormo, quere) are unchanged. M29d (2026-10-22, «Movo» 'muevo') was the generator's: beside the pattern's own
    `[VERB]` the sentence parses with the name as that verb, so the realiser re-rolls such a name.
  - **M152, three grammar findings, all in the generators:** O4 `67hnmEYmuQV5` («ellas podo escolar») was M91's `podar` before an infinitive
    with the infinitive drawn by a noun slot (escolar): the re-roll now looks at the next word's readings. O4 `64w1kOJzrut1` («buenas grandes
    asquerosas pizzas famoso») is a second parse of the pattern after a word-order mutation (famoso as the last `[ADJ]`): `MutationGen.WordOrder`
    no longer moves an adjective before a noun followed by a possible descriptive adjective. O3 `9bsqxl_sAPE4` («eso sois comida») and
    `bdh2bD_Aaao1` («no fueron comida»): a subject-less `ser` drew a random person; the analyzer's agreement of the predicate noun with a plural
    copula (`noun.number` 'comidas') is its documented rule and stays, though «(vosotros) sois comida» with a mass noun is arguable Spanish.
    The realiser draws the third person singular after eso, esto, aquello and before a literal noun without a plural. Sentence digest of
    `FuzzLanguageStreamTests` re-recorded.
  - **M153, O9's model:** «rehén opinasteis» (`7eW3Enyr2cc8`, deep, GOP, one frame per phone, no blank): a reference with two equal phones in a
    row needs a blank frame between them in a CTC path, so the forced alignment borrowed the «r» frame for the first «e» and the scorer rightly
    tagged nothing. O9 makes no claim for exactly that shape (`unclaimed:repeated-reference-phone-without-blank`); with two frames per phone or
    a blank the claim stays and passes.
  - **M154, «te vemos»:** O3 `djv7NcK9Yke1`, the correct «te vemos» at `fisher.order_offer` got `vocab.wrong` 'nos' as a near miss of the
    farewell «nos vemos»; M117 had stopped only the subject-pronoun pairing. A clitic that makes a clause with the plural finite verb after it
    (te, os, lo, la, los, las, le, les) no longer pairs with another clitic (`IAnalysisRules.IsClauseCliticOfAnyVerb`, default false), and O6's
    `SlipPairModel` follows; «me vemos» still names «nos», and before a singular verb the pair stays a slip («te llamo luz», M97).

- **O4 grammar matching, 2026-12-16.** The first journey gate found an existing failure in
  `MutationTagFuzzTests.OneMutation_YieldsExactlyTheNamedTag_WithTheOriginalFormAsCorrection`.
  Seed `3VJdhgjEf8s6` changes «dónde he roto» to «dónde habo roto». The analyzer reports the expected irregular
  conjugation correction but no longer matches `dónde [VERB:haber] [ART]? [NOUN:material]`. The random retry passed.
  The same seed failed on both a clean copy of `main` at `61cae178` and `feature/first-journey` at `dd7c0caa`.
  Reproduce with `CsCheck_Seed=3VJdhgjEf8s6 scripts/test.sh project Vocaterra.Nlp.Fuzzing.Tests --filter 'Category=Fuzz&FullyQualifiedName~MutationTagFuzzTests'`.
