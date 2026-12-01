namespace Vocaterra.Nlp.Es.Analysis;

using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;

/// <summary>
/// The negation of the clauses of a Spanish line (Z01b, M103): a clause is a finite verb, and it is negated when a negation word stands right before it, with
/// only clitic pronouns between (<c>no tengo pan</c>, <c>no me gusta el pan</c>, <c>no lo sé</c>, <c>yo nunca voy</c>, <c>no es agua</c>).
/// </summary>
/// <remarks>
/// The negation words are <c>no</c>, <c>nunca</c>, <c>jamás</c> and <c>tampoco</c>. A negation word that is not right before a finite verb negates no clause: the
/// answer particles <c>no</c> and <c>no gracias</c> have no verb, <c>no voy a comprar pan</c> has one clause (<c>voy</c>; the infinitive is no clause of its own).
/// A negation word before another negation word (the spoken «No, no tengo agua», <c>no no tengo agua</c>) is the answer particle and negates no clause of its own; the
/// second one negates the verb. A break of the typed text between the negation word and the verb (a comma or full stop: «No, tengo madera») makes the
/// negation word an answer particle: the clause after it is affirmative. Spoken text has no breaks, so <c>no tengo madera</c> is negated.
/// </remarks>
internal static class SpanishNegation
{
    private static readonly string[] NegationWords = ["no", "nunca", "jamás", "jamas", "tampoco"];

    /// <summary>Whether each finite verb of the line is negated, in line order.</summary>
    public static IReadOnlyList<bool> NegatedClauses(IReadOnlyList<AnalyzedToken> resolved, IReadOnlyList<int> breaks, IAnalysisRules rules)
    {
        var clauses = new List<bool>();
        for (var v = 0; v < resolved.Count; v++)
        {
            var readings = resolved[v].Readings;
            if (readings.Count == 0 || !readings.All(ReadingClasses.IsFiniteVerb))
            {
                continue;
            }

            clauses.Add(IsNegated(resolved, v, breaks, rules));
        }

        return clauses;
    }

    private static bool IsNegated(IReadOnlyList<AnalyzedToken> resolved, int verb, IReadOnlyList<int> breaks, IAnalysisRules rules)
    {
        var i = verb - 1;
        while (i >= 0 && IsClitic(resolved[i], rules))
        {
            i--;
        }

        if (i < 0 || !IsNegationWord(resolved[i].Token.Text))
        {
            return false;
        }

        // A break between the negation word and the verb: «No, tengo madera», the negation word is an answer.
        foreach (var mark in breaks)
        {
            if (mark > i && mark <= verb)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsNegationWord(string text)
    {
        return Array.IndexOf(NegationWords, text) >= 0;
    }

    private static bool IsClitic(AnalyzedToken token, IAnalysisRules rules)
    {
        return token.Readings.Count > 0
            && token.Readings.All(r => r.Pos == LexiconSchema.Pronoun && (rules.IsPreverbalPronoun(r.Lemma) || rules.IsClitic(r.Lemma)));
    }
}
