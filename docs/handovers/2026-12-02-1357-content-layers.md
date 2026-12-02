# Handover: content in layers (the CL series)

Created: 2026-12-02 13:57 UTC. Updated: 2026-12-02 17:04 UTC, after launching CL03, CL05 and CL06 (the owner: "Continue next").
- **Running**, each cut from `feature/content-layers` at `6261d7a1`, briefs in `.claude/briefs/`:
  - CL03 (M106), the dialogue, answer and prompt defaults: Sonnet 5.5 at medium, branch `CL03-answer-defaults`, worktree
    `.claude/worktrees/cl03`;
  - CL05, the authoring library and read-only CLI: Sonnet 5.5 at medium, branch `CL05-authoring-cli`, worktree `.claude/worktrees/cl05`;
  - CL06 (with M107), housekeeping: Haiku 5.5, branch `CL06-housekeeping`, worktree `.claude/worktrees/cl06`.
- **When each reports:** verify it, then `GATE_TARGET=feature/content-layers scripts/merge-gate.sh "CL0n:<branch>"` from the
  `feature/content-layers` checkout, one gate at a time. CL06 edits the bundle (rehash), so a later gate re-runs the content loop.
- **After CL03:** CL04 (the core's JSON schemas, so they include CL03's defaults) and CL10 (M108).
- **Done:** CL01 (merge `8baac6ec`) and CL02 / M105 (merge `60aa1a10`).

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
  - `PHRASES.md` is generated from the data (CL19), and the recordings leave the bundle's hash (CL20). This was the owner's yes to
    both recommendations: "yes to both, add them to the milestones".
  - As a result, M107 keeps only the optional effects file, and CL06 shrinks to size S.

## Done

- **CL00:**
  - the review and the plan written;
  - D-game-41 recorded;
  - the CL rows and M105 to M108 registered;
  - status notes on the 2026-11-04 Studio and German reports;
  - C10 marked as replaced by CL05 and CL17;
  - the index rows;
  - the stale "PR #51 open" rows corrected (it was closed unmerged on 2026-11-30).
- **The owner's answers recorded:**
  - D-game-41's later part;
  - CL19 and CL20 registered, and CL15 now waits for CL20;
  - M107 reduced;
  - D-game-10 marked to be amended by CL19.

- **CL01 and CL02 (2026-12-02):** the content locator (merge `8baac6ec`) and the agent shorthand, core M105 (merge `60aa1a10`).
  Gates: 15,318 and 15,385 passed, timing 24, no flaky. CL02's first gate was killed at the shared memory cap while another
  session's tests ran, and passed on the re-run. Findings in `docs/game/findings.md` and `docs/nlp/findings.md`.

## Checks run

- `MarkdownLinkTests`, through `scripts/limited.sh`.
- `git diff --check`.

## Next steps

1. **Gate CL03, CL05 and CL06** as they report (see the top), then launch CL04 and CL10.

   All Phase A milestones (CL01 to CL06), and CL10 after CL03, move no content and can run beside `feature/lessons`.
2. **Before any rewrite** (CL07 to CL09, CL12 to CL14), check that the Z series (Z07 to Z10 on `feature/lessons`) is merged into
   `main`. Then bring `feature/content-layers` up to date with `main`.
3. **Do CL09 before the owner starts marking the speech checklist.** Today 0 of 1,758 files are marked.
4. **CL19 and CL20 wait for the Z series.**
   - **CL19** also needs CL05, the CLI. When it lands, D-game-10, `CLAUDE.md` and `content/README.md` change, because
     `PHRASES.md` stops being the source of truth.
   - **CL20** comes after CL12, and CL15 waits for it.
5. **Recheck ids before taking them.** The CL ids, D-game-41 and M105 to M108 were free on every branch on 2026-12-02; M102 to M104 are
   on `feature/lessons`.

## Other sessions' worktrees (not this workstream; leave them)

- `.claude/worktrees/lessons` is `feature/lessons`.
- `.claude/worktrees/z08` is `Z08-el-pueblo`.
- `.claude/worktrees/ui-overhaul` is `feature/ui-overhaul`.
- The main checkout (`main`) has uncommitted handover moves from another session.
