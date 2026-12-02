# The JSON Schemas

Two sets live here:

- **The game's files** (`*.schema.json` in this folder, draft-07). Each game file names its schema in `$schema`, and
  `ContentSchemaTests` checks it.
- **The core's files** (`core/`, CL04). The core's formats (the manifest, provenance, intents, prompts, dialogue, agents, behaviour
  modules, answer sets and shared lists, the feedback policy, the evaluation settings, the effects, the lexicon and its sidecar) carry no
  `$schema` key. The core hashes its files and does not read such a key, so a schema is attached from outside the file:
  `core/mappings.json` maps each path glob to a schema. `CoreSchemaTests` checks that every core file validates against the schema its
  glob names, and that the fixtures for each shorthand (CL02, CL03) are accepted or refused as the loader does.

## Using the core's schemas in an editor

`mappings.json` is the list to copy. Each entry is `{ "glob": ..., "schema": ... }` with the glob relative to the repository root. Where two
globs match one file (`lexicon/*.source.json` is also `lexicon/**/*.json`), the test uses the first entry in the list; an editor may choose
differently, so keep the sidecar's entry first in your own settings.

**VS Code.** `.vscode/` is git-ignored, so each developer adds this to their own `.vscode/settings.json` (the globs are the mapping's, with a
leading `/` for the workspace root):

```json
{
  "json.schemas": [
    { "fileMatch": ["/content/game-v1/manifest.json"], "url": "./content/schema/core/manifest.schema.json" },
    { "fileMatch": ["/content/game-v1/provenance.json"], "url": "./content/schema/core/provenance.schema.json" },
    { "fileMatch": ["/content/game-v1/intents/**/*.json"], "url": "./content/schema/core/intents.schema.json" },
    { "fileMatch": ["/content/game-v1/prompts/**/*.json"], "url": "./content/schema/core/prompts.schema.json" },
    { "fileMatch": ["/content/game-v1/dialogue/**/*.json"], "url": "./content/schema/core/dialogue.schema.json" },
    { "fileMatch": ["/content/game-v1/agents/**/*.json"], "url": "./content/schema/core/agent.schema.json" },
    { "fileMatch": ["/content/game-v1/behaviours/**/*.json"], "url": "./content/schema/core/behaviour.schema.json" },
    { "fileMatch": ["/content/game-v1/answer-sets/shared/**/*.json"], "url": "./content/schema/core/shared-answers.schema.json" },
    { "fileMatch": ["/content/game-v1/answer-sets/**/*.json"], "url": "./content/schema/core/answer-set.schema.json" },
    { "fileMatch": ["/content/game-v1/feedback/feedback-policy.json"], "url": "./content/schema/core/feedback-policy.schema.json" },
    { "fileMatch": ["/content/game-v1/evaluation/evaluation-config.json"], "url": "./content/schema/core/evaluation-config.schema.json" },
    { "fileMatch": ["/content/game-v1/effects/effects.json"], "url": "./content/schema/core/effects.schema.json" },
    { "fileMatch": ["/content/game-v1/lexicon/*.source.json"], "url": "./content/schema/core/lexicon-source.schema.json" },
    { "fileMatch": ["/content/game-v1/lexicon/**/*.json"], "url": "./content/schema/core/lexicon.schema.json" }
  ]
}
```

**JetBrains (Rider, IntelliJ).** Settings, Languages and Frameworks, Schemas and DTDs, JSON Schema Mappings: add one mapping per entry of
`mappings.json`, with the schema file from `content/schema/core/` and the path pattern from its glob (the `**` patterns are accepted there
as well).

The game's own schemas need no setup: each game file names its schema in `$schema`.
