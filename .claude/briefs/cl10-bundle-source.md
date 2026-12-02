You are implementing CL10, the core milestone M108, "a bundle source seam and a layout source", for the Vocaterra repository (C#, .NET
10). The language core is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects;
the game is Vocaterra.Game.Core, Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in
the core and its content tool.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl10, already on your branch `CL10-bundle-source` (cut from
`feature/content-layers` at `ae2cc3a4`). Commit after each item that builds and passes its tests, with the prefix `CL10 (M108): `. Do not
push your branch: it stays local and the gate merges it from there. Never push or merge `feature/content-layers` or `main`. When you
finish, leave the worktree on your branch, clean.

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
One other agent works on another CL milestone in its own worktree at the same time (CL04 the JSON schemas of the core's formats, CL10
the core's bundle-source seam); stay inside your own milestone.

Read first: CLAUDE.md; docs/nlp/implementation-plan.md §3, §4 and §6 and the row M108 in §5; docs/game/content-layers-plan.md sections 2
(the target layout), 3 (the rules, above all "the core sees one bundle"), 4 (rows CL10, CL11, CL12 and CL20), 4.2 (CL10's guard), 4.3
("CL10, composition" and "CL12, mixed files") and 5.2 (the speech leaving the hash, CL20: the seam must not make that harder);
docs/nlp/adr/0009-core-and-game-boundary.md, 0011-target-language-as-a-bundle-property.md and 0012 (the ADR style to follow); docs/nlp/changing-the-core.md;
docs/nlp/api.md (loading, the manifest and hashes, `ContentLoadOptions`); then src/Vocaterra.Nlp/Content/ContentLoader.cs (`Load` at line ~33,
`BundleFiles` at line ~578), `ContentFiles.Enumerate`, the manifest and hash code (`ContentHash`, the manifest reader and writer), the
loader's catalog readers that read several files per kind since CL03 (ContentLoader.Catalogs.cs), and tools/Vocaterra.Nlp.ContentBuilder
(Program.cs: `hash`, `validate`, `pack`). Read sections, never whole long files; never read `manifest.json` whole.

Why: CL12 will move content/game-v1's files into layers (`content/game/`, `content/languages/es/`, `content/locales/en/`, with one folder
per NPC and per lesson in CL14). The core must keep seeing one bundle, with one language and the same virtual paths (`agents/baker.json`),
so that moving a file without changing its bytes leaves the hash alone. This milestone adds the seam and the layout source; CL11 makes
the game read through it, and CL12 does the move.

Deliverables:
1. **`IBundleSource`** (name it as fits the code): the set of virtual paths, in ordinal order, and each file's bytes; the error text names
   the physical file. `DirectorySource` is today's behaviour (BundleFiles and ContentFiles.Enumerate behind the interface). The loader and
   the content tool take a source; `ContentLoader.Load(string dir, ...)` keeps working and means a directory source.
2. **`LayoutSource`**, read from a layout file (`layout.json`; decide where it lives and whether it is itself hashed, and say why in the
   ADR): an ordered list of mappings from virtual paths (or virtual folders and globs) to physical paths relative to the content root,
   so that several physical files can appear under one virtual folder (CL03 lets intents, prompts and dialogue be several files per kind,
   so most layers need no composition). Refused, with the physical file named: two physical files claiming one virtual path, a mapping that
   matches nothing (unless marked optional), a physical file outside the content root.
3. **Composition by id, only where needed:** per the plan's 4.3, the one object put together from two layers is a prompt's structure (the
   game or the course) and its text (the course). Support exactly that: a prompt entry may come from two physical files and is merged by
   its id; a field given twice is refused. Decide whether composition happens in the source (a composed virtual file) or in the catalog
   reader, and settle in the ADR how a composed entry is hashed (the manifest keeps virtual paths; a composed file must still have one
   stable hash). If you find that the prompt does not need composing once CL03's several files per kind are used, say so, implement
   nothing for it, and record the reasoning in the ADR.
4. **ContentBuilder takes the layout:** `hash`, `validate` and `pack` accept `--layout <file>` (and keep `<bundle dir>`), writing the
   manifest with virtual paths; with no layout they behave exactly as today. `scripts/content.sh` passes the option through.
5. **ADR 0013** in docs/nlp/adr/ (the next free number; check docs/nlp/adr/ and the open branches): the seam, the layout file, where it
   lives and how it is hashed, composition and its hashing, what CL11 and CL12 do next, and what is out of scope (the speech leaving the
   hash is CL20). Update docs/nlp/api.md and docs/nlp/changing-the-core.md.
6. **The proof** (the milestone's guard, C# tests, read-only over the real bundle): a directory source and an identity layout (every file
   mapped to itself) give the same file list, bytes, content hash and loaded catalogs (canonical JSON) for content/game-v1; a layout over a
   temporary copy that moves files into a layered tree (for example agents to `game/npcs/<id>/behaviour.json`, dialogue split by NPC into
   `languages/es/npcs/<id>/lines.json`) gives the same hash where the bytes are unchanged and the same catalogs; each refusal has a test.
7. A findings entry for docs/nlp/findings.md in your report.

Rules: a core milestone edits only the Vocaterra.Nlp projects (src and tools), their tests, tests/golden, docs/nlp/ and, for the option
pass-through, scripts/content.sh; it does not edit content/ and does not make the game read through the seam (CL11). The source must stay
deterministic: ordinal order, no clock, no System.Random, no file-system order leaking into hashes. Fix bugs at the source with a
regression test; never weaken a fuzz oracle (the fuzz content mutations go through the source: check they still run). Follow
docs/nlp/changing-the-core.md.

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (15,471 passed at the last gate; report your count and the new tests); the fuzz schema test:
`scripts/test.sh project tests/Vocaterra.Nlp.Fuzzing.Tests --filter "Category=Fuzz&FullyQualifiedName~ContentSchemaFuzzTests"` passes;
`scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes;
`bash scripts/license-scan.sh --offline` PASSED; the content hash of content/game-v1 is unchanged and `scripts/content.sh validate` with an
identity layout gives the same result. Before reporting, run the core CLI (through a wrapper script, since the command line holds
`eval`) on a few natural, correct lines at the NPCs' prompts, for example
`dotnet run --project tools/Vocaterra.Nlp.Cli -- eval --transcript "quiero dos panes, por favor" --prompt baker-open --content content/game-v1`,
plus a greeting, a name and `usted`, and say the output is as before. `git status` shows nothing under content/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; the API (interfaces, classes, the layout file's format with an example); the ADR's
decisions in five lines; the proof's results; test counts; the fuzz test's result; bugs found and fixed; known-not-fixed with reasoning;
files touched outside the core; the findings entry; anything left undone and why.
