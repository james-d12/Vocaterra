You are implementing CL06, housekeeping (with the core milestone M107, the optional effects file), for the Vocaterra repository (C#, .NET
10). The language core is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects;
the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This
milestone touches the content bundle, the game's schemas and readers, the speech renderer, and one small core change.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl06, already on your branch `CL06-housekeeping` (cut from
`feature/content-layers` at `6261d7a1`). Commit after each item that builds and passes its tests, with the prefix `CL06: ` (`CL06 (M107): `
for the core change). Do not push your branch: it stays local and the gate merges it from there. Never push or merge
`feature/content-layers` or `main`. When you finish, leave the worktree on your branch, clean.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call, through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh and scripts/content-loop.sh call it themselves: run them directly. Never start two heavy commands at once (no `&`, no
background builds, no parallel test runs). Waiting: run a long command with the Bash tool's `run_in_background: true`, end your turn and
wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &` (a hook refuses them). While iterating run
`scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project <test project> --filter ...`); merge
`feature/content-layers` into your branch before your one full run, then run `scripts/test.sh full` once and report only after it has
finished. Exit 137 or 143 means a memory cap killed it (other agents and sessions build at the same time; limited.sh queues you): run it
again when the machine is quieter, lower the parallelism, never work around the cap.

Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may reject
a bare `export`, and it refuses a command line containing the words `eval` or `hash`: for `scripts/content.sh hash`,
`scripts/rehash-bundle.sh` or a CLI `eval` run, write a small wrapper script outside the repository, for example in /tmp, and run that).
Model-gated tests need VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models.

General rules: never create or edit anything under .github/workflows/; do not edit either implementation-plan.md, either decisions.md, or
the shared notes README.md, docs/game/running.md and docs/game/architecture.md (give their text in your report); no System.Random and no
clock in the evaluation path; a regression check is a C# test, never a script with text baselines. Do not commit bin/, obj/ or artifacts/.
Two other agents work on other CL milestones in their own worktrees at the same time (CL03 the core's dialogue and answer defaults, CL05
the authoring CLI, CL06 housekeeping); stay inside your own milestone.

Read first: CLAUDE.md (the content bundle paragraph: after any edit of content/game-v1, rehash, validate and run the whole suite);
content/README.md, "The edit loop" section only; docs/game/content-layers-plan.md sections 3, 4 (rows CL06, CL19 and CL20), 4.1 (the
CL06 bullet), 4.2 (CL06's guard) and 4.3 ("CL06, prose"); docs/research/2026-12-02-content-structure.md sections 1 and 3 (the prose and
key-style findings); docs/nlp/implementation-plan.md row M107 in §5 and docs/nlp/changing-the-core.md; then
src/Vocaterra.Nlp/Content/ContentLoader.cs (line ~214, `ParseRequired(files, ContentPaths.Effects, ...)`), ContentPaths.cs and
ContentValidator.cs (line ~319); the game's schemas in content/schema/; tools/Vocaterra.SpeechRender (the writer of
content/speech-index.json) and the game's reader of it (grep `speech-index`). Read sections, never whole long files; never read
`manifest.json`, `speech-checklist.md` or the whole of `PHRASES.md`.

Why: about 36,000 characters of design prose live in the `about` fields of hashed data files (30 fields over 120 characters, the largest
in game/world.json at about 7,800, then temperature.json, underground.json, host-events.json, lessons.json, biomes.json, checks.json,
equipment.json), so editing a sentence of history changes the bundle's hash; `effects/effects.json` is an empty table the core requires;
the game's own files mix `generated_by` and `generatedBy`, and content/speech-index.json uses PascalCase keys. Measure these yourself
before relying on them.

Deliverables:
1. **The prose out of hashed data.** Every `about` (and any similar free-text field: check `notes`, `description`) over one line or over
   160 characters in content/game-v1 keeps one short line, and its prose moves, unchanged, to a Markdown file outside the bundle:
   `content/notes/<path of the data file>.md` (for example `content/notes/game/world.md`), with `content/notes/README.md` listing them;
   the short line may end with "(notes: content/notes/game/world.md)". Do it with a re-runnable, idempotent script
   (`scripts/migrations/cl06-prose-out.py`, run with `python3 -I`), because the Z series on another branch edits some of these files and
   the move may have to be replayed on a newer tip: running it twice changes nothing. A JSON file is rewritten keeping its formatting
   (indentation, key order, the escape style); check with `git diff` that only the prose lines changed. `game/scene.json` has comments:
   leave its comments alone.
2. **The guard:** a C# test (in the game's content tests, beside `ContentSchemaTests`) that walks every JSON file of the bundle and fails
   on an `about`, `notes` or `description` value that has a line break or is over 160 characters, naming the file and the JSON path. The
   game's schemas may also say it (`maxLength`); keep them valid.
3. **M107, the effects file optional** (core): the loader reads `effects/effects.json` when present and otherwise uses an empty table; the
   validator's checks still apply to a present file. A test in the core's content tests loads a bundle without the file. Then delete
   `content/game-v1/effects/effects.json` and its provenance item (the core validates one provenance item per file), and update
   docs/nlp/changing-the-core.md and docs/nlp/api.md where they list required files. The fuzz schema test's oracle: if it now accepts a
   bundle with no effects file, add exactly that tolerance in `KnownTolerances`, with its reason; weaken nothing else.
4. **One key style in the game's files:** `generatedBy` (camelCase) in every game file under content/game-v1/game/, with the game's
   schemas and readers following; content/speech-index.json's keys camelCase, with tools/Vocaterra.SpeechRender (writer), the game's
   reader and their tests following (speech-index.json is outside the bundle's hash; the speech files themselves do not change, and
   `scripts/prerender-speech.sh --check` must still say 1,758 unchanged and 0 to render). Leave the core's own formats (for example the
   lexicon's `generated_by`, provenance.json) as they are, and list them in the report.
5. **The content loop:** after the edits, `scripts/rehash-bundle.sh` (through a wrapper script: the command line may not hold the word
   `hash`), then `scripts/content-loop.sh --tier full` once (run it directly, never under limited.sh). The goldens may move only by the
   content hash: if they do, re-record them (`VOCATERRA_RECORD_GOLDEN=1 dotnet test tests/Vocaterra.Nlp.Golden.Tests`, through limited.sh)
   in a commit of their own and say what moved. The save fixture's `stateDigest` depends on world.json, biomes.json and underground.json:
   check whether it digests their bytes or their parsed data; if the prose move changes it, update the fixture the way its tests say
   (`SaveFixture.Read`) and say so.

Rules: this milestone may edit the bundle content/game-v1 (only the prose fields, the key renames, the effects file and its provenance
item, and manifest.json by the rehash), content/schema, content/notes (new), content/speech-index.json (keys only), content/README.md (a
pointer to content/notes), the game projects and SpeechRender with their tests, scripts/migrations (new), and for M107 only
src/Vocaterra.Nlp/Content, its tests and docs/nlp/changing-the-core.md and api.md. No dialogue, prompt, lesson or other learner-facing
text changes. Do not touch `PHRASES.md` (CL19 generates it later).

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (15,385 passed at the last gate; report your count and the new tests); the fuzz schema test:
`scripts/test.sh project tests/Vocaterra.Nlp.Fuzzing.Tests --filter "Category=Fuzz&FullyQualifiedName~ContentSchemaFuzzTests"` passes;
`scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes;
`bash scripts/license-scan.sh --offline` PASSED; `scripts/prerender-speech.sh --check` unchanged; the migration script run a second time
changes nothing.

Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; the prose moved (fields, characters, files) and the notes files; the guard; the
effects change; the key renames (files, readers) and the core keys left alone; the new content hash and whether the goldens or the save
fixture moved; test counts; bugs found and fixed; known-not-fixed with reasoning; files touched outside the milestone's area; the text for
README.md or docs/game/architecture.md if they need it; anything left undone and why.
