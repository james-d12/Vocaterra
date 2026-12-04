using System.Globalization;
using System.Text;
using Vocaterra.Game.Core.Language.Phrases;

namespace Vocaterra.Game.Core.Language.Lessons;

/// <summary>
/// What one lesson asks of the player, measured against the budget of the curriculum plan (<c>docs/game/curriculum-plan.md</c> 2.2 and 3.2, Z05).
/// </summary>
/// <param name="Id">The lesson's id.</param>
/// <param name="Position">The lesson's place in <c>game/lessons.json</c>, from 1.</param>
/// <param name="Steps">The number of steps.</param>
/// <param name="SpeakingSteps">The steps where the player speaks (<c>repeat</c>, <c>answer</c>, <c>review</c>).</param>
/// <param name="Lines">The player's lines: the Spanish of each <c>repeat</c> and <c>answer</c> step's phrase, and of each <c>review</c> step's candidates, in order.</param>
/// <param name="PlayerLines">How many of those lines come from <c>repeat</c> and <c>answer</c> steps (the "lines said" of the plan's 2.2; review candidates aside).</param>
/// <param name="NewWordTypes">The word types of the lines not said in an earlier lesson, every word on its own (no chunk).</param>
/// <param name="NewItems">The new items: like <see cref="NewWordTypes"/>, but each chunk of <see cref="LessonMetrics.Chunks"/> counts as one item.</param>
/// <param name="WordTokens">The word tokens of the lines.</param>
/// <param name="ReusedTokens">How many of those tokens are of a type said in an earlier lesson.</param>
/// <param name="SpineTokens">The tokens of the spine verbs' forms (<see cref="LessonMetrics.SpineForms"/>).</param>
/// <param name="SpineVerbs">How many different spine verbs those tokens belong to.</param>
/// <param name="LongestText">The longest English <c>text</c> of a step, in words.</param>
/// <param name="BuildSteps">The steps with <c>build: true</c> (Z02); null only for a measure made without the flag.</param>
public sealed record LessonMeasure(
    string Id,
    int Position,
    int Steps,
    int SpeakingSteps,
    IReadOnlyList<string> Lines,
    int PlayerLines,
    int NewWordTypes,
    int NewItems,
    int WordTokens,
    int ReusedTokens,
    int SpineTokens,
    int SpineVerbs,
    int LongestText,
    int? BuildSteps)
{
    /// <summary>The share of steps where the player speaks, 0 to 1.</summary>
    public double SpeakingShare => Steps == 0 ? 0 : (double)SpeakingSteps / Steps;

    /// <summary>The share of the player's word tokens said in an earlier lesson, 0 to 1.</summary>
    public double ReuseShare => WordTokens == 0 ? 0 : (double)ReusedTokens / WordTokens;
}

/// <summary>
/// The measure of the recycling check (Z05): for each lesson of a book, how many steps it has, how often the player speaks, how many new items the player's lines
/// bring, how much of what the player says was said in an earlier lesson, how many spine verbs the player says and how long the longest English text is.
/// It is pure: no clock, no random numbers; the lessons in the order they are given are the order the player meets them.
/// </summary>
/// <remarks>
/// A word is a token of a player's line, lower-cased, with punctuation and <c>{player}</c> dropped. A <see cref="Chunks"/> entry counts as one item in <see cref="LessonMeasure.NewItems"/>
/// (its words are not counted again there) and as its words in the token counts; a chunk is new when it was not said in an earlier lesson, a word when no earlier lesson said it.
/// </remarks>
public static class LessonMetrics
{
    /// <summary>The fixed chunks, each counted as one new item («me gusta» since Z11: «me» is known from «me llamo», and the verb is the lesson 9 item).</summary>
    public static IReadOnlyList<string> Chunks { get; } =
    [
        "me llamo", "qué tal", "qué es esto", "por favor", "otra vez", "más despacio", "no sé", "de nada", "mucho gusto", "hasta luego", "buenos días", "voy a", "tengo que", "me gusta", "cuánto cuesta", "dónde está", "cómo te llamas",
    ];

    /// <summary>The forms of the spine verbs, by lemma: querer, tener, necesitar, poder and ir.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> SpineForms { get; } = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        ["querer"] = ["quiero", "quieres", "quiere", "queremos", "quieren"],
        ["tener"] = ["tengo", "tienes", "tiene", "tenemos", "tienen"],
        ["necesitar"] = ["necesito", "necesitas", "necesita", "necesitamos", "necesitan"],
        ["poder"] = ["puedo", "puedes", "puede", "podemos", "pueden"],
        ["ir"] = ["voy", "vas", "va", "vamos", "van"],
    };

    /// <summary>Whether the lesson model carries the build flag (Z02): <see cref="LessonMeasure.BuildSteps"/> counts the steps with <c>build: true</c>.</summary>
    public const bool BuildFlagAvailable = true;

    /// <summary>Measures every lesson of a book, in its order.</summary>
    /// <param name="book">The lesson book.</param>
    /// <param name="sheet">The phrase sheet, which holds the Spanish of each phrase.</param>
    /// <param name="player">The player's name the sheet is filled with (Z03): a phrase that carries it is measured with <c>{player}</c> in its place, so the name the player chose is no word of the lesson.</param>
    public static IReadOnlyList<LessonMeasure> Measure(LessonBook book, PhraseSheet sheet, string? player = null)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(sheet);
        return Measure(book.Lessons, id => sheet.Find(id) is { } row ? (row.NamesPlayer && !string.IsNullOrEmpty(player) ? row.Spanish.Replace(player, "{player}", StringComparison.Ordinal) : row.Spanish) : null);
    }

    /// <summary>Measures lessons given in the order the player meets them.</summary>
    /// <param name="lessons">The lessons.</param>
    /// <param name="spanishOf">The Spanish of a phrase id, or <see langword="null"/> for an unknown one (which is an error).</param>
    public static IReadOnlyList<LessonMeasure> Measure(IReadOnlyList<LessonDefinition> lessons, Func<string, string?> spanishOf)
    {
        ArgumentNullException.ThrowIfNull(lessons);
        ArgumentNullException.ThrowIfNull(spanishOf);
        var wordsBefore = new HashSet<string>(StringComparer.Ordinal);
        var itemsBefore = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<LessonMeasure>();
        foreach (var lesson in lessons)
        {
            var lines = new List<string>();
            var playerLines = 0;
            foreach (var step in lesson.Steps)
            {
                switch (step.Type)
                {
                    case LessonStepType.Repeat or LessonStepType.Answer:
                        lines.Add(Spanish(step.Phrase!, spanishOf));
                        playerLines++;
                        break;
                    case LessonStepType.Review:
                        lines.AddRange((step.Candidates ?? []).Select(c => Spanish(c.Phrase, spanishOf)));
                        break;
                    default:
                        break;
                }
            }

            var tokens = new List<string>();
            var items = new List<string>();
            foreach (var line in lines)
            {
                var words = Words(line);
                tokens.AddRange(words);
                items.AddRange(Items(words));
            }

            var newWords = tokens.Distinct(StringComparer.Ordinal).Where(w => !wordsBefore.Contains(w)).Count();
            var newItems = items.Distinct(StringComparer.Ordinal).Where(i => !itemsBefore.Contains(i)).Count();
            var spine = tokens.Where(IsSpineForm).ToList();
            result.Add(new LessonMeasure(
                lesson.Id,
                result.Count + 1,
                lesson.Steps.Count,
                lesson.Steps.Count(static s => s.WaitsOnTurn),
                lines,
                playerLines,
                newWords,
                newItems,
                tokens.Count,
                tokens.Count(wordsBefore.Contains),
                spine.Count,
                spine.Select(Lemma).Distinct(StringComparer.Ordinal).Count(),
                lesson.Steps.Select(static s => WordCount(s.English)).DefaultIfEmpty(0).Max(),
                lesson.Steps.Count(static s => s.Build)));
            wordsBefore.UnionWith(tokens);
            itemsBefore.UnionWith(items);
        }

        return result;
    }

    /// <summary>The words of a line: lower-cased, with punctuation and <c>{player}</c> dropped.</summary>
    /// <param name="line">A Spanish line.</param>
    public static IReadOnlyList<string> Words(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var text = line.Replace("{player}", " ", StringComparison.Ordinal);
        var builder = new StringBuilder(text.Length);
        foreach (var ch in text.ToLowerInvariant())
        {
            builder.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        }

        return builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>The words of an English text, split on white space.</summary>
    /// <param name="text">The text.</param>
    public static int WordCount(string? text) => string.IsNullOrWhiteSpace(text) ? 0 : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static IEnumerable<string> Items(IReadOnlyList<string> words)
    {
        var chunks = Chunks.Select(static c => c.Split(' ')).ToList();
        var i = 0;
        while (i < words.Count)
        {
            var chunk = chunks.FirstOrDefault(c => i + c.Length <= words.Count && c.Where((w, k) => string.Equals(w, words[i + k], StringComparison.Ordinal)).Count() == c.Length);
            if (chunk is null)
            {
                yield return words[i++];
            }
            else
            {
                yield return string.Join(' ', chunk);
                i += chunk.Length;
            }
        }
    }

    private static bool IsSpineForm(string word) => SpineForms.Values.Any(forms => forms.Contains(word, StringComparer.Ordinal));

    private static string Lemma(string form) => SpineForms.First(pair => pair.Value.Contains(form, StringComparer.Ordinal)).Key;

    private static string Spanish(string phrase, Func<string, string?> spanishOf) =>
        spanishOf(phrase) ?? throw new InvalidDataException($"The phrase '{phrase}' is not in the phrase sheet.");

    /// <summary>Formats the measures as the table the host's <c>--validate-content</c> prints: one row a lesson.</summary>
    /// <param name="rows">The measures.</param>
    public static string Table(IReadOnlyList<LessonMeasure> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var inv = CultureInfo.InvariantCulture;
        var header = new[] { "#", "lesson", "steps", "speak", "speak%", "lines", "new", "newtypes", "reuse%", "spine", "verbs", "longest", "build" };
        var table = new List<string[]> { header };
        foreach (var row in rows)
        {
            table.Add(
            [
                row.Position.ToString(inv),
                row.Id,
                row.Steps.ToString(inv),
                row.SpeakingSteps.ToString(inv),
                (row.SpeakingShare * 100).ToString("0", inv),
                row.PlayerLines.ToString(inv),
                row.NewItems.ToString(inv),
                row.NewWordTypes.ToString(inv),
                (row.ReuseShare * 100).ToString("0", inv),
                row.SpineTokens.ToString(inv),
                row.SpineVerbs.ToString(inv),
                row.LongestText.ToString(inv),
                row.BuildSteps?.ToString(inv) ?? "n/a",
            ]);
        }

        var widths = header.Select((_, c) => table.Max(r => r[c].Length)).ToArray();
        var text = new StringBuilder();
        foreach (var r in table)
        {
            text.AppendJoin("  ", r.Select((cell, c) => c == 1 ? cell.PadRight(widths[c]) : cell.PadLeft(widths[c]))).Append('\n');
        }

        return text.ToString().TrimEnd('\n');
    }
}

/// <summary>One lesson's budget (curriculum-plan 3.2): the limits for its place in the series.</summary>
/// <param name="MinSteps">Fewest steps.</param>
/// <param name="MaxSteps">Most steps.</param>
/// <param name="MaxNewItems">Most new items.</param>
/// <param name="MinSpeakingShare">Smallest share of speaking steps, 0 to 1.</param>
/// <param name="MinReuseShare">Smallest reuse share, 0 to 1.</param>
/// <param name="MinSpineTokens">Fewest spine verb tokens.</param>
/// <param name="MinSpineVerbs">Fewest different spine verbs.</param>
/// <param name="MaxTextWords">Most words in one English text.</param>
/// <param name="MinBuildSteps">Fewest build steps (checked once <see cref="LessonMetrics.BuildFlagAvailable"/>).</param>
public sealed record LessonBudget(
    int MinSteps, int MaxSteps, int MaxNewItems, double MinSpeakingShare, double MinReuseShare, int MinSpineTokens, int MinSpineVerbs, int MaxTextWords, int MinBuildSteps)
{
    /// <summary>The budget of the lesson at a place in the series: 1; 2; 3; 4 and after (Z04: lessons 2 and 3 have their own rows).</summary>
    /// <param name="position">The lesson's place, from 1.</param>
    public static LessonBudget For(int position) => position switch
    {
        <= 1 => new LessonBudget(12, 16, 8, 0.40, 0, 0, 0, 45, 1),
        2 => new LessonBudget(12, 18, 8, 0.55, 0.30, 3, 0, 45, 3),
        3 => new LessonBudget(12, 18, 8, 0.55, 0.40, 3, 0, 45, 3),
        _ => new LessonBudget(12, 20, 5, 0.60, 0.60, 5, 3, 45, 4),
    };

    /// <summary>What the lesson breaks of its budget, one sentence each; empty when it keeps it.</summary>
    /// <param name="m">The lesson's measure.</param>
    public IReadOnlyList<string> Violations(LessonMeasure m)
    {
        ArgumentNullException.ThrowIfNull(m);
        var inv = CultureInfo.InvariantCulture;
        var found = new List<string>();
        if (m.Steps < MinSteps || m.Steps > MaxSteps)
        {
            found.Add(string.Create(inv, $"{m.Steps} steps, the budget is {MinSteps} to {MaxSteps}"));
        }

        if (m.NewItems > MaxNewItems)
        {
            found.Add(string.Create(inv, $"{m.NewItems} new items, at most {MaxNewItems}"));
        }

        if (m.SpeakingShare < MinSpeakingShare)
        {
            found.Add(string.Create(inv, $"{m.SpeakingShare:P0} speaking steps, at least {MinSpeakingShare:P0}"));
        }

        if (m.ReuseShare < MinReuseShare)
        {
            found.Add(string.Create(inv, $"{m.ReuseShare:P0} of the words reused, at least {MinReuseShare:P0}"));
        }

        if (m.SpineTokens < MinSpineTokens)
        {
            found.Add(string.Create(inv, $"{m.SpineTokens} spine verbs said, at least {MinSpineTokens}"));
        }

        if (m.SpineVerbs < MinSpineVerbs)
        {
            found.Add(string.Create(inv, $"{m.SpineVerbs} different spine verbs, at least {MinSpineVerbs}"));
        }

        if (m.LongestText > MaxTextWords)
        {
            found.Add(string.Create(inv, $"an English text of {m.LongestText} words, at most {MaxTextWords}"));
        }

        if (m.BuildSteps is { } build && build < MinBuildSteps)
        {
            found.Add(string.Create(inv, $"{build} build steps, at least {MinBuildSteps}"));
        }

        return found;
    }
}
