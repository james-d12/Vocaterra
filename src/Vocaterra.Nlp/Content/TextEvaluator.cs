using Vocaterra.Nlp.Asr;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Evaluation;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Language.Normalization;
using MatchType = Vocaterra.Nlp.Core.Stages.MatchType;

namespace Vocaterra.Nlp.Content;

/// <summary>Outputs of the shared 7-stage text evaluation path used by both <see cref="TextGrader"/> and <c>UtterancePipeline</c>.</summary>
internal readonly record struct TextEvaluation(
    NormalizedText Normalized,
    MatchResult Match,
    AnalysisResult Analysis,
    IntentResolution Intent,
    PronunciationResult? Pronunciation,
    Verdict Verdict);

/// <summary>
/// Shared 7-stage text evaluation sequence (clean transcript, normalize, match answer set, apply answer corrections, resolve intent, optional pronunciation scoring,
/// assemble verdict) so <see cref="TextGrader"/> and <c>UtterancePipeline</c> stay structurally identical and cannot drift.
/// </summary>
internal static class TextEvaluator
{
    private static readonly IntentResolution NoIntent = new(IntentId.Unknown, SlotMap.Empty, IntentRung.Unresolved, 0.0, 0.0);

    /// <summary>Evaluates an ASR/scripted transcript against a prompt and its answer set.</summary>
    public static TextEvaluation Evaluate(
        ContentBundle content,
        PromptSpec prompt,
        AnswerSet answerSet,
        AsrResult asr,
        VersionStamp versions,
        Func<NormalizedText, PromptSpec, AnalysisResult> analyze,
        IntentResolver resolver,
        Func<NormalizedText, PronunciationResult?>? scorePronunciation = null)
    {
        var language = content.Language;
        var normalization = NormalizationOptions.Analysis;
        var normalized = language.Normalizer.Normalize(CleanTranscript(asr.Transcript), normalization);
        var match = AnswerMatcher.Match(normalized, answerSet, prompt.Difficulty, language, normalization);
        var analysis = AnswerCorrections.WithCanonicalWords(
            analyze(normalized, prompt),
            normalized,
            match,
            answerSet,
            language,
            normalization);

        // A prompt that allows no intent (a quiz) only asks for an answer: the answer match is its resolution, so no intent grammar may claim the
        // utterance (a bare noun would otherwise fit a verb-optional grammar such as cast_spell) and the intent stage is skipped.
        var intent = prompt.AllowedIntentIds.Count == 0
            ? NoIntent
            : resolver.Resolve(normalized, analysis, prompt);
        var pronunciation = scorePronunciation?.Invoke(normalized);

        var verdict = VerdictAssembler.Assemble(new VerdictInputs(
            prompt,
            asr,
            match,
            analysis,
            intent,
            pronunciation,
            content.Intents.RequiredSlots(intent.Intent),
            KnownWords(analysis),
            content.EvaluationConfig,
            versions,
            CanonicalAnswersOf(answerSet),
            language.ErrorTags,
            NearMissOf(content, normalized, match, answerSet, prompt, normalization),
            content.Intents.CarriesNegation(intent)));
        return new TextEvaluation(normalized, match, analysis, intent, pronunciation, verdict);
    }

    private static string CleanTranscript(string transcript)
    {
        return transcript.Replace(GrammarBuilder.UnknownToken, " ", StringComparison.Ordinal);
    }

    private static List<string> KnownWords(AnalysisResult analysis)
    {
        var words = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var token in analysis.Tokens)
        {
            if (token.Readings.Count > 0)
            {
                words.Add(token.Token.Text);
            }
        }

        return [.. words];
    }

    // The answer set's canonical answers; a derived vocab.wrong names its word only when there is exactly one.
    private static IReadOnlyList<string> CanonicalAnswersOf(AnswerSet answerSet)
    {
        return [.. answerSet.Answers.Select(static answer => answer.Canonical)];
    }

    // M75: the one word by which a line that matched no answer of a constrained prompt misses the nearest answer phrase, which a derived vocab.wrong names.
    // The verdict uses it nowhere else, so it is looked for only there.
    private static AnswerNearMiss? NearMissOf(
        ContentBundle content,
        NormalizedText normalized,
        MatchResult match,
        AnswerSet answerSet,
        PromptSpec prompt,
        NormalizationOptions normalization)
    {
        if (match.Type != MatchType.None || prompt.Mode != RecognitionMode.Constrained)
        {
            return null;
        }

        return AnswerNearMisses.Find(normalized, answerSet, prompt.Difficulty, content.Language, content.Lexicon, content.AnalysisRules, normalization);
    }
}
