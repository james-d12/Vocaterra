# CLm2 report (partial: paused by the owner, 2026-12-04)

Branch `CLm2-main-merge` (local, not pushed), worktree `.claude/worktrees/clm2`, clean. Commits: `5afbead7` (renumber M109–M113 →
M120–M124, 41 files, every hit a CL one), `816b857e` (merge `origin/main` at `11fc67d2`, PR #90; all 11 conflicts resolved, bundle
rehashed to `9fedc105…`), `0dd745a1` (5 authoring expected outputs re-recorded for main's content: graph-baker-mermaid, graph-baker-text,
lesson-en-la-panaderia, lesson-list, refs-en-la-panaderia).

- Objectives `axe-handle`, `fruit-for-mar`, `oven-wood`: main's text and sessions, then CL06's prose script (3 fields, 3,591
  characters to `content/notes/game/objectives/`; `--check` clean). No `generated_by`, no `effects/effects.json` from main.
- `speech-index.json`: main's file in camelCase keys; `prerender-speech.sh --check`: 989 lines, 1,978 files, 0 to render.
- `save-v14.json`: `stateDigest` `d7847dc8…dca6` (this branch's value; main's fixture carried `6e0a215f…`).
- Documents: both sides kept; main's M109, M110 rows before this branch's M120–M124. `ContentSchemaFuzzTests.cs`: both sides' tests;
  `KnownTolerances` merged cleanly, no oracle weakened. `negated` was already carried (CLm1); main's M109, M110 added nothing to the
  core formats. Goldens did not move.
- Checks run: renumber step: Release build clean, `test.sh fast` 16,067 passed, doc links. After the merge: `test.sh full` 16,976
  passed, 14 failed (9 save digest, 5 authoring expected; both fixed and re-run alone: pass), 9 skipped; fuzz suite 149/149 (main's
  M109, M110 seeds included); format clean; lint `--strict --level a2` 0 errors; `validate` 0 errors.
- **Not run on the final commit:** a clean `scripts/test.sh full` and `scripts/content-loop.sh --tier full` (both started and stopped
  for the pause). Not gated, not merged.
