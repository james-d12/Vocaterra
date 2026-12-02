# Z07c report (the agent's, 2026-12-02; saved by the orchestrator)

Branch `Z07c-person-in-the-game`, worktree `.claude/worktrees/z07c`, clean. `3c267b13` (every finite verb judged), `cc40f1c9` (merge of
`feature/lessons`), `7ce1a935` (no Spanish literals in `LessonRunner.cs`). 2 files, +263/-13 (`LessonRunner.cs`, new `PersonRuleTests.cs`).

Rule (`LessonRunner.WrongPerson(step, turn, wanted)`, internal): at a step with `person`, every finite verb must have it; the first that
differs is the "said" person. Z07b's `conj.person` special case removed; same outcome whether or not the core flags the line. A line the
core owns is not judged: any other `conj.*`, or a `conj.person` not of M105's shape (a 2sg verb at a 1sg step with no pronoun directly
before it, past adverbs); «yo quieres», «él trabajo», «te llama», «Luz y Mar comió», «me gusta las manzanas» stay the core's slips.
Questions: the game finds each word in the raw `turn.Line` (accent-insensitive, in order) and the mark closing its clause; a verb in a
clause typed with `?` is skipped when another verb stands outside a question; a line that is only a question is judged whole; spoken lines
have no `?`. Mixed-person phrases: if the step's phrase or a variant (read at the step's prompt) has a verb of another person, the old
rule (one verb of the wanted person) applies.

Mixed steps: only `gente-del-pueblo` `g6-works` (its variant «trabaja en la herrería» reads as 2sg imperative; the old rule also missed
it): a content or core-reading issue to file.

Tests: `PersonRuleTests` 16 cases, each with the core's turn and with `conj.person` removed by hand (s3-buy, r2-seek, questions, spoken,
«yo quieres», a sweep of 188 phrase and variant lines over every 1sg step). Lessons plus the literal guard 663 passed. Full run before the
rework 16,278 passed, 1 failed (the literal guard, fixed); Game.Core after merge and rework 6,704 passed, 1 failed (a CPU timing test run
by hand at load 17), 35 skipped. Build 0 warnings; format no output.
