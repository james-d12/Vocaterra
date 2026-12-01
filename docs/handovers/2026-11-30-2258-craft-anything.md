# Handover: craft anything (J01)

Created: 2026-11-30T22:58Z (UTC)
Updated: 2026-12-01T00:55Z (UTC), after J01's gate, record and pull request
Workstream: the J series, craft anything ([game plan section 4.19](../game/implementation-plan.md), D-game-40 in [the game's decisions](../game/decisions.md))
Branch: `feature/craft-anything` (cut from `main` at `7c5edf69`, the PR #85 merge); HEAD: see `git log`
Worktree: `.claude/worktrees/craft-anything`
Previous handover: none (a new workstream)

## Outcome
The owner asked (2026-11-30) for a "craft anything" cheat like Minecraft's creative mode with a JEI-like screen to search any item and get it.
Offered a grid docked beside the inventory or a screen of its own; the owner chose its own screen with its own key. Recorded as D-game-40 and
planned as J01 (M/L, Sonnet 5.5 at high, by the size rule).

## Working tree and running work
- No agent runs. J01 is merged (`0da6c286`), gated (14,587 passed, 23 timing, no flaky; logs `.claude/gate-logs/*-20261201-001707.log`) and
  recorded; its worktree and branch removed. Brief `.claude/briefs/j01-craft-anything.md`, report `.claude/briefs/j01-report.md`.
- A pull request `feature/craft-anything` to `main` is open (`gh pr list --head feature/craft-anything`); CI runs on it.
- Other sessions on this machine (not this workstream): `feature/building` (K13, K14), `feature/lessons` (Z series).

## Completed
- D-game-40, plan section 4.19 (J01 done), the findings entry, `docs/game/running.md` and `docs/game/architecture.md` sections.
- Verification found the give teaching words on a first pickup (against D-game-40 item 4); fixed in `39beec75` before the gate.

## Unfinished and blocked
- The owner's review and merge of the pull request. Not done: a qa pass (ui) on the screen (optional).

## Verification
- Gate as above. Spot-check: `--craft-anything-open gorro --craft-anything-hover abrigo` at 1280 x 720, 125 percent: 1 of 37 items, the pane's
  placeholder (abrigo filtered out); the agent's pictures at 1920 x 1080 and 800 x 600 (100, 150 percent, three fonts) looked at.

## Next steps
1. Read CI on the pull request (`gh run list --branch feature/craft-anything`); a failure becomes a milestone.
2. When the owner merges it, move this handover to `done/` and remove `.claude/worktrees/craft-anything`.
3. Proposals, not authorised: a JEI "used in" view (recipes an item is an ingredient of); the key in the in-game controls help.
