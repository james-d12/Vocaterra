# Spanish learner feedback

The first tests from the [December NLP review](../research/2026-12-04-nlp-architecture-review.md) measure exact written corrections
and check how they change with vocabulary and lesson context. They use the full game lexicon. They require no recordings or external service.

## Run the report

From the repository root, the detailed console log shows both sets of scores, the number of lesson mutations, the LanguageTool
comparison and the rule IDs that learner content did not exercise.

```bash
scripts/test.sh project Vocaterra.Nlp.Tests --filter 'FullyQualifiedName~LearnerBenchmarkTests|FullyQualifiedName~LearnerDiagnosticsTests|FullyQualifiedName~AnswerMutationTests' --logger 'console;verbosity=detailed'
```

These tests run in the regular full suite. The [O17 grammar variations](../../tests/Vocaterra.Nlp.Fuzzing.Tests/README.md)
run in the fuzz suite. To collect branch coverage for just the learner checks, use the installed Coverlet collector.
The output lists the path of the Cobertura XML file.

```bash
scripts/test.sh project Vocaterra.Nlp.Tests --filter 'FullyQualifiedName~LearnerBenchmarkTests|FullyQualifiedName~LearnerDiagnosticsTests|FullyQualifiedName~AnswerMutationTests' --collect "XPlat Code Coverage" --logger 'console;verbosity=detailed'
```

## What the scores mean

[LearnerBenchmarkTests](../../tests/Vocaterra.Nlp.Tests/Content/LearnerBenchmarkTests.cs) uses production normalization and
the analyzer with no prompt grammar. This isolates grammar feedback from answer matching, name slots and NPC decisions.
The first run after fixing noun gender in number corrections gave these results.

| Sample | Clean lines flagged | Exact corrections given | Labelled corrections found |
| --- | ---: | ---: | ---: |
| [Regression cases](../../tests/Vocaterra.Nlp.Tests/Content/Data/learner-errors.jsonl) | 0 of 91 | 84 of 84 | 84 of 85 |
| [Draft dialogue](../../tests/Vocaterra.Nlp.Tests/Content/Data/learner-dialogue-draft.jsonl) | 0 of 24 | 20 of 20 | 20 of 24 |

The 172 regression lines come from existing tests. Each row names its source class. Some reflect course conventions,
including neutral adjective order in shopping dialogue. The 48 AI-drafted lines form 24 contrasting pairs using game vocabulary.
They await human review. Both samples are small and selected. Keep their scores separate. Neither estimates accuracy on real players.

Precision is the share of reported corrections that matched a label. Recall is the share of labels found. Each match requires the same
tag, span, original phrase and replacement. It consumes one label. A wrong replacement counts as both a false correction and a miss.
An empty denominator displays as `n/a`. The test also counts correct sentences that attracted any feedback.

For example, *Tengo dos hermano en el pueblo* originally received *hermanas*. The engine found the number mistake but
changed the meaning. The Spanish checker now passes both the written noun and the resolved lemma to morphology, which
uses the written form's gender and spelling to choose the plural. The expected answer is *hermanos*.

## Reviewing changes

Each JSONL row has a source, a sentence and an array of expected errors. Use an empty array for a clean sentence.
The `actual` phrase must occur exactly once at token boundaries in normalized text. The test derives the span from that phrase.
For example, *dos* normalizes to *2*, so offsets in the original sentence can differ from the reported offsets.

```json
{"source":"ReflexiveCliticTests","text":"él se llamas","errors":[{"tag":"conj.person","actual":"llamas","expected":"llama"}]}
```

The [regression gaps](../../tests/Vocaterra.Nlp.Tests/Content/Data/learner-errors-gaps.txt) and
[draft gaps](../../tests/Vocaterra.Nlp.Tests/Content/Data/learner-dialogue-draft-gaps.txt) record individual discrepancies.
Each line gives the text, missing or extra feedback, tag, half-open character range and correction. The test fails on any change,
so fixing one case cannot conceal a new error on another. Review the Spanish and the intended reading before updating a label.
Remove a resolved gap after checking the correction. When adding cases, update the sentence, clean and label totals in the theory.

## Related checks

- [AnswerMutationTests](../../tests/Vocaterra.Nlp.Tests/Content/AnswerMutationTests.cs) changes a verb after an explicit subject,
  a counted noun or an article in an authored answer. It grades the result at the original prompt and requires exactly one correction
  restoring the authored word. It skips fragments without enough words and answers whose clause or question boundaries would be lost.
- [LearnerDiagnosticsTests](../../tests/Vocaterra.Nlp.Tests/Content/LearnerDiagnosticsTests.cs) runs distinct intent examples and
  answer strings with the bundle's grammar catalogue. It reports sentences the analyzer calls clean where the pinned LanguageTool
  cache flagged agreement. A disagreement needs review. The test never infers correctness from LanguageTool silence.
  It also compares trace events against literal rule IDs in both analysis source folders. Unreached rules may still have dedicated tests.
- [O17](../../tests/Vocaterra.Nlp.Fuzzing.Tests/GrammarRelationFuzzTests.cs) changes vocabulary, number and unambiguous accents
  in clauses with *gustar* and *encantar*. It checks grammatical agreement and the exact repair of a mismatched verb.
