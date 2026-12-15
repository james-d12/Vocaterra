using System.Collections.Frozen;

namespace Vocaterra.Nlp.Es.Analysis;

/// <summary>Small closed Spanish word classes that the lexicon schema cannot express: determiner adjectives, subject pronouns and similar (moved from the engine in M53).</summary>
internal static class WordClasses
{
    private static readonly FrozenSet<string> DeterminerAdjectives = new[]
    {
        "mucho", "poco", "otro", "varios", "todo", "cuánto", "mi", "tu", "su", "nuestro", "vuestro", "este", "ese", "aquel",
    }.ToFrozenSet(StringComparer.Ordinal);

    // The determiner adjectives that make a noun phrase definite: the possessives and the demonstratives (M56).
    private static readonly FrozenSet<string> DefiniteDeterminerAdjectives = new[]
    {
        "mi", "tu", "su", "nuestro", "vuestro", "este", "ese", "aquel",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly string[] SubjectPronounList =
    [
        "yo", "tú", "él", "ella", "usted", "nosotros", "nosotras", "vosotros", "vosotras", "ellos", "ellas", "ustedes",
    ];

    private static readonly FrozenSet<string> SubjectPronouns = SubjectPronounList.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> Clitics = new[] { "me", "te", "se", "lo", "la", "los", "las", "le", "nos", "os", "les" }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> FeminineNounsTakingEl = new[]
    {
        "agua", "arma", "hacha", "águila", "alma", "aula", "hada", "hambre", "área", "ala",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>True for adjectives that behave as determiners: quantifiers, possessives and demonstratives.</summary>
    public static bool IsDeterminerAdjective(string lemma)
    {
        return DeterminerAdjectives.Contains(lemma);
    }

    /// <summary>True for the determiner adjectives that make a noun phrase definite: possessives and demonstratives (<c>mi casa</c>, <c>esta casa</c>).</summary>
    public static bool IsDefiniteDeterminerAdjective(string lemma)
    {
        return DefiniteDeterminerAdjectives.Contains(lemma);
    }

    /// <summary>The personal pronouns that can be the explicit subject of a verb, in listing order.</summary>
    public static IReadOnlyList<string> SubjectPronounLemmas => SubjectPronounList;

    /// <summary>True for personal pronouns that can be the explicit subject of a verb.</summary>
    public static bool IsSubjectPronoun(string lemma)
    {
        return SubjectPronouns.Contains(lemma);
    }

    /// <summary>True for object pronouns that may sit between a subject pronoun and its verb.</summary>
    public static bool IsClitic(string lemma)
    {
        return Clitics.Contains(lemma);
    }

    /// <summary>M154: true for the clitics that make a clause with a verb of any person (<c>te vemos</c>, <c>os veo</c>, <c>lo vemos</c>); <c>me</c>, <c>se</c> and <c>nos</c> need the verb's person.</summary>
    public static bool IsClauseCliticOfAnyVerb(string lemma)
    {
        return lemma is "te" or "os" or "lo" or "la" or "los" or "las" or "le" or "les";
    }

    /// <summary>True for feminine singular nouns that take <c>el</c>/<c>un</c> because they start with a stressed a sound.</summary>
    public static bool TakesElBeforeFeminine(string lemma)
    {
        return FeminineNounsTakingEl.Contains(lemma);
    }
}
