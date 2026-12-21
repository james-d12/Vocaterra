using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;

namespace Vocaterra.Nlp.Es.Tests.Analysis;

/// <summary>Agreement and location corrections with a modified subject, or a resident after dónde.</summary>
public class ModifiedSubjectTests
{
    [Theory]
    [InlineData("La hija del pescador venden pescado.", "venden", "vende", ErrorTags.ConjPerson)]
    [InlineData("Las hijas del pescador vende pescado.", "vende", "venden", ErrorTags.ConjPerson)]
    [InlineData("La hija de los pescadores venden pescado.", "venden", "vende", ErrorTags.ConjPerson)]
    [InlineData("Las casas del pueblo son aquí.", "son", "están", ErrorTags.SerEstar)]
    [InlineData("La casa de los niños es allí.", "es", "está", ErrorTags.SerEstar)]
    [InlineData("La tienda del pueblo es en la plaza.", "es", "está", ErrorTags.SerEstar)]
    [InlineData("¿Dónde vive tus amigos?", "vive", "viven", ErrorTags.ConjPerson)]
    [InlineData("donde viven tu hermano", "viven", "vive", ErrorTags.ConjPerson)]
    public void GivenAClearSubject_WhenTheVerbDisagreesOrUsesSerForPlace_ThenOnlyTheVerbIsCorrected(
        string text, string actual, string expected, string tag)
    {
        var normalized = SpanishTextNormalizer.Normalize(text, NormalizationOptions.Analysis);
        var token = Assert.Single(normalized.Tokens, t => t.Text == actual);
        var error = Assert.Single(Analyze(normalized));
        Assert.Equal(new ErrorTag(tag, token.Span, expected, actual), error);
        var correct = text.Replace(actual, expected, StringComparison.Ordinal);
        Assert.Empty(Analyze(SpanishTextNormalizer.Normalize(correct, NormalizationOptions.Analysis)));
    }

    [Theory]
    [InlineData("La mayoría de los niños comen pan.")]
    [InlineData("Una multitud de personas esperan.")]
    [InlineData("El entrenamiento es aquí.")]
    [InlineData("El entrenamiento del equipo es en la plaza.")]
    [InlineData("La mitad de las manzanas son rojas.")]
    [InlineData("La hija del pescador y la madre venden pescado.")]
    [InlineData("La hija del pescador. Venden pescado.")]
    [InlineData("La hija del pescador, ¿venden pescado?")]
    [InlineData("La fiesta del pueblo es aquí.")]
    [InlineData("La cena de los niños es allí.")]
    [InlineData("Las casas son aquí más caras.")]
    [InlineData("Es aquí.")]
    [InlineData("Es aquí donde vivo.")]
    [InlineData("¿Es aquí la fiesta?")]
    [InlineData("¿Dónde compra tus manzanas?")]
    [InlineData("¿Dónde viven su vida?")]
    [InlineData("¿Dónde vive, amigos?")]
    [InlineData("¿Dónde vive, mis amigos?")]
    [InlineData("¿Dónde vive? Mis amigos venden pescado.")]
    [InlineData("¿Dónde viven tu hermano y tu hermana?")]
    public void GivenAnAmbiguousSubjectOrEvent_WhenAnalyzed_ThenTheLineIsLeftClean(string text)
    {
        Assert.Empty(Analyze(SpanishTextNormalizer.Normalize(text, NormalizationOptions.Analysis)));
    }

    private static IReadOnlyList<ErrorTag> Analyze(NormalizedText text)
    {
        var bundle = GameBundleLocator.Bundle;
        return new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules).Analyze(text).Errors;
    }
}
