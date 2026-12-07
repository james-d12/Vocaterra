using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Audio;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// <see cref="TextGrader"/> (which the content lint grades example expectations with) is the text path of <see cref="UtterancePipeline"/>. These tests keep
/// the two from drifting apart: for every example of every intent and every prompt that allows the intent, both give the same verdict.
/// </summary>
public class TextGraderTests
{
    private static readonly TextGrader Grader = new(TestSupport.Bundle);

    // The lint grader carries no recognizer hash, so the stamps differ; everything else must be identical.
    private static Verdict WithoutVersions(Verdict verdict)
    {
        return verdict with { Versions = VersionStamp.Empty };
    }

    [Fact]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void EveryExampleOfEveryAllowedPromptGetsThePipelinesVerdict()
    {
        var bundle = TestSupport.Bundle;
        var clip = TestSupport.Clip();
        var pairs = new List<(PromptSpec Prompt, string Example)>();
        foreach (var intent in bundle.Intents.Intents)
        {
            foreach (var prompt in bundle.Prompts.Values.Where(p => p.AllowedIntentIds.Contains(intent.Id.Value)))
            {
                foreach (var example in intent.Examples)
                {
                    pairs.Add((prompt, example));
                }
            }
        }

        // Parallelize across threads with thread-local reusable pipelines and graders to avoid constructing thousands of pipelines serially.
        var checkedPairs = 0;
        var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 6) };
        Parallel.ForEach(
            pairs,
            options,
            () =>
            {
                var recognizer = new ThreadRecognizer();
                var pipeline = new UtterancePipeline(new PipelineServices(recognizer, null, null, null, bundle));
                var grader = new TextGrader(bundle);
                return (Recognizer: recognizer, Pipeline: pipeline, Grader: grader);
            },
            (pair, _, state) =>
            {
                state.Recognizer.Transcript = pair.Example;
                state.Recognizer.Mode = pair.Prompt.Mode;
                var context = TestSupport.Context(agentId: pair.Prompt.AgentId ?? "player");
                var expected = state.Pipeline.Evaluate(clip, pair.Prompt, context).Verdict;
                var actual = state.Grader.Grade(pair.Example, pair.Prompt);

                Assert.Equal(TestSupport.Json(WithoutVersions(expected)), TestSupport.Json(WithoutVersions(actual)));
                Interlocked.Increment(ref checkedPairs);
                return state;
            },
            static _ => { });

        Assert.True(checkedPairs > 90, $"only {checkedPairs} pairs were compared");
    }

    private sealed class ThreadRecognizer : IWordRecognizer
    {
        public string Transcript { get; set; } = string.Empty;

        public RecognitionMode Mode { get; set; } = RecognitionMode.Open;

        public string ModelHash => "scripted-test";

        public AsrResult Recognize(PcmClip clip, RecognitionRequest request)
        {
            return TestSupport.Asr(Transcript, Mode, ModelHash);
        }
    }

    [Fact]
    public void ThePromptWithoutIntentsGradesAsAnAnswerOnly()
    {
        var quiz = TestSupport.QuizPrompt;
        var expected = TestSupport.Pipeline("una piedra", quiz.Mode).Evaluate(TestSupport.Clip(), quiz, TestSupport.Context(agentId: "player")).Verdict;

        Assert.Equal(TestSupport.Json(WithoutVersions(expected)), TestSupport.Json(WithoutVersions(Grader.Grade("una piedra", quiz))));
        Assert.True(Grader.Grade("una piedra", quiz).Intent.IsUnknown);
    }

    [Fact]
    public void TheReadmeDemoGivesConjPersonAndNounNumber()
    {
        var verdict = Grader.Grade(TestSupport.WorkedExample, TestSupport.Bundle.Prompts[TestSupport.OpenPrompt]);

        Assert.Equal(["conj.person", "noun.number"], verdict.Errors.Select(static e => e.Tag).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AnUnknownAnswerSetIsRejected()
    {
        var prompt = new PromptSpec("p", RecognitionMode.Open, Difficulty.Beginner, "nope", [], null, []);

        Assert.Throws<ArgumentException>(() => Grader.Grade("hola", prompt));
    }

    [Fact]
    public void ThePipelineUsesTheSharedPoolNames()
    {
        Assert.Equal(ReservedPools.AnswerAccepted, UtterancePipeline.AnswerAcceptedPool);
        Assert.Equal(ReservedPools.NotUnderstood, ResponsePlanner.NotUnderstoodIntent);
    }
}
