# M108 report (the agent's, 2026-12-02; saved by the orchestrator)

Branch `M108-y-tu-off-prompt`, worktree `.claude/worktrees/m108`, clean. `10afa1d2` (fix, tests), `753e5db6` (merge), `968a0e32` (fuzz
follow-ups), `9f2c4d62` (api.md). Files: `VerdictAssembler.cs`, `OffPromptLineTests.cs`, `VerdictAssemblyFuzzTests.cs`,
`Generation/SentenceRealizer.cs`, `docs/nlp/api.md`. No content edit.

Cause: `lesson-what` has the alias «y esto»; «y tú» is one pronoun from it, so M75's near-miss rule derived `vocab.wrong` over «tú»
(expected «esto»); «y usted» the same. Fix: `DeriveVocabWrong` skips the near-miss branch when the intent is unknown and the catalog gave
an `OffPromptIntent`; «cuál es esto» keeps its `vocab.wrong` on «cuál». Tests: a Theory («y tú», «y usted», «mucho gusto», «encantado»,
«me llamo Ana», «soy Ana» at every `lesson-*` prompt: no `vocab.wrong`) and a Fact («y tú» at `lesson-what`: no errors, correctness 1.0,
off-prompt `ask_wellbeing`). Two more fuzz failures fixed without weakening an oracle: `VerdictAssemblyFuzzTests` O10 (seed
`buTeDlkm3be2`: the reference model follows the new rule) and `CorrectSentenceFuzzTests` O3 (seed `7T3SxYF7RJu1`, «soy Désé»: the
generator drew a [NAME] that folds to a form of `dar`; `SentenceRealizer.FromWord` redraws a [NAME] with a non-noun reading).

Checks: replays of the three seeds pass; fuzz suite 143/143 in 1 m 43 s; full 0 failures (Nlp 4640, Game.Core 6718, Game 2273, Nlp.Es 2415,
Host 189, WorldPreview 33, Golden 17), 9 skipped; build 0 warnings; format clean; validate passes; licence scan PASSED; doc links pass.
Known: `DeriveVocabWrong`'s second branch (the first content word at a one-answer prompt) could tag an off-prompt line with a lexicon
content word; none found at `lesson-*` prompts.
