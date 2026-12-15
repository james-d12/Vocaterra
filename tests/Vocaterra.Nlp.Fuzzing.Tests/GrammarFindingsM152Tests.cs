using Vocaterra.Nlp.Fuzzing.Tests.Generation;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;
using Vocaterra.Nlp.Language.Lexicon;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>
/// M152, three generator fixes for the fuzz soak's grammar findings; the analyzer and the oracles are unchanged. (1) O4 seed <c>67hnmEYmuQV5</c>: <c>sí ellas podan escolar</c>,
/// podar before a noun that is also an infinitive (M91 re-rolled only an item drawn as a verb). (2) O4 seed <c>64w1kOJzrut1</c>: <c>buenas grandes pizzas asquerosas famoso</c>,
/// the word-order mutation put a word that can be an adjective right behind the noun, where the grammar binds it as the pattern's last [ADJ] (a mutation fix). (3) O3 seed <c>9bsqxl_sAPE4</c>: <c>eso sois comida</c>, a verb drawn at random after a neuter demonstrative.
/// </summary>
public sealed class GrammarFindingsM152Tests
{
    private static readonly PipelineHarness Harness = PipelineHarness.Shared;

    private static readonly string[] PodarForms = ["podo", "podas", "poda", "podamos", "podáis", "podan", "podes", "pode", "podé", "podés"];

    [Fact]
    public void TheCaseOfSeed67hnmEYmuQV5_NoLongerDrawsPodarBeforeANounThatIsAlsoAnInfinitive()
    {
        var mutation = MutationGen.Build(Harness, new MutationCase(MutationKind.ConjPerson, 922703739040372));
        if (mutation is null)
        {
            return;
        }

        Assert.NotEqual("sí ellas podan escolar", mutation.Source.NormalizedText);
    }

    [Fact]
    public void PodarIsNeverRealisedBeforeAWordThatCanBeAnInfinitive()
    {
        var pattern = GrammarPattern.Parse("[INTERJ]? [PRON]? [VERB:podar] [NOUN:item]");
        var realised = 0;
        for (var seed = 1UL; seed <= 3000; seed++)
        {
            var sentence = SentenceGen.Realize(Harness, new SentenceRecipe("catalog", pattern, seed));
            if (sentence is null)
            {
                continue;
            }

            realised++;
            var words = sentence.NormalizedText.Split(' ');
            for (var i = 0; i + 1 < words.Length; i++)
            {
                var infinitive = Harness.Words.Lexicon.Lookup(words[i + 1]).Any(static r => r is { Pos: LexiconSchema.Verb, Person: null, Tense: null, Mood: null });
                Assert.False(Array.IndexOf(PodarForms, words[i]) >= 0 && infinitive, $"seed {seed}: '{sentence.NormalizedText}'");
            }
        }

        Assert.True(realised > 500, $"Only {realised} of 3000 draws were realised.");
    }

    [Fact]
    public void TheCaseOfSeed64w1kOJzrut1_NoLongerMovesTheAdjectiveInFrontOfANounWhoseNextWordCanBeAnAdjective()
    {
        var mutation = MutationGen.Build(Harness, new MutationCase(MutationKind.WordOrder, 911444656810));
        if (mutation is null)
        {
            return;
        }

        Assert.NotEqual("buenas grandes pizzas asquerosas famoso", mutation.Source.NormalizedText);
    }

    [Fact]
    public void TheNeuterDemonstrativesGetAThirdPersonSingularCopula()
    {
        var pattern = GrammarPattern.Parse("(no)? (eso|esto) [VERB:ser] (agua|pan|comida):object");
        var realised = 0;
        for (var seed = 1UL; seed <= 1000; seed++)
        {
            var sentence = SentenceGen.Realize(Harness, new SentenceRecipe("catalog", pattern, seed));
            if (sentence is null)
            {
                continue;
            }

            realised++;
            Assert.Contains(sentence.NormalizedText.Split(' ').SkipWhile(static w => w is not ("eso" or "esto")).ElementAt(1), new[] { "es", "fue", "era" });
        }

        Assert.True(realised > 500, $"Only {realised} of 1000 draws were realised.");
    }

    // O3 seed bdh2bD_Aaao1: no fueron comida, a plural ser (no subject) before a singular mass noun.
    [Fact]
    public void ASerWithoutASubjectBeforeASingularLiteralNounIsThirdPersonSingular()
    {
        var pattern = GrammarPattern.Parse("(no)? [VERB:ser] (agua|madera|fruta|pan|comida):object");
        var realised = 0;
        for (var seed = 1UL; seed <= 1000; seed++)
        {
            var sentence = SentenceGen.Realize(Harness, new SentenceRecipe("catalog", pattern, seed));
            if (sentence is null)
            {
                continue;
            }

            realised++;
            var words = sentence.NormalizedText.Split(' ');
            if (words[..^2].Any(static w => w is not "no"))
            {
                // A subject pronoun the realiser put in front of the verb (nosotros somos agua) agrees with it.
                continue;
            }

            Assert.True(new[] { "es", "fue", "era" }.Contains(words[^2]), $"seed {seed}: {sentence.NormalizedText}");
        }

        Assert.True(realised > 500, $"Only {realised} of 1000 draws were realised.");
    }
}
