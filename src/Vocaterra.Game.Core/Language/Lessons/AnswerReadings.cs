using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Game.Core.Language.Lessons;

/// <summary>
/// What a lesson step and a check item both ask of an answer beyond its intent (Z10b): the negation the phrase's own reading has, and the lemma of the finite verb. One reading each, shared by
/// <c>LessonRunner</c> (the step's <c>negationRetry</c> and <c>lemma</c>) and <c>CheckGrader</c> (a check item's grade), so «tengo» and «no tengo», «puedo» and «voy a» are told apart the same way in both.
/// </summary>
internal static class AnswerReadings
{
    /// <summary>The intents whose lines answer a question with a particle («No», «no quiero», «No sé»): the learner answers no whatever the negation of the phrase (Z02c).</summary>
    internal static readonly HashSet<string> NegationFreeIntents = new(StringComparer.Ordinal) { "confirm", "deny", "dont_know" };

    /// <summary>The negation the phrase's reading has: <see cref="Negated"/>, and the clause list of a phrase of several clauses with one negated.</summary>
    internal sealed record PhraseNegation(bool Negated, IReadOnlyList<bool>? ClauseNegation)
    {
        /// <summary>The phrase's negation, or <see langword="null"/> when its intent carries none to compare or its reading does not communicate.</summary>
        /// <param name="intent">The phrase's intent.</param>
        /// <param name="verdict">The verdict of the phrase's own text at its prompt.</param>
        internal static PhraseNegation? Of(string intent, Verdict verdict) =>
            !NegationFreeIntents.Contains(intent) && verdict.Communicated ? new PhraseNegation(verdict.Negated, verdict.ClauseNegation) : null;

        /// <summary>Whether the line has this negation: the same <c>Negated</c> and, when the phrase has a clause list, the same list.</summary>
        /// <param name="negated">Whether the line was read as negated.</param>
        /// <param name="clauseNegation">The line's clause list.</param>
        internal bool Agrees(bool negated, IReadOnlyList<bool>? clauseNegation) =>
            negated == Negated && (ClauseNegation is null || (clauseNegation is { } said && said.SequenceEqual(ClauseNegation)));
    }

    /// <summary>
    /// The lemma of the answer's finite verb when it is not the wanted one and the core found no error to flag, else <see langword="null"/>. A line with no finite verb (or none with a lemma)
    /// is not judged; with several verbs one with the wanted lemma is enough.
    /// </summary>
    /// <param name="errors">The line's errors.</param>
    /// <param name="words">The line's words, or <see langword="null"/> when the core gave none.</param>
    /// <param name="wanted">The lemma.</param>
    /// <param name="timeWords">Marks the words that belong to a future-time word (their verb is not the answer's), or <see langword="null"/> for none.</param>
    internal static string? WrongLemma(IReadOnlyList<GuideError> errors, IReadOnlyList<GuideWord>? words, string wanted, Func<IReadOnlyList<string>, bool[]>? timeWords)
    {
        if (errors.Any(static e => e.Tag.StartsWith("conj.", StringComparison.Ordinal)) || words is null)
        {
            return null;
        }

        var lemmas = FiniteVerbs(words, timeWords?.Invoke(words.Select(static w => w.Text).ToList())).Where(static w => !string.IsNullOrEmpty(w.Lemma)).Select(static w => w.Lemma!).ToList();
        return lemmas.Count == 0 || lemmas.Contains(wanted, StringComparer.OrdinalIgnoreCase) ? null : lemmas[0];
    }

    /// <summary>The finite verbs of an answer: those with a person and a number that are not infinitives, leaving out a verb inside a time word.</summary>
    /// <param name="words">The line's words.</param>
    /// <param name="time">Which words are time words, or <see langword="null"/> for none.</param>
    internal static List<GuideWord> FiniteVerbs(IReadOnlyList<GuideWord> words, bool[]? time) =>
        words.Where((w, i) => (time is null || !time[i]) && string.Equals(w.Pos, "verb", StringComparison.Ordinal) && w.Person is { Length: > 0 } && w.Number is { Length: > 0 }
            && !string.Equals(w.Mood, "inf", StringComparison.OrdinalIgnoreCase) && !string.Equals(w.Mood, "infinitive", StringComparison.OrdinalIgnoreCase)).ToList();
}
