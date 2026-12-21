namespace Vocaterra.Nlp.Language.Analysis;

using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Packs;
using Vocaterra.Nlp.Language.SlotGrammar;

/// <summary>
/// Chooses one word class for every token that the lexicon reads as several (a part-of-speech homograph such as <c>libro</c>, a noun and a form of
/// <c>librar</c>), so that the agreement checks run on one reading of each word instead of on all of them. Pure and deterministic.
/// </summary>
/// <remarks>
/// <para>
/// A word class is the part of speech of a reading, with finite verbs apart from infinitives and participles (see <see cref="WordClass"/>). Before those steps, a
/// word that is spelled without an accent and is a lexicon form (<c>esta</c>) may be read as an accented spelling of the same letters (<c>está</c>); see below.
/// The resolver removes readings from each token in three steps. A step never removes the last reading of a token, so a rule that does not fit a word leaves it alone.
/// </para>
/// <list type="number">
/// <item><description>
/// <b>Local syntax.</b> Rules over neighbouring words, repeated until nothing changes. They fire on a word only when every reading it still has is of the kind that
/// triggers them (an article, not <c>la</c> the clitic), and they narrow the neighbour only when one of its readings fits. After an article, numeral or possessive
/// come further determiners and adjectives and then the head of the phrase, which is a noun when the word can be one (<c>una buena lanza</c>); an adjective that does not
/// follow a noun is prenominal, so the word after it is a noun (<c>correcto paseo</c>); a quantifier that is also an adverb (<c>mucho</c>) before a noun is the
/// determiner, and so is the adjective-and-adverb or adjective-and-pronoun word before a noun that cannot be a verb (<c>temprano pasillo</c>), unless it is an adverb
/// that goes before nouns (<c>solo agua</c>); the word after a subject pronoun or a clitic, skipping adverbs and clitics, is a verb, and so is the word after
/// <c>dónde</c> or <c>cómo</c> when it can be one (<c>¿dónde son las casas?</c>, M56), past the pronouns that stand before a verb (<c>¿cómo se llamas?</c>, M59); a
/// preposition of elapsed time that is also a verb (<c>hace</c>) is the preposition only before a phrase of time (<c>hace dos días</c>) and the verb elsewhere
/// (<c>¿qué hace?</c>, M59); the word after a preposition
/// and the complement of a copula are not finite verbs, except a verb after <c>ir a</c> (<c>voy a como</c>, M49) that is nothing else but an adverb, a conjunction or a
/// preposition (<c>va a hace</c>, M59); an interjection reading is the last resort; and a determiner adjective beats an adjective of its own
/// spelling (<c>sus</c> beside <c>su</c>). These rules are what keeps the third step from hiding a real mistake: <c>un lanza</c> and <c>dos libro</c> are mistakes
/// because the word after the determiner can only be the noun, and <c>yo lanza</c> is a person mistake because the word after the pronoun can only be the verb.
/// M58: a lexicon noun may also carry a learner's slip, the regular cell of an irregular verb its spelling is (<c>costa</c> for <c>cuesta</c>, the stem change missed),
/// which the analyzer adds after the noun's readings. The rules above read it like any verb reading (<c>yo jugo</c>, <c>me costa</c>: the verb), and two rules read it
/// alone: after the interrogative quantifier, a word whose noun reading the quantifier cannot agree with is the slip (<c>cuánto costa</c>, not <c>cuánta costa</c>); and
/// after the noun of a phrase that opens the utterance, a word whose slip is a finite verb of the third person is the slip (<c>el pan costa dos monedas</c>; since
/// M66 of either number, <c>los panes costa</c>).
/// M62: a word that is an adjective and also a noun (and no finite verb), right after the noun of a phrase that a determiner opens and agreeing with that noun and
/// its determiners, is that noun's adjective (<c>las manzanas rojas son caras</c>); a word that is an adjective of a kind that goes after its noun (<see cref="IAnalysisRules.IsPostnominalAdjective"/>: the
/// colours) and also a noun, right before a word that can only be a noun that it and the determiners before it agree with, is the adjective put before its noun
/// (<c>tres rojas manzanas</c>, <c>una roja manzana</c>), so the word-order check sees it; the word after an adverb of degree (<see cref="IAnalysisRules.IsDegreeAdverb"/>: <c>muy</c>, <c>tan</c>) is no noun (<c>es muy cara</c>); and a finite
/// form of a copula that is also a noun (<c>son</c>, <c>era</c>), right after the noun of a phrase that a determiner opens and before a word that can be an adjective,
/// is the copula (<c>las manzanas son caras</c>), so the predicate adjective is agreed with its subject.
/// M66: a word that is a noun and a finite verb of the third person in the indicative (and no adjective), right after the noun of the phrase that opens the
/// utterance and its adjectives, is the verb (<c>las manzanas cuesta una moneda</c>), unless <c>y</c>, <c>e</c>, <c>o</c> or <c>u</c> follows it (a list); a form of a
/// copula that is also a noun right after the interrogative quantifier is the copula (<c>¿cuánto son?</c>); and a word right after a modal
/// (<see cref="IAnalysisRules.IsModalVerb"/>: <c>poder</c>, <c>querer</c>, <c>deber</c>, <c>necesitar</c>, <c>tener que</c>) that can be a finite verb of the
/// indicative is that verb, the learner's slip for the infinitive, where its other readings cannot stand there: a noun or an adjective after a modal that takes no
/// noun (<c>puedo pago</c>), a noun before a word that can only be a noun (<c>quiero vendo madera</c>), and a conjunction or an adverb before a phrase opened by a
/// determiner, <c>más</c> or a likely bare object (<c>debo como más fruta</c>, <c>quiero como pan</c>); a noun the modal may take stays to the fallback (<c>quiero vino</c>, <c>necesito pago</c>).
/// M73: a word that is a noun and a finite verb right after the interrogative quantifier in any of its forms is the verb before a neuter pronoun
/// (<see cref="IAnalysisRules.IsNeuterPronoun"/>: <c>¿cuántas cuesta todo?</c>), and before a phrase a determiner opens where its noun cannot agree with the quantifier.
/// </description></item>
/// <item><description>
/// <b>Grammar bindings.</b> When a slot grammar matched the whole utterance, every token was consumed by a grammar element, and that element names the reading:
/// <c>[NOUN:item]</c> keeps the noun readings, <c>[VERB:comprar]</c> the readings of that verb, the implicit leading subject its pronoun readings, a literal that matched
/// through a lemma (<c>querer</c> for <c>quiero</c>) the readings of that lemma, and a literal spelled like the word (<c>lanza</c>, <c>tardes</c>) nothing, because the
/// author wrote a form and not a reading. A word bound only to <c>[WORD]</c> elements is a name: it is a proper noun, which is no class the checks know, so it keeps
/// no reading at all and takes part in no agreement check, whatever the lexicon says about its spelling. A word that tied parses read in different ways (two optional elements that compete for it) keeps what any of them accepts.
/// The bindings come after the local rules, which then run once more: a slot grammar ignores agreement and accepts a modifier where a noun is needed, so where the
/// two disagree the neighbouring words win (<c>yo lanza</c> matches <c>[VERB:lanzar]? [ART]? [NOUN:spell]</c> with the noun, and is still a mistake of person).
/// </description></item>
/// <item><description>
/// <b>Charitable fallback.</b> The words that are still ambiguous are assigned the class combination that makes the checks report the fewest errors; the caller
/// supplies the cost of a reading, which is the number of errors and, for the analyzer, a penalty for a past-time adverb with no verb at all, so that a verb form
/// beside <c>ayer</c> is not read as a noun just to make its tense mistake disappear, and half an error for a word read as a learner's slip (M58), which is dearer
/// than a reading the checks find nothing wrong with and cheaper than one with another mistake. Ties go to the combination that takes the earlier class in reading order. Up to <see cref="MaxExhaustiveCombinations"/> combinations are tried exhaustively in
/// lexicographic order; a longer sentence is settled by coordinate descent (word by word, left to right, at most <see cref="MaxDescentPasses"/> passes).
/// </description></item>
/// </list>
/// <para>
/// <b>Accent variants (step 0).</b> A learner who types without accents writes <c>esta</c> for <c>está</c>, <c>el</c> for <c>él</c>, <c>tu</c> for <c>tú</c>, <c>se</c>
/// for <c>sé</c>, and the lexicon has both spellings as words. The analyzer hands the resolver the readings of the accented spellings next to those of the word as
/// typed, and <see cref="AccentVariantChoice"/> decides first, from the neighbouring words, which of the two sets the word has; the word as typed is the default, so a word
/// that the context does not contradict is read as spelled. A word that a slot grammar binds, and a name, keep the reading the grammar matched. Nothing is reported to the
/// learner for the choice: there is no accent error tag, and a recast restores the accent (<see cref="AccentRestoration"/>) as it does for a word the lexicon lacks as spelled (<c>arbol</c>).
/// </para>
/// <para>
/// What the resolver cannot do: two verbs that share a form (<c>fue</c> is <c>ir</c> and <c>ser</c>) are one class, so a copula check still sees the copula; and a
/// sentence that is a mistake under one reading and correct under another, with nothing in the neighbouring words or in a grammar to prefer either
/// (<c>ayer … intenciones parte</c>, where <c>parte</c> is a noun or a verb), is read the charitable way.
/// </para>
/// </remarks>
internal static class ReadingResolver
{
    /// <summary>The most class combinations tried exhaustively for one sentence.</summary>
    public const int MaxExhaustiveCombinations = 256;

    /// <summary>The most passes of coordinate descent for a sentence with more combinations than <see cref="MaxExhaustiveCombinations"/>.</summary>
    public const int MaxDescentPasses = 4;

    private const int MaxRulePasses = 4;

    /// <summary>
    /// Returns the tokens with the readings narrowed to one word class each. A token that no step narrows keeps all its readings, and an unknown token (no readings)
    /// is returned as it is.
    /// </summary>
    /// <param name="tokens">The tokens with every lexicon reading.</param>
    /// <param name="match">The best slot grammar match over <paramref name="tokens"/>, or null when no grammar matched.</param>
    /// <param name="cost">The cost of a resolved reading of the whole sentence: the number of distinct errors the checks report for it, plus whatever the caller charges for a reading it finds implausible. The fallback takes the cheapest reading.</param>
    /// <param name="accentVariants">For each token, the readings of the accented spellings of a plain lexicon form, or none; the resolver replaces the readings of the token by them when the context calls for it (see the remarks).</param>
    /// <param name="rules">The language's analysis rules: its closed word classes and word lists (M34).</param>
    /// <param name="folding">The language's folding, which the resolver compares literals and surfaces with (M34).</param>
    /// <param name="slips">
    /// For each token, the readings among its own that are a learner's slip besides the lexicon's (M58: <c>costar</c> for <c>costa</c>), or none; null when no token has
    /// any. Only the rule after a noun phrase that opens the utterance reads them; the caller's cost weighs them in the fallback.
    /// </param>
    /// <param name="trace">Optional trace collector for rule firings and charitable-search evaluation count, or null for zero overhead.</param>
    /// <param name="breaks">Indexes of tokens following a clause boundary, when captured by the normalizer.</param>
    public static IReadOnlyList<AnalyzedToken> Resolve(
        IReadOnlyList<AnalyzedToken> tokens,
        IReadOnlyList<IReadOnlyList<LexicalFeatures>> accentVariants,
        SlotGrammarMatch? match,
        Func<IReadOnlyList<AnalyzedToken>, int> cost,
        IAnalysisRules rules,
        ILexiconFolding folding,
        IReadOnlyList<IReadOnlyList<LexicalFeatures>>? slips = null,
        AnalysisTrace? trace = null,
        IReadOnlyList<int>? breaks = null)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(accentVariants);
        ArgumentNullException.ThrowIfNull(cost);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(folding);
        var state = new State(tokens, accentVariants, rules, folding, slips, trace, breaks);
        if (match is not null)
        {
            // Names keep no reading before any rule looks at them, so a name's lexicon readings cannot narrow its neighbours.
            state.ClearNames(match);
        }

        state.ChooseAccentVariants(match);

        state.ApplyLocalSyntax();
        if (match is not null)
        {
            state.ApplyGrammar(match);
            state.ApplyLocalSyntax();
        }

        state.ResolveInitialModal();
        state.ResolveFinalAdjective();
        return state.ChooseCharitably(cost);
    }

    private sealed class State
    {
        private readonly IReadOnlyList<AnalyzedToken> _tokens;
        private readonly IReadOnlyList<IReadOnlyList<LexicalFeatures>> _variants;
        private readonly List<LexicalFeatures>[] _candidates;
        private readonly IAnalysisRules _rules;
        private readonly ILexiconFolding _folding;
        private readonly TypedMatching _typed;
        private readonly IReadOnlyList<IReadOnlyList<LexicalFeatures>>? _slips;
        private readonly AnalysisTrace? _trace;
        private readonly IReadOnlyList<int>? _breaks;

        public State(
            IReadOnlyList<AnalyzedToken> tokens,
            IReadOnlyList<IReadOnlyList<LexicalFeatures>> variants,
            IAnalysisRules rules,
            ILexiconFolding folding,
            IReadOnlyList<IReadOnlyList<LexicalFeatures>>? slips,
            AnalysisTrace? trace,
            IReadOnlyList<int>? breaks)
        {
            _tokens = tokens;
            _variants = variants;
            _slips = slips;
            _trace = trace;
            _breaks = breaks;
            _rules = rules;
            _folding = folding;
            _typed = new TypedMatching(folding, rules);
            _candidates = new List<LexicalFeatures>[tokens.Count];
            for (var i = 0; i < tokens.Count; i++)
            {
                _candidates[i] = [.. tokens[i].Readings];
            }
        }

        private int Count => _candidates.Length;

        // ---- Step 0: accent variants -----------------------------------------------------------------------------------------------

        // Decides every token that has accent variants (see AccentVariantChoice) and gives it their readings in place of those as typed.
        public void ChooseAccentVariants(SlotGrammarMatch? match)
        {
            var chosen = new AccentVariantChoice(_rules).Choose(_tokens, _variants, index => GrammarBinds(match, index));
            for (var i = 0; i < Count; i++)
            {
                if (chosen[i] is { Count: > 0 } readings)
                {
                    _candidates[i].Clear();
                    _candidates[i].AddRange(readings);
                    _trace?.Record("R.accent-variant", i, $"{_tokens[i].Token.Text} -> {readings[0].Pos}:{readings[0].Lemma}");
                }
            }
        }

        // The slot grammar matched the word through one of its readings as typed, so its reading is decided.
        private static bool GrammarBinds(SlotGrammarMatch? match, int index)
        {
            return match is not null && match.Bindings.Any(b => b.TokenIndex == index && !b.Nodes.All(static node => node is WordNode or VocativeNode));
        }

        // ---- Step 1: grammar bindings ----------------------------------------------------------------------------------------------

        public void ClearNames(SlotGrammarMatch match)
        {
            foreach (var index in match.WordTokens)
            {
                if (index >= 0 && index < Count)
                {
                    _candidates[index].Clear();
                }
            }
        }

        public void ApplyGrammar(SlotGrammarMatch match)
        {
            foreach (var binding in match.Bindings)
            {
                if (binding.TokenIndex < 0 || binding.TokenIndex >= Count)
                {
                    continue;
                }

                // A word the best parses read in different ways (two optional elements that compete for it) keeps every reading that one of them accepts.
                var nodes = binding.Nodes;
                if (nodes.All(static node => node is WordNode or VocativeNode))
                {
                    continue;
                }

                var surface = _folding.LenientKey(_tokens[binding.TokenIndex].Token.Text);
                Narrow(binding.TokenIndex, r => nodes.Any(node => Accepts(node, r, surface)), "R.grammar-binding");
            }
        }

        private bool Accepts(GrammarNode node, LexicalFeatures reading, string surface)
        {
            return node switch
            {
                TypedNode typed => _typed.MatchesTyped(reading, typed),

                // A name in a tied parse: the word may be the name whatever its readings are, so the other tied elements decide.
                WordNode or VocativeNode => true,

                // A literal spelled like the word (lanza, muestra, tardes) says nothing about its part of speech: the author wrote a form, not a reading. A literal that
                // matched through a lemma (querer for quiero) keeps the readings of that lemma.
                LiteralNode literal => string.Equals(surface, _folding.LenientKey(literal.Word), StringComparison.Ordinal) || _typed.HasLemma(reading, literal.Word),
                DefaultSubjectNode => reading.Pos == LexiconSchema.Pronoun && _rules.IsSubjectPronoun(reading.Lemma),
                _ => true,
            };
        }

        // ---- Step 2: local syntax --------------------------------------------------------------------------------------------------

        public void ApplyLocalSyntax()
        {
            for (var pass = 0; pass < MaxRulePasses; pass++)
            {
                var changed = false;
                for (var i = 0; i < Count; i++)
                {
                    changed |= ApplyRulesAt(i);
                }

                if (!changed)
                {
                    return;
                }
            }
        }

        private bool ApplyRulesAt(int i)
        {
            var changed = false;
            var next = i + 1;

            // An interjection reading is the last resort: an imported lexicon lists sus and sé as interjections as well, and no check needs them.
            changed |= Narrow(i, r => r.Pos != LexiconSchema.Interjection, "R.drop-interjection");

            // A determiner adjective that an imported lexicon also lists as an adjective of its own (sus beside su) is the determiner.
            if (All(i, r => ReadingClasses.IsDeterminerReading(r, _rules) || r.Pos == LexiconSchema.Adjective))
            {
                changed |= Narrow(i, IsDeterminer, "R.determiner-over-adj");
            }

            // M69: a form of a copula that is also a noun right after the interrogative quantifier in any of its forms is the copula (¿cuántos son?: how many are there,
            // not cuántos sones; ¿cuántos son todo?), as M66 reads it after cuánto below; the noun phrase rule after a determiner would take the noun.
            if (next < Count
                && All(i, r => r.Pos == LexiconSchema.Adjective && _rules.IsInterrogativeQuantifier(r.Lemma))
                && HasReading(next, r => r.Pos == LexiconSchema.Noun)
                && HasReading(next, IsCopulaReading))
            {
                changed |= Narrow(next, IsCopulaReading, "R.copula-after-quantifier");
            }

            // M73 (M69's left point): a word that is a noun and a finite verb right after the interrogative quantifier in any of its forms is the verb before a neuter
            // pronoun (¿cuántas cuesta todo?: costar, whose subject todo is, not the noun phrase cuántas cuestas with no verb), and before a phrase that a determiner
            // opens where its noun cannot agree with the quantifier (¿cuántas cuesta el pan?), as M69 reads it after cuánto below; the noun phrase rule after a
            // determiner would take the noun. A noun that agrees with the quantifier and no neuter pronoun after it stays the noun (¿cuántas cuestas hay?).
            if (next < Count
                && All(i, r => r.Pos == LexiconSchema.Adjective && _rules.IsInterrogativeQuantifier(r.Lemma))
                && HasReading(next, r => r.Pos == LexiconSchema.Noun)
                && HasReading(next, r => ReadingClasses.IsFiniteVerb(r) && !IsSlip(next, r))
                && (NeuterPronounAt(next + 1)
                    || (!HasReading(next, n => n.Pos == LexiconSchema.Noun && HasReading(i, q => Agree(q, n))) && OpensDeterminedPhrase(next + 1))))
            {
                changed |= Narrow(next, r => ReadingClasses.IsFiniteVerb(r) && !IsSlip(next, r), "R.verb-after-quantifier");
            }

            // A noun phrase that starts with a determiner, or with an adjective that starts the utterance (buenos días), has a noun as its head.
            if (IsCertainDeterminer(i) || (i == 0 && IsCertainAdjective(i)))
            {
                changed |= ResolveNounPhraseHead(i);
            }

            // M58: a noun phrase that opens the utterance does not run on into a bare noun. A word right after its noun that is a lexicon noun and, as a learner's slip,
            // a finite verb of the third person and the number of that noun is the verb (el pan costa dos monedas: costar with its stem change missed), so the slip is
            // reported. A real verb form that is also a noun (el pan cuesta) is left to the fallback as before.
            // M66: of either number (los panes costa dos monedas: costar, which the person check then agrees with the phrase, cuestan).
            if (i == 0 && _slips is not null && HasReading(0, IsDeterminer))
            {
                changed |= ResolveSlipAfterOpeningPhrase();
            }

            // M66: nor into a noun that is also a verb of the third person. A word right after its noun that is a lexicon noun and a finite verb of the third person in
            // the indicative, and no adjective, is the verb (las manzanas cuesta una moneda: costar, which the person check then agrees with the phrase, cuestan; before
            // M66 the fallback read the noun cuesta, which hid the mistake). A list said without its commas (el pan vino y agua) is left as it was.
            if (i == 0 && HasReading(0, IsDeterminer))
            {
                changed |= ResolveVerbAfterOpeningPhrase();
            }

            // An adjective that does not follow a word that can be a noun (looking back over the adjectives before it) is prenominal, so a word after it that can be a
            // noun is one (correcto paseo, not correcto and a verb); behind a noun it is one of the adjectives of that noun (guapos prohibidos) and the next word is free.
            if (next < Count && IsCertainAdjective(i) && !FollowsNoun(i) && HasReading(next, r => r.Pos == LexiconSchema.Noun))
            {
                changed |= Narrow(next, r => r.Pos == LexiconSchema.Noun, "R.noun-after-prenominal-adj");
            }

            // A quantifier that is also an adverb (mucho, poco) before a noun, or before adjectives and a noun, is the determiner, because an adverb does not modify a
            // noun. The interrogative cuánto is left to the fallback when the next word can be a finite verb as well (cuánto cuesta: the adverb, then the verb;
            // cuánto dinero: the determiner). M58: when the next word is a verb only as a learner's slip, and a noun that the interrogative cannot agree with as its
            // determiner, it is the verb (cuánto costa: costar with its stem change missed, not cuánta costa), and the interrogative is left to the fallback.
            if (next < Count
                && HasReading(i, r => r.Pos == LexiconSchema.Adjective && _rules.IsDeterminerAdjective(r.Lemma))
                && HasReading(i, r => r.Pos == LexiconSchema.Adverb))
            {
                var head = next;
                while (head < Count && IsCertainAdjective(head))
                {
                    head++;
                }

                var interrogative = HasReading(i, r => _rules.IsInterrogativeQuantifier(r.Lemma));
                if (head < Count && HasReading(head, r => r.Pos == LexiconSchema.Noun) && interrogative && IsSlipVerbAfterQuantifier(i, head))
                {
                    changed |= Narrow(head, r => IsSlip(head, r), "R.slip-after-quantifier");
                }
                else if (head == next && interrogative && HasReading(head, r => r.Pos == LexiconSchema.Noun) && HasReading(head, IsCopulaReading))
                {
                    // M66: a form of a copula that is also a noun right after the interrogative is the copula (¿cuánto son?, ¿cuánto son todo?: ser, which the person
                    // check agrees with todo), as after dónde.
                    changed |= Narrow(head, IsCopulaReading, "R.copula-after-quantifier");
                }
                else if (head == next
                    && interrogative
                    && HasReading(head, r => ReadingClasses.IsFiniteVerb(r) && !IsSlip(head, r))
                    && HasReading(head, r => r.Pos == LexiconSchema.Noun)
                    && !HasReading(head, n => n.Pos == LexiconSchema.Noun && HasReading(i, q => q.Pos == LexiconSchema.Adjective && Agree(q, n)))
                    && OpensDeterminedPhrase(head + 1))
                {
                    // M69: a word that is a noun and a finite verb right after the interrogative, whose noun the interrogative cannot agree with as its determiner, and
                    // before a phrase that a determiner opens, is the verb (¿cuánto cuestas el pan?: costar, which the person check agrees with the phrase, cuesta; not
                    // the adverb and the noun cuestas, slopes), as M58 reads a learner's slip there.
                    changed |= Narrow(head, r => ReadingClasses.IsFiniteVerb(r) && !IsSlip(head, r), "R.verb-after-quantifier");
                }
                else if (head < Count
                    && HasReading(head, r => r.Pos == LexiconSchema.Noun)
                    && !(interrogative && HasReading(head, ReadingClasses.IsFiniteVerb)))
                {
                    changed |= Narrow(i, r => r.Pos == LexiconSchema.Adjective, "R.quantifier-before-noun");
                }
            }

            // A modifier before a noun: a word that is an adjective and also an adverb or a pronoun (temprano, ninguno), and never a noun or a verb, is the adjective
            // before a noun that cannot be a verb. An adverb does not modify a noun and a pronoun does not take one, except the adverbs of IsNounModifyingAdverb
            // (solo agua, más agua).
            if (next < Count
                && HasReading(i, r => r.Pos == LexiconSchema.Adjective)
                && !HasReading(i, r => r.Pos is LexiconSchema.Noun or LexiconSchema.Verb)
                && !HasReading(i, r => r.Pos == LexiconSchema.Adverb && _rules.IsNounModifyingAdverb(r.Lemma))
                && HasReading(next, r => r.Pos == LexiconSchema.Noun)
                && !HasReading(next, ReadingClasses.IsFiniteVerb))
            {
                changed |= Narrow(i, r => r.Pos == LexiconSchema.Adjective, "R.modifier-before-noun");
            }

            // After a subject pronoun or a clitic comes the verb (skipping adverbs and clitics).
            if (IsCertainSubjectPronoun(i) || IsCertainClitic(i))
            {
                var verb = NextContent(next);
                if (verb >= 0)
                {
                    changed |= Narrow(verb, r => r.Pos == LexiconSchema.Verb, "R.verb-after-pronoun-or-clitic");
                }
            }

            // M56: a question word that takes a verb (dónde, cómo) is followed by the verb when the next word can be one: ¿dónde son las casas? is ser, not the noun son,
            // so that the ser/estar check sees it. M59: past the pronouns that stand before a verb (¿cómo se llamas?: the verb, not the noun llamas).
            if (next < Count && _rules.IsVerbSeekingQuestionWord(_tokens[i].Token.Text))
            {
                var verb = next;
                while (verb < Count - 1 && verb - next < ReadingClasses.MaxSkippedBetween && All(verb, r => r.Pos == LexiconSchema.Pronoun && _rules.IsPreverbalPronoun(r.Lemma)))
                {
                    verb++;
                }

                if (HasReading(verb, ReadingClasses.IsFiniteVerb))
                {
                    changed |= Narrow(verb, ReadingClasses.IsFiniteVerb, "R.verb-after-question-word");
                }
            }

            // M59: a preposition of elapsed time that is also a finite verb (hace) is the preposition only before a phrase of time (hace dos días, hace un rato, hace mucho
            // tiempo, hace mucho); elsewhere it is the verb (¿qué hace?, hace pan, hace frío), so that the checks see it and the host reads the verb.
            if (HasReading(i, r => r.Pos == LexiconSchema.Preposition && _rules.IsElapsedTimePreposition(r.Lemma)) && HasReading(i, ReadingClasses.IsFiniteVerb))
            {
                changed |= ElapsedTimePhraseFollows(i)
                    ? Narrow(i, r => r.Pos == LexiconSchema.Preposition, "R.hace-time-vs-verb")
                    : Narrow(i, ReadingClasses.IsFiniteVerb, "R.hace-time-vs-verb");
            }

            // A preposition does not govern a finite verb (a casa, de lanza).
            if (next < Count && IsCertainPreposition(i))
            {
                // M49: after "ir a" a word that is a finite verb and nothing but a conjunction or adverb besides (voy a como) keeps the verb, so that the near-future check
                // sees it; a word that can also be a noun, adjective or pronoun is still the noun phrase (voy a casa). M59: a preposition besides counts as nothing
                // either, since none follows the a of "ir a" (va a hace un hacha: the verb).
                if (IsIrA(i)
                    && HasReading(next, ReadingClasses.IsFiniteVerb)
                    && All(next, r => ReadingClasses.IsFiniteVerb(r) || r.Pos is LexiconSchema.Conjunction or LexiconSchema.Adverb or LexiconSchema.Preposition))
                {
                    changed |= Narrow(next, ReadingClasses.IsFiniteVerb, "R.verb-after-ir-a");
                }
                else
                {
                    changed |= Narrow(next, r => !ReadingClasses.IsFiniteVerb(r), "R.after-preposition");
                }
            }

            // M51: a form of ir that is also a noun (van) right before a word that can only be an infinitive (van tener) is the verb, so that the missing-a check sees it.
            // After a determiner (la van) the noun phrase rules above have already decided.
            if (next < Count
                && !(i > 0 && IsCertainDeterminer(i - 1))
                && HasReading(i, r => ReadingClasses.IsFiniteVerb(r) && _rules.IsNearFutureAuxiliary(r.Lemma) && r.Mood != LexiconSchema.Imperative)
                && All(next, r => r.Pos == LexiconSchema.Verb && r.Person is null))
            {
                changed |= Narrow(i, r => ReadingClasses.IsFiniteVerb(r) && _rules.IsNearFutureAuxiliary(r.Lemma), "R.ir-before-infinitive");
            }

            // M66: a modal takes an infinitive (puedo pagar, quiero vender, tengo que ir), so a word right after it that can be a finite verb of the indicative is the
            // learner's slip for one (puedo pago, quiero vendo madera, debo como más fruta), which the checks report as after ir a, where its other readings cannot stand
            // there (IsFiniteVerbAfterModal); a noun the modal may take stays to the fallback (quiero vino).
            if (ModalComplement(i, out var modal) is var governed and >= 0 && IsFiniteVerbAfterModal(i, governed, modal))
            {
                changed |= Narrow(governed, r => IsIndicativeVerb(governed, r), "R.verb-after-modal");
            }

            // M62: a word that is a descriptive adjective and also a noun, and no finite verb, right after the noun of a phrase that a determiner opens and agreeing with
            // that noun and its determiners, is that noun's adjective and no noun of its own (las manzanas rojas son caras: the phrase is the copula's subject, and rojas
            // is not a bare noun before the verb). A phrase that disagrees with itself (veintidós emperador americano) is left as it was, so the slip is reported once,
            // and so is a word that can be the verb after the phrase (la tradición limpia: limpiar), which the grammar or the fallback decides.
            if (i > 1
                && All(i - 1, r => r.Pos == LexiconSchema.Noun)
                && HasReading(i, r => r.Pos == LexiconSchema.Noun)
                && !HasReading(i, ReadingClasses.IsFiniteVerb)
                && HasReading(i, r => r.Pos == LexiconSchema.Adjective
                    && !_rules.IsDeterminerAdjective(r.Lemma)
                    && HasReading(i - 1, n => Agree(r, n))
                    && DeterminersAgreeWith(i - 1, r)))
            {
                changed |= Narrow(i, r => r.Pos == LexiconSchema.Adjective, "R.postnominal-adj");
            }

            // M62: a word that is an adjective of a kind that goes after its noun (IsPostnominalAdjective: the colours) and also a noun (roja, rojas, blanca, gris), right
            // before a word that can only be a noun that it and the determiners before it agree with, is the adjective put before its noun (tres rojas manzanas, una roja
            // manzana), as a word that is only such an adjective is (rojo, azul); the word-order check then reports the order. Before a word that can be something else
            // (la roja casa: casa is also casar), or where the phrase would not agree (una rosa, pan y agua, its commas dropped), it is left to the other rules and the
            // fallback.
            if (IsPostnominalAdjectiveBeforeNoun(i))
            {
                changed |= Narrow(i, r => r.Pos == LexiconSchema.Adjective, "R.prenominal-colour-adj");
            }

            // M62: an adverb of degree (muy, tan) modifies an adjective or an adverb and never a noun, so the word after it is no noun (es muy cara: the adjective, not the
            // noun cara), and the checks see the adjective.
            if (next < Count && All(i, r => r.Pos == LexiconSchema.Adverb && _rules.IsDegreeAdverb(r.Lemma)))
            {
                changed |= Narrow(next, r => r.Pos != LexiconSchema.Noun, "R.after-degree-adverb");
            }

            // M62: a noun phrase with a determiner does not run on into the noun of a copula's form. A word that is a finite form of a copula and a noun (son, era), right
            // after the noun of such a phrase (and the adjectives after it) and before a word that can be an adjective (past adverbs), is the copula: las manzanas son
            // caras, la casa era grande. The predicate adjective is then agreed with the phrase. Elsewhere (son cerca, el son cubano) the other rules and the fallback
            // decide as before. M69: and before a preposition (la tienda y la herrería son en el pueblo, las casas son de madera), so the ser/estar check sees it.
            // M69: and right after a lone noun that opens the utterance or a noun right after a preposition (las casas de luz son bonitos), before a word that can be an
            // adjective (luz son alta: the checks then see the copula, whose number the predicate shows to be the slip).
            if (HasReading(i, r => r.Pos == LexiconSchema.Noun)
                && HasReading(i, IsCopulaReading)
                && NextContent(next) is var predicate and >= 0
                && ((FollowsDeterminedNoun(i) && (HasReading(predicate, r => r.Pos == LexiconSchema.Adjective) || IsCertainPreposition(predicate)))
                    || ((i == 1 || (i > 2 && IsCertainPreposition(i - 2)))
                        && All(i - 1, r => r.Pos == LexiconSchema.Noun)
                        && HasReading(predicate, r => r.Pos == LexiconSchema.Adjective))))
            {
                changed |= Narrow(i, IsCopulaReading, "R.copula-after-subject");
            }

            // M69: a word that is a common descriptive adjective (IsPredicateAdjective) and also a noun, and no finite verb, right after a copula with no determiner
            // between, is the adjective when none of its noun readings agrees with both the subject before the copula (a subject pronoun, or the noun of a phrase, past
            // its adjectives) and the copula's number: él es alta (alto, not the noun alta, the discharge), la casa es bonito (bonita, not the tuna), luz son alta (the
            // copula's number is then the slip). A noun that agrees may be a predicate noun (es alta, la casa es alta), and a preposition after the word makes it a noun
            // with its complement (es falta de respeto); the agreement checks then see the adjective.
            if (IsCertainCopula(i) && NextContent(next) is var word and >= 0 && IsPredicateAdjectiveAfterCopula(i, word))
            {
                changed |= Narrow(word, r => r.Pos == LexiconSchema.Adjective, "R.predicate-adj-after-copula");
            }

            // M69: a finite form of a copula that is also a noun (son, era), with no determiner before it, right before an adverb of place that a copula takes
            // (IsLocationAdverb: lejos, cerca), past adverbs of degree, is the copula: son cerca, son muy lejos, era cerca (a noun takes no such adverb), so the
            // ser/estar check sees the copula. After a determiner (el son cerca de la plaza) the noun phrase rules have already decided.
            if (HasReading(i, r => r.Pos == LexiconSchema.Noun)
                && HasReading(i, IsCopulaReading)
                && !(i > 0 && HasReading(i - 1, IsDeterminer))
                && LocationAdverbFollows(next))
            {
                changed |= Narrow(i, IsCopulaReading, "R.copula-before-location");
            }

            // A copula is followed by an adjective, a noun or an adverb, not by another finite verb.
            if (IsCertainCopula(i))
            {
                var complement = NextContent(next);
                if (complement >= 0)
                {
                    changed |= Narrow(complement, r => !ReadingClasses.IsFiniteVerb(r), "R.after-copula");
                }
            }

            return changed;
        }

        // The words after a determiner: any further determiners and adjectives that cannot be anything else, and then the head. The head is the first word that is
        // not one of those, and it is a noun when it can be one (una buena lanza, los 18 arrestados puestos). A word that is a noun and an adjective (rojo, puestos)
        // is the head, as the checks have always taken it. A word that follows the determiner directly is at least a noun, an adjective or a determiner.
        private bool ResolveNounPhraseHead(int determiner)
        {
            var head = determiner + 1;
            while (head < Count && (IsCertainDeterminer(head) || IsCertainAdjective(head) || IsPostnominalAdjectiveBeforeNoun(head)))
            {
                head++;
            }

            if (head >= Count)
            {
                return false;
            }

            var changed = false;
            if (head == determiner + 1)
            {
                changed |= Narrow(head, r => r.Pos is LexiconSchema.Noun or LexiconSchema.Adjective || ReadingClasses.IsDeterminerReading(r, _rules), "R.after-determiner");
            }

            if (HasReading(head, r => r.Pos == LexiconSchema.Noun))
            {
                changed |= Narrow(head, r => r.Pos == LexiconSchema.Noun, "R.np-head");
            }

            return changed;
        }

        // The word after the noun of the noun phrase that opens the utterance (a determiner, further determiners and adjectives, a noun and nothing else), when one of
        // its slip readings is a finite verb of the third person that agrees in number with the noun.
        private bool ResolveSlipAfterOpeningPhrase()
        {
            var head = 1;
            while (head < Count && (IsCertainDeterminer(head) || IsCertainAdjective(head)))
            {
                head++;
            }

            var verb = head + 1;
            if (verb >= Count || _slips![verb].Count == 0 || !All(head, r => r.Pos == LexiconSchema.Noun))
            {
                return false;
            }

            bool IsThirdPersonSlip(LexicalFeatures r) => IsSlip(verb, r) && ReadingClasses.IsFiniteVerb(r) && r.Person == "3";
            return HasReading(verb, IsThirdPersonSlip) && Narrow(verb, IsThirdPersonSlip, "R.slip-after-opening-np");
        }

        // M66: the word after the noun of the noun phrase that opens the utterance (as ResolveSlipAfterOpeningPhrase reads it) and its adjectives, when it is a lexicon noun and a finite
        // verb of the third person in the indicative, no adjective, and no y, e, o or u follows it.
        private bool ResolveVerbAfterOpeningPhrase()
        {
            var head = 1;
            while (head < Count && (IsCertainDeterminer(head) || IsCertainAdjective(head)))
            {
                head++;
            }

            // Past the adjectives of the noun (las manzanas rojas cuesta), once the rule of M62 has read them as adjectives.
            var verb = head + 1;
            while (verb < Count && IsCertainAdjective(verb))
            {
                verb++;
            }

            if (verb >= Count
                || !All(head, static r => r.Pos == LexiconSchema.Noun)
                || !HasReading(verb, static r => r.Pos == LexiconSchema.Noun)
                || HasReading(verb, static r => r.Pos == LexiconSchema.Adjective)
                || (verb + 1 < Count && _candidates[verb + 1].Exists(static r => r.Pos == LexiconSchema.Conjunction && r.Lemma is "y" or "e" or "o" or "u")))
            {
                return false;
            }

            bool IsThirdPersonVerb(LexicalFeatures r) => IsIndicativeVerb(verb, r) && r.Person == "3";
            return HasReading(verb, IsThirdPersonVerb) && Narrow(verb, r => ReadingClasses.IsFiniteVerb(r) && !IsSlip(verb, r), "R.verb-after-opening-np");
        }

        // M59: the words after a preposition of elapsed time are a phrase of time: determiners (dos, un, unos, mucho, poco) and then a noun of a stretch of time (hace dos
        // días, hace un rato, hace mucho tiempo), or determiners alone that no noun follows (hace mucho, hace poco). An adjective is no part of it (hace buen tiempo: the verb).
        private bool ElapsedTimePhraseFollows(int preposition)
        {
            var k = preposition + 1;
            while (k < Count && HasReading(k, IsDeterminer) && !HasReading(k, r => r.Pos == LexiconSchema.Noun))
            {
                k++;
            }

            if (k < Count && HasReading(k, r => r.Pos == LexiconSchema.Noun && _rules.IsElapsedTimeNoun(r.Lemma)))
            {
                return true;
            }

            return k > preposition + 1 && (k == Count || !HasReading(k, r => r.Pos == LexiconSchema.Noun));
        }

        // True when the word before the adjectives that end at index, or before the one at index, can be a noun.
        private bool FollowsNoun(int index)
        {
            var before = index - 1;
            while (before >= 0 && IsCertainAdjective(before))
            {
                before--;
            }

            return before >= 0 && HasReading(before, r => r.Pos == LexiconSchema.Noun);
        }

        // An article, numeral or determiner adjective: the word opens a noun phrase.
        private bool IsCertainDeterminer(int index)
        {
            return All(index, IsDeterminer);
        }

        private bool IsDeterminer(LexicalFeatures reading)
        {
            return ReadingClasses.IsDeterminerReading(reading, _rules);
        }

        // M58: the word at head after the quantifier is a finite verb only by a learner's slip, and none of its noun readings agrees in gender and number with an
        // adjective reading of the quantifier (cuánto costa; not cuánta costa).
        private bool IsSlipVerbAfterQuantifier(int quantifier, int head)
        {
            return !HasReading(head, r => ReadingClasses.IsFiniteVerb(r) && !IsSlip(head, r))
                && HasReading(head, r => ReadingClasses.IsFiniteVerb(r) && IsSlip(head, r))
                && !HasReading(head, n => n.Pos == LexiconSchema.Noun && HasReading(quantifier, q => q.Pos == LexiconSchema.Adjective && Agree(q, n)));
        }

        private static bool Agree(LexicalFeatures left, LexicalFeatures right)
        {
            return (left.Gender is null || right.Gender is null || left.Gender == right.Gender)
                && (left.Number is null || right.Number is null || left.Number == right.Number);
        }

        // True when the reading is one of a learner's slip that the word was given besides the lexicon's (M58).
        private bool IsSlip(int index, LexicalFeatures reading)
        {
            return _slips is not null && _slips[index].Contains(reading);
        }

        private bool IsCertainAdjective(int index)
        {
            return All(index, r => r.Pos == LexiconSchema.Adjective);
        }

        private bool IsCertainSubjectPronoun(int index)
        {
            return All(index, r => r.Pos == LexiconSchema.Pronoun && _rules.IsSubjectPronoun(r.Lemma));
        }

        private bool IsCertainClitic(int index)
        {
            return All(index, r => r.Pos == LexiconSchema.Pronoun && _rules.IsClitic(r.Lemma));
        }

        private bool IsCertainPreposition(int index)
        {
            return All(index, r => r.Pos == LexiconSchema.Preposition);
        }

        // The preposition at index is the a of "ir a": the word before it is a finite form of ir (voy, vamos, iba).
        private bool IsIrA(int index)
        {
            return index > 0
                && _rules.IsNearFutureLinker(_candidates[index][0].Lemma)
                && All(index - 1, r => ReadingClasses.IsFiniteVerb(r) && _rules.IsNearFutureAuxiliary(r.Lemma))
                && HasReading(index - 1, r => r.Mood != LexiconSchema.Imperative);
        }

        // M66: the index of the word the modal at index governs, the next one (puedo pagar) or the one after its linking word (tengo que ir), with the modal's lemma;
        // -1 when the word at index is no finite verb whose readings of the indicative are all the modal's (podamos is poder's subjunctive but podar's indicative, and
        // podar takes a noun: los podamos estudio; podemos is poder's indicative and podar's subjunctive, the modal).
        private int ModalComplement(int index, out string modal)
        {
            modal = string.Empty;
            if (!All(index, ReadingClasses.IsFiniteVerb))
            {
                return -1;
            }

            var indicative = _candidates[index].FindAll(static r => r.Mood == LexiconSchema.Indicative);
            if (indicative.Count == 0)
            {
                return -1;
            }

            var lemma = indicative[0].Lemma;
            if (!indicative.TrueForAll(r => string.Equals(r.Lemma, lemma, StringComparison.Ordinal)))
            {
                return -1;
            }

            if (index + 1 < Count && _rules.IsModalVerb(lemma, null))
            {
                modal = lemma;
                return index + 1;
            }

            if (index + 2 < Count && _candidates[index + 1].Count > 0 && _rules.IsModalVerb(lemma, _candidates[index + 1][0].Lemma))
            {
                modal = lemma;
                return index + 2;
            }

            return -1;
        }

        // M66: a reading that is a finite verb of the indicative and no learner's slip.
        private bool IsIndicativeVerb(int index, LexicalFeatures reading)
        {
            return ReadingClasses.IsFiniteVerb(reading) && reading.Mood == LexiconSchema.Indicative && !IsSlip(index, reading);
        }

        // M66: the word at complement, after the modal at modalIndex, can be a finite verb of the indicative other than the modal, and its other readings cannot stand
        // after the modal:
        //  - a noun or an adjective, after a modal that takes no noun as its object (puedo pago, tengo que pago: poder and tener que);
        //  - a noun, and no adjective, before a word that can only be a noun and says no time, which a noun would run into (quiero vendo madera: two bare nouns make
        //    no phrase);
        //  - a conjunction or an adverb, before a phrase that a determiner or a noun-modifying adverb opens and that says no time (debo como más fruta, debo como un
        //    pan), with no object pronoun before the modal (te quiero como a un hermano).
        // Left to the other rules and the fallback: a word that is also a preposition, a pronoun, a determiner or a verb without a person; a noun that a modal which
        // takes nouns may take (quiero vino, necesito pago, quiero vino blanco, quiero vino el domingo); an adjective after such a modal (quiero lleno el vaso); and the
        // conjunction before anything else (necesito como mínimo dos panes, puedo como mucho dos, quiero como postre fruta).
        private bool IsFiniteVerbAfterModal(int modalIndex, int complement, string modal)
        {
            if (!HasReading(complement, r => IsIndicativeVerb(complement, r) && !string.Equals(r.Lemma, modal, StringComparison.Ordinal)))
            {
                return false;
            }

            var others = _candidates[complement].FindAll(static r => !ReadingClasses.IsFiniteVerb(r));
            if (others.Count == 0 || others.Exists(static r => r.Pos is not (LexiconSchema.Noun or LexiconSchema.Adjective or LexiconSchema.Conjunction or LexiconSchema.Adverb)))
            {
                return false;
            }

            var next = complement + 1;
            if (others.TrueForAll(static r => r.Pos is LexiconSchema.Noun or LexiconSchema.Adjective))
            {
                return !_rules.ModalTakesNounObject(modal)
                    || (others.TrueForAll(static r => r.Pos == LexiconSchema.Noun)
                        && next < Count
                        && All(next, r => r.Pos == LexiconSchema.Noun && !_rules.IsElapsedTimeNoun(r.Lemma)));
            }

            return others.TrueForAll(static r => r.Pos is LexiconSchema.Conjunction or LexiconSchema.Adverb)
                && !(modalIndex > 0 && All(modalIndex - 1, r => r.Pos == LexiconSchema.Pronoun && _rules.IsPreverbalPronoun(r.Lemma) && !_rules.IsSubjectPronoun(r.Lemma)))
                && next < Count && _breaks?.Contains(complement) != true && _breaks?.Contains(next) != true
                // With a noun-taking modal, a numeral can indicate approximation (quiero como dos panes).
                && !(_rules.ModalTakesNounObject(modal) && All(next, static r => r.Pos == LexiconSchema.Numeral))
                && OpensDeterminedPhrase(next);
        }

        // Use a bare object as evidence only after explicit grammar bindings. A spoken clause can end at
        // the modal without punctuation (cuando puedo como pan). A second noun phrase can signal a role
        // (quiero como fruta una manzana), so require a final object or one followed by a preposition.
        public void ResolveInitialModal()
        {
            if (Count < 3)
            {
                return;
            }

            var index = IsCertainSubjectPronoun(0) ? 1 : 0;
            var complement = ModalComplement(index, out _);
            var noun = complement + 1;
            if (complement < 0 || noun >= Count || (noun + 1 < Count && !IsCertainPreposition(noun + 1))
                || _breaks?.Contains(complement) == true || _breaks?.Contains(noun) == true
                || !HasReading(complement, static r => r.Pos is LexiconSchema.Conjunction or LexiconSchema.Adverb))
            {
                return;
            }

            Narrow(complement, v => IsIndicativeVerb(complement, v)
                && HasReading(noun, n => n.Pos == LexiconSchema.Noun && _rules.IsLikelyBareObject(v.Lemma, n.Lemma)), "R.verb-after-modal");
        }

        // M66: a phrase that is no phrase of time starts at index, opened by a determiner (un pan, dos panes, la fruta) or a noun-modifying adverb before a noun (más
        // fruta).
        // M73: the word at index is a neuter pronoun as written (todo, eso), which the language's rules name.
        private bool NeuterPronounAt(int index)
        {
            return index < Count && _rules.IsNeuterPronoun(_tokens[index].Token.Text);
        }

        private bool OpensDeterminedPhrase(int index)
        {
            if (index >= Count)
            {
                return false;
            }

            int head;
            if (All(index, r => r.Pos == LexiconSchema.Adverb && _rules.IsNounModifyingAdverb(r.Lemma)))
            {
                head = index + 1;
            }
            else if (HasReading(index, IsDeterminer) && !HasReading(index, static r => r.Pos == LexiconSchema.Preposition))
            {
                head = index + 1;
                while (head < Count && (IsCertainDeterminer(head) || IsCertainAdjective(head)))
                {
                    head++;
                }
            }
            else
            {
                return false;
            }

            return head < Count
                && HasReading(head, static r => r.Pos == LexiconSchema.Noun)
                && !HasReading(head, r => r.Pos == LexiconSchema.Noun && _rules.IsElapsedTimeNoun(r.Lemma));
        }

        // Once explicit grammar bindings have had their say, a final descriptive colour can still be a noun in
        // the lexicon (las espadas roja). Keep it as a modifier when only its number disagrees. Requiring both
        // adjective classes leaves independent colour nouns such as rosa and naranja available to the fallback.
        public void ResolveFinalAdjective()
        {
            var last = Count - 1;
            var head = last - 1;
            if (head < 1 || !HasReading(last, r => r.Pos == LexiconSchema.Noun)
                || !All(last, r => r.Pos is LexiconSchema.Adjective or LexiconSchema.Noun)
                || _breaks?.Contains(last) == true || _breaks?.Contains(head) == true)
            {
                return;
            }

            if (HasReading(last, a => a.Pos == LexiconSchema.Adjective && a.Number is not null && a.Gender is not null
                && _rules.IsPostnominalAdjective(a.Lemma) && _rules.IsPredicateAdjective(a.Lemma)
                && All(head, n => n.Pos == LexiconSchema.Noun && n.Gender == a.Gender && n.Number is not null
                    && n.Number != a.Number && DeterminersAgreeWith(head, n))))
            {
                Narrow(last, r => r.Pos == LexiconSchema.Adjective, "R.final-adjective-number");
            }
        }

        // M62: the word at index is an adjective of a kind that goes after its noun (the colours) and also a noun, the word after it can only be a noun, and the phrase
        // read that way agrees but for the order: the adjective agrees with that noun, and so do the determiners right before the word (tres rojas manzanas, una roja
        // manzana). A list read without its commas does not (una rosa, pan y agua: una is not pan's; dorado, biblias), and the two nouns stay two phrases.
        private bool IsPostnominalAdjectiveBeforeNoun(int index)
        {
            var noun = index + 1;
            if (noun >= Count
                || !HasReading(index, r => r.Pos == LexiconSchema.Noun)
                || !All(noun, r => r.Pos == LexiconSchema.Noun)
                || !HasReading(index, r => r.Pos == LexiconSchema.Adjective && _rules.IsPostnominalAdjective(r.Lemma) && HasReading(noun, n => Agree(r, n))))
            {
                return false;
            }

            for (var k = index - 1; k >= 0 && HasReading(k, IsDeterminer); k--)
            {
                if (!HasReading(k, d => IsDeterminer(d) && HasReading(noun, n => Agree(d, n))))
                {
                    return false;
                }
            }

            return true;
        }

        // M62: a determiner opens the phrase of the noun at index, past the adjectives before the noun (las manzanas, una buena manzana), and every determiner of it
        // agrees with the reading.
        private bool DeterminersAgreeWith(int noun, LexicalFeatures reading)
        {
            var k = noun - 1;
            while (k >= 0 && IsCertainAdjective(k))
            {
                k--;
            }

            if (k < 0 || !IsCertainDeterminer(k))
            {
                return false;
            }

            for (; k >= 0 && IsCertainDeterminer(k); k--)
            {
                if (!HasReading(k, d => Agree(d, reading)))
                {
                    return false;
                }
            }

            return true;
        }

        // M62: the word before index is the noun of a phrase that a determiner opens (las manzanas, las manzanas rojas, una buena casa), past the words after that
        // noun that can be adjectives.
        private bool FollowsDeterminedNoun(int index)
        {
            var k = index - 1;
            while (k >= 0 && !All(k, r => r.Pos == LexiconSchema.Noun) && HasReading(k, r => r.Pos == LexiconSchema.Adjective))
            {
                k--;
            }

            if (k < 1 || !All(k, r => r.Pos == LexiconSchema.Noun))
            {
                return false;
            }

            k--;
            while (k >= 0 && IsCertainAdjective(k))
            {
                k--;
            }

            return k >= 0 && IsCertainDeterminer(k);
        }

        // M69: the word at index, right after the copula at copula (past adverbs), is a descriptive adjective of IsPredicateAdjective and a noun, and no finite verb or
        // determiner, no preposition follows it, and none of its noun readings agrees with the subject before the copula (when there is one) and the copula's number.
        private bool IsPredicateAdjectiveAfterCopula(int copula, int index)
        {
            if (!HasReading(index, r => r.Pos == LexiconSchema.Adjective && _rules.IsPredicateAdjective(r.Lemma))
                || !HasReading(index, r => r.Pos == LexiconSchema.Noun)
                || HasReading(index, r => ReadingClasses.IsFiniteVerb(r) || IsDeterminer(r))
                || (index + 1 < Count && HasReading(index + 1, r => r.Pos == LexiconSchema.Preposition)))
            {
                return false;
            }

            var subject = SubjectBeforeCopula(copula);
            return !HasReading(index, n => n.Pos == LexiconSchema.Noun
                && (subject.Count == 0 || subject.Exists(s => Agree(n, s)))
                && _candidates[copula].Exists(c => c.Number is null || n.Number is null || c.Number == n.Number));
        }

        // M69: the readings of the subject before the copula at index, past at most two skippable words: a subject pronoun, or a word that can only be a noun (past the
        // adjectives after it: la casa grande es); none when the word there is something else.
        private List<LexicalFeatures> SubjectBeforeCopula(int copula)
        {
            var k = copula - 1;
            for (var skipped = 0; k >= 0 && skipped < ReadingClasses.MaxSkippedBetween && ReadingClasses.IsSkippable(_candidates[k], _rules); skipped++)
            {
                k--;
            }

            if (k >= 0 && IsCertainSubjectPronoun(k))
            {
                return _candidates[k];
            }

            while (k > 0 && IsCertainAdjective(k))
            {
                k--;
            }

            return k >= 0 && All(k, r => r.Pos == LexiconSchema.Noun) ? _candidates[k] : [];
        }

        // M69: the word at index, past adverbs of degree (muy, tan), is an adverb of place that a copula takes (lejos, cerca).
        private bool LocationAdverbFollows(int index)
        {
            var adverb = index;
            while (adverb < Count - 1 && adverb - index < ReadingClasses.MaxSkippedBetween && All(adverb, r => r.Pos == LexiconSchema.Adverb && _rules.IsDegreeAdverb(r.Lemma)))
            {
                adverb++;
            }

            return adverb < Count && HasReading(adverb, r => r.Pos == LexiconSchema.Adverb && _rules.IsLocationAdverb(r.Lemma));
        }

        private bool IsCopulaReading(LexicalFeatures reading)
        {
            return ReadingClasses.IsFiniteVerb(reading) && _rules.IsCopula(reading.Lemma);
        }

        private bool IsCertainCopula(int index)
        {
            return All(index, r => ReadingClasses.IsFiniteVerb(r) && _rules.IsCopula(r.Lemma))
                && HasReading(index, r => r.Mood != LexiconSchema.Imperative);
        }

        private bool All(int index, Func<LexicalFeatures, bool> predicate)
        {
            var readings = _candidates[index];
            return readings.Count > 0 && readings.TrueForAll(r => predicate(r));
        }

        private bool HasReading(int index, Func<LexicalFeatures, bool> predicate)
        {
            return _candidates[index].Exists(r => predicate(r));
        }

        // The word the checks would take for the verb or complement after index - 1: the first one that is not an adverb, interjection or clitic.
        private int NextContent(int from)
        {
            var index = from;
            var skipped = 0;
            while (index < Count && skipped < ReadingClasses.MaxSkippedBetween && ReadingClasses.IsSkippable(_candidates[index], _rules))
            {
                index++;
                skipped++;
            }

            return index < Count ? index : -1;
        }

        // Keeps the readings that satisfy the predicate when some do and some do not; returns true when it removed anything.
        private bool Narrow(int index, Func<LexicalFeatures, bool> keep, string ruleId)
        {
            var readings = _candidates[index];
            var kept = 0;
            foreach (var reading in readings)
            {
                if (keep(reading))
                {
                    kept++;
                }
            }

            if (kept == 0 || kept == readings.Count)
            {
                return false;
            }

            readings.RemoveAll(r => !keep(r));
            _trace?.Record(ruleId, index, $"{_tokens[index].Token.Text} -> {readings[0].Pos}:{readings[0].Lemma}");
            return true;
        }

        // ---- Step 3: charitable fallback -------------------------------------------------------------------------------------------

        public IReadOnlyList<AnalyzedToken> ChooseCharitably(Func<IReadOnlyList<AnalyzedToken>, int> cost)
        {
            var ambiguous = new List<int>();
            var options = new List<WordClass[]>();
            for (var i = 0; i < Count; i++)
            {
                var classes = DistinctClasses(_candidates[i]);
                if (classes.Length > 1)
                {
                    ambiguous.Add(i);
                    options.Add(classes);
                }
            }

            var fixedTokens = new AnalyzedToken[Count];
            for (var i = 0; i < Count; i++)
            {
                fixedTokens[i] = _candidates[i].SequenceEqual(_tokens[i].Readings) ? _tokens[i] : new AnalyzedToken(_tokens[i].Token, [.. _candidates[i]]);
            }

            if (ambiguous.Count == 0)
            {
                return fixedTokens;
            }

            var search = new Search(this, fixedTokens, ambiguous, options, cost);
            var chosen = search.Run();
            if (_trace is not null)
            {
                _trace.SearchEvaluations += search.Evaluations;
                foreach (var index in ambiguous)
                {
                    var picked = chosen[index].Readings[0];
                    _trace.Record("R.charitable-fallback", index, $"{_tokens[index].Token.Text} -> {picked.Pos}:{picked.Lemma}");
                }
            }

            return chosen;
        }

        private static WordClass[] DistinctClasses(List<LexicalFeatures> readings)
        {
            var classes = new List<WordClass>(3);
            foreach (var reading in readings)
            {
                var wordClass = ReadingClasses.ClassOf(reading);
                if (!classes.Contains(wordClass))
                {
                    classes.Add(wordClass);
                }
            }

            return [.. classes];
        }

        public AnalyzedToken ReadingsOfClass(int index, WordClass wordClass)
        {
            var readings = _candidates[index].FindAll(r => ReadingClasses.ClassOf(r) == wordClass);
            return new AnalyzedToken(_tokens[index].Token, [.. readings]);
        }
    }

    private sealed class Search
    {
        private readonly State _state;
        private readonly AnalyzedToken[] _fixed;
        private readonly List<int> _ambiguous;
        private readonly List<WordClass[]> _options;
        private readonly Func<IReadOnlyList<AnalyzedToken>, int> _cost;

        public int Evaluations { get; private set; }

        public Search(State state, AnalyzedToken[] fixedTokens, List<int> ambiguous, List<WordClass[]> options, Func<IReadOnlyList<AnalyzedToken>, int> cost)
        {
            _state = state;
            _fixed = fixedTokens;
            _ambiguous = ambiguous;
            _options = options;
            _cost = cost;
        }

        public IReadOnlyList<AnalyzedToken> Run()
        {
            long combinations = 1;
            foreach (var option in _options)
            {
                combinations *= option.Length;
                if (combinations > MaxExhaustiveCombinations)
                {
                    break;
                }
            }

            var choice = combinations <= MaxExhaustiveCombinations ? Exhaustive() : Descent();
            return Build(choice);
        }

        private int[] Exhaustive()
        {
            var choice = new int[_ambiguous.Count];
            var best = (int[])choice.Clone();
            var bestCost = Cost(choice);
            while (Advance(choice))
            {
                var cost = Cost(choice);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = (int[])choice.Clone();
                }
            }

            return best;
        }

        // Odometer in lexicographic order: the last ambiguous token changes fastest. Returns false after the last combination.
        private bool Advance(int[] choice)
        {
            for (var k = choice.Length - 1; k >= 0; k--)
            {
                if (++choice[k] < _options[k].Length)
                {
                    return true;
                }

                choice[k] = 0;
            }

            return false;
        }

        private int[] Descent()
        {
            var choice = new int[_ambiguous.Count];
            var current = Cost(choice);
            for (var pass = 0; pass < MaxDescentPasses; pass++)
            {
                var changed = false;
                for (var k = 0; k < choice.Length; k++)
                {
                    var original = choice[k];
                    var bestAlternative = original;
                    var bestCost = current;
                    for (var alternative = 0; alternative < _options[k].Length; alternative++)
                    {
                        if (alternative == original)
                        {
                            continue;
                        }

                        choice[k] = alternative;
                        var cost = Cost(choice);
                        if (cost < bestCost)
                        {
                            bestCost = cost;
                            bestAlternative = alternative;
                        }
                    }

                    choice[k] = bestAlternative;
                    if (bestAlternative != original)
                    {
                        current = bestCost;
                        changed = true;
                    }
                }

                if (!changed)
                {
                    break;
                }
            }

            return choice;
        }

        private int Cost(int[] choice)
        {
            Evaluations++;
            return _cost(Build(choice));
        }

        private AnalyzedToken[] Build(int[] choice)
        {
            var tokens = (AnalyzedToken[])_fixed.Clone();
            for (var k = 0; k < _ambiguous.Count; k++)
            {
                tokens[_ambiguous[k]] = _state.ReadingsOfClass(_ambiguous[k], _options[k][choice[k]]);
            }

            return tokens;
        }
    }
}
