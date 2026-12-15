namespace Vocaterra.Nlp.Es.Analysis;

using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Language.Lexicon;

// M141: the present perfect (he comido). The analyzer reads the auxiliary and the participle after it as one verb (LinguisticAnalyzer.ReadPerfects): the auxiliary keeps its
// reading of haber, with its person and number, and the participle is a verb reading with VerbForm part. The checks here are the tense ones, all conj.tense, and the
// agreement of the auxiliary with its subject is the ordinary subject-verb check (yo ha comido gives he).
internal sealed partial class SpanishAgreementChecker
{
    // True when the word at index is a participle read after an auxiliary (every reading of it is one).
    private bool IsParticiple(int index)
    {
        return index >= 0
            && index < _tokens.Count
            && _tokens[index].Readings.Count > 0
            && _tokens[index].Readings.All(static r => r.VerbForm == LexiconSchema.Participle);
    }

    // True when the word at index is the auxiliary of a present perfect: every reading of it is the auxiliary and a participle follows.
    private bool IsPerfectAuxiliary(int index)
    {
        return index + 1 < _tokens.Count
            && IsParticiple(index + 1)
            && _tokens[index].Readings.Count > 0
            && _tokens[index].Readings.All(_rules.IsPerfectAuxiliary);
    }

    // The auxiliary's reading (its person and number) and the participle's (its verb) of the perfect that starts at index.
    private (LexicalFeatures Auxiliary, LexicalFeatures Participle) PerfectAt(int index)
    {
        return (_tokens[index].Readings[0], _tokens[index + 1].Readings[0]);
    }

    // The perfect after a past-time marker or a future-time marker is the wrong tense for it: ayer he comido gives comí, mañana he comido gives voy a comer, so the learner
    // meets the form the marker takes, as with a present verb (ayer como). The error spans both words, as ir without a does: the expected form replaces the pair.
    private void AddPerfectTense(int index, bool future, string ruleId)
    {
        var (auxiliary, participle) = PerfectAt(index);
        string? expected;
        if (future)
        {
            var goer = _morphology.Conjugate("ir", auxiliary.Person!, auxiliary.Number!, LexiconSchema.Present);
            expected = goer is null ? null : goer + " a " + participle.Lemma;
        }
        else
        {
            expected = _morphology.Conjugate(participle.Lemma, auxiliary.Person!, auxiliary.Number!, LexiconSchema.Preterite);
        }

        Add(ErrorTags.ConjTense, index, index + 1, expected ?? string.Empty, TextOf(index) + " " + TextOf(index + 1), ruleId);
    }

    // A finite verb right after the auxiliary (he comí) is the participle's place: conj.tense, the participle of the verb expected, as a finite verb after ir a or a modal
    // expects the infinitive. Only a word that is a finite verb in every reading is taken (he vino would be a noun after the auxiliary), and the auxiliary is the present of
    // haber with a reading that is the auxiliary; a word that is no auxiliary (he, the adverb of he aquí) is left alone.
    private void CheckPerfectParticiple()
    {
        for (var i = 0; i + 1 < _tokens.Count; i++)
        {
            if (IsPerfectAuxiliary(i) || !_tokens[i].Readings.Any(_rules.IsPerfectAuxiliary))
            {
                continue;
            }

            var next = i + 1;
            var finite = Readings(next, static r => IsDeclarativeFiniteVerb(r) && r.Lemma != "haber");
            if (finite.Count == 0 || !_tokens[next].Readings.All(IsFiniteVerb))
            {
                continue;
            }

            var representative = finite.FirstOrDefault(static r => r.Mood == LexiconSchema.Indicative) ?? finite[0];
            if (_morphology.PastParticiple(representative.Lemma) is { } expected)
            {
                Add(ErrorTags.ConjTense, next, next, expected, TextOf(next), "C.perfect-finite");
            }
        }
    }
}
