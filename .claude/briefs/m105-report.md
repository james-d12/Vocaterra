# M105 report (the agent's, 2026-12-02; saved by the orchestrator)

Branch `M105-person-per-clause`, worktree `.claude/worktrees/m105`, clean. Commits `6a930d09` (fix, tests, docs), `63d19ab1` (merge
`feature/lessons`), `e82cc763` (`o` alternative left alone), `d7361bef` (2sg only, a clause joint required, `como` fix). 12 files,
+370/-6; no content edit; identity baseline unmoved. Agent's checks: build 0 warnings, full 15,934 passed (70 new: `ClausePersonTests`,
`ClausePersonLinesTests`, `TextNormalizerTests` Questions rows), format clean, validate passes, licence scan PASSED.

Why: the person check ran only on a subject pronoun before the verb (`CheckSubjectVerb`); a subjectless clause had no default subject, and
a lone «quieres agua» is correct (addressed to the listener).

Fix: `SpanishClausePerson` (`src/Vocaterra.Nlp.Es/Analysis`) through a new default member `IAnalysisRules.ClausePersonErrors`, called after
the agreement checker (`LinguisticAnalyzer.Complete`). A finite verb all of whose readings are 2sg declarative non-subjunctive is flagged
when the line has a 1sg clause joined to it by a typed break or `y`, `e`, `pero`, `sino`, `ni`, `pues`, `además`. Not flagged: a clause
ended by `?`, a clause with its own subject pronoun, a question word or subordinator, an `o`/`u` alternative, a word already `conj.person`,
`como` as the question word. `expected` is the 1sg form in the verb's tense. Public additions: `NormalizedText.Questions` (token indexes a
`?` follows; null when none; omitted from JSON), `TokenizedWord.EndsQuestion`.

CLI: `lesson-want` «quieres comprar pan, pero no tengo monedas» quieres>quiero, «quiero comprar pan, pero no tienes monedas» tienes>tengo
(both none before); `stall-need` «quiero pan, pero no tienes monedas», «quieres pan, pero no tengo monedas» flagged. Clean: «quiero comprar
pan, pero no tengo monedas», «tengo agua y quiero pan», «¿tienes agua? quiero pan», «quiero pan, ¿y tú?», «quiero pan y tú tienes agua»,
«quiero que tengas pan», «quiero agua, por favor», «tengo pan, ¿tienes agua?»; greetings, names and «usted» lines at `villager-open`,
`guide-open` unchanged.

Fixed on the way: «como te llamas» flagged (`como` an opener now); «comes pan o yo como fruta» (`CoordinatedSubjectTests`); word-salad fuzz
inputs moved 46 baseline checks until the joint and 2sg-only rules.

Known: «tienes agua y quiero pan» without `?` is flagged (spoken lines have no `?`); 3sg (`tiene`) and vosotros never flagged; a line with
no 1sg clause read as before; whether Z07b's `personRetry` fires depends on the game reading `conj.person`.
