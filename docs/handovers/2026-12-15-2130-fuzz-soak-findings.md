# Handover: fuzz soak findings

Created: 2026-12-15T21:30Z (UTC)
Updated: 2026-12-15T22:20Z (UTC)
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
- Running (launched 2026-12-15 21:40Z), each on a local branch from `cd93826b`; briefs `.claude/briefs/m15x-*.md`, reports
  `.claude/briefs/m15x-report.md`:
  - M150 (Haiku 5.5): `slot-2`, branch `M150-soak-pipeline`, brief `m150-soak-pipeline.md`.
  - M151 (Sonnet 5.5, medium): `slot-3`, branch `M151-name-slot-verb`, brief `m151-name-slot-verb.md`.
  - M152 (Sonnet 5.5, medium): `slot-4`, branch `M152-grammar-findings`, brief `m152-grammar-findings.md`.
  - M153 (Sonnet 5.5, medium): `slot-5` (pool run with `VOCATERRA_WORKTREE_SLOTS=5`), branch `M153-hiatus-vowel`, brief `m153-hiatus-vowel.md`.
- Reported and verified: M150 (HEAD `8512e856`), M151 (HEAD `b37b0d4e`), M153 (HEAD `a2924c3a`); reports `.claude/briefs/m15x-report.md`.
  M151's agent was resumed for M154 («te vemos», seed `djv7NcK9Yke1`) on its own branch; M152's agent was sent M151's second new seed
  `bdh2bD_Aaao1` («no fueron comida», the family of its item 3). Gate all four branches together when M152 and M154 report.
- O14 seed `82JV07Y4rw84` replayed at `--depth deep` on `6a0fee99`: passes (M117's fix); no milestone.
- The owner (2026-12-15): "open the PR once the gate passes".
- If a report is lost: inspect the branch against its brief and relaunch in the same slot.

## Unfinished and blocked
- M150 to M153 running. Gate them (batched) with `--pr`, record, push, open one PR to `main`.

## Verification
- Seed `525DSFTpB1c4` replayed locally on `6a0fee99` with `--filter`: fails again («soy Moro»), 42 s.

## Next steps
1. On each report: verify the branch against its brief, gate, record the row and a `docs/nlp/findings.md` entry, release the slot.
2. After all four: `GATE_TARGET=feature/fuzz-soak-findings scripts/merge-gate.sh --pr …`, push, open the PR.
3. After the PR merges: a dispatch of the soak (`gh workflow run fuzz-soak.yml`) to see the summary and `--keep-going` live.
