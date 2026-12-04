You are doing CLm1 for the Vocaterra repository (C#, .NET 10): renumber the content-layers series' core milestones, then merge
`origin/main` into the series' branch. The language core is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the
Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and tools/Vocaterra.SpeechRender.
Read `CLAUDE.md` first, then `docs/game/content-layers-plan.md` (sections 4 and 6) and the CL entries of `docs/game/findings.md` (CL01 to
CL11, 2026-12-02) so you know what this branch changed.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/clm1, already on your branch `CLm1-main-merge` (cut from
`feature/content-layers`). Commit often with the prefix `CLm1: `. Do not push your branch; it stays local and the orchestrator's gate
merges it. Never push or merge `feature/content-layers` or `main`. Leave the worktree on your branch, clean, when you finish.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call, through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4`; tests with
`-m:2`). scripts/test.sh, scripts/content-loop.sh and scripts/rehash-bundle.sh call it themselves: run them directly. Never start two
heavy commands at once (no `&`, no background builds, no parallel test runs). Waiting: run a long command with the Bash tool's
`run_in_background: true`, end your turn and wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`.
Prefix dotnet with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`. The sandbox refuses command lines holding
the words `eval` or `hash`: put such a command in a wrapper script under /tmp/claude-1000/ and run the wrapper. Another session works on
`feature/lessons` in other worktrees; leave every other worktree alone.

## Part 1: renumber (one commit, before the merge)

`main` has taken M105 to M108 for the Z series (PR #89). The owner decided on 2026-12-04 (D-game-41, last paragraph) that this series'
core milestones become: M105 → M109 (the agent shorthand, CL02), M106 → M110 (the defaults, CL03), M107 → M111 (the optional effects
file, CL06), M108 → M112 (the bundle source, CL10).

1. `git grep -nE '\bM10[5-8]\b'` on your branch before merging: every hit names a CL milestone (the Z series' M105 to M108 are not on
   this branch yet). Read each hit's context to confirm; report any that does not fit.
2. Replace them whole-word in `src/`, `tests/`, `tools/`, `scripts/`, `content/` (the schemas and notes; nothing hashed should hold one,
   and if a hashed file does, say so and leave it), `docs/` and `README.md`, and ranges such as "M105 to M108" become "M109 to M112".
   **Leave alone:** `docs/game/decisions.md` (the orchestrator has already done it), everything under `docs/handovers/`, `.claude/`,
   any `.docx`, and git history. Phrases like "M102 to M104 are on `feature/lessons`" become "M102 to M108 are the Z series'".
3. `git grep -nE '\bM10[5-8]\b'` afterwards should list only the excluded paths. Build (Release, warnings as errors), run
   `scripts/test.sh fast` and the doc-link test (`scripts/limited.sh dotnet test tests/Vocaterra.Nlp.Tests -m:2 --filter MarkdownLinkTests`),
   then commit (`CLm1: the series' core milestones renumbered M105 to M108 → M109 to M112`).

## Part 2: merge `origin/main`

`git fetch origin` and `git merge origin/main` (it was `46570ab2`: PRs #87 to #89, 188 commits, the Z series Z01 to Z08 with core M102
to M108, plus G01 to G04). A trial merge conflicted in 13 files: `content/game-v1/game/checks.json`,
`content/game-v1/game/objectives/fruit-for-mar.json`, `content/game-v1/manifest.json`, `content/speech-index.json`,
`docs/game/README.md`, `docs/game/findings.md`, `docs/handovers/README.md`, `docs/nlp/changing-the-core.md`, `docs/nlp/findings.md`,
`docs/nlp/implementation-plan.md`, `docs/open-items.md`, `tests/Vocaterra.Game.Core.Tests/Fixtures/save-v13.json`,
`tests/Vocaterra.Game.Core.Tests/Language/Lessons/LessonBookTests.cs`.

Resolution rules:
- **Documents** (plans, findings, open items, READMEs, the handover index): keep both sides' entries. In
  `docs/nlp/implementation-plan.md` main's M105 to M108 rows (the Z series) and this branch's M109 to M112 rows all stay, in number
  order. Do not add or change statuses or decisions beyond the merge itself.
- **Content JSON** (`checks.json`, `fruit-for-mar.json`): keep main's new content and this branch's form (CL06's key style and short
  `about` lines). `manifest.json`: take either side and rehash (below).
- **`content/speech-index.json`**: main's entries in CL06's camelCase keys (CL06 renamed the keys; SpeechRender and
  `GrammarStringsExtractor` write them). Check with `scripts/prerender-speech.sh --check` (through limited.sh): it must report no line
  needing a new recording that main did not already need; report its counts.
- **`save-v13.json`**: its `stateDigest` hashes the raw bytes of `world.json`, `biomes.json` and `underground.json`; set it to the value
  the merged files give (the failing test prints it) and say whether it moved.
- **`LessonBookTests.cs`**: keep both sides' tests and intent.

Meaning to check after the text merge (a clean text merge is not enough):
- **CL06 on main's new content:** run `python3 -I scripts/migrations/cl06-prose-out.py` (it moves any new `about`, `notes` or
  `description` over 160 characters to `content/notes/`), then `--check` shows nothing left; make sure main added no `generated_by` key
  in the game's files (CL06's style is `generatedBy`; the core's lexicon and `provenance.json` keep theirs) and no
  `effects/effects.json` (CL06 deleted it; M111 made it optional).
- **Main's core changes against this branch's core:** main's M106 lets a transition condition name `negated`. This branch's agent
  shorthand (`AgentShorthand`, behaviour modules, `AgentShorthand.Convert`) must carry it through, and CL04's schemas
  (`content/schema/core/agent.schema.json`, `behaviour.schema.json`, and any other that describes a condition) must accept it:
  `CoreSchemaTests` validates every core file of the bundle. Do the same for anything else main's M102 to M108 added to a core format
  (intents, prompts, answer sets, dialogue). Merge the fuzz suite's `KnownTolerances` from both sides; never weaken an oracle.
- **CL01's guard against literal bundle paths and CL11's source:** main's new code, tests and scripts must go through the locator
  (`GameContentPaths`, `GameFiles`, `scripts/lib/content-paths.sh`) where the guard requires it; fix what the guard flags.
- **CL05's authoring expected outputs** (`tests/Vocaterra.Authoring.Tests/Expected/`) follow the content main changed: re-record them
  with `VOCATERRA_RECORD_GOLDEN=1` only where the change is main's content, in a commit of their own, and list which moved.

Then rehash (`scripts/rehash-bundle.sh` from a wrapper script) and run `scripts/content-loop.sh --tier full` once. Re-record the
end-to-end goldens (`VOCATERRA_RECORD_GOLDEN=1 dotnet test tests/Vocaterra.Nlp.Golden.Tests`, through limited.sh) only if they moved by
the merge, in a commit of their own. Then `scripts/test.sh full`, `dotnet format Vocaterra.sln --verify-no-changes` (through
limited.sh), the content gate (`scripts/content.sh lint content/game-v1 --strict --level a2 --fail-on-level --host-pools 'guide.*'` and
`validate`), and the doc-link test. Fix what fails in the merge's own commits (`CLm1: ...`), never by weakening a test.

## Report (one page)

The renumber: how many hits and files, and any hit that did not fit. The merge: how each conflict was resolved; what the meaning checks
found and changed (the `negated` condition in the shorthand and schemas, the prose move, paths the guard flagged); the new content hash;
whether the goldens, the authoring expected files and the save digest moved; `prerender-speech.sh --check`'s counts; the last
`scripts/test.sh full` count (the branch's last gate had 15,842 passed; main's last had about 16,010); anything left for the
orchestrator. Notes for `README.md`, `docs/game/running.md` or `docs/game/architecture.md`, if any, go in the report, not in those files.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
