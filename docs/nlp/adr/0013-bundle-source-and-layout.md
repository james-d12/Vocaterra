# ADR 0013: A bundle source seam and a layout file

- Status: accepted
- Date: 2026-12-02
- Deciders: repository owner (2026-12-02, D-game-41: content in layers, "the core sees one bundle"); the milestone is M108 in
  [implementation-plan.md](../implementation-plan.md), the game's CL10 in [content-layers-plan.md](../../game/content-layers-plan.md)
- Builds on: [ADR 0009](0009-core-and-game-boundary.md) (one bundle, the game's words stay in the game), [ADR 0011](0011-target-language-as-a-bundle-property.md)
  (one bundle has one language)

## Context

The core reads a bundle as one folder: `ContentLoader.Load(dir)`, `ContentManifest.Compute(dir)` and the content tool enumerate the files below it, and every
path in the manifest, in a problem report and in the catalogs is a path below that folder. The game now wants its content in layers (the plan's section 2: a
game layer of ids and rules, a course per language, a locale per interface language, with one folder per NPC and per lesson). The files of one bundle then lie
in several places, and moving a file must not change its bytes, its name in the manifest or the bundle hash: the hash is what saves, verdicts and replay
records pin (ADR 0002), and a move is not a change of content.

The core must therefore keep seeing one bundle with one language and the same virtual paths (`agents/baker.json`), whatever the physical tree is.

## Decision

1. **A seam: `IBundleSource`.** A source presents the virtual paths of a bundle (relative, `/` separators, ordinal order, never the manifest), the bytes of each,
   the manifest's bytes and the full path the manifest is written to, and `PhysicalName(path)`, the file behind a virtual path. `ContentLoader.Load(IBundleSource)`,
   `ContentManifest.Compute(IBundleSource)` and the content tool read a bundle only through it. `DirectorySource` is the behaviour of every release until now (the files
   below one folder, except the manifest and dot-files); `ContentLoader.Load(string)` and `ContentManifest.Compute(string)` keep working and mean a directory source,
   and a directory source's problems read exactly as before. The seam moves bytes only: it never parses a content format and it adds no clock, no random draw and no
   file-system order (every list is sorted ordinally).
2. **A layout source: `LayoutSource`, read from `layout.json`.** The layout file is an ordered list of mappings from virtual to physical paths, relative to the
   content root (by default the folder that holds the layout file), and the place of the manifest (`manifest.json` at the root unless the file says otherwise):

   ```json
   {
     "schemaVersion": 1,
     "mappings": [
       { "virtual": "agents/{id}.json",    "physical": "game/npcs/{id}/behaviour.json" },
       { "virtual": "dialogue/{id}.json",  "physical": "languages/es/npcs/{id}/lines.json" },
       { "virtual": "lexicon/",            "physical": "languages/es/reference/lexicon/" },
       { "virtual": "provenance.json",     "physical": "provenance.json" },
       { "virtual": "effects/effects.json", "physical": "game/effects.json", "optional": true }
     ]
   }
   ```

   A mapping is a file, a folder (both sides end in `/`: every file below, at any depth, keeps its relative path) or a pattern (`{name}` placeholders, the same names
   on both sides, each once, each standing for one or more characters of one path segment). Several physical files appear under one virtual folder by several
   mappings. The result is a set: the order of the mappings changes the order problems are listed in and nothing else. The layout is refused as a whole, every problem
   listed and each naming the layout file and the physical file, when: two physical files claim one virtual path; one physical file would appear at two virtual
   paths (a file has one place in the bundle); a mapping matches nothing and is not `"optional": true`; a physical file lies outside the content root (a `..`
   segment, an absolute path, or a link that leads out of the root); a path is malformed; or a mapping would make the manifest or the layout file a bundle file.
   Folder and pattern sweeps leave out dot-names, the manifest and the layout file, as a directory bundle leaves out its dot-files and its manifest.
3. **Where the layout file lives, and that it is not hashed.** `layout.json` sits at the content root (`content/layout.json` once CL12 has moved the layers),
   beside the folders it maps, outside the virtual tree: it is not listed in the manifest and not hashed. Moving a file changes the layout, and the bundle hash must
   not change when a file moves; the hash is over what the layout produces (the virtual paths and the bytes). A stale or wrong layout cannot pass unseen: it changes the
   virtual tree, and the load then fails the manifest's file list or a file's hash. The manifest keeps the virtual paths.
4. **Problems name the physical file.** The loader's problems speak virtual paths (the file name must equal the id, the catalogs name the file they read). When a source maps
   a path elsewhere, the loader writes each virtual path in a problem as `physical/path.json (as virtual/path.json)`, so the text names the file to edit and the
   name the manifest and the catalogs know. A directory source maps nothing and its text is unchanged.
5. **Composition by id, only for a prompt.** CL03 already lets intents, prompts, dialogue and answer sets be several files per kind, and the layout maps each physical
   file to a virtual file of its own, so the layers need no composition. The one object put together from two layers is a prompt: its structure (the game: intents, answer
   set, slots) and its text (the course). It is composed in the catalog reader, not in the source: a prompts file may be an *overlay* (`"overlay": true`), whose
   entries are matched by `promptId` to a prompt another file defines and add their members to it; the defaults of the file that defines the prompt still fill what neither
   gives. A member given in both is refused, a prompt overlaid twice is refused, and an overlay entry whose prompt no file defines is refused, each naming the files.
   A file without the key reads as it always did (a prompt repeated in two files is still refused). A source that merged files would have to know the format, and its
   composed bytes would be no author's file.
6. **A composed prompt has no hash of its own.** The manifest lists both files under their virtual paths, each hashed by its own bytes; the composed prompt is a function
   of two hashed files, so it is as stable as they are, and moving either file leaves the hash alone. The cost is that splitting a prompts file into a structure file and a
   text file changes bytes, so the hash changes once, as a declared content change (CL14), where a pure move (CL12) changes nothing.
7. **The content tool takes the layout.** `validate`, `hash`, `pack`, `lint` and `cefr-check` accept `--layout <file>` beside `<bundle dir>`, which then names the content
   root; the manifest is written with virtual paths (to the layout's manifest place), `pack` writes the virtual tree and the manifest into the archive, as the extracted
   folder a host ships, and without the option every command behaves as before. `scripts/content.sh` passes the option through unchanged (it hands every option after the
   bundle folder to the tool).

## Consequences

- CL11 makes the game, the host, the speech renderer and the scripts read through a source, with the content root replacing "the bundle directory"; CL12 moves the files into
  the layers by a replayable command that also writes `layout.json`, and its guard is that the manifest and the hash are byte-identical. CL14 splits the mixed files (and
  uses overlay prompts), a declared change.
- The speech leaving the hash (CL20) needs nothing more of the seam: the recordings and their index are not mapped into the bundle, so they are simply not in `Paths`.
- Host files (the game's own files in the bundle) are read through the same seam, with verified bytes (`ContentBundle.TryReadHostFile`); the game's `GameContentPaths` still
  names a folder until CL11.
- The hash of every existing bundle is unchanged: the manifest format, the canonical form of a file and the bundle hash are untouched, and a bundle read as a directory takes the
  same path as before.
- A layout is code-free data, but a wrong one is dangerous only to the build: it can hide a file (the hash shows it) or leave the root (refused).

## Out of scope

- Moving any content file, or making the game read through the seam (CL11, CL12).
- The recordings leaving the bundle's hash, and their freshness test (CL20).
- A source other than a folder or a layout (a zip, an embedded bundle); the interface does not forbid one.
- Composing any other object, or merging files of one kind inside the source.
- Hashing the layout file, or recording it in provenance.
