namespace Vocaterra.Nlp.Es.Analysis;

using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Morphology;

/// <summary>
/// The person of each clause of a Spanish line (M105, <see cref="IAnalysisRules.ClausePersonErrors"/>). The agreement checker agrees a verb with an explicit subject
/// pronoun (<c>yo quieres pan</c>), and a lone <c>quieres agua</c> is a sentence put to the listener, so neither is a mistake in a line of one clause. In a line of
/// several, a clause with no subject of its own is the speaker's, as the clause beside it shows: «quieres comprar pan, pero no tengo monedas» and «quiero comprar pan,
/// pero no tienes monedas» say <c>quieres</c> and <c>tienes</c> where the speaker means <c>quiero</c> and <c>tengo</c>.
/// </summary>
/// <remarks>
/// A finite verb is flagged when every reading it has is a second-person declarative form (not an imperative, which shares its spelling with the third person, and not
/// a subjunctive), another clause of the line has a first-person singular verb, and the clause is none of: one a question mark ends («tengo pan, ¿tienes agua?»,
/// «¿tienes agua? quiero pan»: put to the listener); one with a subject pronoun of its own before or after the verb (<c>quiero pan y tú tienes agua</c>); one a question
/// word or a subordinator opens (<c>quiero que tengas pan</c>, <c>quiero pan porque tienes agua</c>), whose subject is its own; or one next to an alternative with <c>o</c> (<c>comes pan o yo como fruta</c>). Two clauses count as such only when a typed break or a conjunction (<c>y</c>, <c>pero</c>...) stands between their verbs, so a string of words with no joint is left alone, and a <c>como</c> that is the question word is no first-person clause. A clause begins after the last
/// break of the typed text or the last finite verb before it. Spoken text carries no marks, so a spoken line is read as a statement. The expected form is the verb
/// in the first person singular, in the verb's own tense; a word that already has a person error gets no second one.
/// </remarks>
internal static class SpanishClausePerson
{
    private static readonly string[] Subordinators = ["que", "porque", "si", "cuando", "aunque", "mientras", "pues", "como", "donde", "adonde", "cuanto"];

    public static IReadOnlyList<ErrorTag> Errors(
        IReadOnlyList<AnalyzedToken> resolved,
        IReadOnlyList<int> breaks,
        IReadOnlyList<int> questions,
        IReadOnlyList<ErrorTag> found,
        IMorphology morphology,
        IAnalysisRules rules)
    {
        var verbs = new List<int>();
        for (var i = 0; i < resolved.Count; i++)
        {
            var readings = resolved[i].Readings;
            if (readings.Count > 0 && readings.All(ReadingClasses.IsFiniteVerb))
            {
                verbs.Add(i);
            }
        }

        var anchors = verbs.Where(v => resolved[v].Readings.All(IsFirstSingular) && !IsOpener(resolved[v].Token.Text, rules)).ToList();
        if (verbs.Count < 2 || anchors.Count == 0)
        {
            return [];
        }

        var errors = new List<ErrorTag>();
        for (var n = 0; n < verbs.Count; n++)
        {
            var verb = verbs[n];
            var second = resolved[verb].Readings.Where(IsSecondDeclarative).ToList();
            if (second.Count == 0 || second.Count != resolved[verb].Readings.Count)
            {
                continue;
            }

            var token = resolved[verb].Token;
            if (found.Any(e => e.Tag == ErrorTags.ConjPerson && e.Span.Start < token.Span.End && token.Span.Start < e.Span.End))
            {
                continue;
            }

            var start = Math.Max(n > 0 ? verbs[n - 1] + 1 : 0, breaks.Where(b => b <= verb).DefaultIfEmpty(0).Max());
            var end = breaks.Where(b => b > verb).DefaultIfEmpty(resolved.Count).Min();
            if (!anchors.Exists(a => Joined(resolved, breaks, Math.Min(a, verb), Math.Max(a, verb))))
            {
                continue;
            }

            var next = n + 1 < verbs.Count ? verbs[n + 1] : resolved.Count;
            if (questions.Any(q => q >= verb && q < end) || HasOwnSubject(resolved, start, verb, end, rules) || HasAlternative(resolved, n > 0 ? verbs[n - 1] + 1 : 0, next))
            {
                continue;
            }

            var reading = second[0];
            var expected = morphology.Conjugate(reading.Lemma, "1", LexiconSchema.Singular, reading.Tense ?? LexiconSchema.Present);
            errors.Add(new ErrorTag(ErrorTags.ConjPerson, token.Span, expected ?? string.Empty, token.Text));
        }

        return errors;
    }

    private static bool IsFirstSingular(LexicalFeatures reading) => reading is { Person: "1", Number: LexiconSchema.Singular };

    private static bool IsSecondDeclarative(LexicalFeatures reading) =>
        reading is { Person: "2", Number: LexiconSchema.Singular } && reading.Mood is not (LexiconSchema.Imperative or LexiconSchema.Subjunctive);

    // «como te llamas»: como is the question word here, not the verb comer, and no first-person clause.
    private static bool IsOpener(string text, IAnalysisRules rules) => rules.IsQuestionWord(text) || Array.IndexOf(Subordinators, text) >= 0;

    // The two clauses are joined as clauses: a typed break or a coordinating conjunction stands between their verbs (word salad has neither).
    private static bool Joined(IReadOnlyList<AnalyzedToken> resolved, IReadOnlyList<int> breaks, int first, int second)
    {
        if (breaks.Any(b => b > first && b <= second))
        {
            return true;
        }

        for (var i = first + 1; i < second; i++)
        {
            if (resolved[i].Token.Text is "y" or "e" or "pero" or "sino" or "ni" or "pues" or "además")
            {
                return true;
            }
        }

        return false;
    }

    // «comes pan o yo como fruta»: an alternative between clauses (o, u) puts the speaker and the listener side by side, as «tú o yo» does; it is left alone.
    private static bool HasAlternative(IReadOnlyList<AnalyzedToken> resolved, int from, int to)
    {
        for (var i = from; i < to; i++)
        {
            if (resolved[i].Token.Text is "o" or "u")
            {
                return true;
            }
        }

        return false;
    }

    // A subject pronoun, a question word or a subordinator in the clause before the verb, or a subject pronoun right after it (tienes tú).
    private static bool HasOwnSubject(IReadOnlyList<AnalyzedToken> resolved, int start, int verb, int end, IAnalysisRules rules)
    {
        for (var i = start; i < verb; i++)
        {
            var text = resolved[i].Token.Text;
            if (rules.IsSubjectPronoun(text) || rules.IsQuestionWord(text) || Array.IndexOf(Subordinators, text) >= 0)
            {
                return true;
            }
        }

        return verb + 1 < end && rules.IsSubjectPronoun(resolved[verb + 1].Token.Text);
    }
}
