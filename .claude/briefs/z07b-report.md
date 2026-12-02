# Z07b report (the agent's, 2026-12-02; saved by the orchestrator)

Branch `Z07b-negation-replies`, worktree `.claude/worktrees/z07b`, clean. Commits `0bff20d3` (content, tests, `LessonRunner`), `84f9f7c5`
(baseline), `3ae1b32f` (merge `feature/lessons`, docs), `976068b2` (stall pool `shop_refuse`; count, host-text and literal-guard fixes),
`167d52e6` (baseline), `1b3a5a2e` (per-NPC speech counts). 57 files, +889/-26.

1. Each NPC has `<npc>_refuse` (2 lines; `shop_refuse` for the stall). The twin `{"intent": X, "negated": true}` stays in the state, has
no host event, listed before the plain transition, for `request_item`, `state_want`, `state_action`, and `state_have` where the plain reply
was praise. Replies: baker «Vale. Si quieres pan, aquí estoy.» / «Bueno. ¿Qué necesitas?»; farmer «Vale. Si quieres manzanas, aquí
estoy.» / «Bueno, está bien.»; fisher «Vale. Aquí estoy.» / «Está bien.»; guide «Vale. ¿Qué necesitas?» / «Está bien. Aquí estoy.»;
villager «Vale. ¿Qué necesitas?» / «Está bien.»; innkeeper «Vale. Si quieres una habitación, aquí estoy.» / «Está bien.»; shopkeeper
«Vale. Si quieres algo, aquí estoy.» / «Bueno. ¿Qué necesitas?»; smith «Vale. Si quieres algo, aquí estoy.» / «Está bien.». English in
`locale/en/lines.json`; WAVs rendered; no Opus pass yet; grammar 0 new findings; A2 lint clean. Left: `offer_item`, `state_wellbeing`,
smith's `smith_offer` to `state_have`.

CLI before → after: baker-open negated lines «Toma tu pan. ¡Gracias!» → «Bueno. ¿Qué necesitas?»; «no tengo monedas» «¡Qué bien!» →
refusal; stall-need negated lines (bottle given) → «Vale. Si quieres algo, aquí estoy.»; «no», «no, gracias» unknown/`thank` → `deny`
«Está bien.»; villager «Aquí tienes.» → refusal; farmer «Aquí tienes. ¡Gracias!» → refusal; smith «Aquí tienes. ¡Gracias!» → «Está
bien.»; fisher «¡Eso es!» → «Está bien.»; guide «¡Muy bien!» → refusal; inn-offer «¡Claro! La habitación es gratis…» → refusal. At
smith-open and fisher-open «no quiero comprar pan» is `unknown` (no `request_item` there). Plain lines unchanged.

2. `deny` back on `stall-need`; the shopkeeper's `done` state gained `deny` → `shop_deny` («Está bien.» / «Bueno.»).

3. `LessonRunner.WrongPerson` returned null whenever the core flagged a `conj.*`; now a `conj.person` with no pronoun in the line
(`Pos == "pron"`) at a 1sg step shows the step's `personRetry`; «yo quieres» stays the core's slip. Cases: `s3-buy` («quieres comprar pan
pero no tengo monedas», «quiero comprar pan pero no tienes monedas»), `r2-seek` («necesitas monedas pero no tengo», «necesito monedas pero
no tienes»).

4. `NegatedReplyTests` (twins before plain ones; no host event and the refuse pool for three negated lines at every NPC point; plain lines
never refused; the baker sells for «quiero pan», none for negated; the stall's deny). Pools 480 → 488.

Tests: with models 16,262 passed, 1 failed (per-NPC speech count, fixed, class re-run 14/14; whole run not repeated); without models on
the final HEAD 16,212 passed, 60 skipped. Build 0 warnings; format clean. Baseline moved twice (16 new, 7 moved, dialogue ids).

Not done: scripted runs, the route with screenshots. Known: «no estoy bien» still «¡Qué bien!»; «no» alone `unknown` at the open prompts
(no `deny`); «no, gracias» `thank` there; content-loop's Debug/Release golden step in a fresh worktree.
