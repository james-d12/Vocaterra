# The language core's architecture: a review, with testing to add (2026-12-04)

Asked for by the owner: "A major component of this game is the NLP ... as I have been developing lessons and adding new content, lots of
fixes have been needed to the NLP. Can you do a review of the NLP architecture, and identify any issues? Also identify any automated
testing that can be introduced, we already use fuzz testing, but perhaps other forms of testing / using tools can help." First pass by
Opus 5.5, read-only, on `main` at `f2e4ad8a` (line numbers checked on `46570ab2`); revised after a second-pass audit on `46570ab2` that
checked the pipeline, linter, identity guard, slot-grammar matcher and lexicon against the initial proposals; revised again after a
third-pass code and test audit on `46570ab2` that checked the Spanish pack, pipeline responses, answer alignment, `LessonRunner`,
`PhraseSheetTests`, `TextGraderTests`, LanguageTool cache metrics and ADR constraints. It read:

- the 63 commits to `src/Vocaterra.Nlp` and `src/Vocaterra.Nlp.Es` since 2026-10-15;
- the findings log, `known-gaps.md`, the QA reports and the plan's milestone rows M56 to M101 (plus M103 to M108 on `46570ab2`);
- the code of the analysis, pipeline, intent, matching, content-lint, lexicon and test projects.

Nothing was built or run. Counts of branches and call sites are from grep, so they are close but not exact.

**Verdict.** The contracts round the engine are sound: the verdict, replay, content bundle, determinism and the pack seam. So is the
test machinery: CsCheck oracles O1 to O16, the identity guard and the gate. The weak spots are:

- **the middle of the analysis:** reading choice is split across five passes (`SpanishSlipContext`, `SlotGrammarMatcher`,
  `AccentVariantChoice`, `ReadingResolver`, `ReadAccentedVerbs`/`ReportedReadings`), with `ReadingResolver` and `SpanishAgreementChecker`
  deciding each other; both grow by one hand-written rule per finding, ignore clause breaks, and keep open-class word lists in C#;
- **the boundary around it:** `AnswerMatcher`, `AnswerNearMisses`, `IntentResolver` and `VerdictAssembler.DeriveVocabWrong` overlap on
  every constrained turn (the other half of lesson churn), while `UtterancePipeline`, `TextGrader`, `ContentLinter` and
  `SpanishIdentityTests` duplicate orchestration and have already drifted on `NormalizationOptions`.

New lesson content widens the Spanish the engine sees, so each lesson finds new constructions and prompt-interaction edge cases, and each
becomes another rule. The tests are strong at checking that the engine agrees with itself. Nothing yet checks the engine's Spanish against
an independent judge, or checks every lesson's learner strings in their actual prompt.

## 1. What the history shows

- **Fixes for one construction dominate.** 51 of the 63 commits change behaviour. Of those, 26 add or narrow a Spanish grammar rule for
  one construction or one word, 5 are spelling tolerance (a missing accent, n for ñ), 7 change recast or verdict wording, and 4 change
  intent resolution.
- **Hot spots** (commits per file):

  | File | Commits |
  | --- | --- |
  | `Language/Analysis/ReadingResolver.cs` | 17 |
  | `Es/Analysis/SpanishAnalysisTables.cs` | 16 |
  | `Es/Analysis/SpanishAgreementChecker*.cs` | 32 across its partial files |
  | `Pipeline/UtterancePipeline.cs` | 12 |
  | `Es/Analysis/SpanishAnalysisRules.cs` | 11 |
  | `Language/Analysis/IAnalysisRules.cs` | 10, with 12 predicates added since M53 |

  Outside `src/`, the fuzz generator's `SentenceRealizer.cs` changes with most agreement milestones.
- **The same construction is fixed more than once:**
  - **An amount before `ser`.** M64 (`ec620247`) made it one sum. `8a040d90` widened it to `fue` and `era`. M73 (`d0909306`) found it
    had silenced *dos panes es caro* and narrowed it to money.
  - **The derived `vocab.wrong`** was rewritten four times: M67, M72, M75 and M97.
  - **The colour adjectives** of M62 were corrected twice on the day they landed (`a351605b`, `f9941b2d`).
  - **The lone-name rule** of M59 was reversed on its own branch (`b1cb427f`).
  - **ñ folding** (M70) needed a follow-up for its side effect (`fc9e7bd0`).
  - **`la semana pasada`** stopped being a past marker without anyone noticing (`0f20d3dd`).
  - **Lint speed** was fixed at M60, lost again by M74 to M83, and fixed at M85.
- **Where the bugs came from** (approximate; each commit counted once, by its main trigger):

  | Source | Commits |
  | --- | --- |
  | Fuzz seeds and the identity baseline | about 14 |
  | Writing lessons (V10 to V13 and what was left from them) | about 13 |
  | QA reports | about 7 |
  | Reviews and handovers | about 5 |
  | Owner decisions, playtests and issues | about 12 |

  Many fuzz seeds were hit by chance in gates of unrelated game work.
- **After the review.** PR #89 (`feature/lessons`, M103 to M108) landed on `main` while this review was being written. It does not
  touch `ReadingResolver`, `SpanishAgreementChecker` or `SpanishAnalysisTables`, so the findings stand. It repeats the pattern:
  - M105 added a `conj.person` check for each clause (`6a930d09`, `d7361bef`, `e82cc763`).
  - M107 removed it again (`9ecb8395`, "the core flags no unstated tu (ClausePersonErrors removed)").
  - It moved 3062 lines of the identity baseline.
- **Regression tests are written well.** Nearly every fix brings a theory file named after the construction, in
  `tests/Vocaterra.Nlp.Es.Tests/Analysis/`, pairing the error cases with clean neighbours. So the problem is not missing regression
  tests. The problem is that each test pins one sentence family, while the next lesson brings a different one.

## 2. Architecture issues, most important first

### I1. Reading choice is split across five passes and coupled to error checking

Disambiguation is not one stage; it is five sequential passes that each re-scan neighbouring tokens with their own rules:

1. `LinguisticAnalyzer.ReadingsFor` and `SpanishSlipContext.CallsForSlip` (regularized verbs, plural slips);
2. `SlotGrammarMatcher.Match` (`LinguisticAnalyzer.cs:81-82, 114-131`), which runs on raw lexicon readings **before** accent variants are
   resolved;
3. `AccentVariantChoice.Choose` (`AccentVariantChoice.cs`, 266 lines, up to 3 fixed-point passes);
4. `ReadingResolver.Resolve` (`ApplyLocalSyntax` → `ApplyGrammar` → `ApplyLocalSyntax` → `ChooseCharitably`);
5. `LinguisticAnalyzer.ReadAccentedVerbs` (`LinguisticAnalyzer.cs:283-333`, re-running `SpanishAgreementChecker` per trial) and
   `ReportedReadings.Choose` (`ReportedReadings.cs`, re-deciding imperative vs indicative and interjection vs noun).

At the centre of step 4, `LinguisticAnalyzer.Cost` (`src/Vocaterra.Nlp/Language/Analysis/LinguisticAnalyzer.cs:367`) runs a whole
`SpanishAgreementChecker` over one candidate reading of the sentence, and returns its distinct error count, plus extras for a past marker
with no verb and for slip readings. `ReadingResolver.ChooseCharitably` (:1024 to 1201) uses that cost to pick, among the words still
ambiguous, the combination with the fewest errors:

- every combination when there are at most `MaxExhaustiveCombinations = 256`;
- otherwise coordinate descent with `MaxDescentPasses = 4`.

So the checks decide the part of speech, and the part of speech decides what the checks see. This has four consequences:

- **One rule moves many sentences.** A change to one check can change which reading wins in sentences that have nothing to do with it.
  That is why fixes come back as unrelated fuzz seeds, and why the identity baseline moved 15, 86, 306, 318 and 4007 entries over M56
  to M72.
- **The fallback hides mistakes by design.** The reading with the fewest errors is the one that explains the learner's mistake away.
  Most of the resolver's about 23 local rules (`ReadingResolver.cs:265-544`, M49 to M73) exist only to stop the fallback from hiding a
  real mistake: *yo lanza*, *cuánto costa*, *las manzanas cuesta*, *¿dónde son las casas?*. Each new lesson construction that the
  fallback explains away needs one more such rule.
- **Typed unaccented input can miss slot grammars.** Because `LookupWithAccentVariants` puts accented readings (`está`, `él`) in
  `variants` rather than `exact` (`LinguisticAnalyzer.cs:463-470`), and `SlotGrammarMatcher` runs before `AccentVariantChoice`, an
  unaccented typed line like *dónde esta el pan* or *el come pan* fails typed grammar elements such as `[VERB:estar]` or `[PRON]`.
- **It costs search.** Up to 256 checker runs per sentence, plus the `ReadAccentedVerbs` trials (:283). This is part of why lint speed
  regressed twice.

`docs/nlp/known-gaps.md` (Part of speech) and the 2026-10-20 [scaling approaches](2026-10-20-scaling-approaches.md) report already
name the root cause: not knowing each word's part of speech. The report's M20 (a trained tagger behind the resolver seam) was never
scheduled; it waits on D9 and D10.

### I2. Rules pile up as imperative code with no names

| | Branches | Notes |
| --- | --- | --- |
| `ReadingResolver` | 73 | 30 narrowing sites, fixed-point passes up to `MaxRulePasses = 4` |
| `SpanishAgreementChecker` | 202 | across 6 partial files, 12 checks run in a fixed order (`SpanishAgreementChecker.cs:37-51`), about 26 sites that add an error |

Rules run in source order. The class remarks of `ReadingResolver` have become a changelog by milestone (M49, M51, M56, M58, M59, M62,
M66, M69, M73). A rule has no identity, so nobody can:

- ask which rules fired on a sentence;
- list the rules no test reaches;
- switch one rule off to see what it does;
- measure how often a rule is right.

Narrow conditions on words remain in the checker's code. Examples:

- `TextOf(verbIndex - 1) is "porque" or "si"` (`SpanishAgreementChecker.cs:259`);
- `verb.Lemma is "ser" or "estar" or "haber" or "tener"` (:502);
- `lemma == "quedar"` after a question word of place (`.Postverbal.cs:265`);
- `TextOf(before) is "cuánto" or "cuanto"` (`.Postverbal.cs:288`);
- the expected text hardcoded as `"cuánto"` (`.Postverbal.cs:114`, :119).

### I3. Word lists live in code, not in bundle data

`SpanishAnalysisTables.cs` holds about 40 `FrozenSet<string>`s (plus surface-form and pair tables such as `FixedPluralExpressions`,
`PastTimeAdjectiveForms`, `Ordinals` and `AmountPredicates`). Examples:

- `EstarAdjectives`, `PricePredicates {caro, barato}`, `MoneyNouns`, `PriceVerbs {costar, valer}`;
- `BarePlaceNouns {casa}`, `LikingVerbs`;
- the event nouns that take `ser`, 26 ordinals (`2d4c2dc8`), and modals.

Two more open-class lists sit outside `SpanishAnalysisTables.cs` entirely: `WordsSpelledWithN` (32 forms never folded from `n` to `ñ`)
lives in `Es/Normalization/TextFolding.cs:13-17` (called via `ILanguagePack.Folding.UnmarkedSpellings`), and `FeminineNounsTakingEl`
(only 10 nouns — missing *arte*, *ave*, *acta*, *arca*, etc.) lives in `Es/Analysis/WordClasses.cs:28-31` and is called statically by
`MorphologyGenerator.Article` and `NumberAgreement.Agree`.

Whether a word belongs to one of these is a fact about that word. Yet a lesson that brings `barato`'s sibling, a new event noun or a new
price verb needs a change to C#, a core milestone and a gate. **This is the most direct reason that adding content leads to engine
fixes.** These classes belong in versioned bundle data — specifically a dedicated, hand-authored, lemma-keyed data file rather than
inside `wiktionary-es.json` (which is 4.7 MB of machine-generated CC BY-SA 4.0 surface forms; see A). Note that moving them requires
updating `AnalysisRules.For(pack)` and `IRecastPolicy` (`SpanishRecastPolicy` currently constructs fresh pack-only rules per recast).

### I4. No phrase or clause structure, so every check finds phrases again on its own

The checker never builds clauses, noun phrases, verb groups or the subject once. Each check walks the neighbouring words with its own
rules for what it may skip:

- **Finding the subject before a copula** is written five times: `PredicateSubjectOf` (`.Predicate.cs:100-135`), `TryFindSubjectOfPlace`
  (`.Postverbal.cs:225-240`), `HasPreverbalSubject` (`.Postverbal.cs:317`), `SubjectPronounBefore` (`.Liking.cs:79`) and
  `ReadingResolver.SubjectBeforeCopula` (:931). `TryFindPreverbalSubject` (`.Preverbal.cs:155`) is the one shared helper.
- **NP and verb-following scanning** is duplicated a third time in `AccentVariantChoice.cs` (`ContinuesNounPhrase`, `FormsNounPhrase`,
  `VerbFollows`) and again in `SpanishSlipContext.cs`.
- **Finding the word a modal governs** is copied: `ModalComplementIndex` (`SpanishAgreementChecker.cs:517`) and
  `ReadingResolver.ModalComplement` (:720). One reads `SpanishAnalysisTables` directly, the other goes through `IAnalysisRules`.
- **The coordinators {y, e, o, u, ni}** are written inline seven times:
  - `SpanishAgreementChecker.cs:277`;
  - `.Postverbal.cs:305` and :386;
  - `.Predicate.cs:71`, which adds `pero`;
  - `.Preverbal.cs:184` and :190;
  - `ReadingResolver.cs:617`.

  `CoordinatorKind` (`.Coordination.cs:120`) already exists.
- **Walking a de/del phrase** appears in three files: `.Coordination.cs:155`, `.Postverbal.cs:279` and :479, `.Predicate.cs:208`.
- **`ser`, `estar` and `ir a`** are hardcoded in the checker (`SpanishAgreementChecker.cs:432-439`, :652, `.Predicate.cs:38`), while the
  resolver asks `IAnalysisRules.IsCopula` and `IsNearFutureAuxiliary` for them.
- **The pronoun lists overlap — and diverge with an active bug:** `WordClasses.Clitics` (`{me, te, lo, le, nos, les}`) omits `"se"` (plus
  `"os"`, `"la"`, `"los"`, `"las"`), whereas `SpanishAnalysisTables.PreverbalPronouns` includes them. Because `ReadingClasses.IsSkippable`
  checks `rules.IsClitic`, `CheckSubjectVerb` stops at `se` and silently skips subject-verb agreement on reflexive sentences with explicit
  subject pronouns (*él se llamas*, *ellos se llama*), and `ReadingResolver.IsCertainClitic` fails to narrow homograph verbs after `se`
  (*se llama*).
- **Clause boundaries are ignored outside negation — and spoken input has no punctuation.** `NormalizedText.Breaks` (M103) is read only by
  `SpanishNegation.cs`. Neither `ReadingResolver`, `AccentVariantChoice` nor `IAgreementChecker` (`IAnalysisRules.cs:178`) receives
  `Breaks`. Worse, `CheckTense` (`SpanishAgreementChecker.cs:337-372`) applies `HasPastTimeMarker()` across the entire utterance, so a
  two-clause line like *ayer comí pan y ahora tengo hambre* falsely flags *tengo* as `conj.tense`. Crucially, that line has **no
  punctuation** (`Breaks` is null), and ASR transcripts never carry punctuation (`SpanishNegation.cs:16`), so scoping `CheckTense`
  requires **lexical/syntactic clause cues** (`y`/`pero`/`porque` + opposing present/future markers) alongside `Breaks`, not `Breaks`
  alone.

When copies disagree about what counts as a phrase or clause boundary, a fix in one check leaves the others with the old boundary. That is
one source of the "left points" that came back as M69.

### I5. The language seam leaks Spanish into the neutral core

Spanish word literals are nearly absent from `src/Vocaterra.Nlp`; ADR 0012 and M53 did that well. But the structure is Spanish across
several core files:

- **`ReadingResolver` is a Spanish tagger written in the abstract.** It lives in the core, and every rule is a Spanish phenomenon
  behind a predicate: `IsElapsedTimePreposition` is `hace`, `IsNearFutureAuxiliary`/`IsNearFutureLinker` is `ir a`,
  `IsInterrogativeQuantifier` is `cuánto`, and `IsModalVerb(lemma, linker)` covers `tener que`. `IAnalysisRules` has 22 such
  predicates. A German pack (D14) would have to answer Spanish questions, and could not add its own reading rules without changing the
  core.
- **Other Spanish-shaped stages still in `src/Vocaterra.Nlp`:**
  - `AccentVariantChoice.cs` (266 lines of Spanish `esta`/`el`/`como`/`cuanto`/`porqué` rules) and `AccentRestoration.cs` (called only by
    `SpanishRecastPolicy`, directly instantiating `AccentVariantChoice`);
  - `ReportedReadings.cs` (Spanish imperative/indicative syncretism and `gracias` interjection-first rule);
  - `LinguisticAnalyzer.ReadAccentedVerbs` (:283-333, Spanish tense-accent recovery), `AccentNote.cs`/`AccentNotes.cs`, and
    `IAgreementChecker.HasPastTimeMarker` (`LinguisticAnalyzer.cs:373`, Spanish past-adverb cost penalty);
  - `RecastBuilder.cs:204-263` (`GenderAfter`, `NounRightAfter`, `GenderOf` hardcoding `"noun"`, `"adj"`, `"num"`, `"art"`, defaulting
    unknown gender to `"m"`, and encoding Spanish `1` + stressed-`a` agreement);
  - `VerdictAssembler.cs:16-28` (`FunctionPartsOfSpeech` hardcoding non-schema strings like `"article"` and `"determiner"`).
- **Smaller leaks:**
  - `ErrorTags.SerEstar` in the core taxonomy (`Core/Taxonomy/ErrorTags.cs:28`);
  - `ContentManifest.DefaultLanguage = "es"` (:46) and `KokoroSynthesizer.DefaultLanguage = "es"` (:35);
  - `r.Lemma is "y" or "e" or "o" or "u"` (`ReadingResolver.cs:617`);
  - `Person == "1"` and `"3"` comparisons (`AccentVariantChoice.cs:178`, `ReadingResolver.cs:592`, :622);
  - `Lexicon.CarriesTheTypedAccents` (`Lexicon.cs:253-270`, assumes 1:1 char length, silently disabling typed-accent filtering for German
    `ß` → `ss`), `LexiconFileReader` interning only Spanish v1 `LexiconSchema` arrays (:176-196), and `Lexicon.Empty._derived` sharing a
    process-wide string-keyed cache across packs (`Lexicon.cs:102, 316-320`).

The fix is to move reading, accent-variant, reported-reading and recast-agreement rules behind the pack, as the agreement checker already is
(`IAnalysisRules.CreateAgreementChecker`).

### I6. The fuzz generator is not an independent judge

`tests/Vocaterra.Nlp.Fuzzing.Tests/Generation/SentenceRealizer.cs` is 2387 lines, with 45 non-`"none"` skip/re-roll sites across 33
distinct reason strings (plus 3 post-realization skips in `SentenceGen.cs`). The [2026-11-16 codebase review](2026-11-16-codebase-review.md)
(T3) already raised this, and M98 added a realisation-rate gate in response. The generator therefore encodes the analyzer's own idea of
Spanish. O3 (correct sentences analyze clean) and O4 (one mutation gives exactly its tag) check that the engine agrees with itself and
catch crashes and inconsistencies very well, but they cannot tell that both are wrong about a construction.

### I7. Baselines that store only hashes hide what changed, and the identity guard has drifted from production

The Spanish identity guard (`tests/Vocaterra.Nlp.Golden.Tests/Data/identity/`) holds 6934 baseline lines (6349 corpus inputs plus 585
dialogue renders) with a 16-hex hash for each stage. A failure names the stage but not what changed. M72 moved 4007 entries, and a reviewer
had no way to read which verdicts changed and whether each change was right. The end-to-end goldens are readable, but there are two of them.

The guard itself has also drifted from the production pipeline (`SpanishIdentityTests.cs:143-172`):

- its `normalize`, `analyze`, `match` and `recast` stages call `SpanishTextNormalizer.Normalize(row.Text)` with default
  `NormalizationOptions` (`ConvertIndefiniteArticles: true, CaptureBreaks: false`), whereas `UtterancePipeline` and `TextGrader` run
  with `ConvertIndefiniteArticles: false, CaptureBreaks: true`;
- its `recast` stage passes `SpanishLexicon.Empty` (`:158`), so accent restoration is never exercised there.

### I8. Answer sets never go through the analyzer, and expectation checks ignore spans

| Content | What checks it |
| --- | --- |
| The 822 intent examples (`46570ab2`) | `ContentLinter` analyzes them. `expect.mismatch` compares only the set of tags for 721 of them (159 expect errors, 562 expect `[]`), not spans or the expected word; 101 plain-string examples have no expectation check |
| The 74 answer sets (457 canonicals + 1,869 aliases = 2,326 strings) | `GameBundleContractTests` matches canonicals (and `yes-no` `yes` aliases) through `AnswerMatcher` only. Neither canonicals nor aliases are analyzed as text |
| `content/game-v1/game/phrases.json` (111 `says`/`both` rows + 369 variants) | Already tested in prompt context by `tests/Vocaterra.Host.Tests/PhraseSheetTests.cs` (clean lines and error examples), plus CEFR, LanguageTool and `--validate-content` |
| NPC dialogue, lesson text | CEFR, LanguageTool and the host's `--validate-content` only |

So answer-set aliases and cross-prompt collisions first meet the analyzer in a playtest or a QA run. That is where many of the lesson fixes came from.

### I9. Normalization drift, duplicated text orchestration, and overlapping meaning systems

Lesson churn is not only inside `ReadingResolver` and `SpanishAgreementChecker`; a second cluster sits in `Pipeline`, `Content`, `Intent`
and `Evaluation`:

- **Active normalization drift.** `UtterancePipeline.cs:36` and `TextGrader.cs:27` normalize with `ConvertIndefiniteArticles: false,
  CaptureBreaks: true`, whereas `ContentLinter.cs:49` and `LintCoverage.cs:13` omit `CaptureBreaks: true`. `LintCoverage` and
  `LintConfusion` therefore evaluate comma-separated examples like *No, tengo madera* with `Breaks = null` (`Negated = true`), which alters
  M106's rule tie-breaking (`IntentResolver.cs:358`) relative to runtime.
- **Duplicated text pipeline.** `UtterancePipeline.Read` (`UtterancePipeline.cs:143-176`) and `TextGrader.Grade` (`TextGrader.cs:61-103`)
  duplicate the same 7-stage evaluation sequence, and `PromptGrammars.For` is copied three times (`UtterancePipeline.cs:347`,
  `TextGrader.cs:128`, `SpanishIdentityTests.cs:192`).
- **Three overlapping meaning/grading systems.** Every constrained turn runs `AnswerMatcher`, `AnswerNearMisses` and `IntentResolver`
  (allowed intents plus full-catalog off-prompt pass) and reconciles them in `VerdictAssembler.DeriveVocabWrong` (`:272-304`) — which is
  why `vocab.wrong` has been rewritten five times (M67, M72, M75, M97, M108). In addition, `ReadingResolver` consumes `SlotGrammarMatch`,
  making POS resolution and grammar errors **prompt-coupled** (the same sentence can get different errors at different prompts).
- **Silent backtracking truncation and cache eviction.** `SlotGrammarMatcher` (`:70`) silently stops at `MaxSteps = 200_000` without
  signalling a dropped parse. And `LintConfusion.cs:40` calls the 3-arg `SlotGrammarMatcher.Match(tokens, grammar, language)`, which uses
  the cached `AnalysisRules.For(language)` singleton rather than `context.Bundle.AnalysisRules`; because `TokenFacts.Known` is keyed only
  by `tokens`, alternating the two evicts the `TokenFacts` cache between passes.
- **Unexposed `NormalizedText.Questions` causing a fragile game workaround.** `NormalizedText.Questions`
  (`Core/Stages/NormalizedText.cs:35`, populated via `TokenizedWord.EndsQuestion` in `TextTokenizer.cs:13, 83-85, 172`) was kept by M107
  when removing `ClausePersonErrors` and has zero readers in `src/Vocaterra.Nlp`. However, `Vocaterra.Game.Core`'s
  `LessonRunner.QuestionSpans` (`LessonRunner.cs:1313-1343`) explicitly notes that because `Questions` is not surfaced on
  `PipelineResult`, the game re-scans raw text to find `?`-terminated clauses — which breaks on number words and `al`/`del` contractions.

### I10. Active runtime bugs in pipeline responses, answer alignment and recast accent restoration

The third-pass code audit surfaced six concrete runtime bugs outside the grammar rules:

- **`CanonicalOf` ignores the active prompt's `AnswerSet`** (`UtterancePipeline.Response.cs:178-207`): iterates *all* `content.AnswerSets.Values`
  in alphabetical order to look up `match.AnswerId`, colliding across 40+ reused `answerId`s (`"name"` ×8, `"bread"` ×6, `"river"` ×6,
  `"plan"` ×9) and modelling a canonical from the wrong prompt when `item.Expected` is empty.
- **`ApplyActions` can throw `ArgumentOutOfRangeException`** (`UtterancePipeline.Response.cs:129-155`): uses raw loop index `i` in
  `lines.Insert(replyIndex + i, line)` even after `continue` skips an action with a missing dialogue pool.
- **`AnswerAlignment` vs. `AnswerMatcher` drift + 1-word alias bug** (`AnswerAlignment.cs:51-59`, `AnswerCorrections.cs:85-88`):
  `AnswerMatcher` and `AnswerNearMisses` rank phrases by `Math.Min(spelling, phonetic)` with ordinally sorted aliases, whereas
  `AnswerAlignment.NearestPhrase` uses spelling-only distance and authoring-order aliases; `AnswerCorrections.ReplacementFor` ignores the
  matched alias on 1-token inputs and replaces with `canonical`. Additionally, `AnswerSet` phrases are re-normalized up to 4× per turn.
- **Analysis vs. recast accent divergence** (`AccentRestoration.cs:15, 32`, `SpanishRecastPolicy.cs:23, 44`, `UtterancePipeline.cs:174`):
  `SpanishRecastPolicy` re-runs `AccentVariantChoice.Choose` with `isDecided: _ => false` (ignoring slot-grammar bindings that
  `ReadingResolver` respected) and allocates a fresh `SpanishAnalysisRules`/`MorphologyGenerator` per recast; meanwhile, answer-derived
  verb `AccentNotes` merged in `UtterancePipeline.Read` (`:174`) are never passed into `RecastBuilder`, so `PipelineResult.Notes` and the
  recast can disagree.
- **Dead open-pass fallback & ADR 0002 Rule 6 unmargined floats** (`UtterancePipeline.cs:127-139, 197`, `ForcedReading.cs:26`): on
  answer-only prompts (`AllowedIntentIds.Count == 0`) with `firstTaken == true`, `Analyze` runs a second open ASR decode whose result can
  never win (`Unknown == Unknown`); `ForcedReading.LooksForced`, `UtterancePipeline.ClearsWordFloor` and `EnergyVad.SpeechFrames` compare
  floats without a `Margin`.
- **Same-turn RNG stream reuse** (`UtterancePipeline.Response.cs:31, 106, 126, 253`, `UtterancePipeline.HostTurn.cs:35, 41`): `NewRng`
  resets to state 0 at every draw site in the same turn, correlating transitions, replies, extra actions and repairs. (Also
  `SpanishAccentNotes.cs:46` emits `"vosotros"` despite Latin American defaults.)

### Smaller points

- **Errors on the same word are not ranked against each other.** `VerdictAssembler.CollectErrors` removes exact duplicates of (tag,
  start, length) only. Two tags on one word are both kept and both charged (`1 − Σ WeightFor(tag)`). `FeedbackPolicy.Plan` quotes
  `Errors[0]`, so the order by `ErrorTagSet.Rank` decides what the learner hears. That is worth a test of its own.
- **The thresholds are hand-picked and unmeasured:** `OpenPassWordFloor` 0.5, `OpenPassMinCoverage` 0.6, `EmbeddingTop1` 0.80, the
  pronunciation thresholds. There is no real learner audio yet (`known-gaps.md`).
- **The docs disagree with each other:**
  - The fuzz README describes a weekly `fuzz-soak` CI job that `ci.yml` does not have.
  - `docs/nlp/tools.md` §8 still calls CsCheck "planned".
  - `building-and-testing.md` says the fuzz suite runs in the normal run, but `scripts/test.sh` and the gate exclude it.

## 3. Architecture recommendations

A, B, E and F need no owner decision. **D needs the owner — and should be decided before C**, because a dependency parser removes the need
to build a hand-written chunker.

- **F. Fix active bugs (I10), unify the text path, fix normalization drift and wire clause boundaries (S).**
  - Fix the I10 runtime bugs: add missing clitics (`se`, `os`, `la`, `los`, `las`) to `WordClasses.Clitics`, pass active `AnswerSet` to
    `CanonicalOf`, fix `ApplyActions` insertion offset, align `AnswerAlignment` with `AnswerMatcher` (`Math.Min(spelling, phonetic)` +
    ordinal alias order) and 1-token `AnswerCorrections`, record/reuse accent-variant choices + answer-derived `AccentNotes` in recast,
    skip the dead second open ASR pass on answer-only prompts, wrap unmargined float thresholds in `Margin` (ADR 0002 Rule 6), and cache
    normalized `AnswerSet` candidates per set/options.
  - Define one shared `NormalizationOptions` for analysis/grading (`ConvertIndefiniteArticles: false, CaptureBreaks: true`) and extract a
    shared text-evaluation helper used by both `UtterancePipeline.Read` and `TextGrader.Grade` (and one `PromptGrammars.For`).
  - Fix `ContentLinter.cs:49`, `LintCoverage.cs:13` and `GameBundleContractTests.cs:27` to capture breaks, fix `LintConfusion.cs:40` to
    pass `context.Bundle.AnalysisRules`, and fix `SpanishIdentityTests` to test production normalization options and the real bundle
    lexicon for `recast`.
  - Expose question-clause info from `NormalizedText.Questions` on `AnalysisResult`/`PipelineResult` and replace `LessonRunner.QuestionSpans`'s
    fragile raw-string scanner (instead of deleting `Questions`).
  - Scope `CheckTense` to clauses using **lexical/syntactic clause boundaries** (`y`/`pero`/`porque` + opposing present/future markers)
    **and** `NormalizedText.Breaks`, so spoken ASR utterances (which have no punctuation) and typed utterances behave consistently.
- **A. Lexical classes as a separate lemma-level data file (M).**
  - Move the open-class tables of `SpanishAnalysisTables` (money, price predicates, event nouns, `estar`/`ser` adjectives, bare place nouns,
    liking/experiencer verbs, duration/quantity nouns, plus surface/pair tables like `FixedPluralExpressions`, `Ordinals`,
    `AmountPredicates`) — and decide on `TextFolding.WordsSpelledWithN` and `WordClasses.FeminineNounsTakingEl` — into a **dedicated
    hand-authored bundle file** (for example `analysis/word-classes.json`, Apache-2.0), loaded by `ContentLoader` and passed to
    `ILanguagePack.CreateAnalysisRules`.
  - **Clean up the pack-only seams first:** `AnalysisRules.For(pack)` (`AnalysisRules.cs:17-27`), the 3-arg `SlotGrammarMatcher.Match`,
    the default `IntentResolver` constructor (`rules = null`), and `SpanishRecastPolicy.RestoredSpellings` currently bypass
    `ContentBundle.AnalysisRules` under the old invariant *"word classes must not depend on bundle data"*. Split closed grammar classes
    (pack-level) from open lexical classes (bundle-level) so bundle-added words are never silently ignored.
  - **Do not** add `"classes"` to `EntryFeatures` / `wiktionary-es.json`: `wiktionary-es.json` is 4.7 MB of machine-generated CC BY-SA 4.0
    surface forms (~41k rows, ~60 forms per verb), so embedding hand-authored lemma classes there mixes licences, breaks on re-import,
    bloats `LexicalFeatures` memory/load time (against the 300 ms gate), and churns every identity hash.
  - Keep the closed function-word lists (articles, clitics, coordinators) in the pack, in one place each.
  - Missing classes are surfaced empirically by prompt-scoped lesson tests (T1), learner benchmarks (T3) and metamorphic probes (T4) — static
    lint cannot infer semantic classes like "takes `estar`" on its own.
- **B. Rule ids and a final-pass trace (S).**
  - Give every resolver narrowing and every place the checker adds an error a stable id, for example `R.after-determiner` or
    `C.predicate-adjective`.
  - Record the ids that fired in a debug trace (`Vocaterra.Nlp.Cli eval --trace`). Keep it out of the `Verdict` and the replay record,
    so replay and the goldens do not move.
  - **Record only the winning reading's final pass** (or separate candidate-search traces from the final trace) so `ChooseCharitably`'s
    up-to-256 checker invocations do not pollute the trace or allocate during search.
  - Testing items T2, T3 and T6 build on it, and so does debugging.
- **C. A shallow clause-and-phrase chunker, built once — conditional on D (M).**
  - **Skip C if D chooses a UD tagger + dependency parser** (which already provides `nsubj`, `det`, `amod`, `cop`, `obl` arcs).
  - Build C only if the owner decides to stay D0 rule-based or POS-only. If built, segment clauses using `NormalizedText.Breaks` first,
    then build noun phrases, verb groups, coordinated lists and subjects once — and design it so `AccentVariantChoice`, `ReadingResolver`,
    `SpanishSlipContext` and `SpanishAgreementChecker` share the same boundary definitions instead of adding a fourth scanner (and avoid
    running a heavy chunker 256× per sentence inside `ChooseCharitably`).
- **D. Stop choosing readings by fewest errors — compare UD parser vs. in-house tagger (M to L; needs the owner).**
  - Choose readings by grammatical likelihood rather than fewest errors, **using a confidence margin / abstention threshold** (stay
    conservative/charitable when the margin is narrow). Never use "exact ties only": integer model scores rarely tie, so a 51/49 guess on
    a real ambiguity (*vino*, *como*, *cara*) would emit false-positive errors on correct Spanish, violating the core precision rule.
  - Account explicitly for what POS tagging alone does **not** cover:
    - **unaccented typed Spanish** (*esta*/*está*, *el*/*él*, *como*/*cómo*, *compre*/*compré*) — and resolve accent variants **before**
      `SlotGrammarMatcher` (or inside a shared lattice) so typed grammars see them;
    - **within-POS / cross-lemma homographs** (*fue* = *ser*/*ir*, *podamos* = *poder*/*podar*, *gustamos* pres/pret) and **learner slips**
      (*costa*→*cuesta*, *podo*→*puedo*, *esto*→*estoy*);
    - **UD-to-`LexiconSchema` tagset mapping** (17 UPOS tags vs. 10 `LexiconSchema` POS values) and interaction with `SlotGrammar` bindings;
    - **domain mismatch & training data:** AnCora is formal 3rd-person news prose (it mis-tagged *bebí* as ADJ in the 2026-10-20 test), and
      `MutationGen` mutates `GeneratedSentence` ASTs rather than CoNLL-U trees. Training for learner dialogue requires either synthetic
      dialogue sentences from `SentenceRealizer` plus a CoNLL-U mutator, or domain adaptation on top of a UD model.
  - Two concrete routes for the owner to pick between (note: measure both on ungrammatical A1/A2 learner text via **T3** and against the
    300 ms bundle-load gate — currently 217–267 ms — before committing):
    - **D1 — Self-trained UD tagger + dependency parser** (e.g. UDPipe 1 trained on AnCora CC BY 4.0 + synthetic dialogue; note the
      2026-10-20 34-sentence experiment ran **UDPipe 2**, not UDPipe 1, and the survey found **no** permissive lightweight ONNX UD
      dependency parser). Requires resolving D10 (MPL-2.0), native SWIG cross-compilation per RID (and mobile feasibility), `ADR 0004`
      model-gating (a core analyzer model cannot be skipped in normal/fuzz/identity runs without losing coverage), and `ReplayEnvelope` /
      `VersionStamp` recording. Also test whether dependency arcs degrade on broken A1/A2 learner sentences before assuming C can be
      skipped and rewriting `SpanishAgreementChecker`'s 202 branches onto arcs.
    - **D2 — In-house pure-C# integer averaged-perceptron tagger (and optionally a greedy/beam integer transition-based dependency
      parser)** (D0 bit-identical across x64/ARM64/mobile, Apache-2.0, zero native deps, no `ADR 0004` gating split, restricts POS
      predictions to lexicon readings). Avoids D9/D10/SWIG blockers; POS-only D2 still requires **C** (chunker) plus explicit handling of
      accents, slips and lemma ties, whereas an integer transition parser would also supply dependency arcs.
  - Keep `HomographSentencesTests` and the M56 to M73 theory files as its first test set.
- **E. Move the remaining Spanish out of the core (S to M).**
  - Move `ser_estar` into the Spanish pack's `ErrorTagSet`, drop the `"es"` defaults, and clean up `VerdictAssembler.FunctionPartsOfSpeech`.
  - Move `AccentVariantChoice`, `AccentRestoration`, `ReportedReadings`, `ReadAccentedVerbs`, `HasPastTimeMarker` and `RecastBuilder`'s
    Spanish gender/numeral agreement behind the pack seam alongside the reading rules, and fix the `Lexicon.CarriesTheTypedAccents` /
    `LexiconFileReader` / `Lexicon.Empty._derived` multi-language leaks so `src/Vocaterra.Nlp` stays genuinely language-neutral.
- **G. Decouple grammar errors from prompts and simplify constrained-turn reconciliation (M; deferred until after F/T1/T3).**
  - Address I9's second half: make grammar error checking independent of prompt-specific `SlotGrammarMatch` (or formalize the contract) and
    simplify the `AnswerMatcher` / `AnswerNearMisses` / `IntentResolver` / `VerdictAssembler.DeriveVocabWrong` overlap.

## 4. Testing to add, by value for the effort

| # | Test | Size | What it catches |
| --- | --- | --- | --- |
| T10 | `ContentLinter` / `SpanishIdentityTests` parity tests | S | Normalization, negation and intent drift between runtime and lint |
| T1 | Prompt-scoped answer-set contract & cross-prompt tests (+ answer mutations later) | S, then M | Answer-set gaps, false errors and cross-prompt `vocab.wrong` collisions when written |
| T2 | A readable approval corpus with grouped diffs | S to M | What a rule change moved, bucketed by tag transition |
| T3 | A labelled A1/A2 learner-error benchmark, precision and recall per tag | M | Accuracy drops per tag; a measure of progress |
| T4 | Scoped metamorphic grammar relations (oracle O17) | S to M | Rules that work only for one word or break on clause/word context |
| T5 | Independent dev-time judges: LanguageTool false-negative check + external tagger | S, then M | Missed agreement errors and wrong POS choices shared by engine and generator |
| T6 | Rule coverage and mutation testing | S, then M | Dead rules and rules no test reaches |
| T7 | More from the fuzz suite | S | Combined errors, ASR noise, long-run seeds |
| T8 | Determinism on other platforms | S | Determinism drift beyond Linux x64 |
| T9 | Ceilings on resolver search, grammar backtracking and load time | S | Speed regressions and silent `MaxSteps` parse truncation |

- **T10. `ContentLinter` / `SpanishIdentityTests` parity tests (S).**
  - `TextGrader` vs. scripted `UtterancePipeline` parity is already tested by `TextGraderTests.cs` (>90 intent-example × prompt pairs),
    `NameLineTests`, `NearMissLineTests` and `OffPromptLineTests`. Add the missing parity tests asserting `ContentLinter`'s `LintContext`,
    `GameBundleContractTests` and `SpanishIdentityTests` agree with `TextGrader` on normalization, `Negated`, intent resolution and error
    tags (accounting for lint's intentional `NameFallback.None`).
- **T1. Prompt-scoped answer-set contract & cross-prompt tests (S, highest value; answer mutations M).**
  - `content/game-v1/game/phrases.json` is already tested in prompt context by `tests/Vocaterra.Host.Tests/PhraseSheetTests.cs` (and is
    host-owned under ADR 0009, so it stays out of `ContentLinter`).
  - Extend `ContentLinter` (`src/Vocaterra.Nlp/Content/ContentLinter.cs`) or a bundle contract test to evaluate all **2,326 answer-set
    strings** (457 canonicals + 1,869 aliases) in the context of their actual prompt(s) (with prompt grammars and `NameFallback`), plus
    every error-free intent example. Require `Communicated == true`, `Errors == []`, expected `ResolvedBy` and recast idempotence
    (`Recast(s) == normalized(s)`). Keep a small waiver list for intentional prefix fragments (`me llamo`, `soy` in `lesson-my-name.json`)
    and the 11 intentional unaccented aliases (`si`, `si quiero`, etc.) where accent restoration changes the recast.
  - **Do not** require rendered multi-sentence NPC dialogue or feedback templates (`Se dice «{expected}», no «{actual}»`) to analyze clean
    in `LinguisticAnalyzer`: it is a single-utterance learner analyzer that strips punctuation, and LanguageTool already checks NPC prose.
  - Add **cross-prompt contamination checks**: run answers from *other* lessons/intents against each constrained prompt to assert they do
    not accidentally fuzzy-match or produce bogus `vocab.wrong` near misses (the M97/M108 bug class).
  - Widen `expect.mismatch` to compare spans and expected words, not only the set of tags.
  - **Follow-up (M): lesson-answer mutations.** `MutationGen.TryMutate` operates on `GeneratedSentence` ASTs (`TokenRole`, `Head`,
    `Coordination`), not raw strings, so mutating lesson answers requires a separate analyzer-driven mutator (skipping non-mutatable
    fragments like *hola* or *sí*).
- **T2. A readable approval corpus with grouped diffs (S to M).**
  - First fix `SpanishIdentityTests` to run production normalization options and the real lexicon for `recast` (I7).
  - Next to, or in place of, the hashes in `Data/identity/baseline.jsonl`, store one plain JSONL line per sentence: the chosen word
    classes, the tags with spans and expected words, the grammar id and the recast.
  - Pair it with a **grouped diff summary** (bucketed by `old_tags → new_tags` with N sample sentences per bucket). Recording stays
    `VOCATERRA_RECORD_IDENTITY=1`. That makes even a 4000-line move reviewable instead of an unreadable raw diff.
- **T3. A labelled A1/A2 learner-error benchmark with precision and recall per tag (M).**
  - Gather into one data file, for example `tests/corpus/learner-errors.jsonl`:
    - the 631 rows of `tests/Vocaterra.Nlp.Tests/Pipeline/Lines/`;
    - the 159 tagged intent examples;
    - the lines of the QA language reports;
    - the sentences of the construction theory files;
    - an **LLM-drafted, human-approved A1/A2 dialogue set** (Freeze pattern, as in the 2026-10-20 report) scoped to `content/game-v1`'s
      vocabulary and error taxonomy, including realistic English-L1 slips and unaccented typed variants.
  - Each line gives its expected tags, spans and expected words. A test reports precision and recall per tag, and the gate fails if any
    tag drops below its recorded figure (a ratchet).
  - **Real learner text (COWS-L2H):** COWS-L2H is university B1/B2 essay writing (multi-sentence, lots of OOV vocabulary and out-of-scope
    errors like subjunctive and *por*/*para*). Use it only after licence verification and filtering to short sentences inside the bundle's
    vocabulary and supported error taxonomy.
- **T4. Scoped metamorphic grammar relations, a new fuzz oracle O17 (S to M).** This is aimed straight at I2 and I3: a rule that holds only
  for one word fails these. Preconditions matter in Spanish so the relations do not produce false failures:
  - swap a noun for another of the same gender, number, lexical class **and stressed-`a` feminine class** (excluding homographs,
    `FixedPluralExpressions`, `DurationNouns` and `QuantityNouns`; and an adjective likewise): the verdict is the same;
  - make a whole correct singular phrase plural (changing the article via `MorphologyGenerator.Article`, noun via `InflectNoun`, adjective
    via `AgreeAdjective`, and agreeing verb via `Conjugate` — note `MorphologyGenerator` does not inflect noun gender or non-article
    determiners): still clean;
  - strip the accents **only on words whose unaccented spelling is not another lexicon form** (not *él*/*el*, *compró*/*compro*,
    *sé*/*se*, *sí*/*si*, *más*/*mas*, where accent stripping legitimately changes Spanish grammar): still clean, with accent notes only;
  - **exploratory probes first (promote to gating after fixing clause/context rules):** prepend a greeting, *por favor* or *gracias*, or
    insert *no* before the finite verb. Today these will immediately expose real fragilities (`i == 0` checks in `ReadingResolver`,
    `IsClauseStart` not skipping *por favor*, `verbIndex - 1` adjacency checks, and `MaxSkippedBetween = 2` overflow).

  It uses the existing CsCheck setup and the fuzz project's generators.
- **T5. Independent dev-time judges: LanguageTool false-negative check + external tagger (S, then M).**
  - **Immediate win (S):** LanguageTool is already wired up in `tools/Vocaterra.Nlp.ContentBuilder/Grammar/` (`--offline` replays
    `game-v1-cache.json` only; checking new strings requires running the local HTTP server via `scripts/languagetool.sh start`). Because LT
    6.6 `es` has a high false-negative rate on learner Spanish (silent on 28.9% of tagged intent examples in `game-v1-cache.json`,
    including 14.1% of `conj.person` and 15.2% of `gender.agree`, plus *tú habla*, *las casa*, *un espada*), treating LT silence as a
    "false-positive detector" is noisy. Instead, expand `rule-tags.json` with the 5 missing Spanish agreement rules already seen in the
    cache (`AGREEMENT_GUSTAR`, `AGREEMENT_POSTPONED_ADJ`, `AGREEMENT_SUBJECT_VERB_SG_PL`, `DET_FEM_NOM_FEM`, `AGREEMENT_SER_ADJ_SG`) and
    use the existing `GrammarCommand.AddOracle` path (`oracle.untagged-but-flagged`) as a **false-negative detector**: surface sentences
    that the analyzer calls clean but LanguageTool flags for agreement.
  - **External tagger (M):** Run Stanza or UDPipe as a separate local process (allowed by D10's dev-time half) over correct content and
    generated sentences, using an explicit **UD-to-`LexiconSchema` 10-POS crosswalk**, and report where its POS differs from
    `ReadingResolver`'s. Cache answers keyed by text and tool version, replay offline in CI, and keep accepted differences (such as AnCora's
    known news-domain errors on short dialogue) in a waiver file with a reason. If D goes ahead, this becomes that tagger's evaluation.
- **T6. Rule coverage and mutation testing (S, then M).**
  - `coverlet.collector` is referenced in the four core test projects but never collected. Run `--collect "XPlat Code Coverage"` once
    per gate or weekly, and report branch coverage of `Language/Analysis` and `Es/Analysis`.
  - With B, report the rule ids that never fire on the corpus.
  - Run Stryker.NET by hand on `ReadingResolver.cs` and `SpanishAgreementChecker*.cs` only. It finds branches no test would notice
    breaking. It is heavy, so it runs through `scripts/limited.sh` and outside the gate.
- **T7. More from the fuzz suite (S).**
  - Add the weekly soak job the fuzz README describes.
  - Generate two mutations in one sentence in O4/O5: `VerdictAssembler` dedup and ranking are already fuzzed by O10, but O4 only ever
    applies one mutation, leaving multi-error interactions inside `LinguisticAnalyzer` and `RecastBuilder` untested.
  - Add mutations shaped like speech recognition errors: homophones (*a* and *ha*, *haber* and *a ver*), a dropped function word.
  - Have a failing seed append itself to a corpus file, so it runs on every later gate without being hand-pinned.
- **T8. Determinism on other platforms (S).** Add a CI matrix with `windows-latest`, `macos-latest` and an arm64 runner, running the
  identity guard only. `known-gaps.md` lists it as never run.
- **T9. Ceilings on search size, grammar backtracking and bundle load (S).**
  - Count the combinations the resolver tries and the checker runs per sentence, and assert a ceiling over the corpus. A rule that blows
    up the search then fails at once, instead of as a lint timeout weeks later (M60, M85).
  - Also assert a ceiling on `SlotGrammarMatcher` backtracking steps (well below `MaxSteps = 200_000`) so no grammar silently truncates
    parses, and guard bundle load time when adding data files in A.
  - These step counts are deterministic, unlike the wall-clock timing tests.

Also: fix the doc disagreements listed under smaller points.

## 5. Suggested order

1. **F (including I10 bug fixes), T10, T1 (prompt-scoped answer sets + cross-prompt), T2 (with grouped diff) and T5's inverted LanguageTool
   false-negative check.** Fixes active runtime bugs and pipeline/linter/identity drift, catches answer-set gaps and cross-prompt
   `vocab.wrong` collisions when content is written, and makes rule diffs readable. None needs an owner decision.
2. **B (final-pass trace), T3 (A1/A2 benchmark), T6, T9 and A (separate lemma file, after cleaning up `AnalysisRules.For` / `IRecastPolicy`).**
   Rules get names/coverage, search/backtracking bounds are locked down, and open-class words become bundle data without touching
   `wiktionary-es.json`.
3. **Owner decision on D (before starting C), informed by T3.** Decide between a UD tagger + dependency parser (**D1**), an in-house
   pure-C# integer perceptron POS tagger + chunker (**D2 + C**, or an integer transition-based parser), or staying D0 rule-based with a
   shared clause-aware chunker (**C only**).
4. **Execute D (with T5 tagger comparison) and/or C, plus G (prompt-independent grammar checking / meaning reconciliation), then promote
   T4's metamorphic probes to gating invariants.**

T7, T8, E and T1's analyzer-driven mutation follow-up can slot into any milestone.

## 6. Questions for the owner

1. **Which path for D (and therefore C) — after F, T1, T2 and T3 give a clean baseline and benchmark?**
   - **(a) Self-trained UD tagger + dependency parser** (e.g. UDPipe 1 behind the pack seam; requires settling D10 MPL-2.0, native SWIG
     cross-compilation/RIDs, `ADR 0004` model gating, `ReplayEnvelope` recording and the 300 ms load budget) — replaces chunker **C** only
     if its learner-error LAS holds up on ungrammatical A1/A2 sentences;
   - **(b) In-house pure-C# integer perceptron POS tagger (+ chunker C, or an integer transition-based dependency parser)** — stays D0,
     Apache-2.0, zero native deps and no `ADR 0004` gating split, while owning the training data, confidence margin and tagset crosswalk;
   - **(c) Stay D0 rule-based** — skip a trained tagger and invest in **A, B, F and a clause-aware shared chunker C** only.
2. **For T3's learner-error benchmark, should we draft an A1/A2 dialogue set under the Freeze pattern, and/or filter real learner text
   (COWS-L2H, if its licence passes the allowlist) to short in-vocabulary sentences?** It would sit in the test tree, not the shipped bundle.
3. **Which items become core milestones, and in what order?** By the repository's rules, they would be core milestones in
   `docs/nlp/implementation-plan.md`.
