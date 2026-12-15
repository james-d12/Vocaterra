# Handover: fuzz soak findings

Created: 2026-12-15T21:30Z (UTC)
Updated: 2026-12-15T23:50Z (UTC)
Workstream: the failures of the nightly fuzz soak and the soak's own fixes (core M150 to M153; M150 to M159 reserved)
Branch: `feature/fuzz-soak-findings` (from `main` `6a0fee99`)
Worktree: `.claude/worktrees/fuzz-soak-findings`
Previous handover: none

## Outcome
The owner (2026-12-15) asked for an analysis of every run of `.github/workflows/fuzz-soak.yml`, then: "ok go ahead with the fixes and
the pipeline changes on a new branch". All seven runs (2026-12-08 to 2026-12-14) failed: 10 failures, 6 distinct bugs. Five are
milestones M151 to M153; the sixth (O14 seed `82JV07Y4rw84`, 2026-12-08, on `b33dd3a3`) ran before M117's O14 fix (`41fbbbcb`) reached
`main`, and is replayed here to confirm. M150 fixes the soak itself. Rows: `docs/nlp/implementation-plan.md` §5.

| Run | Date | Commit | Depth | Passes | Failures |
|---|---|---|---|---|---|
| 48064201139 | 2026-12-08 (dispatch) | `b33dd3a3` | deep | 1 | O3 `9bsqxl_sAPE4`, O4 `64w1kOJzrut1`, O9 `7eW3Enyr2cc8`, O14 `82JV07Y4rw84` |
| 48328810212 | 2026-12-09 | `6a0fee99` | soak | 1 | O3 `aAu-OotmHrma` (names) |
| 48597773302 | 2026-12-10 | `6a0fee99` | soak | 1 | O4 `67hnmEYmuQV5` (podo) |
| 48844121339 | 2026-12-11 | `6a0fee99` | soak | 2 | O3 `9Qg5-IjKvq66` (names) |
| 49000320022 | 2026-12-12 | `6a0fee99` | soak | 1 | O3 `0l5PeV81S6h6` (names) |
| 49130964875 | 2026-12-13 | `6a0fee99` | soak | 4 | O3 `6aeBpu318Jk3` (names) |
| 49347255838 | 2026-12-14 | `6a0fee99` | soak | 2 | O3 `525DSFTpB1c4` (names) |

Also seen, not ours to fix: GitHub created the 02:17 UTC scheduled runs 12 to 16 hours late (14:50 to 18:09 UTC).

## Working tree and running work
- All five milestones merged into `feature/fuzz-soak-findings` (merges `a713b46d` M150, `52057846` M151 + M154, `4fb81fd3` M152,
  `30111cfb` M153) and recorded; pool slots 2 to 5 released, milestone branches deleted. No agent runs.
- The owner (2026-12-15): "open the PR once the gate passes": the PR to `main` is open (see `gh pr list --head feature/fuzz-soak-findings`).

## Completed
- M150 to M154: rows in `docs/nlp/implementation-plan.md` §5 (and M29d closed by M151), entry in `docs/nlp/findings.md`, M154's
  `IAnalysisRules` member in `docs/nlp/api.md` and ADR 0009.

## Unfinished and blocked
- Nothing blocked. Not done: an issue opened by the soak on failure (proposed to the owner, not asked for).

## Verification
- Gate `--pr` on the merged tree (log `.claude/gate-logs/*-20261215-222721.log`): 17,446 passed, timing 24, fuzz 160, no flaky, format,
  content and licence scans clean.
- CLI on the merged tree: «soy Moro» and «Me llamo Neva» `ask_name` clean; «te vemos» at `fisher.order_offer` clean; «me vemos» names
  `vocab.wrong`; «yo podo ir» `conj.irregular`; the demo «yo quiere dos espada» exactly `conj.person` + `noun.number`.
- O14 seed `82JV07Y4rw84` replayed at `--depth deep` on `6a0fee99`: passes (M117's fix).
- The owner: "pull from main and resolve any conflicts": `origin/main` (PR #106 diary, PR #107 nlp-correctness) merged (conflict: the core
  plan §5, both sides' rows kept), gated `--pr`: 17,780 passed, timing 24, fuzz 170, no flaky; the CLI spot-check unchanged.

## Next steps
1. Check the PR's CI (`gh run list --branch feature/fuzz-soak-findings`).
2. After the PR merges: a dispatch of the soak (`gh workflow run fuzz-soak.yml`) to see the summary and `--keep-going` live.
