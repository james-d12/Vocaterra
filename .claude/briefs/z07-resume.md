# Z07 resume: finish lesson 4, «En la tienda» (2026-12-02)

You are finishing Z07 for the Vocaterra repository. An earlier agent built most of it and was stopped before its full run and report.
Work in the existing worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z07`, on its branch `Z07-en-la-tienda` (clean, HEAD
`4c1e8b0a`). Commit with the prefix `Z07: `. Do not push your branch; never push or merge `feature/lessons` or `main`. When you finish,
leave the worktree on your branch, clean.

## Read first

1. `/home/james/Dev/Vocaterra/.claude/worktrees/lessons/.claude/briefs/z07-en-la-tienda.md`: the full brief. Its scope, rules,
   resource limits (every heavy command through `scripts/limited.sh`, builds `-m:4`, tests `-m:2`; `scripts/content-loop.sh` directly),
   checks and report format all still hold.
2. `/home/james/Dev/Vocaterra/.claude/worktrees/lessons/.claude/briefs/z07-status.md`: what is built (commit by commit), the lesson's
   16 steps as built, and what is left. The last commit, `4c1e8b0a`, is an unverified WIP (the scripted runs' `PRE_PICKS`); verify it or
   redo it.
3. `/home/james/Dev/Vocaterra/.claude/worktrees/lessons/.claude/briefs/z06d-report.md`: what Z06d, now merged into `feature/lessons`
   (`a29a37e8`, recorded at `316dbba9`), changed: one small-talk set for every NPC in every free-talk state (the shopkeeper included),
   Luna's line in lesson 1, `pointPlace`/`pointWhile`, «Pablo» added to the lexicon supplement and `cefr/a2.txt`.

## What to do, in order

1. **Merge `feature/lessons` (now `316dbba9`) into your branch.** The conflicts the status file expects: `agents/shopkeeper.json` (Z06d's
   small-talk transitions in every free-talk state against your stall-class offer and free-talk lines: keep both, and check
   `SmallTalkTests` still holds for any new shopkeeper state you added), `dialogue/dialogue.json`, `prompts/prompts.json`,
   `content/PHRASES.md`, the speech index and provenance, the grammar cache (merge by key), `content/locale/en/*.json`, the lexicon
   supplement and `cefr/a2.txt` (one «Pablo» entry each), `scripts/scripted-runs.sh` (regenerate the picks after the merge), and
   `manifest.json` (take either side, then `scripts/rehash-bundle.sh`). Re-render speech only for lines whose text changed. Re-record the
   identity baseline after the merge, in its own commit.
2. **Fix the echo at `s3-coins` / `s3-buy`.** As built, the player says «No tengo monedas.» and at the very next step «Quiero comprar pan,
   pero no tengo monedas.»: the owner's accepted review (`z04b-review.md`) rules out echoing a line just said. Make the player say they
   have no coins once. The preferred fix: drop the «¿Tienes monedas?» exchange of `s3-coins`, so `s3-buy`'s «pero» line is where the
   player first says it (the «no tengo» chunk is from lesson 3); if that breaks a budget (`LessonBudgetTests`, the speaking share) or the
   flow, choose another fix that keeps one saying, and explain it. Keep the row `si-quiero-comprar-pan` unmade (Z08 makes it).
3. **Finish the checks** the status file lists: the scripted runs before and after (r04, r05, r06, r09, r10, r16, r20), the CLI on every
   said phrase, variant and error example at its prompt, the learner's route with its screenshots, then one full run
   (`scripts/test.sh full`, with the models folder if it exists) after the merge, `scripts/limited.sh dotnet format Vocaterra.sln
   --verify-no-changes` clean, and the Release build with warnings as errors.

## Report

The one-page report of the full brief, plus: how the merge's conflicts were resolved; how the echo was fixed (the steps as they now read);
how the same-day replay was settled (`GiftRequired` or `alsoOn`); the metrics row; the text for `docs/game/lessons.md` and any other
shared doc (do not edit `README.md`, `docs/game/running.md`, `docs/game/architecture.md`, the plans or the decision registers yourself).
