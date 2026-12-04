# Handover: content in layers (the CL series), 2026-12-04

Created: 2026-12-04 12:21 UTC
Updated: 2026-12-04 17:33 UTC (CLm1b and CL21 running; waiting for the owner to merge PR #90)
Workstream: content in layers, the CL series (D-game-41), with core M109 to M113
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
- **Agents running** (Haiku 5.5, both from `10136d9d`; if a report is lost, inspect the worktree's `git log` and relaunch with the
  same brief plus a note of the commits made):
  - **CLm1b**, the fix for CI's fuzz failure (run 47340229366: the harness's `fuzz_plain` action gets an undefined pool by CL03's
    default): worktree `.claude/worktrees/clm1b`, branch `CLm1b-fuzz-plain`, brief `.claude/briefs/clm1b-fuzz-plain.md`.
  - **CL21 / M113**, `grammar --layout`: worktree `.claude/worktrees/cl21`, branch `CL21-grammar-layout`, brief
    `.claude/briefs/cl21-grammar-layout.md`.
- **Pull request:** a draft for `feature/content-layers` into `main` (see `gh pr list --head feature/content-layers`); PR #91. Its first CI run
  (47340229366) failed only in the fuzz suite (2 of 145): CLm1b fixes it.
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

## Owner, later on 2026-12-04

- Z10 is done on `feature/lessons` (PR #90, draft, CI green) but not in `main`. The owner will merge PR #90 and say so; then merge
  `main` into this branch (no direct merge of `feature/lessons`).
- The rewrites start after Z10 even though Z11 to Z14 keep editing content: CL07 and CL08 are re-runnable migrations, re-run at each
  later merge.
- CL21 / M113 launched now.

## Next steps

1. Gate CLm1b and CL21 as they report (one at a time, `GATE_TARGET=feature/content-layers scripts/merge-gate.sh "<id>:<branch>"`),
   spot-check, record, push; read CI on PR #91.
2. When the owner says PR #90 is merged: merge `main` in (a CLm2 milestone like CLm1), then CL07 and CL08 (they can run together),
   then CL09.
