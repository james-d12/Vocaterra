# Handover: content in layers (the CL series)

Created: 2026-12-02 13:57 UTC. Updated: 2026-12-02 14:15 UTC.
- **The owner's answers:** two of the plan's section 5 questions are answered (`villager` renamed `mayor`; NPC names per course).
- **Recommendations:** two are recommended and await the owner's yes (`PHRASES.md` generated; the speech out of the hash).
- **Nothing is running.**

## Where things stand

- **Branch:** `feature/content-layers`, cut from `main` at `f2e4ad8a`, in the worktree `.claude/worktrees/content-layers`, pushed to
  `origin`.
  - **Its commits:** they register the series and record the owner's answers, and hold documents only.
  - **Pull request:** none opened. Open one when the owner asks, or when the first milestone lands.
- **Where the series is written up:**
  - the plan: [content-layers plan](../game/content-layers-plan.md);
  - the review behind it: [content structure report](../research/2026-12-02-content-structure.md);
  - the decision: [D-game-41](../game/decisions.md);
  - the statuses: [the game plan](../game/implementation-plan.md) section 4.20, and the core rows M105 to M108 in
    [the core plan](../nlp/implementation-plan.md) section 5 (M27b and M27c are marked superseded);
  - the rows "Content layers" and "Game CL" in [open items](../open-items.md).
- **The owner's answers (2026-12-02):**
  - the layout by layer (`game/`, `languages/<l2>/`, `locales/<l1>/`, with one folder per NPC and per lesson);
  - an authoring CLI first, and the Studio after;
  - pluggable only, proved with a toy course and a pseudo-locale, German a later decision;
  - write up and register, with no content or code changes until the owner picks a milestone.
- **Later the same day, the plan's section 5:**
  - `villager` is renamed `mayor` (the owner wrote "major"; the NPC's label is «Alcalde»), in CL09 with the naming convention;
  - NPC names and labels are set per course (CL14);
  - for `PHRASES.md` and the generated speech, the owner asked for a recommendation. Both are written in the plan's sections 5.1 and
    5.2, and await the owner's yes.

## Done

- **CL00:**
  - the review and the plan written;
  - D-game-41 recorded;
  - the CL rows and M105 to M108 registered;
  - status notes on the 2026-11-04 Studio and German reports;
  - C10 marked as replaced by CL05 and CL17;
  - the index rows;
  - the stale "PR #51 open" rows corrected (it was closed unmerged on 2026-11-30).

## Checks run

- `MarkdownLinkTests`, through `scripts/limited.sh`.
- `git diff --check`.

## Next steps

1. **Wait for the owner** to pick the first milestone. Recommended, in parallel:
   - CL01 (Haiku 5.5);
   - CL02/M105 (Sonnet 5.5, high);
   - CL05 once CL01 is in.

   All Phase A milestones (CL01 to CL06), and CL10 after CL03, move no content and can run beside `feature/lessons`.
2. **Before any rewrite** (CL07 to CL09, CL12 to CL14), check that the Z series (Z07 to Z10 on `feature/lessons`) is merged into
   `main`. Then bring `feature/content-layers` up to date with `main`.
3. **Do CL09 before the owner starts marking the speech checklist.** Today 0 of 1,758 files are marked.
4. **The two recommendations of the plan's section 5.** When the owner says yes:
   - **The sheet:** move its part out of CL06 into Phase B.
   - **The speech:** register the milestone that takes the speech out of the hash after CL12, and reduce M107 to the optional effects
     file.
   - **The record:** amend D-game-41, and D-game-10 for the sheet.
5. **Recheck ids before taking them.** The CL ids, D-game-41 and M105 to M108 were free on every branch on 2026-12-02; M102 to M104 are
   on `feature/lessons`.

## Other sessions' worktrees (not this workstream; leave them)

- `.claude/worktrees/lessons` is `feature/lessons`.
- `.claude/worktrees/z08` is `Z08-el-pueblo`.
- `.claude/worktrees/ui-overhaul` is `feature/ui-overhaul`.
- The main checkout (`main`) has uncommitted handover moves from another session.
