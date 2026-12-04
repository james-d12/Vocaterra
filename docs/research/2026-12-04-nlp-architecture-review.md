# The language core's architecture: a review, with testing to add (2026-12-04)

Asked for by the owner: "A major component of this game is the NLP ... as I have been developing lessons and adding new content, lots of
fixes have been needed to the NLP. Can you do a review of the NLP architecture, and identify any issues? Also identify any automated
testing that can be introduced, we already use fuzz testing, but perhaps other forms of testing / using tools can help." Done by Opus 5.5,
read-only, on `main` at `f2e4ad8a`; line numbers checked again on `46570ab2`. It read:

- the 63 commits to `src/Vocaterra.Nlp` and `src/Vocaterra.Nlp.Es` since 2026-10-15;
- the findings log, `known-gaps.md`, the QA reports and the plan's milestone rows M56 to M101;
- the code of the analysis path and the test projects.

Nothing was built or run. Counts of branches and call sites are from grep, so they are close but not exact.

**Verdict.** The contracts round the engine are sound: the verdict, replay, content bundle, determinism and the pack seam. So is the
test machinery: CsCheck oracles O1 to O16, the identity guard and the gate. The weak spot is the middle of the analysis:

- how a word's part of speech is chosen (`ReadingResolver`), and how agreement is checked (`SpanishAgreementChecker`);
- the two decide each other;
- both grow by one hand-written rule, about one sentence, per finding;
- the Spanish word lists they need are kept in C# instead of the lexicon.

New lesson content widens the Spanish the engine sees, so each lesson finds new constructions, and each construction becomes another rule.
The tests are strong at checking that the engine agrees with itself. Nothing yet checks the engine's Spanish against an independent judge.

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

### I1. Choosing a reading and checking for errors decide each other

`LinguisticAnalyzer.Cost` (`src/Vocaterra.Nlp/Language/Analysis/LinguisticAnalyzer.cs:367`) runs a whole `SpanishAgreementChecker`
over one candidate reading of the sentence, and returns its distinct error count, plus extras for a past marker with no verb and for
slip readings. `ReadingResolver`'s last step (`ChooseCharitably`, :1024 to 1201) uses that cost to pick, among the words still
ambiguous, the combination with the fewest errors:

- every combination when there are at most `MaxExhaustiveCombinations = 256`;
- otherwise coordinate descent with `MaxDescentPasses = 4`.

So the checks decide the part of speech, and the part of speech decides what the checks see. This has three consequences:

- **One rule moves many sentences.** A change to one check can change which reading wins in sentences that have nothing to do with it.
  That is why fixes come back as unrelated fuzz seeds, and why the identity baseline moved 15, 86, 306, 318 and 4007 entries over M56
  to M72.
- **The fallback hides mistakes by design.** The reading with the fewest errors is the one that explains the learner's mistake away.
  Most of the resolver's about 23 local rules (`ReadingResolver.cs:265-544`, M49 to M73) exist only to stop the fallback from hiding a
  real mistake: *yo lanza*, *cuánto costa*, *las manzanas cuesta*, *¿dónde son las casas?*. Each new lesson construction that the
  fallback explains away needs one more such rule.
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

### I3. Word lists live in code, not in the lexicon

`SpanishAnalysisTables.cs` holds about 40 `FrozenSet<string>`s. Examples:

- `EstarAdjectives`, `PricePredicates {caro, barato}`, `MoneyNouns`, `PriceVerbs {costar, valer}`;
- `BarePlaceNouns {casa}`, `LikingVerbs`;
- the event nouns that take `ser`, 26 ordinals (`2d4c2dc8`), modals, and the words never folded from n to ñ.

Whether a word belongs to one of these is a fact about that word. Yet a lesson that brings `barato`'s sibling, a new event noun or a new
price verb needs a change to C#, a core milestone and a gate. **This is the most direct reason that adding content leads to engine
fixes.** The lexicon (`content/game-v1/lexicon`) is already data, versioned and linted, and it is where these classes belong.

### I4. No phrase structure, so every check finds phrases again on its own

The checker never builds noun phrases, verb groups or the subject once. Each check walks the neighbouring words with its own rules for
what it may skip:

- **Finding the subject before a copula** is written five times: `PredicateSubjectOf` (`.Predicate.cs:100-135`), `TryFindSubjectOfPlace`
  (`.Postverbal.cs:225-240`), `HasPreverbalSubject` (`.Postverbal.cs:317`), `SubjectPronounBefore` (`.Liking.cs:79`) and
  `ReadingResolver.SubjectBeforeCopula` (:931). `TryFindPreverbalSubject` (`.Preverbal.cs:155`) is the one shared helper.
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
- **The pronoun lists overlap:** `WordClasses.Clitics`, `SpanishAnalysisTables.DativePronouns` and `PreverbalPronouns`.

When copies disagree about what counts as a phrase boundary, a fix in one check leaves the others with the old boundary. That is one
source of the "left points" that came back as M69.

### I5. The language seam leaks Spanish into the neutral core

Spanish word literals are nearly absent from `src/Vocaterra.Nlp`; ADR 0012 and M53 did that well. But the structure is Spanish:

- **`ReadingResolver` is a Spanish tagger written in the abstract.** It lives in the core, and every rule is a Spanish phenomenon
  behind a predicate: `IsElapsedTimePreposition` is `hace`, `IsNearFutureAuxiliary`/`IsNearFutureLinker` is `ir a`,
  `IsInterrogativeQuantifier` is `cuánto`, and `IsModalVerb(lemma, linker)` covers `tener que`. `IAnalysisRules` has 22 such
  predicates. A German pack (D14) would have to answer Spanish questions, and could not add its own reading rules without changing the
  core.
- **Smaller leaks:**
  - `ErrorTags.SerEstar` in the core taxonomy (`Core/Taxonomy/ErrorTags.cs:28`);
  - `ContentManifest.DefaultLanguage = "es"` (:46) and `KokoroSynthesizer.DefaultLanguage = "es"` (:35);
  - `r.Lemma is "y" or "e" or "o" or "u"` (`ReadingResolver.cs:617`);
  - `Person == "1"` and `"3"` comparisons (`AccentVariantChoice.cs:178`, `ReadingResolver.cs:592`, :622).

The fix is to move the reading rules behind the pack, as the agreement checker already is (`IAnalysisRules.CreateAgreementChecker`).

### I6. The fuzz generator is not an independent judge

`tests/Vocaterra.Nlp.Fuzzing.Tests/Generation/SentenceRealizer.cs` is 2380 lines, with 54 re-roll rules that skip sentences the analyzer
would read another way. The [2026-11-16 codebase review](2026-11-16-codebase-review.md) (T3) already raised this, and M98 added a
realisation-rate gate in response. The generator therefore encodes the analyzer's own idea of Spanish. O3 (correct sentences analyze
clean) and O4 (one mutation gives exactly its tag) check that the engine agrees with itself and catch crashes and inconsistencies very
well, but they cannot tell that both are wrong about a construction.

### I7. Baselines that store only hashes hide what changed

The Spanish identity guard (`tests/Vocaterra.Nlp.Golden.Tests/Data/identity/`) is 6349 inputs with a 16-hex hash for each stage. A
failure names the stage but not what changed. M72 moved 4007 entries, and a reviewer had no way to read which verdicts changed and
whether each change was right. The end-to-end goldens are readable, but there are two of them.

### I8. Most shipped content never goes through the analyzer

| Content | What checks it |
| --- | --- |
| The 726 intent examples | `ContentLinter` analyzes them. `expect.mismatch` compares only the set of tags for 632 of them (139 expect errors), not spans or the expected word |
| Answer sets | `GameBundleContractTests` matches each canonical against itself. The aliases are not analyzed as text |
| `content/game-v1/game/phrases.json`, NPC dialogue, lesson text | CEFR, LanguageTool and the host's `--validate-content` only |

So a lesson's sentences first meet the analyzer in a playtest or a QA run. That is where 13 of the fixes came from.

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

A to C and E need no owner decision. D does: it is the one change that removes I1.

- **A. Lexical classes as data (S to M).**
  - Move the `SpanishAnalysisTables` sets that name open-class words (money, price adjectives, event nouns, adjectives that take
    `estar`, ordinals, place nouns, liking verbs) into lexicon features, for example `"classes": ["money"]`.
  - Keep the closed function-word lists (articles, clitics, coordinators) in the pack, in one place each.
  - Let the lint report a lesson word that lacks a class its sentences need. The author then adds the word as data, with no C#.
- **B. Rule ids and a trace (S).**
  - Give every resolver narrowing and every place the checker adds an error a stable id, for example `R.after-determiner` or
    `C.predicate-adjective`.
  - Record the ids that fired in a debug trace (`Vocaterra.Nlp.Cli eval --trace`). Keep it out of the `Verdict` and the replay record,
    so replay and the goldens do not move.
  - Testing items T2, T3 and T6 build on it, and so does debugging.
- **C. A shallow chunker, built once (M).** After readings are chosen, build:
  - noun phrases: determiners, numerals and possessives, adjectives, the noun, adjectives after it, and a `de` phrase;
  - verb groups: clitics, then an auxiliary or modal with its linker, then the verb;
  - lists joined by a coordinator, and the subject of each finite verb.

  Rewrite the checks to read these instead of walking the words themselves. That removes I4's copies, gives one definition of a phrase
  boundary, and gives the trace (B) a place to show the structure. `TryFindPreverbalSubject` is the pattern to grow.
- **D. Stop choosing readings by fewest errors (M; needs the owner).**
  - Choose readings by how likely they are as grammar alone, and let the error count break exact ties only.
  - The 2026-10-20 report proposed a trained tagger, waiting on D9 (determinism) and D10 (the MPL-2.0 licence of UDPipe). A way through
    that settles both: **an averaged-perceptron part-of-speech tagger written in C# in the pack**.
    - Train it offline on UD Spanish AnCora (CC BY 4.0, as the report found), and ship its integer weights as a pinned file in the
      bundle.
    - It has no MPL or GPL dependency.
    - Integer arithmetic gives the same result on every platform, so it is a D0 component under the current determinism rules.
    - It may only choose among the lexicon's readings, never invent one.
  - To make it robust to learner text, train it on AnCora sentences with `MutationGen`'s errors added, keeping the gold tags, so that a
    wrong agreement does not move the tag. *yo lanza* stays a verb.
  - Keep the few local rules that still pay as overrides, and keep `HomographSentencesTests` and the M56 to M73 theory files as its
    first test set.
  - A and C make D smaller, and they are worth doing first.
- **E. Move the remaining Spanish out of the core (S).**
  - Move `ser_estar` into the Spanish pack's `ErrorTagSet`, and drop the `"es"` defaults.
  - Later, with C or D, move the reading rules behind `IAnalysisRules`, as the agreement checker already is, so that
    `ReadingResolver` keeps only the neutral search.

## 4. Testing to add, by value for the effort

| # | Test | Size | What it catches |
| --- | --- | --- | --- |
| T1 | Content checks scoped to each lesson | S | A lesson's gaps when it is written, not in a playtest |
| T2 | A readable approval corpus | S to M | What a rule change reached, sentence by sentence |
| T3 | A labelled learner-error corpus, precision and recall per tag | M | Accuracy drops per tag; a measure of progress |
| T4 | Metamorphic grammar relations (oracle O17) | S to M | Rules that work only for one word |
| T5 | An independent tagger to compare against | M | Wrong part-of-speech choices that the engine and generator share |
| T6 | Rule coverage and mutation testing | S, then M | Dead rules and rules no test reaches |
| T7 | More from the fuzz suite | S | Combined errors, ASR noise, long-run seeds |
| T8 | Determinism on other platforms | S | Determinism drift beyond Linux x64 |
| T9 | A ceiling on the search size | S | Speed regressions in the resolver and the lint |

- **T1. Content checks scoped to each lesson (S, highest value).**
  - Extend `ContentLinter` (`src/Vocaterra.Nlp/Content/ContentLinter.cs`) so that these must analyze clean, with no error tag at all:
    every answer canonical and alias, every `phrases.json` line, and every rendered NPC line. The grammar collector in
    `tools/Vocaterra.Nlp.ContentBuilder/Grammar/` already gathers every string, templates included.
  - Then apply `MutationGen`'s mutations to each lesson's own answers, and require that each one gives its named tag at its word.
  - The gaps a new lesson exposes then show up in the content gate, in the author's loop, before any playtest. `expect.mismatch` should
    also compare spans and expected words, not only the set of tags.
- **T2. A readable approval corpus (S to M).**
  - Next to, or in place of, the hashes in `Data/identity/baseline.jsonl`, store one plain JSONL line per sentence: the chosen word
    classes, the tags with spans and expected words, the grammar id and the recast.
  - On a change, the test prints a per-sentence diff grouped by tag. Recording is the existing `VOCATERRA_RECORD_IDENTITY=1`.
  - Each rule change then comes with a reviewable list of what it moved. A large move, like M72's 4007, can be read instead of trusted.
- **T3. A labelled learner-error corpus with precision and recall per tag (M).**
  - Gather into one data file, for example `tests/corpus/learner-errors.jsonl`:
    - the about 575 rows of `tests/Vocaterra.Nlp.Tests/Pipeline/Lines/`;
    - the 139 tagged intent examples;
    - the lines of the QA language reports;
    - the sentences of the construction theory files.
  - Each line gives its expected tags, spans and expected words. A test reports precision and recall per tag, and the gate fails if any
    tag drops below its recorded figure (a ratchet).
  - Real learner text should come next. COWS-L2H (a corpus of Spanish written by learners) is a candidate; its licence needs checking
    against the allowlist first.
- **T4. Metamorphic grammar relations, a new fuzz oracle O17 (S to M).** This is aimed straight at I2 and I3: a rule that holds only for
  one word fails these. Each relation either leaves the verdict alone or moves it in a known way:
  - swap a noun for another of the same gender, number and lexical class (and an adjective likewise): the verdict is the same;
  - make a whole correct phrase plural or feminine, with the determiner, noun, adjective and agreeing verb changed together through
    `MorphologyGenerator`: still clean;
  - put a greeting, *por favor* or *gracias* before or after the sentence: the same tags, with spans shifted;
  - put *no* before the finite verb: the same tags, with the clause's negation flag (M103) set;
  - strip the accents from a correct sentence: still clean, with the accent notes only.

  It uses the existing CsCheck setup and the fuzz project's generators.
- **T5. An independent tagger to compare against, at development time (M).**
  - Run Stanza or UDPipe as a separate local process. D10's partial decision allows such tools at development time, as LanguageTool is
    run. Run it over the correct sentences (content and generated), and report where its part of speech differs from
    `ReadingResolver`'s.
  - Cache the answers keyed by text and tool version, and replay the cache offline in CI and the gate, as `game-v1-cache.json` is
    replayed for LanguageTool. Accepted differences go in a waiver file with a reason.
  - This is the first judge of the resolver that does not share its knowledge (I6). If D goes ahead, it becomes that tagger's evaluation.
- **T6. Rule coverage and mutation testing (S, then M).**
  - `coverlet.collector` is referenced in the four core test projects but never collected. Run `--collect "XPlat Code Coverage"` once
    per gate or weekly, and report branch coverage of `Language/Analysis` and `Es/Analysis`.
  - With B, report the rule ids that never fire on the corpus.
  - Run Stryker.NET by hand on `ReadingResolver.cs` and `SpanishAgreementChecker*.cs` only. It finds branches no test would notice
    breaking. It is heavy, so it runs through `scripts/limited.sh` and outside the gate.
- **T7. More from the fuzz suite (S).**
  - Add the weekly soak job the fuzz README describes.
  - Generate two mutations in one sentence: O4 only ever makes one, and the verdict's dedup and ranking are untested for two.
  - Add mutations shaped like speech recognition errors: homophones (*a* and *ha*, *haber* and *a ver*), a dropped function word.
  - Have a failing seed append itself to a corpus file, so it runs on every later gate without being hand-pinned.
- **T8. Determinism on other platforms (S).** Add a CI matrix with `windows-latest`, `macos-latest` and an arm64 runner, running the
  identity guard only. `known-gaps.md` lists it as never run.
- **T9. A ceiling on the search size (S).**
  - Count the combinations the resolver tries and the checker runs per sentence, and assert a ceiling over the corpus. A rule that blows
    up the search then fails at once, instead of as a lint timeout weeks later (M60, M85).
  - This is deterministic, unlike the wall-clock timing tests.

Also: fix the doc disagreements listed under smaller points.

## 5. Suggested order

1. **T1, T2 and T4.** They find content gaps when content is written, and show what a change moved. None needs an owner decision.
2. **A and B, then T3 and T6.** Words become data, and rules get names, a measure and coverage.
3. **C.** One phrase structure. This is the refactor I4 asks for, and the gate and T2 keep it honest.
4. **D with T5.** Choose readings by grammar, not by fewest errors, judged by an independent tagger. This needs the owner on D9 and D10
   (see below).

T7 to T9 and E are small and can go into any milestone.

## 6. Questions for the owner

1. **Should D go ahead as an in-house integer perceptron tagger?** It needs no MPL dependency, so D10's open half would not block it, and
   it is D0 under the current determinism rules, so D9 would not either. Or should it wait for D9 and D10 as the 2026-10-20 report
   planned?
2. **Should real learner text (T3) be used if a corpus's licence allows it?** It would sit in the test tree, not the shipped bundle.
3. **Which items become core milestones, and in what order?** By the repository's rules, they would be core milestones in
   `docs/nlp/implementation-plan.md`.
