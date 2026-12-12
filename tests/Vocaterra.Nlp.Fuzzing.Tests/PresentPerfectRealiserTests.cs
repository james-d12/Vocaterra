using Vocaterra.Nlp.Fuzzing.Tests.Generation;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;
using SlotGrammarType = Vocaterra.Nlp.Language.SlotGrammar.SlotGrammar;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>
/// M141 (DY02): the sentence realiser knows the present perfect, so O3 neither builds a perfect that the checker then flags nor misses one it should clean. A perfect written
/// into a pattern beside a past or a future marker is wrong by construction (<c>ayer he comido</c>: the preterite; <c>mañana he comido</c>: <c>ir a</c>), and so is a conjugated
/// <c>[VERB]</c> right after the auxiliary (<c>he como</c>); both are drawn again. A perfect with a present marker or none is realised, and is correct for the analyzer.
/// </summary>
public sealed class PresentPerfectRealiserTests
{
    private static readonly PipelineHarness Harness = PipelineHarness.Shared;

    [Theory]
    [InlineData("ayer he comido [ART]? [NOUN:item]", "perfect-with-past-or-future-marker")]
    [InlineData("la semana pasada hemos hablado", "perfect-with-past-or-future-marker")]
    [InlineData("mañana ha comido [ART]? [NOUN:item]", "perfect-with-past-or-future-marker")]
    [InlineData("he [VERB:comer] [ART]? [NOUN:item]", "finite-verb-after-auxiliary")]
    [InlineData("[PRON] ha [VERB:comer] [ART]? [NOUN:item]", "finite-verb-after-auxiliary")]
    public void APerfectThatTheMarkersContradictIsDrawnAgain(string patternText, string reason)
    {
        var diagnostics = new FuzzDiagnostics();
        var pattern = GrammarPattern.Parse(patternText);
        for (var seed = 1UL; seed <= 20; seed++)
        {
            Assert.Null(SentenceGen.Realize(Harness, new SentenceRecipe("skeleton", pattern, seed), diagnostics: diagnostics));
        }

        Assert.Equal(20, diagnostics.Get($"skip:{reason}"));
    }

    [Theory]
    [InlineData("hoy he comido [ART]? [NOUN:item]")]
    [InlineData("esta mañana hemos hablado")]
    [InlineData("ya ha comido [ART]? [NOUN:item]")]
    [InlineData("he comido [ART]? [NOUN:item] (hoy|esta semana)?")]
    public void APerfectWithAPresentMarkerOrNoneIsRealisedAndCorrect(string patternText)
    {
        var pattern = GrammarPattern.Parse(patternText);
        var grammar = SlotGrammarType.Parse(pattern.Render());
        var realised = 0;
        for (var seed = 1UL; seed <= 20; seed++)
        {
            if (SentenceGen.Realize(Harness, new SentenceRecipe("skeleton", pattern, seed)) is not { } sentence)
            {
                continue;
            }

            realised++;
            var analysis = Harness.Analyzer.Analyze(PipelineHarness.Normalize(sentence.Text), [grammar]);
            Assert.True(analysis.Errors.Count == 0, $"{sentence.Text}: {string.Join("; ", analysis.Errors.Select(static e => $"{e.Tag} {e.Actual}->{e.Expected}"))}");
        }

        Assert.True(realised >= 10, $"Only {realised} of 20 realised for {patternText}.");
    }
}
