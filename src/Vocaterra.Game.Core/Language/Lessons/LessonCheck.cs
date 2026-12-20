using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Asr;
using Vocaterra.Nlp.Core.Audio;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Game.Core.Language.Lessons;

/// <summary>A recap question. In a spoken exercise the options are listening vocabulary, never buttons.</summary>
public sealed record LessonCheck(string Question, IReadOnlyList<string> Options, int Correct, string Help)
{
    /// <summary>The model and other valid responses, including complete sentences for missing words.</summary>
    public IReadOnlyList<string> Answers { get; init; } = [];

    /// <summary>Whether to ask for Spanish by voice or keyboard.</summary>
    public bool Spoken => Answers.Count > 0;

    internal GuideTurn Hear(string npc, string digest, IWordRecognizer recognizer, PcmClip? clip)
    {
        if (clip is null)
        {
            return Grade(npc, digest, "", InputKind.Spoken);
        }

        // Include wrong answers too, so the decoder isn't forced towards the model.
        var request = RecognitionRequest.Constrained([.. Options, .. Answers.Skip(1)], SpokenUtteranceEvaluator.SingleBest);
        var result = recognizer.Recognize(clip, request);
        // Like ordinary speech, ignore noise tokens around words. Noise alone leaves an empty line.
        var line = result.Transcript.Replace(GrammarBuilder.UnknownToken, " ", StringComparison.Ordinal).Trim();
        return Grade(npc, digest, line, InputKind.Spoken, UncertaintyRule.MeanWordConfidence(result));
    }

    internal GuideTurn Grade(string npc, string digest, string line, InputKind input, double? confidence = null)
    {
        var plain = PhraseSheet.Plain(line);
        var uncertain = input == InputKind.Spoken && (plain.Length == 0 || confidence < UncertaintyRule.ConfidenceThreshold);
        var match = Answers.FirstOrDefault(a => PhraseSheet.Plain(a) == plain);
        var correct = !uncertain && match is not null && input != InputKind.Button;
        return new GuideTurn(line, "lesson_check", correct, correct ? 1 : 0, [], null, [], null, "", [], null, null, null,
            digest, SlotMap.Empty, Input: input, Confidence: confidence, Npc: npc, Uncertain: uncertain)
        {
            LessonHandled = true,
            AnswerAccepted = correct,
            CheckAnswer = match ?? Answers[0],
        };
    }
}
