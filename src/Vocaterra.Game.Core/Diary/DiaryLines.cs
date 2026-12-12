using System.Globalization;
using Vocaterra.Game.Core.Content;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// The left page of the diary (DY01): today's tracked events, one line per kind, in the support language for now (<c>Ate: pan ×2, fruta</c>). The right page's text and the
/// questions are a later milestone. Plain text; no drawing.
/// </summary>
public static class DiaryLines
{
    /// <summary>The multiplication sign before a count above one.</summary>
    public const char Times = '×';

    /// <summary>One line per tracked kind that has an entry, in <see cref="DiaryKinds.All"/>'s order.</summary>
    /// <param name="entries">A day's entries (<see cref="DayLog.Today"/>).</param>
    /// <param name="locale">The support language (the kind labels).</param>
    /// <param name="npcName">An NPC's name from its id.</param>
    /// <param name="lessonName">A lesson's short name from its id.</param>
    public static IReadOnlyList<string> Of(IReadOnlyList<DiaryEntry> entries, LocaleText locale, Func<string, string> npcName, Func<string, string> lessonName)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(locale);
        ArgumentNullException.ThrowIfNull(npcName);
        ArgumentNullException.ThrowIfNull(lessonName);
        var lines = new List<string>();
        foreach (var kind in DiaryKinds.All)
        {
            var items = entries
                .Where(entry => string.Equals(entry.Kind, kind.Kind, StringComparison.Ordinal))
                .Select(entry => Item(NounText(entry, npcName, lessonName), entry.Count))
                .ToArray();
            if (items.Length > 0)
            {
                lines.Add(locale.Ui("diaryLine", ("what", locale.Ui(kind.LabelKey)), ("items", string.Join(", ", items))));
            }
        }

        return lines;
    }

    private static string NounText(DiaryEntry entry, Func<string, string> npcName, Func<string, string> lessonName) => entry.Kind switch
    {
        DiaryKinds.Talked => npcName(entry.Noun),
        DiaryKinds.LessonDone => lessonName(entry.Noun),
        _ => entry.Noun,
    };

    private static string Item(string noun, int count) => count > 1 ? string.Create(CultureInfo.InvariantCulture, $"{noun} {Times}{count}") : noun;
}
