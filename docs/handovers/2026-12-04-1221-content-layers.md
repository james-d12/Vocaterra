# Handover: content in layers (the CL series), 2026-12-04

Created: 2026-12-04 12:21 UTC
Updated: 2026-12-04 23:39 UTC, **paused by the owner** ("I will need this work to be put on pause. Lessons 8 and 9 from the lesson branch will be the final changes for now")
Workstream: content in layers, the CL series (D-game-41), with core M120 to M124 (block M120 to M139)
Branch: `feature/content-layers`, pushed to `origin`; HEAD: this handover's commit
Worktree: `.claude/worktrees/content-layers`
Previous handover: [2026-12-02-1357-content-layers](done/2026-12-02-1357-content-layers.md) (CL01 to CL06, CL10 and CL11, all done)

## Owner decisions today (recorded in D-game-41, last paragraph)

1. The series' core milestones are renumbered M105 to M108 → M109 to M112, because PR #89 (the Z series) reached `main` with its own
   M105 to M108. Commits before today keep the old numbers.
2. `origin/main` (PRs #87 to #89: Z01 to Z08, G01 to G04) is merged in now: milestone **CLm1**, which does the renumber first.
3. After the merge, the content tool's `grammar` command gets `--layout`: core **M113**, the game's **CL21** (both registered, planned).
4. A **draft pull request** for `feature/content-layers` is opened, so CI checks every push: opened after CLm1 (see "Running work").

## Running work

- **CLm1 is done:** gated and merged at `371b74fd` (16,830 passed, timing 24, no flaky), recorded in the plans and
  `docs/game/findings.md`; its worktree and branch are removed. The content hash is `dd996bc1…`.
- **CLm1b and CL21 / M113 are done:** gated and merged at `392543d5` and `dcd371a0` (16,833 passed), recorded; worktrees and
  branches removed. **No agent or gate of this workstream is running.**
- **CLm2 paused, not gated:** worktree `.claude/worktrees/clm2` (keep it), local branch `CLm2-main-merge` (not pushed: milestone
  branches stay local), clean, three commits: `5afbead7` the second renumber (M109 to M113 → M120 to M124), `816b857e` the merge of
  `origin/main` at `11fc67d2` (PR #90; all conflicts resolved; content hash `9fedc105…`), `0dd745a1` five authoring expected outputs.
  Report: [`.claude/briefs/clm2-report-partial.md`](../../.claude/briefs/clm2-report-partial.md). Its fuzz suite passed 149/149; a
  clean `scripts/test.sh full` and `scripts/content-loop.sh --tier full` on the final commit have **not** run. No agent is running.
- **`feature/content-layers` itself** holds everything up to CL21 and CLm1b, gated; it does not yet have PR #90's content or the
  M120 numbering (both are on `CLm2-main-merge`). The D-game-41 paragraph on the M120 to M139 block is on `feature/content-layers`.
- **Pull request:** a draft for `feature/content-layers` into `main` (see `gh pr list --head feature/content-layers`); PR #91. Its first CI run
  (47340229366) failed only in the fuzz suite (2 of 145), fixed by CLm1b; CI run 47394589866 after them was green.
- **Other sessions' worktrees, leave alone:** `.claude/worktrees/lessons` (`feature/lessons`), `.claude/worktrees/z09`
  (`Z09-numeros-y-pan`, Z09 in progress), `.claude/worktrees/ui-overhaul`. The main checkout has another session's uncommitted
  handover moves.

## Unfinished and blocked

- **Still blocked on the Z series:** Z09 and Z10 (and Z11 to Z14, which also edit content) are not in `main`. CL07 to CL09, CL12 to
  CL14, CL19 and CL20 rewrite or move content; the plan (section 4) holds them until Z10 is in `main`.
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

## Owner, late on 2026-12-04: the pause

The owner paused the CL work: "Lessons 8 and 9 from the lesson branch will be the final changes for now". Read it as: the lessons
branch finishes lessons 8 and 9 (Z11) and reaches `main`, then the content work resumes; confirm with the owner before resuming.

## Next steps (when the owner resumes)

1. Check that `.claude/worktrees/clm2` is clean on `CLm2-main-merge` at `0dd745a1`. If `main` has moved (lessons 8 and 9, Z11),
   merge `origin/main` into `CLm2-main-merge` first (an agent with CLm2's brief and this report), with any new M ids from other series
   outside M120 to M139.
2. Run `scripts/content-loop.sh --tier full` there (one agent or the gate), then gate `CLm2:CLm2-main-merge`, spot-check, record
   (add a note of the M120 to M139 block to `docs/nlp/implementation-plan.md`), push, read CI on PR #91.
3. Brief CL07 and CL08 (together), then CL09 (owner, 2026-12-04: start after Z10 even though later lessons still edit content; the
   migrations are re-run at each merge).
