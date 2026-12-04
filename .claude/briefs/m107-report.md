# M107 report (the agent's, 2026-12-02; saved by the orchestrator)

Branch `M107-fuzz-after-m105`, worktree `.claude/worktrees/m107`, clean. `9ecb8395` (ClausePersonErrors removed; the fuzz reference rules
know `negated` and inherent negation), `34caf5e9` (merge of `feature/lessons`, handover only). 10 files, +61/-194 (`SpanishClausePerson.cs`
deleted).

Built: (1) M105's clause-person error removed (`SpanishClausePerson.cs`, `IAnalysisRules.ClausePersonErrors`, its override and the call in
`LinguisticAnalyzer`); `NormalizedText.Questions`, `TokenizedWord.EndsQuestion` stay; `ClausePersonTests` and `ClausePersonLinesTests`
assert the fuzz lines and «quieres comprar pan, pero no tengo monedas» are not flagged, and «yo quieres pan y tengo agua», «yo quieres pan,
pero no tengo monedas» still are. (2) `DecisionFuzzTests` O11: the machine was right; the reference model now matches
`AgentCondition.Negated` (Fact `TheReferenceRulesKnowNegated`). (3) `PipelineFuzzTests` O14: the pipeline was right («no sabe por favor»
reads `dont_know`, which carries its own negation, so `Negated` is false); the by-hand composition now passes
`bundle.Intents.CarriesNegation(intent)` (Fact `AnIntentThatCarriesItsOwnNegationReportsNoNegation`).

Checks: fuzz suite 143 passed (2 m 30 s), both seeds pass on replay; full 16,258 passed, 4 failed (Game.Core: `EnLaTiendaLessonTests` and
`ElPuebloLessonTests` `TheWrongPersonIsTheStepsPersonRetry`, 2 cases each: Z07c not yet merged), 9 skipped; baseline unmoved; build 0
warnings; format clean; validate passes; licence scan PASSED. CLI: «yo quieres pan» conj.person; «quieres comprar pan, pero no tengo
monedas» and the fuzz line clean; greetings, names, «ustedes quieren agua» unchanged; «usted tiene pan» at `villager-open` `unknown` (not
compared with the old core).
