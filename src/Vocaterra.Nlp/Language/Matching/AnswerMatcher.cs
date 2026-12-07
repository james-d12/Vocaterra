using System.Runtime.CompilerServices;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Language.Packs;

// System.IO.MatchType (implicit usings) would otherwise make the name ambiguous.
using MatchType = Vocaterra.Nlp.Core.Stages.MatchType;

namespace Vocaterra.Nlp.Language.Matching;

/// <summary>
/// Matches normalized text against an <see cref="AnswerSet"/>: exact on a canonical phrase, then on an alias, then fuzzy.
/// </summary>
/// <remarks>
/// All comparisons ignore accents on both sides. The fuzzy stage compares against every canonical and alias phrase twice, once
/// as spelled and once as phonetic keys (see <see cref="IPhoneticKey"/>), and takes the smaller Damerau-Levenshtein distance
/// <c>d</c>. The budget is inclusive: the allowed distance is <c>floor(length / divisor)</c> with the phrase's length in characters and
/// divisor 4, 5 or 6 for Beginner, Intermediate and Advanced, so a phrase of 4 to 7 characters allows one edit at Beginner. The decision
/// runs through a <see cref="Margin"/> on the distance: <c>d</c> below the budget is an accepted fuzzy match, <c>d</c> exactly at the budget
/// is uncertain and still a match, and <c>d</c> above it is no match. Every fuzzy match has type <see cref="MatchType.Fuzzy"/> and
/// confidence <c>1 - d/length</c>; the budget's edge is not reported as a low confidence of its own, so a near miss at the edge is
/// communicated like any other match. The lowest distance wins; equal distances go to the ordinally smallest answer id.
/// </remarks>
public static class AnswerMatcher
{
    // Half a character: integer distances then land strictly Accept below the budget, Uncertain on it and Reject above it.
    private const double LimitEpsilon = 0.5;

    /// <summary>
    /// Matches the text against the answer set. <paramref name="language"/> supplies the accent folding, the phonetic key and the normalizer of
    /// the set's own phrases. <paramref name="options"/> normalizes the set's own phrases and should equal the options used to normalize
    /// <paramref name="text"/> (default options when null).
    /// </summary>
    /// <returns>
    /// The match. For <see cref="MatchType.None"/> the answer id is null, confidence is 0 and the distance is the smallest one found.
    /// For fuzzy matches the distance is the smaller of the spelling and phonetic distances, so a spelling variant that sounds
    /// identical (for example <c>baca</c> for <c>vaca</c>) has distance 0 and <c>LikelyPronunciation</c> set.
    /// </returns>
    public static MatchResult Match(
        NormalizedText text,
        AnswerSet set,
        Difficulty difficulty,
        ILanguagePack language,
        NormalizationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(language);
        var divisor = Divisor(difficulty);

        var input = language.Folding.MatchingKey(text.Text);
        var candidates = BuildCandidates(set, language, options ?? NormalizationOptions.Default);

        if (input.Length > 0)
        {
            foreach (var candidate in candidates)
            {
                if (!candidate.IsAlias && string.Equals(candidate.Phrase, input, StringComparison.Ordinal))
                {
                    return new MatchResult(candidate.AnswerId, MatchType.Exact, 0, false, 1.0);
                }
            }

            foreach (var candidate in candidates)
            {
                if (candidate.IsAlias && string.Equals(candidate.Phrase, input, StringComparison.Ordinal))
                {
                    return new MatchResult(candidate.AnswerId, MatchType.Alias, 0, false, 1.0);
                }
            }
        }

        return MatchFuzzy(input, candidates, divisor, language.PhoneticKey);
    }

    /// <summary>Returns the largest edit distance that still counts as a fuzzy match for a phrase of the given length.</summary>
    public static int MaxDistance(int length, Difficulty difficulty)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        return length / Divisor(difficulty);
    }

    private static MatchResult MatchFuzzy(string input, IReadOnlyList<Candidate> candidates, int divisor, IPhoneticKey phonetic)
    {
        var inputKey = phonetic.Compute(input);
        Candidate? best = null;
        var bestDistance = 0;
        var bestPhonetic = 0;
        var bestSpelling = 0;
        var smallest = int.MaxValue;

        // Candidates are sorted by ordinal answer id, so keeping the first of equal distances breaks ties by id.
        foreach (var candidate in candidates)
        {
            var (spelling, phoneticDistance) = Distances(input, inputKey, candidate.Phrase, phonetic);
            var distance = Math.Min(spelling, phoneticDistance);
            smallest = Math.Min(smallest, distance);

            var limit = candidate.Phrase.Length / divisor;
            if (Decide(distance, limit) == MarginDecision.Reject)
            {
                continue;
            }

            if (best is null || distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
                bestSpelling = spelling;
                bestPhonetic = phoneticDistance;
            }
        }

        if (best is not { } winner)
        {
            return new MatchResult(null, MatchType.None, smallest == int.MaxValue ? 0 : smallest, false, 0.0);
        }

        var confidence = 1.0 - ((double)bestDistance / winner.Phrase.Length);
        var likelyPronunciation = bestPhonetic == 0 && bestSpelling > 0;
        return new MatchResult(winner.AnswerId, MatchType.Fuzzy, bestDistance, likelyPronunciation, confidence);
    }

    /// <summary>
    /// The spelling and the phonetic distance between an input and a candidate phrase, both in matching-key form; the match distance is the smaller. The near miss
    /// of <see cref="AnswerNearMisses"/> measures the nearest phrase with the same distance.
    /// </summary>
    internal static (int Spelling, int Phonetic) Distances(string input, string inputKey, string phrase, IPhoneticKey phonetic)
    {
        return (DamerauLevenshtein.Distance(input, phrase), DamerauLevenshtein.Distance(inputKey, phonetic.Compute(phrase)));
    }

    // Lower distance is better, so the score is the negated distance and the threshold the negated limit.
    private static MarginDecision Decide(int distance, int limit)
    {
        return new Margin(-limit, LimitEpsilon).Evaluate(-distance);
    }

    private static int Divisor(Difficulty difficulty)
    {
        return difficulty switch
        {
            Difficulty.Beginner => 4,
            Difficulty.Intermediate => 5,
            Difficulty.Advanced => 6,
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Unknown difficulty."),
        };
    }

    private static readonly ConditionalWeakTable<AnswerSet, Dictionary<(ILanguagePack Language, NormalizationOptions Options), IReadOnlyList<Candidate>>> CandidateCache = new();

    /// <summary>
    /// The phrases of the set the matcher compares a line with, every canonical phrase and alias normalized and in matching-key form, in the matcher's order:
    /// ordinal answer id, the canonical phrase before the aliases, then ordinal phrase. A phrase that normalizes to nothing is left out.
    /// Cached per <see cref="AnswerSet"/>, language pack and normalization options so matching, near-miss search and alignment do not re-normalize the set on every turn.
    /// </summary>
    internal static IReadOnlyList<Candidate> BuildCandidates(AnswerSet set, ILanguagePack language, NormalizationOptions options)
    {
        var byKey = CandidateCache.GetOrCreateValue(set);
        var key = (language, options);
        lock (byKey)
        {
            if (byKey.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var candidates = new List<Candidate>();
        foreach (var answer in set.Answers)
        {
            AddCandidate(candidates, answer.AnswerId, answer.Canonical, isAlias: false, language, options);
            foreach (var alias in answer.Aliases)
            {
                AddCandidate(candidates, answer.AnswerId, alias, isAlias: true, language, options);
            }
        }

        // Stable sort: ordinal answer id, canonical before aliases, then ordinal phrase.
        IReadOnlyList<Candidate> ordered = candidates
            .OrderBy(static c => c.AnswerId, StringComparer.Ordinal)
            .ThenBy(static c => c.IsAlias)
            .ThenBy(static c => c.Phrase, StringComparer.Ordinal)
            .ToArray();

        lock (byKey)
        {
            if (!byKey.TryGetValue(key, out var existing))
            {
                byKey.Add(key, ordered);
                return ordered;
            }

            return existing;
        }
    }

    private static void AddCandidate(List<Candidate> candidates, string answerId, string raw, bool isAlias, ILanguagePack language, NormalizationOptions options)
    {
        var normalized = language.Normalizer.Normalize(raw, options);
        var phrase = language.Folding.MatchingKey(normalized.Text);
        if (phrase.Length > 0)
        {
            candidates.Add(new Candidate(answerId, phrase, isAlias, normalized));
        }
    }

    /// <summary>One phrase of an answer: its matching key (<see cref="Phrase"/>) and the phrase normalized as the line is (<see cref="Normalized"/>).</summary>
    internal readonly record struct Candidate(string AnswerId, string Phrase, bool IsAlias, NormalizedText Normalized);
}
