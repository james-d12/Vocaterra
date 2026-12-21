namespace Vocaterra.Nlp.Language.Analysis;

using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Morphology;
using Vocaterra.Nlp.Language.Packs;
using Vocaterra.Nlp.Language.SlotGrammar;

/// <summary>
/// Looks up every token, resolves each word to one part of speech (see <see cref="ReadingResolver"/>), checks agreement and word order on that reading, and
/// extracts slots with slot grammars; pure and deterministic.
/// </summary>
public sealed class LinguisticAnalyzer
{
    // More than one error, so that a tense mistake is not explained away by reading the verb form as a noun; see Cost.
    private const int PastMarkerWithoutVerbCost = 2;

    private readonly Lexicon _lexicon;
    private readonly IMorphology _morphology;
    private readonly IAnalysisRules _rules;
    private readonly ILanguagePack _language;

    /// <summary>Creates an analyzer over a lexicon with the pack's morphology and analysis rules built over the same lexicon, for the language of the pack.</summary>
    public LinguisticAnalyzer(Lexicon lexicon, ILanguagePack language)
        : this(lexicon, ValidPack(language).CreateMorphology(lexicon), language)
    {
    }

    /// <summary>Creates an analyzer with an explicit morphology, for the language of the pack (the bundle's <c>Language</c>); the analysis rules are the pack's over the same lexicon and morphology.</summary>
    public LinguisticAnalyzer(Lexicon lexicon, IMorphology morphology, ILanguagePack language)
        : this(lexicon, morphology, language, ValidPack(language).CreateAnalysisRules(lexicon, morphology))
    {
    }

    /// <summary>Creates an analyzer with explicit morphology and analysis rules (M34, additive).</summary>
    /// <param name="lexicon">The lexicon.</param>
    /// <param name="morphology">The morphology of the language.</param>
    /// <param name="language">The language pack.</param>
    /// <param name="rules">The analysis rules of the language (the bundle's <c>AnalysisRules</c>).</param>
    public LinguisticAnalyzer(Lexicon lexicon, IMorphology morphology, ILanguagePack language, IAnalysisRules rules)
    {
        ArgumentNullException.ThrowIfNull(lexicon);
        ArgumentNullException.ThrowIfNull(morphology);
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(rules);
        _lexicon = lexicon;
        _morphology = morphology;
        _language = language;
        _rules = rules;
    }

    private static ILanguagePack ValidPack(ILanguagePack language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return language;
    }

    /// <summary>Analyzes the text without any slot grammar.</summary>
    public AnalysisResult Analyze(NormalizedText text)
    {
        return Analyze(text, []);
    }

    /// <summary>
    /// Analyzes the text: unknown words, regularized irregular verbs, agreement, tense, ser/estar and word-order errors,
    /// plus the slots of the best matching grammar. Errors are ordered by span start and then by taxonomy order.
    /// </summary>
    /// <remarks>
    /// A word that the best grammar binds to a <c>[WORD]</c> element is a name: it is not reported as <c>vocab.unknown</c>, it does not lower the confidence, and it takes
    /// part in no agreement check (see <see cref="ReadingResolver"/>).
    /// The grammar is matched first, on every reading of every word, because the words it binds tell the resolver which part of speech each ambiguous word is.
    /// The checks then run on the resolved readings only; the returned tokens still list every reading of the lexicon, which the intent stage matches lemmas on.
    /// The analysis is exactly <see cref="Read"/>, <see cref="BestMatch(TextReadings, IReadOnlyList{SlotGrammar})"/> and <see cref="Complete"/>.
    /// </remarks>
    public AnalysisResult Analyze(NormalizedText text, IReadOnlyList<SlotGrammar> grammars)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(grammars);
        var readings = Read(text);
        return Complete(readings, BestMatch(readings, grammars));
    }

    /// <summary>The analysis of <see cref="Analyze(NormalizedText, IReadOnlyList{SlotGrammar})"/> with the name reading of M78 (<paramref name="names"/>).</summary>
    public AnalysisResult Analyze(NormalizedText text, IReadOnlyList<SlotGrammar> grammars, NameFallback names)
    {
        return Analyze(text, grammars, names, null);
    }

    /// <summary>
    /// The analysis of <see cref="Analyze(NormalizedText, IReadOnlyList{SlotGrammar}, NameFallback)"/> with an optional <see cref="AnalysisTrace"/> collector
    /// recording rule firings and search evaluations on the winning pass only. The returned <see cref="AnalysisResult"/> is identical with or without a trace.
    /// </summary>
    public AnalysisResult Analyze(NormalizedText text, IReadOnlyList<SlotGrammar> grammars, NameFallback names, AnalysisTrace? trace)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(grammars);
        var readings = Read(text);
        return Complete(readings, BestMatch(readings, grammars), names, trace);
    }

    /// <summary>The first half of an analysis: every lexicon reading of every token, which depends on the text alone.</summary>
    internal TextReadings Read(NormalizedText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var analyzed = new AnalyzedToken[text.Tokens.Count];
        var slips = new WordSlip?[text.Tokens.Count];
        var variants = new IReadOnlyList<LexicalFeatures>[text.Tokens.Count];
        for (var i = 0; i < text.Tokens.Count; i++)
        {
            analyzed[i] = new AnalyzedToken(text.Tokens[i], ReadingsFor(text.Tokens[i], out slips[i], out variants[i]));
        }

        ReadPerfects(text, analyzed, slips, variants);
        return new TextReadings(text, analyzed, slips, variants);
    }

    // M141: the present perfect. A word with a reading of the perfect's auxiliary (he, has, ha, hemos, habéis, han) before a word that is a past participle of a lexicon verb
    // (comido, abierto, sido) is read as one verb: the auxiliary keeps its person, and only that reading (he is also an imperative and an adverb), and the participle has the one
    // reading of the verb it belongs to, a participle (VerbForm part) with no person, so it is no adjective (hoy he comido pan has no comido pan to put in order) and no unknown
    // word (he tenido). A participle the verb does not take (abrido) is that reading too, with the learner's slip, conj.irregular with abierto expected.
    private void ReadPerfects(NormalizedText text, AnalyzedToken[] analyzed, WordSlip?[] slips, IReadOnlyList<LexicalFeatures>[] variants)
    {
        for (var i = 0; i + 1 < analyzed.Length; i++)
        {
            var auxiliary = analyzed[i].Readings.Where(_rules.IsPerfectAuxiliary).ToList();
            if (auxiliary.Count == 0)
            {
                continue;
            }

            if (!_morphology.TryGetParticiple(text.Tokens[i + 1].Text, out var participle))
            {
                // A finite verb right after the auxiliary (he comí) is the participle's place, and the auxiliary is not an imperative or an adverb there: reading it as
                // the auxiliary lets the checks recast the verb; the readings that would call it clean cost nothing, so the resolver would take them.
                if (analyzed[i + 1].Readings.Count > 0 && analyzed[i + 1].Readings.All(r => ReadingClasses.IsFiniteVerb(r) && !_rules.IsPerfectAuxiliary(r)))
                {
                    analyzed[i] = new AnalyzedToken(analyzed[i].Token, auxiliary);
                }

                continue;
            }

            var token = text.Tokens[i + 1];
            LexicalFeatures[] reading = [new(participle.Lemma, LexiconSchema.Verb, null, null, null, null, null, VerbForm: LexiconSchema.Participle)];
            analyzed[i] = new AnalyzedToken(analyzed[i].Token, auxiliary);
            analyzed[i + 1] = new AnalyzedToken(token, reading);
            slips[i + 1] = participle.Regularized
                ? new WordSlip(reading, new ErrorTag(ErrorTags.ConjIrregular, token.Span, participle.Expected, token.Text), WordSlipKind.Only)
                : null;
            variants[i] = [];
            variants[i + 1] = [];
            i++;
        }
    }

    /// <summary>
    /// The match an analysis completes with: the best of the grammars over every reading of every word, or null when none matches. Only this step reads the grammars.
    /// A grammar is matched over the readings of a learner's slip besides the lexicon's (<c>costa</c> as <c>costar</c>, M58) only when it matches nothing without
    /// them, and among equal matches one without them wins, so correct Spanish is read as written wherever a grammar takes it.
    /// </summary>
    internal SlotGrammarMatch? BestMatch(TextReadings readings, IReadOnlyList<SlotGrammar> grammars)
    {
        ArgumentNullException.ThrowIfNull(readings);
        return BestMatch(grammars, grammar => Match(readings, grammar));
    }

    /// <summary>The match of one grammar over every reading of every word, or null; a function of the readings and the grammar alone.</summary>
    internal SlotGrammarMatch? Match(TextReadings readings, SlotGrammar grammar)
    {
        ArgumentNullException.ThrowIfNull(readings);
        var match = SlotGrammarMatcher.Match(readings.Tokens, grammar, _language, _rules);
        if (match is null && readings.HasAlternativeSlips && SlotGrammarMatcher.Match(readings.TokensWithSlips, grammar, _language, _rules) is { } slipMatch)
        {
            match = slipMatch with { ReadsSlips = true };
        }

        return match ?? MatchAsName(readings, grammar);
    }

    /// <summary>
    /// M151: a word the lexicon lacks that has the form of an irregular verb with its stem change left out (<c>dole</c>, <c>more</c>, <c>moro</c>) is read as that verb's slip,
    /// a verb reading no name element takes (<c>[NAME]</c> wants a word with no reading or only noun readings). Where a grammar matches only when such a word is
    /// a name (<c>soy [NAME:name]</c>: <c>soy Moro</c>), it is the name the learner said, as for any other word the lexicon lacks, and the slip is not reported. The word is
    /// read as unknown for this one match, and the match counts only where a name element binds it; the readings of the other words stay as they are.
    /// </summary>
    private SlotGrammarMatch? MatchAsName(TextReadings readings, SlotGrammar grammar)
    {
        for (var i = 0; i < readings.Tokens.Count; i++)
        {
            if (readings.Slips[i] is not { Kind: WordSlipKind.Only, Error.Tag: ErrorTags.ConjIrregular })
            {
                continue;
            }

            var tokens = new List<AnalyzedToken>(readings.Tokens);
            tokens[i] = new AnalyzedToken(tokens[i].Token, []);
            if (SlotGrammarMatcher.Match(tokens, grammar, _language, _rules) is { } found && found.WordTokens.Contains(i))
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// The best of the grammars' matches, each given by <paramref name="match"/>: in list order, a match replaces the best so far only when it beats it, so the earlier
    /// grammar wins a tie, except that on a tie a match without the readings of a learner's slip replaces one with them (M58). A caller that has matched a grammar over
    /// the same readings before can pass that match in (the content lint does).
    /// </summary>
    internal static SlotGrammarMatch? BestMatch(IReadOnlyList<SlotGrammar> grammars, Func<SlotGrammar, SlotGrammarMatch?> match)
    {
        ArgumentNullException.ThrowIfNull(grammars);
        ArgumentNullException.ThrowIfNull(match);
        SlotGrammarMatch? best = null;
        foreach (var grammar in grammars)
        {
            var found = match(grammar);
            if (found is not null
                && (best is null
                    || SlotGrammarMatch.Beats(found, best)
                    || (best.ReadsSlips && !found.ReadsSlips && !SlotGrammarMatch.Beats(best, found))))
            {
                best = found;
            }
        }

        return best;
    }

    /// <summary>
    /// The second half of an analysis: names, errors, the resolved readings, the checks and the resolved words, given the readings and the grammar match over them. It is a
    /// function of the two alone, and since a match is a function of the readings and its grammar, a caller that analyzes one text against many lists of grammars can
    /// complete it once per winning grammar (the content lint does). The readings are not changed: each result gets its own list of tokens.
    /// </summary>
    internal AnalysisResult Complete(TextReadings readings, SlotGrammarMatch? match, NameFallback fallback = NameFallback.None, AnalysisTrace? trace = null)
    {
        ArgumentNullException.ThrowIfNull(readings);
        var text = readings.Text;
        var breaks = text.Breaks ?? [];
        var sentenceBreaks = text.SentenceBreaks ?? [];
        var errors = new List<ErrorTag>();
        var slipErrors = new List<ErrorTag>();
        var analyzed = new List<AnalyzedToken>(readings.Tokens);

        // What the reading resolver reads: the lexicon's readings and, after them, those of a learner's slip the word may stand for (M58), where the slip is one to
        // consider: always beside a noun (costa), and only for a grammar that needed it otherwise (podo, a form of podar, as poder in me [VERB:poder] ...).
        var input = new List<AnalyzedToken>(readings.Tokens);
        var slips = new IReadOnlyList<LexicalFeatures>[analyzed.Count];
        for (var i = 0; i < analyzed.Count; i++)
        {
            slips[i] = [];
            if (readings.Slips[i] is { IsAlternative: true } slip && (slip.Kind == WordSlipKind.BesideNoun || match is { ReadsSlips: true }))
            {
                input[i] = readings.TokensWithSlips[i];
                slips[i] = slip.Readings;
            }
            else if (readings.Slips[i] is { Kind: WordSlipKind.ByGrammarOnly } other && _rules.CallsForSlip(readings.Tokens, i, other.Readings))
            {
                // M69: a word of another class whose neighbours call for the slip it may stand for, where no reading of it as written fits them (yo podo ir: podar takes
                // no infinitive; yo esto cansado), is read as the slip alone, without a grammar that names the verb.
                input[i] = new AnalyzedToken(readings.Tokens[i].Token, other.Readings);
                slips[i] = other.Readings;
            }
        }

        // The grammar decides first which words are names ([WORD] elements). A name is not an unknown word, and it is no learner's slip either (an irregular verb
        // form, a plural), even when its spelling is one. It carries no reading at all, so no rule, check or recast treats it as a word (a lexicon verb form would be
        // conjugated by a recast).
        // M78: and, where the caller asks for it, a word the lexicon lacks that no grammar binds is a name where a name is said (soy pedro, hola, soy pedro, hola pedro:
        // after the words that introduce a name, the pack's IsNamePosition), or alone on the line when written with a capital (Pedro; a lone lower-case word, xyzzy, cannot be told from a mistyped word). Any other unknown word stays unknown.
        var names = new HashSet<int>(match?.WordTokens ?? new HashSet<int>());
        if (fallback != NameFallback.None)
        {
            var words = analyzed.Select(static a => a.Token.Text).ToList();
            for (var i = 0; i < analyzed.Count; i++)
            {
                var alone = fallback == NameFallback.IntroducedOrAlone && analyzed.Count == 1 && char.IsUpper(analyzed[i].Token.Original.FirstOrDefault());
                // M151: a regularized verb form the lexicon lacks (soy Moro) is a name too where a name is said.
                var unknown = (analyzed[i].Readings.Count == 0 && readings.Slips[i] is null)
                    || (readings.Slips[i] is { Kind: WordSlipKind.Only, Error.Tag: ErrorTags.ConjIrregular });
                if (unknown && (alone || _rules.IsNamePosition(words, i)) && IsNameShaped(analyzed[i].Token.Text))
                {
                    names.Add(i);
                }
            }
        }

        var allKnown = true;
        for (var i = 0; i < analyzed.Count; i++)
        {
            if (names.Contains(i))
            {
                analyzed[i] = new AnalyzedToken(analyzed[i].Token, []);
                input[i] = analyzed[i];
                slips[i] = [];
                continue;
            }

            if (readings.Slips[i] is { Kind: WordSlipKind.Only } slip)
            {
                slipErrors.Add(slip.Error);
            }

            if (analyzed[i].Readings.Count == 0)
            {
                allKnown = false;
                errors.Add(new ErrorTag(ErrorTags.VocabUnknown, analyzed[i].Token.Span, string.Empty, analyzed[i].Token.Text));
            }
        }

        var resolved = ReadingResolver.Resolve(input, readings.AccentVariants, match, r => Cost(r, slips, breaks, sentenceBreaks), _rules, _language.Folding, slips, trace, breaks);

        // An alternative slip is the learner's when the resolver read the word as the slip and nothing else; the returned token then lists its readings after the
        // lexicon's, as the intent stage needs them (cuánto costa matches cuánto [VERB:costar]). Otherwise the word is what the lexicon says, and nothing changes.
        for (var i = 0; i < analyzed.Count; i++)
        {
            if (slips[i].Count > 0 && readings.Slips[i] is { } slip && slip.IsChosen(resolved[i].Readings))
            {
                slipErrors.Add(slip.Error);
                analyzed[i] = readings.TokensWithSlips[i];
            }
        }

        var checkErrors = new List<ErrorTag>();
        var checkerTrace = trace is null ? null : new AnalysisTrace();
        _rules.CreateAgreementChecker(resolved, checkErrors, breaks, checkerTrace, sentenceBreaks).Run();
        var notes = ReadAccentedVerbs(names, breaks, sentenceBreaks, ref resolved, ref checkErrors);
        if (trace is not null)
        {
            if (notes.Count == 0)
            {
                foreach (var ev in checkerTrace!.Events)
                {
                    trace.Record(ev.RuleId, ev.TokenIndex, ev.Detail);
                }
            }
            else
            {
                foreach (var note in notes)
                {
                    var index = IndexOfSpan(resolved, note.Span);
                    trace.Record("R.accent-verb", index, $"{note.Written} -> {note.Accented} ({note.Marks})");
                }

                // Re-run checker tracing on the final resolved tokens so superseded pre-accent errors (e.g. "ayer compre pan") are never left in the trace.
                _rules.CreateAgreementChecker(resolved, [], breaks, trace, sentenceBreaks).Run();
            }
        }

        errors.AddRange(checkErrors);

        // A slip's error gives way to a check's error of the same tag on the same word (hay un pans: the article's number, pan, not the plural's ending).
        foreach (var slipError in slipErrors)
        {
            if (!errors.Exists(e => e.Tag == slipError.Tag && e.Span == slipError.Span))
            {
                errors.Add(slipError);
            }
        }

        // Z01b (M103): which clauses are negated, read on the resolved readings (names carry none) and the typed breaks.
        var negation = _rules.NegatedClauses(resolved, breaks);
        return new AnalysisResult(
            analyzed,
            match?.Slots ?? [],
            OrderErrors(errors),
            match?.Grammar.Id,
            allKnown ? 1.0 : 0.5,
            ResolvedWords(text, analyzed, resolved, names),
            notes.Count == 0 ? null : notes,
            negation.Contains(true),
            negation.Count > 1 && negation.Contains(true) ? negation : null);
    }

    private static bool IsNameShaped(string text) => text.Length > 0 && text.All(static c => char.IsLetter(c));

    // M70 (the owner's answer of 2026-11-01, D-game-22 item 3): a verb written without the accent that marks its tense (compre for compré) is read as the accented
    // form where the written form has a tense error and nothing else, the accented form has a person and number of the written one, and reading it takes the error
    // away and adds none: ayer compre pan is ayer compré pan, with a note that names compré and no cost. The person is the learner's: ayer compro pan keeps
    // conj.tense compré (compró is the third person, another sentence), and a person error is left as it is (ella compro pan: compra; usted compro: compra; cómo se
    // llamo: llama), because the accented form there would change whom the sentence is about. A word whose accented forms are another verb's or no verb's (como,
    // cómo) is left to the accent variants of step 0.
    private List<AccentNote> ReadAccentedVerbs(
        IReadOnlySet<int> names,
        IReadOnlyList<int> breaks,
        IReadOnlyList<int> sentenceBreaks,
        ref IReadOnlyList<AnalyzedToken> resolved,
        ref List<ErrorTag> checkErrors)
    {
        var notes = new List<AccentNote>();
        for (var i = 0; i < resolved.Count; i++)
        {
            var token = resolved[i].Token;
            var onWord = checkErrors.FindAll(e => e.Span.Start < token.Span.End && token.Span.Start < e.Span.End);
            var written = resolved[i].Readings.Where(ReadingClasses.IsFiniteVerb).ToList();
            if (names.Contains(i) || onWord.Count == 0 || !onWord.TrueForAll(e => e.Tag == ErrorTags.ConjTense && e.Span == token.Span) || written.Count == 0)
            {
                continue;
            }

            var variants = _lexicon.LookupWithAccentVariants(token.Text).Variants
                .Where(v => ReadingClasses.IsFiniteVerb(v.Reading) && written.Exists(w => string.Equals(w.Lemma, v.Reading.Lemma, StringComparison.Ordinal)))
                .ToList();
            foreach (var form in variants.Select(static v => v.Form).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            {
                var readings = variants
                    .Where(v => string.Equals(v.Form, form, StringComparison.Ordinal) && written.Exists(w => w.Person == v.Reading.Person && w.Number == v.Reading.Number))
                    .Select(static v => v.Reading)
                    .Distinct()
                    .ToList();
                if (readings.Count == 0)
                {
                    continue;
                }

                var trial = new List<AnalyzedToken>(resolved);
                trial[i] = new AnalyzedToken(token, readings);
                var trialErrors = new List<ErrorTag>();
                _rules.CreateAgreementChecker(trial, trialErrors, breaks, null, sentenceBreaks).Run();
                var before = checkErrors;
                if (trialErrors.Exists(e => e.Span.Start < token.Span.End && token.Span.Start < e.Span.End) || trialErrors.Exists(e => !before.Contains(e)))
                {
                    continue;
                }

                resolved = trial;
                checkErrors = trialErrors;
                var reading = readings[0];
                var marks = written.Exists(w => string.Equals(w.Lemma, reading.Lemma, StringComparison.Ordinal) && w.Tense == reading.Tense && w.Mood == reading.Mood)
                    ? AccentMark.Person
                    : AccentMark.Tense;
                notes.Add(new AccentNote(token.Span, token.Text, form, marks, reading));
                break;
            }
        }

        return notes;
    }

    // One resolved word per token: a name keeps no reading, an unknown word has none, and a word gets the reading the resolver left first.
    private List<ResolvedWord> ResolvedWords(NormalizedText text, IReadOnlyList<AnalyzedToken> analyzed, IReadOnlyList<AnalyzedToken> resolved, IReadOnlySet<int> names)
    {
        var words = new List<ResolvedWord>(text.Tokens.Count);
        var reported = new ReportedReadings(_rules).Choose(text.Tokens, analyzed, resolved, names, _lexicon);
        var inQuestion = QuestionTokens(text);
        ReportPerfects(reported);
        for (var i = 0; i < text.Tokens.Count; i++)
        {
            if (names.Contains(i))
            {
                words.Add(new ResolvedWord(text.Tokens[i], WordRole.Name, null, inQuestion[i]));
            }
            else if (analyzed[i].Readings.Count == 0)
            {
                words.Add(new ResolvedWord(text.Tokens[i], WordRole.Unknown, null, inQuestion[i]));
            }
            else
            {
                words.Add(new ResolvedWord(text.Tokens[i], WordRole.Word, reported[i], inQuestion[i]));
            }
        }

        return words;
    }

    // M141: the auxiliary of a present perfect is reported as the verb of the participle after it, in the present perfect, with the person and number of the auxiliary
    // (he comido: he is comer, 1 sg, perf, ind). The participle keeps its own reading: the verb, with no person, tense or mood, and VerbForm part.
    private void ReportPerfects(LexicalFeatures?[] reported)
    {
        for (var i = 0; i + 1 < reported.Length; i++)
        {
            if (reported[i] is { } auxiliary && _rules.IsPerfectAuxiliary(auxiliary) && reported[i + 1] is { VerbForm: LexiconSchema.Participle } participle)
            {
                reported[i] = auxiliary with { Lemma = participle.Lemma, Tense = LexiconSchema.PresentPerfect };
            }
        }
    }

    // Tokens belonging to a clause closed by a question mark (NormalizedText.Questions, bounded on the left by NormalizedText.Breaks).
    private static bool[] QuestionTokens(NormalizedText text)
    {
        var inQuestion = new bool[text.Tokens.Count];
        if (text.Questions is not { Count: > 0 } questions)
        {
            return inQuestion;
        }

        var breaks = text.Breaks ?? [];
        foreach (var q in questions)
        {
            if (q < 0 || q >= inQuestion.Length)
            {
                continue;
            }

            var start = 0;
            foreach (var b in breaks)
            {
                if (b <= q)
                {
                    start = b;
                }
                else
                {
                    break;
                }
            }

            for (var i = start; i <= q; i++)
            {
                inQuestion[i] = true;
            }
        }

        return inQuestion;
    }

    // What the resolver minimizes: the number of distinct errors the checks find in one resolved reading of the sentence. A sentence that has a past-time adverb and
    // no finite verb at all costs two more, which is more than one tense mistake: ayer canto is not a noun and an adverb, it is a present verb after ayer. Without a
    // past-time adverb no such charge is made, because a sentence of nouns and adjectives (a list, a name, a greeting) has no verb and is fine.
    //
    // M58: a word read as a learner's slip (costa as costar) costs half an error: the slip is an error, so a reading of the word as written that the checks find
    // nothing wrong with is cheaper (la costa, costa alone), and a reading of it that makes another mistake is dearer (cuánto costa: the noun disagrees with
    // cuánto, so the verb is read, with its missed stem change). The errors are counted double so that the half is a whole number; the order of every other
    // reading is unchanged.
    private static int IndexOfSpan(IReadOnlyList<AnalyzedToken> tokens, TextSpan span)
    {
        for (var i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].Token.Span == span)
            {
                return i;
            }
        }

        return -1;
    }

    private int Cost(IReadOnlyList<AnalyzedToken> resolved, IReadOnlyList<IReadOnlyList<LexicalFeatures>> slips, IReadOnlyList<int> breaks, IReadOnlyList<int> sentenceBreaks)
    {
        var found = new List<ErrorTag>();
        var checker = _rules.CreateAgreementChecker(resolved, found, breaks, null, sentenceBreaks);
        checker.Run();
        var cost = found.Distinct().Count();
        cost += checker.HasPastTimeMarker() && !resolved.Any(static t => t.Readings.Any(ReadingClasses.IsFiniteVerb)) ? PastMarkerWithoutVerbCost : 0;
        cost *= 2;
        for (var i = 0; i < resolved.Count; i++)
        {
            if (slips[i].Count > 0 && resolved[i].Readings.Count > 0 && resolved[i].Readings.All(slips[i].Contains))
            {
                cost++;
            }
        }

        return cost;
    }

    private List<ErrorTag> OrderErrors(List<ErrorTag> errors)
    {
        var ordered = errors.Distinct().ToList();
        ordered.Sort(CompareErrors);
        return ordered;
    }

    private int CompareErrors(ErrorTag left, ErrorTag right)
    {
        var cmp = left.Span.Start.CompareTo(right.Span.Start);
        if (cmp != 0)
        {
            return cmp;
        }

        cmp = TagRank(left.Tag).CompareTo(TagRank(right.Tag));
        if (cmp != 0)
        {
            return cmp;
        }

        cmp = left.Span.Length.CompareTo(right.Span.Length);
        if (cmp != 0)
        {
            return cmp;
        }

        cmp = string.CompareOrdinal(left.Tag, right.Tag);
        if (cmp != 0)
        {
            return cmp;
        }

        cmp = string.CompareOrdinal(left.Expected, right.Expected);
        return cmp != 0 ? cmp : string.CompareOrdinal(left.Actual, right.Actual);
    }

    // The rank of the tag in the language's error tag set; a tag the set does not list sorts after all that it does.
    private int TagRank(string tag)
    {
        return _language.ErrorTags.Rank(tag);
    }

    private static bool IsDigits(string text)
    {
        if (text.Length == 0)
        {
            return false;
        }

        foreach (var c in text)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    // The readings of one token, and the learner's slip it may stand for (M58): an irregular verb form the lexicon lacks is the verb, with the conj.irregular error it
    // stands for (costan), a lexicon word that is also such a form gets the verb as an alternative (costa), and a plural the lexicon lacks that is a lexicon noun with
    // the wrong ending is the plural noun, with the noun.number error it stands for (pans); the caller drops a slip for a name. The accent variants are the readings
    // of the accented spellings of a plain lexicon form (esta, está); only the resolver reads them, and it keeps them only where the neighbouring words call for
    // them, so the returned tokens, the grammar matching and the intent stage see the readings of the spelling as typed.
    private IReadOnlyList<LexicalFeatures> ReadingsFor(Token token, out WordSlip? slip, out IReadOnlyList<LexicalFeatures> accentVariants)
    {
        slip = null;
        accentVariants = [];
        if (_morphology.TryGetRegularization(token.Text, out var regularized))
        {
            IReadOnlyList<LexicalFeatures> verb = [VerbReading(regularized)];
            slip = new WordSlip(verb, IrregularError(token, regularized), WordSlipKind.Only);
            return verb;
        }

        var found = _lexicon.LookupWithAccentVariants(token.Text);
        if (found.Exact.Count > 0)
        {
            accentVariants = [.. found.Variants.Select(static v => v.Reading)];
            IReadOnlyList<LexicalFeatures> readings = [.. found.Exact];
            slip = SlipOfWord(token, readings);
            return readings;
        }

        if (IsDigits(token.Text))
        {
            var number = string.Equals(token.Text, "1", StringComparison.Ordinal) ? LexiconSchema.Singular : LexiconSchema.Plural;
            return [new LexicalFeatures(token.Text, LexiconSchema.Numeral, null, number, null, null, null)];
        }

        if (_morphology.TryGetPluralSlip(token.Text, out var plural) && PluralReadings(plural) is { Count: > 0 } nouns)
        {
            slip = new WordSlip(nouns, new ErrorTag(ErrorTags.NounNumber, token.Span, plural.Expected, token.Text), WordSlipKind.Only);
            return nouns;
        }

        return [];
    }

    // The regularized verb a lexicon word may also stand for (costa for cuesta), unless the word already has that reading. Beside nouns only, the resolver weighs it
    // in every sentence; beside a word of another class (podo, solo, esto), only a grammar that names the verb does, so that yo solo quiero pan stays the adverb.
    private WordSlip? SlipOfWord(Token token, IReadOnlyList<LexicalFeatures> readings)
    {
        if (!_morphology.TryGetRegularizationOfWord(token.Text, out var regularized))
        {
            return null;
        }

        var verb = VerbReading(regularized);
        if (readings.Contains(verb))
        {
            return null;
        }

        var kind = readings.All(static r => r.Pos == LexiconSchema.Noun) ? WordSlipKind.BesideNoun : WordSlipKind.ByGrammarOnly;
        return new WordSlip([verb], IrregularError(token, regularized), kind);
    }

    // The readings of the plural the learner meant, as the lexicon has them (panes: pan, a masculine plural noun), or else those of the singular made plural. M66: an
    // adjective's too (azules), after the noun's when the lemma is both.
    private List<LexicalFeatures> PluralReadings(PluralSlip slip)
    {
        return [.. PluralReadings(slip, LexiconSchema.Noun), .. PluralReadings(slip, LexiconSchema.Adjective)];
    }

    private List<LexicalFeatures> PluralReadings(PluralSlip slip, string pos)
    {
        var plural = _lexicon.Lookup(slip.Expected)
            .Where(r => r.Pos == pos && r.Number == LexiconSchema.Plural && string.Equals(r.Lemma, slip.Lemma, StringComparison.Ordinal))
            .ToList();
        if (plural.Count > 0)
        {
            return plural;
        }

        return _lexicon.Lookup(slip.Lemma)
            .Where(r => r.Pos == pos && string.Equals(r.Lemma, slip.Lemma, StringComparison.Ordinal))
            .Select(static r => r with { Number = LexiconSchema.Plural })
            .Distinct()
            .ToList();
    }

    private static LexicalFeatures VerbReading(RegularizedForm regularized)
    {
        return new LexicalFeatures(
            regularized.Lemma,
            LexiconSchema.Verb,
            regularized.Person,
            regularized.Number,
            regularized.Tense,
            LexiconSchema.Indicative,
            null);
    }

    private static ErrorTag IrregularError(Token token, RegularizedForm regularized)
    {
        return new ErrorTag(ErrorTags.ConjIrregular, token.Span, regularized.Expected, token.Text);
    }
}
