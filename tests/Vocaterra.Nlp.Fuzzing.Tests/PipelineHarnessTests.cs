using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;
using Vocaterra.Nlp.Language.Normalization;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>Guards the builders stage 2 oracles rely on, so the harness cannot rot between stages.</summary>
public sealed class PipelineHarnessTests
{
    private static readonly PipelineHarness Harness = PipelineHarness.Shared;

    [Fact]
    public void TheHarnessLoadsTheCommittedBundleWithVerifiedHashes()
    {
        Assert.Equal(ContentManifest.Compute(Harness.BundleDirectory).BundleHash, Harness.Bundle.ContentHash);
        Assert.NotEmpty(Harness.Bundle.Prompts);
        Assert.NotEmpty(Harness.Bundle.Dialogue.Pools);
        Assert.NotEmpty(Harness.Grammars.Grammars);
    }

    [Fact]
    public void TheScriptedPipelineEvaluatesTheWorkedExample()
    {
        var prompt = Harness.Prompt("villager-open");
        var pipeline = Harness.NewPipeline("yo quiere dos espada", prompt.Mode, phonemes: true);

        var result = pipeline.Evaluate(PipelineHarness.Clip(), prompt, Harness.NewContext("villager", "idle"));

        Assert.Equal("request_item", result.Verdict.Intent.Value);
        Assert.Equal([ErrorTags.ConjPerson, ErrorTags.NounNumber], result.Verdict.Errors.Select(static e => e.Tag).ToArray());
        Assert.NotEmpty(result.Verdict.Pronunciation);
        Assert.Equal(RecognitionMode.Open, prompt.Mode);
    }

    [Fact]
    public void AFreshAnalyzerAndResolverAgreeWithTheSharedOnes()
    {
        var normalized = PipelineHarness.Normalize("yo quiere dos espada");
        var shared = Harness.Analyzer.Analyze(normalized, Harness.Bundle.Intents.Grammars);
        var fresh = Harness.NewAnalyzer().Analyze(normalized, Harness.Bundle.Intents.Grammars);

        Assert.Equal(shared, fresh);
        Assert.Equal(
            Harness.NewResolver(embeddings: true).Resolve(normalized, shared, Harness.Prompt("villager-open")),
            Harness.NewResolver(embeddings: true).Resolve(normalized, fresh, Harness.Prompt("villager-open")));
    }

    // M117 (PR #100's CI, fuzz seed 8pUnXjYEO3T4, O14): the harness normalized without the clause breaks the pipeline captures, so «Y?O NO, ¿SÉ» was a negated clause
    // by hand and no clause negation in the pipeline (a comma between «no» and the verb makes «no» an answer, not a negation).
    [Fact]
    public void TheHarnessNormalizesWithThePipelinesOwnOptions()
    {
        Assert.Equal(NormalizationOptions.Analysis, PipelineHarness.Normalization);
    }

    [Fact]
    public void ACommaBetweenNoAndTheVerbIsNoNegationByHandAndInThePipeline()
    {
        var prompt = Harness.Prompt("lesson-mar-fished");
        var verdict = Harness.NewPipeline("Y?O NO, ¿SÉ", prompt.Mode, phonemes: false).Evaluate(PipelineHarness.Clip(), prompt, Harness.NewContext("nobody", "idle")).Verdict;
        var analysis = Harness.Analyzer.Analyze(PipelineHarness.Normalize("no, sé"), Harness.Bundle.Intents.Grammars);

        Assert.False(verdict.Negated);
        Assert.False(analysis.Negated);
    }
}
