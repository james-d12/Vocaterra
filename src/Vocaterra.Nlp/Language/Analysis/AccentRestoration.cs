namespace Vocaterra.Nlp.Language.Analysis;

using Vocaterra.Nlp.Core.Stages;

/// <summary>
/// Names the accented spelling of a word that the analysis read as an accented word although the learner wrote it without the accent (<c>esta</c> read as <c>está</c> in
/// <c>dónde esta el árbol</c>), so that a recast can restore the accent as it does for a word the lexicon lacks as spelled (<c>arbol</c>). Nothing about the accent is an
/// error: the analysis does not report it, and only a recast that is built for another reason uses this.
/// </summary>
public static class AccentRestoration
{
    /// <summary>
    /// Returns, for each token of the analysis that is spelled without an accent, is a lexicon form and was read as one accented word, the position of the token in the text
    /// (<c>Token.Span.Start</c>) and that accented spelling. When <see cref="AnalysisResult.Words"/> is populated, the choice comes directly from the reading the resolver
    /// picked (so slot-grammar bindings and analysis choices are respected); otherwise it falls back to <see cref="AccentVariantChoice"/>. A token with two accented
    /// spellings matching its reading is left out.
    /// </summary>
    /// <param name="lexicon">The lexicon the words are looked up in.</param>
    /// <param name="analysis">The analysis of the text.</param>
    /// <param name="rules">The language's analysis rules (<see cref="IAnalysisRules"/>), used only when <see cref="AnalysisResult.Words"/> is null.</param>
    public static IReadOnlyDictionary<int, string> SpellingsFor(Lexicon.Lexicon lexicon, AnalysisResult analysis, IAnalysisRules? rules = null)
    {
        ArgumentNullException.ThrowIfNull(lexicon);
        ArgumentNullException.ThrowIfNull(analysis);
        if (analysis.Words is { Count: > 0 } words && words.Count == analysis.Tokens.Count)
        {
            return SpellingsFromResolvedWords(lexicon, analysis.Tokens, words);
        }

        ArgumentNullException.ThrowIfNull(rules);
        var found = new List<IReadOnlyList<Lexicon.AccentVariant>>(analysis.Tokens.Count);
        foreach (var token in analysis.Tokens)
        {
            found.Add(token.Readings.Count == 0 ? [] : lexicon.LookupWithAccentVariants(token.Token.Text).Variants);
        }

        var readings = found.Select(static variants => (IReadOnlyList<LexicalFeatures>)[.. variants.Select(static v => v.Reading)]).ToList();
        var chosen = new AccentVariantChoice(rules).Choose(analysis.Tokens, readings, _ => false);
        var spellings = new Dictionary<int, string>();
        for (var i = 0; i < analysis.Tokens.Count; i++)
        {
            if (chosen[i] is not { Count: > 0 } picked)
            {
                continue;
            }

            var forms = found[i].Where(v => picked.Contains(v.Reading)).Select(static v => v.Form).Distinct(StringComparer.Ordinal).ToList();
            if (forms.Count == 1)
            {
                spellings[analysis.Tokens[i].Token.Span.Start] = forms[0];
            }
        }

        return spellings;
    }

    private static Dictionary<int, string> SpellingsFromResolvedWords(
        Lexicon.Lexicon lexicon,
        IReadOnlyList<AnalyzedToken> tokens,
        IReadOnlyList<ResolvedWord> words)
    {
        var spellings = new Dictionary<int, string>();
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            var word = words[i];
            if (token.Readings.Count == 0
                || word.Role != WordRole.Word
                || word.Reading is not { } reading
                || token.Readings.Contains(reading))
            {
                continue;
            }

            var variants = lexicon.LookupWithAccentVariants(token.Token.Text).Variants;
            if (variants.Count == 0)
            {
                continue;
            }

            var forms = variants
                .Where(v => v.Reading == reading)
                .Select(static v => v.Form)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (forms.Count == 1)
            {
                spellings[token.Token.Span.Start] = forms[0];
            }
        }

        return spellings;
    }
}
