using System.Diagnostics;
using System.Text.Json;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// Answer sets graded in their prompts (M140, review T1). The answer sets were only ever matched alone (<c>GameBundleContractTests</c>); a gap in an answer or a collision between
/// the answers of two prompts (the M97 and M108 <c>vocab.wrong</c> bug class) was first seen in a playtest. Both tests grade with <see cref="TextGrader"/>, which applies the prompt's
/// grammars and name fallback, and neither edits the bundle.
/// <list type="bullet">
/// <item><description><b>Own prompt.</b> Every canonical and every alias of the answer set of every prompt, graded at that prompt, must be communicated, carry no error, be resolved
/// as an answer match (<see cref="ResolvedBy.Exact"/> for a canonical, <see cref="ResolvedBy.Exact"/> or <see cref="ResolvedBy.Alias"/> for an alias) and recast to itself (the
/// recast of the line normalizes to the line's own normalized text).</description></item>
/// <item><description><b>Cross-prompt.</b> At each constrained prompt, the canonicals of every other answer set that are not also a string of the prompt's own set (compared after
/// normalization) are correct lines that are not this prompt's answers. They must not be taken as an answer (<see cref="ResolvedBy.Fuzzy"/>, or an exact or alias match, would
/// mean the matcher took a stranger's phrase for this prompt's) and must not draw a bogus <c>vocab.wrong</c>: the verdict's near-miss route (<see cref="AnswerNearMisses"/>, which
/// <c>VerdictAssembler.DeriveVocabWrong</c> turns into a <c>vocab.wrong</c> naming the answer's word) fired for two unrelated phrases, one slip of a pair of words apart. The other
/// route of <c>DeriveVocabWrong</c> (the first content word of a line no intent understands, at a prompt with one answer or a quiz) is the design's way of telling the learner what
/// the answer was, not a collision, and is not checked. Each distinct normalized foreign string is graded once per prompt.</description></item>
/// </list>
/// A failure that holds today is listed in <c>Data/answer-set-waivers.json</c> (<see cref="AnswerSetWaivers"/>): the test fails on a failure not waived and on a waiver that no longer fails.
/// </summary>
public class AnswerSetPromptTests
{
    private static readonly NormalizationOptions Options = NormalizationOptions.Analysis;

    [Fact]
    public void EveryAnswerOfEveryPromptsSetIsGradedAsAnAnswerInItsOwnPrompt()
    {
        var bundle = TestSupport.Bundle;
        var grader = new TextGrader(bundle);
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var failures = new List<AnswerSetWaivers.Failure>();
        var graded = 0;

        foreach (var prompt in bundle.Prompts.Values.OrderBy(static prompt => prompt.PromptId, StringComparer.Ordinal))
        {
            if (!bundle.AnswerSets.TryGetValue(prompt.AnswerSetId, out var set))
            {
                continue;
            }

            foreach (var answer in set.Answers)
            {
                foreach (var (text, isAlias) in Strings(answer))
                {
                    graded++;
                    var verdict = grader.Grade(text, prompt);
                    CheckOwn(failures, bundle, analyzer, prompt, set, text, isAlias, verdict);
                }
            }
        }

        Assert.True(graded > 0);
        AnswerSetWaivers.Assert("own-prompt", failures, graded);
    }

    [Fact]
    public void AnotherSetsAnswersAreNeitherTakenNorGivenABogusNearMissAtAConstrainedPrompt()
    {
        var bundle = TestSupport.Bundle;
        var grader = new TextGrader(bundle);
        var language = bundle.Language;
        var failures = new List<AnswerSetWaivers.Failure>();
        var graded = 0;
        var stopwatch = Stopwatch.StartNew();

        // Each foreign canonical once, with the normalized text that identifies it, in ordinal set order.
        var foreign = new List<(string SetId, string Text, string Key)>();
        foreach (var set in bundle.AnswerSets.Values.OrderBy(static set => set.AnswerSetId, StringComparer.Ordinal))
        {
            foreach (var answer in set.Answers)
            {
                foreign.Add((set.AnswerSetId, answer.Canonical, language.Normalizer.Normalize(answer.Canonical, Options).Text));
            }
        }

        foreach (var prompt in bundle.Prompts.Values.Where(static prompt => prompt.Mode == RecognitionMode.Constrained).OrderBy(static prompt => prompt.PromptId, StringComparer.Ordinal))
        {
            if (!bundle.AnswerSets.TryGetValue(prompt.AnswerSetId, out var own))
            {
                continue;
            }

            var ownKeys = own.Answers.SelectMany(Strings).Select(pair => language.Normalizer.Normalize(pair.Text, Options).Text).ToHashSet(StringComparer.Ordinal);
            var seen = new HashSet<string>(ownKeys, StringComparer.Ordinal);
            foreach (var (setId, text, key) in foreign)
            {
                if (string.Equals(setId, own.AnswerSetId, StringComparison.Ordinal) || !seen.Add(key))
                {
                    continue;
                }

                graded++;
                var verdict = grader.Grade(text, prompt);
                CheckForeign(failures, bundle, prompt, own, setId, text, verdict);
            }
        }

        Assert.True(graded > 0);
        AnswerSetWaivers.Assert("cross-prompt", failures, graded);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(30), $"the cross-prompt grading took {stopwatch.Elapsed.TotalSeconds:F1} s");
    }

    private static IEnumerable<(string Text, bool IsAlias)> Strings(Answer answer)
    {
        yield return (answer.Canonical, false);
        foreach (var alias in answer.Aliases)
        {
            yield return (alias, true);
        }
    }

    private static void CheckOwn(
        List<AnswerSetWaivers.Failure> failures,
        ContentBundle bundle,
        LinguisticAnalyzer analyzer,
        PromptSpec prompt,
        AnswerSet set,
        string text,
        bool isAlias,
        Verdict verdict)
    {
        void Fail(string check, string what)
        {
            failures.Add(new AnswerSetWaivers.Failure(prompt.PromptId, set.AnswerSetId, text, check, what));
        }

        if (!verdict.Communicated)
        {
            Fail("communicated", "not communicated");
        }

        if (verdict.Errors.Count > 0)
        {
            Fail("errors", "errors [" + string.Join(", ", verdict.Errors.Select(static error => error.Tag)) + "]");
        }

        var expected = isAlias ? verdict.ResolvedBy is ResolvedBy.Exact or ResolvedBy.Alias : verdict.ResolvedBy == ResolvedBy.Exact;
        if (!expected)
        {
            Fail("resolved-by", $"resolved by {verdict.ResolvedBy}, expected {(isAlias ? "Exact or Alias" : "Exact")}");
        }

        var normalized = bundle.Language.Normalizer.Normalize(text, Options);
        var analysis = analyzer.Analyze(normalized, PromptGrammars.For(bundle.Intents, prompt), NameFallbacks.For(prompt));
        var recast = RecastBuilder.Build(normalized, analysis, bundle.Lexicon, bundle.Language, verdict.Errors);
        var again = bundle.Language.Normalizer.Normalize(recast, Options).Text;
        if (!string.Equals(again, normalized.Text, StringComparison.Ordinal))
        {
            Fail("recast", $"recast \"{recast}\" normalizes to \"{again}\", not \"{normalized.Text}\"");
        }
    }

    private static void CheckForeign(
        List<AnswerSetWaivers.Failure> failures,
        ContentBundle bundle,
        PromptSpec prompt,
        AnswerSet own,
        string foreignSetId,
        string text,
        Verdict verdict)
    {
        if (verdict.ResolvedBy == ResolvedBy.Fuzzy)
        {
            failures.Add(new AnswerSetWaivers.Failure(prompt.PromptId, foreignSetId, text, "fuzzy", $"taken as a fuzzy answer of '{own.AnswerSetId}' (intent {verdict.Intent.Value}, communicated {verdict.Communicated})"));
        }
        else if (verdict.ResolvedBy is ResolvedBy.Exact or ResolvedBy.Alias)
        {
            failures.Add(new AnswerSetWaivers.Failure(prompt.PromptId, foreignSetId, text, "answer-take", $"taken as an {verdict.ResolvedBy} answer of '{own.AnswerSetId}' (intent {verdict.Intent.Value}, communicated {verdict.Communicated})"));
        }

        var normalized = bundle.Language.Normalizer.Normalize(text, Options);
        var nearMiss = AnswerNearMisses.Find(normalized, own, prompt.Difficulty, bundle.Language, bundle.Lexicon, bundle.AnalysisRules, Options);
        if (nearMiss is not null)
        {
            var bogus = verdict.Errors.FirstOrDefault(error => error.Tag == ErrorTags.VocabWrong
                && string.Equals(error.Expected, nearMiss.Expected, StringComparison.Ordinal)
                && string.Equals(error.Actual, nearMiss.Actual, StringComparison.Ordinal));
            if (bogus is not null)
            {
                failures.Add(new AnswerSetWaivers.Failure(prompt.PromptId, foreignSetId, text, "vocab-wrong", $"vocab.wrong says \"{bogus.Actual}\" should be \"{bogus.Expected}\""));
            }
        }
    }
}

/// <summary>The waiver file of the answer-set tests: one entry per (prompt or <c>*</c>, string, check), a reason class and a note; it can only shrink.</summary>
internal static class AnswerSetWaivers
{
    private static readonly string[] Reasons = ["fragment", "unaccented-alias", "content-gap", "core-gap"];

    internal sealed record Failure(string Prompt, string SetId, string Text, string Check, string What);

    private sealed record Waiver(string Prompt, string Text, string Check, string Reason, string Note);

    public static void Assert(string scope, List<Failure> failures, int graded)
    {
        var waivers = Load().Where(waiver => IsScope(waiver, scope)).ToList();
        var used = new HashSet<Waiver>();
        var unwaived = new List<Failure>();
        foreach (var failure in failures)
        {
            var waiver = waivers.FirstOrDefault(candidate => Covers(candidate, failure));
            if (waiver is null)
            {
                unwaived.Add(failure);
            }
            else
            {
                used.Add(waiver);
            }
        }

        var stale = waivers.Where(waiver => !used.Contains(waiver)).ToList();
        if (Environment.GetEnvironmentVariable("VOCATERRA_M140_DUMP") is { Length: > 0 } dump)
        {
            File.WriteAllText(Path.Combine(dump, scope + ".json"), JsonSerializer.Serialize(failures.Select(static f => new { f.Prompt, f.SetId, f.Text, f.Check, f.What }), new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }

        Xunit.Assert.True(
            unwaived.Count == 0 && stale.Count == 0,
            $"{scope}: {graded} strings graded, {failures.Count} failures, {waivers.Count} waivers.\n"
            + (unwaived.Count == 0 ? string.Empty : $"{unwaived.Count} failures are not waived (fix the content or the engine, or waive with a reason in answer-set-waivers.json):\n"
                + string.Join("\n", unwaived.Take(60).Select(static f => $"  [{f.Prompt}] set '{f.SetId}' \"{f.Text}\" {f.Check}: {f.What}")) + "\n")
            + (stale.Count == 0 ? string.Empty : $"{stale.Count} waivers no longer fail (delete them):\n"
                + string.Join("\n", stale.Take(60).Select(static w => $"  [{w.Prompt}] \"{w.Text}\" {w.Check} ({w.Reason})"))));
    }

    private static bool IsScope(Waiver waiver, string scope)
    {
        return scope == "own-prompt"
            ? waiver.Check is "communicated" or "errors" or "resolved-by" or "recast"
            : waiver.Check is "fuzzy" or "answer-take" or "vocab-wrong";
    }

    private static bool Covers(Waiver waiver, Failure failure)
    {
        return string.Equals(waiver.Check, failure.Check, StringComparison.Ordinal)
            && string.Equals(waiver.Text, failure.Text, StringComparison.Ordinal)
            && (waiver.Prompt == "*" || string.Equals(waiver.Prompt, failure.Prompt, StringComparison.Ordinal));
    }

    private static List<Waiver> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "answer-set-waivers.json");
        var waivers = JsonSerializer.Deserialize<List<Waiver>>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        foreach (var waiver in waivers)
        {
            Xunit.Assert.True(Reasons.Contains(waiver.Reason, StringComparer.Ordinal) && waiver.Note.Length > 0, $"waiver [{waiver.Prompt}] \"{waiver.Text}\" {waiver.Check} needs a reason class ({string.Join(", ", Reasons)}) and a note");
        }

        Xunit.Assert.Equal(waivers.Count, waivers.Select(static w => (w.Prompt, w.Text, w.Check)).Distinct().Count());
        return waivers;
    }
}
