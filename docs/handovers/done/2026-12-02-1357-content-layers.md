# Handover: content in layers (the CL series)

Created: 2026-12-02 13:57 UTC
Updated: 2026-12-02 22:45 UTC, stopped for the day on the owner's word ("ok stop and document handover for tomorrow")
Workstream: content in layers, the CL series (D-game-41), with the core milestones M105 to M108
Branch: `feature/content-layers`; HEAD: see `git log -1` (the record commit after `e33a236c`), pushed to `origin`
Worktree: `.claude/worktrees/content-layers`
Previous handover: none

## Outcome

The series was planned and registered in the morning. During the day, every milestone that leaves the content where it is was built,
gated and merged: CL01 to CL06, CL10 and CL11, which include the core milestones M105 to M108. Nothing is running. Everything left moves
or rewrites content, so it waits for the Z series (Z07 to Z10 on `feature/lessons`) to reach `main`.

## Working tree and running work

- **This branch:** `feature/content-layers` is clean and pushed. It holds 63 commits beyond `main` (cut at `f2e4ad8a`).
- **Pull request:** none open. Open one only when the owner asks; the owner has not yet said whether to open one now or after more milestones.
- **No agent, gate or build of this workstream is running.** Every CL milestone worktree and local branch has been removed.
- **Other sessions' worktrees** (leave them alone): `.claude/worktrees/lessons` (`feature/lessons`), `.claude/worktrees/z09`
  (`Z09-numeros-y-pan`) and `.claude/worktrees/ui-overhaul` (`feature/ui-overhaul`). The main checkout (`main`) has uncommitted
  handover moves from another session.

## Completed

All of these were gated on `feature/content-layers` with the merge gate, and their findings are in `docs/game/findings.md` and
`docs/nlp/findings.md`.

| Milestone | Merge | What it is | Gate |
| --- | --- | --- | --- |
| CL00 | (documents) | The review ([content structure report](../../research/2026-12-02-content-structure.md)), the [plan](../../game/content-layers-plan.md), D-game-41, the CL rows and M105 to M108 registered, and the owner's answers | links |
| CL01 | `8baac6ec` | One content locator (`GameContentPaths`, `GameFiles`, `scripts/lib/content-paths.sh`), and a guard against literal bundle paths | 15,318 passed |
| CL02 / M105 | `60aa1a10` | The agent shorthand (`behaviours/` modules, `include`, `anyState`, bare pool actions, derived `variantPools`) and `AgentShorthand.Convert` | 15,385 (re-run after a memory-cap kill) |
| CL05 | `8a9283a2` | The authoring library and its read-only CLI (`scripts/content.sh author check, refs, graph, talk, lesson`) | 15,404 |
| CL03 / M106 | `eb66df64` | The defaults for dialogue, answer sets and prompts, several files per kind, and converters | 15,471 (one FLAKY, an `OutOfMemoryException` already known from T9) |
| CL04 | `1e8dbd38` | JSON schemas for the core's 14 formats (`content/schema/core/`, `mappings.json`, `CoreSchemaTests`) | 15,588 |
| CL10 / M108 | `028955aa` | `IBundleSource`, `LayoutSource` (`layout.json`, not hashed), the prompt overlay, ContentBuilder's `--layout`, ADR 0013 | 15,685 |
| CL11 | `81d2cd91` | The game reads through the source (`GameContentPaths.Open`, `GameContentRoot`, `locale-layout.json`, the `VocaterraLexiconSeed` property) | 15,695 |
| CL06 / M107 | `97b999ed` | The prose moved to `content/notes/`, an optional effects file, and one key style. The content hash is now `9ad3d227…` | 15,842 (the first gate FAILED on a clash with a CL10 test, which was fixed) |

The owner's answers are in [D-game-41](../../game/decisions.md) and in the [plan](../../game/content-layers-plan.md)'s section 5:
- the layout by layer;
- an authoring CLI first, the Studio after;
- pluggable only (a toy course and a pseudo-locale; German later);
- `villager` renamed `mayor` in CL09;
- NPC names and labels set per course (CL14);
- `PHRASES.md` generated from the data (CL19);
- the recordings out of the hash (CL20).

During the day the owner stopped CL06 once ("finish it" later), and paused and resumed the work once ("pls pause", "continue").

## Unfinished and blocked

- **Blocked on the Z series reaching `main`:** CL07 to CL09, CL12 to CL14, CL19 and CL20. These rewrite or move content, which
  `feature/lessons` is still editing. CL15 to CL18 follow them.
- **Possible now, if the owner agrees:** a small core change that gives the content tool's `grammar` command a `--layout`. CL11 found
  that it lacks one, and CL12 needs it. It is not yet registered as a milestone: recheck a free M id on every branch first (M102 to M104
  are on `feature/lessons`; M105 to M108 are taken by this series).
- **Two questions are waiting on the owner:** whether to run the `grammar --layout` change now, and whether to open a pull request for
  `feature/content-layers` now or later.
- **Things CL12 must handle** (from CL11's findings):
  - speech playback (`NpcVoice`, `SpeechStore`) reads WAVs from a folder, so a layout must map `speech/` whole;
  - `tests/Shared/GameBundleLocator.cs`, `Repo.cs` and `TempBundle` read files from disk;
  - the `--content` help texts still say "bundle folder".
- **For CL08's brief:** four tests read dialogue, prompt or answer-set files directly and will break when they are shortened or split.
  They are listed in CL03's entry in `docs/game/findings.md`. Only 50 of the 86 prompts can drop the `ask_help, dont_know` defaults
  without reordering their lists.
- **To watch:**
  - The gate's test-time warning (16 to 29 percent) recurs while another full suite shares the machine; it is load, not the
    milestones (findings).
  - Once, a solution-wide run rejected `Vocaterra.Authoring.Tests.dll` as an invalid argument (CL06's findings).
  - `AgentShorthand.cs`'s class summary names an `npc` key that the loader refuses; fix the comment with the next core change there.

## Verification

- Each milestone passed the merge gate. The counts are in the table above, with timing 24 each time, format clean, the content gate and
  the grammar replay clean, and the licence scans passed. The logs are in `.claude/gate-logs/`.
- `MarkdownLinkTests` and `git diff --check` passed after each record commit.

## Next steps

1. **Read this handover and `git log --oneline -5` on `feature/content-layers`.** Check that `origin/feature/content-layers` matches,
   and that no CL worktree is left (`git worktree list`).
2. **Ask the owner** about the `grammar --layout` core change and a pull request (see "Unfinished and blocked").
3. **When the Z series is in `main`:** merge `main` into `feature/content-layers`, rehash the bundle and run the content loop. Then start
   the rewrites, with CL09 among the first, before the owner starts marking the speech checklist (0 of 1,758 marked today). CL07 and
   CL08 can run first; CL09 needs both. The briefs follow the ones in `.claude/briefs/cl0*.md` and `cl1*.md`.
4. **Recheck ids before taking new ones**, on every branch.
