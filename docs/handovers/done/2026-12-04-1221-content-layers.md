# Handover: content in layers (the CL series), 2026-12-04

Created: 2026-12-04 12:21 UTC
Updated: 2026-12-08 14:50 UTC (closed: PR #91 merged into `main` at `f29f036f`)
Workstream: content in layers, the CL series (D-game-41), with core M120 to M124 (block M120 to M139)
Branch: `feature/content-layers`, pushed to `origin`; HEAD: this handover's commit
Worktree: `.claude/worktrees/content-layers`
Previous handover: [2026-12-02-1357-content-layers](done/2026-12-02-1357-content-layers.md) (CL01 to CL06, CL10 and CL11, all done)

**Closed 2026-12-08:** the owner merged PR #91 (`f29f036f`). The parked rows (CL12 to CL18, CL22), the standalone CL19 and CL20, and the
two `LayoutSource` bugs to fix before the layout seam is used are in the series plan; the unplanned findings (two-intent lines, `docs/nlp/`
examples with old prompt ids) in the findings logs and `docs/open-items.md`. No agent, gate or milestone worktree is left.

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
- **CL08 is done:** merge `ffd28d69` (17,151 passed). It broke `ContentSchemaFuzzTests` (CI runs 47828301913, 47832410094 failed),
  fixed in M125.
- **CL07 and core M125 are done:** merge `f525ce88` (17,178 passed; the `--pr` run before a last test fix had fuzz 149/149). Content hash
  `622177d1…`. Recorded in the series plan, the core plan and both findings logs; worktrees and branches removed. Briefs and reports in
  `.claude/briefs/` (cl07-, cl08-, m125-). CI green again (run 47842495409).
- **CL09 is done:** merge `d16bb83d` (gated `--pr`: 17,191 passed, fuzz 149; the gate's FAIL was only its pre-merge lint flag, the
  merged `gate-check` is clean). `CLAUDE.md`, `running.md`, `architecture.md` updated from its report. Content hash `6f052bb6…`.
- **Owner, 2026-12-07 (D-game-41):** names `<owner>.<name>`; an outside review taken in (per-course layout via CL22, CL20 before CL12,
  the game layer's language listed for CL13/CL14, brief notes); Spanish only (no toy course); CL17's string formats deferred; PR #91
  leaves draft after CL09 and CLm4, the rest on a new branch.
- **CLm4 is done:** merge `32ba368c` (gated `--pr`: 17,282 passed, fuzz 150); content hash `b655f730…`; no conflict with `main` at
  `0ecd58ac`. **No agent or gate of this workstream is running.**
- **Owner, 2026-12-07 evening (D-game-41 last paragraph):** the series is doing too much. Authoring tooling removed whole (CL23); the
  core's `Convert()` and `anyState` out (M126, after CL23); layout seam kept, frozen; CL12 to CL18 and CL22 parked; CL19, CL20 standalone;
  #91 lands as one PR after the trim, with a review guide. **PR #91 is back in draft** until then. Lesson 11 (Z13/Z14, old names,
  `agentId: villager`) is converted by hand when it meets this work.
- **CL23 is done:** merge `da6f7eca` (gated `--pr`: 17,234 passed, fuzz 150; hash unchanged `b655f730…`); recorded.
- **M126 is done:** merge `ddefed4f` (17,198 passed; timing re-run 24/24 after a load failure); recorded. **No agent or gate of this
  workstream is running.**
- **PR #91 conflicts with `main`:** PR #99 (Z13, lesson 11 in the old names; core M112, which changed `ContentLoader` and
  `ContentManifest`) reached `main` at `a7665ff9`, so CI no longer runs on #91. Description rewritten and a review guide posted
  (comment 7493454073); still draft.
- **CLm5 is done:** merge `7cddb447` (gated `--pr`: 17,294 passed, fuzz 150); content hash `9e8cb938…`; no conflict with `main` at
  `a7665ff9`. **No agent or gate of this workstream is running.**
- **CLm6, M127, CL24 are done (2026-12-08):** batched gate `--pr` (merges `52a7407a`, `90faa081`, `4399bb68`): 17,364 passed, fuzz 150;
  content hash `6e36e67c…`; recorded. PR #91's second review approves once CLm6 is in and CI is green. **No agent or gate of this
  workstream is running.** (The lesson 13 review pasted the same day was for PR #100, the lessons session's.)
- **CI on #91 failed (run 47942413302, the handover-only push `f4301dc1`):** the content fuzz drew a removal of
  `agents/baker.json /states/0/fallback/to`, optional in the core, not in `KnownTolerances`; random per run, so earlier runs passed by luck.
  **#91 is back in draft.** **M128 is done** (merge `2c8ff3e9`, 17,364 passed, fuzz 151; 5 rows; a 20,000-run clean). Nothing running.
- **#91's third review (2026-12-08, an outside AI review pasted by the owner):** five findings, the three that can happen now verified by
  reading the code: (1) `AgentShorthand.NormalizeActions` fills in `variantPoolId` even under an explicit `variantPools`, so a long-form
  agent can be refused or its draws shift; (2) `SpeechLines.BaseSpeaker`'s `First` throws when two agents without an NPC entry share a
  pool; (3) the gate, `content.sh` and CI call `host-pools.sh` without the bundle, and it turns a missing file into an empty list. (4) and
  (5), `LayoutSource` symlink loops and repeated trailing slashes, are unreachable without a layout file: recorded in the series plan's
  status section for when the seam is used. **#91 is back in draft.**
- **M129 and CL25 are done:** gated `--pr` together (merges `362e4fee`, `efd9b031`): 17,372 passed, fuzz 151; one timing test failed under
  load and passed alone (24/24); content hash unchanged `6e36e67c…`; recorded; worktrees and branches removed. **Nothing running.**
- **PR #91 conflicts with `main` (2026-12-08):** PRs #100 (lessons, Z14 to Z16, core M113 to M117, all in the old names) and #101 (fuzz
  soak workflow) reached `main` at `b33dd3a3`; a trial merge conflicts in 117 files. Owner: "ok merge from main, we have conflicts".
  **CLm7 is done:** merge `749af8da` (gated `--pr`: 17,410 passed, timing 24, fuzz 151); content hash `bc481e46…`; recorded; worktree and
  branch removed. It first dropped main's `a6bcebc2` silently (re-applied; see its findings entry). **Nothing running.**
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

1. #91 is ready (CI run 48075121517 green on both attempts, `2b6186c1`; description updated). Wait for the owner's merge; merge `main`
   again (CLm8) only if #91 conflicts or the owner asks; after any hand-resolved merge, check no `main` commit was dropped.
2. Lessons content reaching `main` after #91 in the old names is converted by hand at the next merge (or by the lessons session once #91
   is in `main`).
3. For the owner: the two-intent finding (`docs/nlp/findings.md`, 2026-12-07) is unplanned; `docs/nlp/` examples still name old prompt
   ids (a small core-docs task).
