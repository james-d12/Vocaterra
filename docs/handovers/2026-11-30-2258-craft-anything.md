# Handover: craft anything (J01)

Created: 2026-11-30T22:58Z (UTC)
Updated: 2026-12-01T00:10Z (UTC), after J01's report and a follow-up fix asked
Workstream: the J series, craft anything ([game plan section 4.19](../game/implementation-plan.md), D-game-40 in [the game's decisions](../game/decisions.md))
Branch: `feature/craft-anything` (cut from `main` at `7c5edf69`, the PR #85 merge); HEAD: see `git log`
Worktree: `.claude/worktrees/craft-anything`
Previous handover: none (a new workstream)

## Outcome
The owner asked (2026-11-30) for a "craft anything" cheat like Minecraft's creative mode with a JEI-like screen to search any item and get it.
Offered a grid docked beside the inventory or a screen of its own; the owner chose its own screen with its own key. Recorded as D-game-40 and
planned as J01 (M/L, Sonnet 5.5 at high, by the size rule).

## Working tree and running work
- J01 reported (2 commits, `d6e115c4`, `fea6e724`; full run 14,585 passed, 0 failed; report summary below). A follow-up runs on the same agent and branch: a give must not call `LearnItem` (D-game-40 item 4). J01 was: a general-purpose agent (Sonnet 5.5, high) in `.claude/worktrees/j01` on branch `J01-craft-anything`, cut from
  `feature/craft-anything`. Brief: `.claude/briefs/j01-craft-anything.md` (main checkout). If its report is lost, inspect the worktree
  (`git -C .claude/worktrees/j01 log --oneline feature/craft-anything..`), commit any WIP there and relaunch with the brief plus "resume from
  the branch's commits".
- Other sessions on this machine (not this workstream): `feature/building` (K13, K14), `feature/lessons` (Z series).

## Completed
- D-game-40, the plan section 4.19 with the J01 row, the brief, this handover.

- J01's report (kept in this session; key facts): setting `CraftAnything` (`craftAnythingCheat`), key G, `VoxelCommandKind.Give`, screen in `Items/Creative/` and `UI/Creative/`, flags `--craft-anything-open [query]` and `--craft-anything-hover <item>`, Shift+G types a g; screenshots in the session scratchpad `j01/`.

## Unfinished and blocked
- J01 itself; then its gate, the record, a pull request to `main`.

## Verification
- None yet (no code merged).

## Next steps
1. When J01 reports: verify the branch (diff stat, no `content/game-v1`, no plan or decision edits), then
   `GATE_TARGET=feature/craft-anything scripts/merge-gate.sh "J01:J01-craft-anything"` from `.claude/worktrees/craft-anything`.
2. Spot-check the screen in the game (its flag and screenshots), record the row, findings and shared notes, push, open a pull request.
3. Optional: a `qa` pass (ui) on the screen.
