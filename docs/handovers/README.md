# Handovers

A handover is a snapshot of a session: where the work stopped and what comes next, written so that a fresh session can resume
without the conversation. The [orchestrator](../../.claude/agents/orchestrator.md#writing-a-handover) writes or updates one at a
**session boundary, pause, or PR completion** (or whenever the owner asks) — not after every individual milestone launch or gate.

## Open or done

- **This folder IS the open index:** `ls docs/handovers/*.md` (ignoring this README) lists every open workstream, at most one file per
  workstream. No manual index table is kept here (eliminating cross-branch merge conflicts).
- **`done/` holds closed handovers.** Move a handover there (`git mv`) when a later handover replaces it or when its PR merges.
  A handover in `done/` is frozen (never edited except to fix broken links).
- **No duplication:** milestone statuses stay in the active series plan, owner decisions in the decision registers, and bugs in
  [the QA reports](../qa-reports/README.md); a handover links them rather than copying them.

## Naming

`YYYY-MM-DD-HHMM-<slug>.md`, lowercase kebab-case using the creation time in UTC (`date -u +%Y-%m-%d-%H%M`) and a short workstream slug
(for example `2026-12-05-1430-dev-velocity.md`). Append `-2`, `-3` on collision.

## Template

```markdown
# Handover: <readable name>

Created: <YYYY-MM-DDTHH:MMZ> (UTC)
Updated: <YYYY-MM-DDTHH:MMZ> (UTC)
Workstream: <task or milestone series>
Branch: <branch>; HEAD: <commit>
Worktree: <path>
Previous handover: <relative link, or none>

## Outcome
<What this session achieved and where work stopped.>

## Working tree and running work
- <Uncommitted changes, commit/push/PR state.>
- <Surviving agents, pool slots or processes; or none.>

## Completed
- <Finished work, with links to plans, commits or PRs.>

## Unfinished and blocked
- <Remaining work, dependencies, known failures and open owner decisions.>

## Verification
- <Checks actually run and their result; note any skipped checks.>

## Next steps
1. <First concrete action with enough context to resume safely.>
2. <Next action.>
```
