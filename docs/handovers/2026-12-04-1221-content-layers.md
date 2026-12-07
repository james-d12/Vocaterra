# Handover: content in layers (the CL series), 2026-12-04

Created: 2026-12-04 12:21 UTC
Updated: 2026-12-07 13:55 UTC (CL08 merged; M125 done, merging feature/content-layers into its branch; then CL07 + M125 gated)
Workstream: content in layers, the CL series (D-game-41), with core M120 to M124 (block M120 to M139)
Branch: `feature/content-layers`, pushed to `origin`; HEAD: this handover's commit
Worktree: `.claude/worktrees/content-layers`
Previous handover: [2026-12-02-1357-content-layers](done/2026-12-02-1357-content-layers.md) (CL01 to CL06, CL10 and CL11, all done)

## Owner decisions today (recorded in D-game-41, last paragraph)

1. The series' core milestones are renumbered M105 to M108 → M109 to M112, because PR #89 (the Z series) reached `main` with its own
   M105 to M108. Commits before today keep the old numbers.
2. `origin/main` (PRs #87 to #89: Z01 to Z08, G01 to G04) is merged in now: milestone **CLm1**, which does the renumber first.
3. After the merge, the content tool's `grammar` command gets `--layout`: core M113, now **M124**, the game's **CL21** (done).
4. A **draft pull request** for `feature/content-layers` is opened, so CI checks every push: opened after CLm1 (see "Running work").

## Running work

- **CLm1 is done:** gated and merged at `371b74fd` (16,830 passed, timing 24, no flaky), recorded in the plans and
  `docs/game/findings.md`; its worktree and branch are removed. The content hash is `dd996bc1…`.
- **CLm1b and CL21 / M124 are done:** gated and merged at `392543d5` and `dcd371a0` (16,833 passed), recorded; worktrees and
  branches removed. **No agent or gate of this workstream is running.**
- **CLm2 is done:** gated and merged at `ce5aeafc` (16,990 passed, timing 24, no flaky), recorded; worktree and branch removed. The
  branch now has `main` up to PR #90 (`11fc67d2`) and the M120 to M124 numbering; content hash `9fedc105…`.
- **CLm3 is done (2026-12-07):** `origin/main` at `d574523d` (PRs #93 to #95) merged; merge `a81da2a9`, gated with main's gate
  `--pr` (17,119 passed, fuzz 149/149, 1 flaky timing test), recorded; worktree and branch removed. Content hash `7cccc40b…`. The
  branch now carries main's process: briefs gitignored, `merge-gate.sh --scope/--pr`, `scripts/worktree-pool.sh`, the handover kept at
  session boundaries.
- **Running (2026-12-07 12:25 UTC):**
  - **CL07** (agents to behaviour modules, `content migrate agents`): Sonnet 5.5 medium, worktree `.claude/worktrees/cl07`, branch
    `CL07-migrate-agents`, brief `.claude/briefs/cl07-migrate-agents.md` (in this worktree, gitignored).
    CL07 reported (2026-12-07 12:40): built and committed (`9387c999`, report saved in `.claude/briefs/cl07-report.md`), but 23 core
    tests and 2 fuzz tests edit agents as long-form JSON. Not gated; waits for M125.
  - **M125** (core, tests only: those tests reach agents through the loader or `AgentShorthand`): Sonnet 5.5 medium, worktree
    `.claude/worktrees/m125`, branch `M125-agent-test-edits` cut from `CL07-migrate-agents`, brief
    `.claude/briefs/m125-agent-test-edits.md`. Gate CL07 and M125 in one call (`"CL07:CL07-migrate-agents" "M125:M125-agent-test-edits"`).
  - **CL08 is done:** merge `ffd28d69` (17,151 passed), recorded; worktree removed.
  - M125 reported (tests only, `TempBundle.ExpandAgents`; fast, fuzz-core and the whole fuzz suite pass; report saved in
    `.claude/briefs/m125-report.md`) and was sent back to merge `feature/content-layers` (CL08) into its branch: conflicts in
    `AuthoringCli.cs`, `scripts/content.sh`, `manifest.json`; plus three runs of `ContentSchemaFuzzTests` for the OOM flake. Then gate
    `"M125:M125-agent-test-edits"` alone (its branch holds CL07) and record CL07 and M125 both.
  - Each saves its report as `.claude/briefs/<id>-report.md` in its own worktree. If a report is lost: inspect the worktree, commit
    any work as a WIP snapshot, relaunch with the same brief saying what is done. Gate each with `--scope auto` (the second to merge
    resolves `manifest.json` by rehash and the CLI's one dispatch line).
- **Pull request:** a draft for `feature/content-layers` into `main` (see `gh pr list --head feature/content-layers`); PR #91. Its first CI run
  (47340229366) failed only in the fuzz suite (2 of 145), fixed by CLm1b; CI run 47394589866 after them was green.
- **Other sessions' worktrees, leave alone:** `.claude/worktrees/lessons` (`feature/lessons`), `.claude/worktrees/z09`
  (`Z09-numeros-y-pan`, Z09 in progress), `.claude/worktrees/ui-overhaul`. The main checkout has another session's uncommitted
  handover moves.

## Unfinished and blocked

- **Unblocked since CLm3:** Z10 and Z11 are in `main`, so CL07 to CL09, CL12 to CL14, CL19 and CL20 (which rewrite or move content)
  may start. Z12 runs in another session (`.claude/worktrees/slot-1`) and needs a CLm4 merge when it reaches `main`; CL07 and CL08 are
  re-runnable migrations, re-run at that merge.
- **For CL12** (from CL11; `grammar --layout` is done, CL21): speech playback reads WAVs from a folder, so a layout maps `speech/` whole; `tests/Shared/GameBundleLocator.cs`,
  `Repo.cs` and `TempBundle` read from disk; the `--content` help texts still say "bundle folder".
- **For CL08:** four tests read dialogue, prompt or answer-set files directly (CL03's entry in `docs/game/findings.md`); only 50 of 86
  prompts can drop the `ask_help, dont_know` defaults without reordering.
- **To watch:** the gate's test-time warning under shared load; one solution-wide run rejected `Vocaterra.Authoring.Tests.dll`;
  `AgentShorthand.cs`'s summary names an `npc` key the loader refuses (fix with M113 or the next core change there).

## Owner, later on 2026-12-04

- Z10 is done on `feature/lessons` (PR #90, draft, CI green) but not in `main`. The owner will merge PR #90 and say so; then merge
  `main` into this branch (no direct merge of `feature/lessons`).
- The rewrites start after Z10 even though Z11 to Z14 keep editing content: CL07 and CL08 are re-runnable migrations, re-run at each
  later merge.
- CL21 / M113 launched now.

## Owner, evening of 2026-12-04

- PR #90 is merged into `main` (`11fc67d2`: Z09, Z10, Z11's lessons and core M109, M110).
- `main`'s M109 and M110 clashed with the series again: the series moves to M120 to M124 and keeps M120 to M139 (D-game-41, last
  paragraph). Add a note of the block to the core plan when recording CLm2, so other series see it.

## Owner, late on 2026-12-04 and 2026-12-05

- 2026-12-04: paused ("Lessons 8 and 9 from the lesson branch will be the final changes for now").
- 2026-12-05: "can you resume the content work?" CLm2 gated and merged. The lessons series is paused after Z11 (lessons 8 and 9);
  **its PR #93 is open, CI green, waiting for the owner's merge.** That is all the content rewrites wait for. PR #94 (dev-velocity,
  69 files) is open too and may conflict with whichever lands second.

## Next steps

1. Read CI on PR #91 (run 47819137570 for CLm3's push).
2. Verify, gate, spot-check and record CL07 and CL08 as they report; then brief CL09 (shared small talk, one naming convention,
   `villager` → `mayor`; plan 4.3; the naming convention is agreed with the owner).
4. For the owner: the greeting-before-a-request finding (`docs/nlp/findings.md`, 2026-12-07) is unplanned.
3. Read CI on PR #91 after each push.
