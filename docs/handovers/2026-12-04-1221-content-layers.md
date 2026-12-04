# Handover: content in layers (the CL series), 2026-12-04

Created: 2026-12-04 12:21 UTC
Updated: 2026-12-04 23:08 UTC (PR #90 merged by the owner; CLm2 launched)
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
- **CLm2 running** (Sonnet 5.5, medium): the second renumber (M109 to M113 → M120 to M124, the owner's block M120 to M139) and the
  merge of `origin/main` at `11fc67d2` (PR #90). Worktree `.claude/worktrees/clm2`, branch `CLm2-main-merge`, brief
  `.claude/briefs/clm2-main-merge.md`. If its report is lost: inspect `git log` in the worktree and relaunch with the brief plus a note.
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

## Next steps

1. When CLm2 reports: verify, gate, spot-check, record (with the block note in `docs/nlp/implementation-plan.md`), push; read CI.
2. Brief CL07 and CL08 (they can run together; take their briefs' form from `.claude/briefs/cl02-agent-shorthand.md` and
   `cl03-answer-defaults.md`, and the four tests named in CL03's findings for CL08), then CL09.
