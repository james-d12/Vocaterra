# M106 report (the agent's, 2026-12-02; saved by the orchestrator)

Branch `M106-negated-transitions`, worktree `.claude/worktrees/m106`, clean; `feature/lessons` merged in. Commits `1fe46890` (the
`negated` condition), `7ec75929` (the readings, api.md), `2ef7ebde` (merge), `c562054b` (a SpineReadingsTests row), `08197378` (identity
baseline). 13 files, +258/-39.

Built: `AgentCondition.Negated` (`bool?`, last parameter, omitted from JSON when null), matched against `Verdict.Negated`, first match
wins; a `negated` on a host-event transition throws in the machine's constructor (the loader reports it); lint `reach.transition` for a
`negated: true` transition after a plain one for the same intent and state. No agent JSON schema exists. Readings: (1) `IntentResolver.
TryRules`: in a line with a negated clause, a tie on lemma count goes to the rule that fills more slots (deny's bare `no` tied the verb's
rule and the rung skipped the tie); (2) five verb-first `request_item` grammars in `intents.json` begin with `(no)?`.

Tests: full run after the merge 15,886 passed, 2 failed (the SpineReadingsTests row «no quiero comprar pan» at `stall-need`, now
`request_item` negated, and the baseline), both fixed, not re-run as a whole. New: 4 AgentStateMachineTests, 2 LintTests, 1 ContentLoader
row, 17 NegatedReadingsTests. Build 0 warnings; format no output; validate 0 errors; licence scan PASSED. Baseline: 27 inputs, `analyze`
stage only (the grammar id), never `intent`; goldens unchanged.

CLI at `stall-need`: «no quiero pan» unknown → `request_item {pan}` neg; «no quiero comprar pan» `state_action` neg → `request_item {pan}`
neg; «no necesito pan» unknown → `request_item {pan}` neg; «no tengo monedas» `state_have` neg (same); «no, gracias» `thank` (same,
`deny` not allowed). With `deny` and `state_want` added (scratch bundle): the negated verb lines as above, «no» and «no, gracias» `deny`,
«no quiero» `deny` neg. `lesson-yesno` pinned by 4 tests. Natural lines at `villager-open`, `stall-need`, `baker-open` unchanged.

Known not fixed: «no quiero pan» reads `request_item` negated (not `state_want`) where `request_item` is allowed: Z07b matches
`request_item` with `negated: true`; the tie rule only for negated lines; `state_want`/`state_action` grammars not given `(no)?` (their
keyword rules read negated lines); «no me da pan» not checked; «usted» alone at `villager-open` unknown (not compared with base).
