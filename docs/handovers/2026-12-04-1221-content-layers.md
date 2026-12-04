# Handover: content in layers (the CL series), 2026-12-04

Created: 2026-12-04 12:21 UTC
Updated: 2026-12-04 12:22 UTC (CLm1 launched from `3a11fee0`)
Workstream: content in layers, the CL series (D-game-41), with core M109 to M113
Branch: `feature/content-layers`, pushed to `origin`; HEAD: this handover's commit
Worktree: `.claude/worktrees/content-layers`
Previous handover: [2026-12-02-1357-content-layers](done/2026-12-02-1357-content-layers.md) (CL01 to CL06, CL10 and CL11, all done)

## Owner decisions today (recorded in D-game-41, last paragraph)

1. The series' core milestones are renumbered M105 to M108 → M109 to M112, because PR #89 (the Z series) reached `main` with its own
   M105 to M108. Commits before today keep the old numbers.
2. `origin/main` (PRs #87 to #89: Z01 to Z08, G01 to G04) is merged in now: milestone **CLm1**, which does the renumber first.
3. After the merge, the content tool's `grammar` command gets `--layout`: core **M113** (not yet in the core plan; add its row and a CL
   row when CLm1 is recorded).
4. A **draft pull request** for `feature/content-layers` is opened, so CI checks every push. Not opened yet: open it after CLm1 is
   gated and pushed (CI on today's branch would only test the pre-merge state).

## Running work

- **CLm1** (Sonnet 5.5, medium): worktree `.claude/worktrees/clm1`, branch `CLm1-main-merge` (local only), brief
  [`.claude/briefs/clm1-main-merge.md`](../../.claude/briefs/clm1-main-merge.md). If its report is lost: inspect `git log` and
  `git status` in the worktree; relaunch with the same brief plus a note naming the commits already made.
- **Other sessions' worktrees, leave alone:** `.claude/worktrees/lessons` (`feature/lessons`), `.claude/worktrees/z09`
  (`Z09-numeros-y-pan`, Z09 in progress), `.claude/worktrees/ui-overhaul`. The main checkout has another session's uncommitted
  handover moves.

## Unfinished and blocked

- **Still blocked on the Z series:** Z09 and Z10 (and Z11 to Z14, which also edit content) are not in `main`. CL07 to CL09, CL12 to
  CL14, CL19 and CL20 rewrite or move content; the plan (section 4) holds them until Z10 is in `main`.
- **For CL12** (from CL11): speech playback reads WAVs from a folder, so a layout maps `speech/` whole; `tests/Shared/GameBundleLocator.cs`,
  `Repo.cs` and `TempBundle` read from disk; the `--content` help texts still say "bundle folder".
- **For CL08:** four tests read dialogue, prompt or answer-set files directly (CL03's entry in `docs/game/findings.md`); only 50 of 86
  prompts can drop the `ask_help, dont_know` defaults without reordering.
- **To watch:** the gate's test-time warning under shared load; one solution-wide run rejected `Vocaterra.Authoring.Tests.dll`;
  `AgentShorthand.cs`'s summary names an `npc` key the loader refuses (fix with M113 or the next core change there).

## Next steps

1. When CLm1 reports: verify, gate (`GATE_TARGET=feature/content-layers scripts/merge-gate.sh "CLm1:CLm1-main-merge"`), spot-check
   the core demo line and a host command, record, push.
2. Open the draft pull request; read CI after each push (`gh run list --branch feature/content-layers`).
3. Register M113 (core plan) and its CL row; brief it (Haiku 5.5, size S) and launch.
4. When Z10 is in `main`: merge `main` again, then CL07 and CL08, then CL09.
