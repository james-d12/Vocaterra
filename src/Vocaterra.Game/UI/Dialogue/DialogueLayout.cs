using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Dialogue;

/// <summary>Inline lesson instruction, hint and action buttons rendered directly inside the unified conversation panel (ON03).</summary>
/// <param name="InstructionRows">Wrapped English instruction rows.</param>
/// <param name="HintRows">Wrapped hint rows (shown after Help or retry).</param>
/// <param name="Buttons">Inline lesson action buttons (Continue, Start, Skip, Listen options).</param>
public sealed record InlineLessonInput(
    IReadOnlyList<string> InstructionRows,
    IReadOnlyList<string> HintRows,
    IReadOnlyList<(LessonAction Action, string Label)> Buttons);

/// <summary>Hit boxes for one expanded suggestion row inside the collapsible "Puedes decir" drawer (ON03).</summary>
public sealed record SuggestionRowLayout(
    SupportCard Card,
    PixelBox RowBox,
    PixelBox PlayBox,
    PixelBox SlowBox,
    PixelBox FavBox,
    PixelBox PractiseBox);

/// <summary>
/// Unified layout for the conversation panel (ON03): combines chat lines, inline lesson instruction &amp; Continue/Skip/Listen controls,
/// collapsible "Puedes decir" suggestions with per-suggestion normal/slow audio, favourite and practice buttons, speech buttons, choices,
/// and text input in one non-competing panel that expands cleanly for long content and enlarged text scales.
/// </summary>
public readonly record struct DialogueLayout
{
    /// <summary>The widest panel.</summary>
    public const int MaxWidth = 980;

    /// <summary>The base height of the panel.</summary>
    public const int PanelHeight = 300;

    /// <summary>The maximum height the unified panel may expand to for lesson controls, long lines or expanded suggestions (ON03).</summary>
    public const int MaxExpandedHeight = 520;

    /// <summary>The gap between the panel and the window's edge.</summary>
    public const int Margin = 16;

    /// <summary>The padding inside the panel.</summary>
    public const int Padding = 12;

    /// <summary>The height of a line of text.</summary>
    public const int LineHeight = 20;

    /// <summary>The height of a button.</summary>
    public const int ButtonHeight = 28;

    /// <summary>The height of a suggestion row when expanded (ON03).</summary>
    public const int SuggestionRowHeight = 26;

    /// <summary>The gap between buttons, in a row and between rows.</summary>
    public const int Gap = 8;

    /// <summary>The horizontal padding inside a button around its text.</summary>
    public const int ButtonPadding = 10;

    /// <summary>The height of the text box.</summary>
    public const int InputHeight = 28;

    /// <summary>The canvas height under which the panel is compact (X08).</summary>
    public const int CompactBelow = 540;

    /// <summary>The gap between the panel and the canvas's edge when the panel is compact.</summary>
    public const int CompactMargin = 8;

    /// <summary>The shortest a compact panel is.</summary>
    public const int CompactMinHeight = 190;

    /// <summary>The height of the header band of a normal panel.</summary>
    public const int HeaderHeight = 46;

    /// <summary>The height of the header band of a compact panel.</summary>
    public const int CompactHeaderHeight = 34;

    /// <summary>The header band's height for a canvas of this height.</summary>
    public static int HeaderHeightFor(int viewportHeight) => IsCompact(viewportHeight) ? CompactHeaderHeight : HeaderHeight;

    /// <summary>Whether a canvas of this height gets the compact panel.</summary>
    public static bool IsCompact(int viewportHeight) => viewportHeight < CompactBelow;

    /// <summary>The base height of the panel for a canvas, before any lesson controls, long lines or suggestions (a little over half of a compact canvas, otherwise <see cref="PanelHeight"/>).</summary>
    public static int BaseHeightFor(int viewportHeight)
    {
        var compact = IsCompact(viewportHeight);
        var margin = compact ? CompactMargin : Margin;
        var maxAllowed = Math.Max(120, viewportHeight - (margin * 2));
        return compact
            ? Math.Min(PanelHeight, Math.Max((int)Math.Round(viewportHeight * 0.5), CompactMinHeight))
            : Math.Min(PanelHeight, maxAllowed);
    }

    /// <summary>The panel box for a canvas: centred along the bottom. With no <paramref name="desiredHeight"/> it is the base height, which is what the lesson strip and the cards stand clear of.</summary>
    public static PixelBox PanelBox(int viewportWidth, int viewportHeight, int? desiredHeight = null)
    {
        var compact = IsCompact(viewportHeight);
        var margin = compact ? CompactMargin : Margin;
        var width = Math.Min(MaxWidth, Math.Max(viewportWidth - (margin * 2), 200));
        var maxAllowed = Math.Max(120, viewportHeight - (margin * 2));
        var cap = compact ? Math.Min(maxAllowed, Math.Max((int)Math.Round(viewportHeight * 0.72), CompactMinHeight)) : Math.Min(maxAllowed, MaxExpandedHeight);
        var baseHeight = BaseHeightFor(viewportHeight);
        var height = Math.Clamp(desiredHeight ?? baseHeight, Math.Min(baseHeight, cap), cap);
        return new PixelBox((viewportWidth - width) / 2, viewportHeight - height - margin, width, height);
    }

    /// <summary>Computes the unified conversation panel layout.</summary>
    public DialogueLayout(
        int viewportWidth,
        int viewportHeight,
        Func<string, float> measure,
        IReadOnlyList<string> choiceLabels,
        IReadOnlyList<SpeechButton> buttons,
        bool typing,
        Func<SpeechButton, string>? buttonText = null,
        string? hints = null,
        InlineLessonInput? lesson = null,
        IReadOnlyList<SupportCard>? suggestions = null,
        bool suggestionsExpanded = false,
        int selectedSuggestion = 0,
        LocaleText? ui = null)
    {
        ArgumentNullException.ThrowIfNull(measure);
        ArgumentNullException.ThrowIfNull(choiceLabels);
        ArgumentNullException.ThrowIfNull(buttons);

        var compact = IsCompact(viewportHeight);
        var rowGap = compact ? 4 : Gap;
        var visibleSuggestions = suggestions ?? [];
        SelectedSuggestion = Math.Clamp(selectedSuggestion, 0, Math.Max(0, visibleSuggestions.Count - 1));
        Suggestions = visibleSuggestions;
        var extraHeight = 0;
        if (lesson is not null)
        {
            extraHeight += ((lesson.InstructionRows.Count + lesson.HintRows.Count) * LineHeight) + ButtonHeight + 16;
        }

        if (visibleSuggestions.Count > 0)
        {
            extraHeight += SuggestionRowHeight + 6;
            if (suggestionsExpanded)
            {
                extraHeight += Math.Min(visibleSuggestions.Count, 4) * (SuggestionRowHeight + 4);
            }
        }

        Panel = PanelBox(viewportWidth, viewportHeight, BaseHeightFor(viewportHeight) + extraHeight);
        Header = HeaderHeightFor(viewportHeight);
        var left = Panel.X + Padding;
        InnerWidth = Panel.Width - (Padding * 2);
        Buttons = [];
        Choices = [];
        HintRows = [];
        LessonInstructionRows = [];
        LessonHintRows = [];
        LessonButtons = [];
        SuggestionRows = [];
        SuggestionsToggleBox = null;
        LessonInstructionY = 0;
        LessonHintY = 0;

        for (var pass = 0; pass < 3; pass++)
        {
            var showHints = pass == 0;
            ButtonsGlossed = pass < 2 && buttonText is not null;
            var widths = buttons.Select(button => (int)Math.Ceiling(measure(pass < 2 ? buttonText?.Invoke(button) ?? button.Text : button.Text)) + (ButtonPadding * 2)).ToList();
            HasHints = showHints;
            var hintRows = hints is null ? [string.Empty] : HintRowsFor(hints, InnerWidth, measure);
            HintRows = showHints ? hintRows : [];
            HintsY = Panel.Bottom - Padding - (hintRows.Count * LineHeight) + 2;
            var floor = showHints ? HintsY - 6 : Panel.Bottom - Padding;

            if (typing)
            {
                InputBox = new PixelBox(left, floor - InputHeight, InnerWidth, InputHeight);
                floor = InputBox.Value.Y - 6;
            }
            else
            {
                InputBox = null;
            }

            // Speech buttons row(s).
            var rowCount = 1;
            var x = left;
            foreach (var width in widths)
            {
                if (x > left && x + width > left + InnerWidth)
                {
                    rowCount++;
                    x = left;
                }

                x += width + Gap;
            }

            var buttonsY = floor - ButtonHeight - ((rowCount - 1) * (ButtonHeight + rowGap));
            var placed = new List<(SpeechAction Action, PixelBox Box)>();
            x = left;
            var rowY = buttonsY;
            for (var i = 0; i < widths.Count; i++)
            {
                if (x > left && x + widths[i] > left + InnerWidth)
                {
                    rowY += ButtonHeight + rowGap;
                    x = left;
                }

                placed.Add((buttons[i].Action, new PixelBox(x, rowY, Math.Min(widths[i], InnerWidth), ButtonHeight)));
                x += widths[i] + Gap;
            }

            Buttons = placed;
            var top = buttonsY;

            // Choices row (when offered).
            var choices = new List<(SpeechAction Action, PixelBox Box)>();
            if (choiceLabels.Count > 0)
            {
                var choicesY = top - rowGap - ButtonHeight;
                x = left;
                for (var i = 0; i < Math.Min(choiceLabels.Count, 3); i++)
                {
                    var text = ChoiceText(i, choiceLabels[i]);
                    var width = Math.Min((int)Math.Ceiling(measure(text)) + (ButtonPadding * 2), InnerWidth);
                    choices.Add((SpeechButtons.ChoiceAt(i)!.Value, new PixelBox(x, choicesY, width, ButtonHeight)));
                    x += width + Gap;
                }

                top = choicesY;
            }

            Choices = choices;

            // ON03: Collapsible "Puedes decir" suggestions drawer (folded by default).
            var suggestionRows = new List<SuggestionRowLayout>();
            SuggestionsToggleBox = null;
            if (visibleSuggestions.Count > 0)
            {
                var lessonSpace = lesson is null ? 0 : (Math.Min(lesson.InstructionRows.Count, compact ? 2 : 3) + Math.Min(lesson.HintRows.Count, 2)) * LineHeight + ButtonHeight + 12;
                var minLinesReserve = Panel.Y + Header + (LineHeight * (compact ? 1 : 2)) + 28 + lessonSpace;
                var maxExpandedRows = suggestionsExpanded
                    ? Math.Max(1, Math.Min(visibleSuggestions.Count, (top - minLinesReserve - SuggestionRowHeight - 8) / (SuggestionRowHeight + 4)))
                    : 0;
                if (maxExpandedRows > 0)
                {
                    var start = Math.Max(0, SelectedSuggestion - maxExpandedRows + 1);
                    var playW = Math.Max(48, (int)Math.Ceiling(measure(ui?.Ui("chatPlay") ?? string.Empty)) + 12);
                    var slowW = Math.Max(48, (int)Math.Ceiling(measure(ui?.Ui("chatSlow") ?? string.Empty)) + 12);
                    var favW = Math.Max(28, (int)Math.Ceiling(measure("*")) + 12);
                    var pracW = Math.Max(76, (int)Math.Ceiling(measure(ui?.Ui("practise") ?? string.Empty)) + 12);
                    var rowsBlockHeight = (maxExpandedRows * SuggestionRowHeight) + ((maxExpandedRows - 1) * 4);
                    var startY = top - rowGap - rowsBlockHeight;
                    for (var i = 0; i < maxExpandedRows; i++)
                    {
                        var ry = startY + (i * (SuggestionRowHeight + 4));
                        var rowBox = new PixelBox(left, ry, InnerWidth, SuggestionRowHeight);
                        var rx = rowBox.Right - 4;
                        var pracBox = new PixelBox(rx - pracW, ry + 2, pracW, SuggestionRowHeight - 4);
                        rx = pracBox.X - 4;
                        var favBox = new PixelBox(rx - favW, ry + 2, favW, SuggestionRowHeight - 4);
                        rx = favBox.X - 4;
                        var slowBox = new PixelBox(rx - slowW, ry + 2, slowW, SuggestionRowHeight - 4);
                        rx = slowBox.X - 4;
                        var playBox = new PixelBox(rx - playW, ry + 2, playW, SuggestionRowHeight - 4);
                        suggestionRows.Add(new SuggestionRowLayout(visibleSuggestions[start + i], rowBox, playBox, slowBox, favBox, pracBox));
                    }

                    top = startY;
                }

                var toggleY = top - rowGap - SuggestionRowHeight;
                SuggestionsToggleBox = new PixelBox(left, toggleY, InnerWidth, SuggestionRowHeight);
                top = toggleY;
            }

            SuggestionRows = suggestionRows;

            // ON03: Inline lesson instruction, hint and Continue/Skip/Listen buttons inside chat.
            var lessonButtons = new List<(LessonAction Action, PixelBox Box, string Label)>();
            LessonInstructionRows = [];
            LessonHintRows = [];
            if (lesson is not null)
            {
                var lBtnH = compact ? 24 : ButtonHeight;
                var inner = InnerWidth;
                var lWidths = lesson.Buttons.Select(b => Math.Min((int)Math.Ceiling(measure(b.Label)) + (ButtonPadding * 2), inner)).ToList();
                var lRowCount = 0;
                if (lWidths.Count > 0)
                {
                    lRowCount = 1;
                    var lx = left;
                    foreach (var w in lWidths)
                    {
                        if (lx > left && lx + w > left + InnerWidth)
                        {
                            lRowCount++;
                            lx = left;
                        }

                        lx += w + Gap;
                    }

                    var lButtonsY = top - rowGap - lBtnH - ((lRowCount - 1) * (lBtnH + rowGap));
                    lx = left;
                    var ly = lButtonsY;
                    for (var i = 0; i < lWidths.Count; i++)
                    {
                        if (lx > left && lx + lWidths[i] > left + InnerWidth)
                        {
                            ly += lBtnH + rowGap;
                            lx = left;
                        }

                        lessonButtons.Add((lesson.Buttons[i].Action, new PixelBox(lx, ly, lWidths[i], lBtnH), lesson.Buttons[i].Label));
                        lx += lWidths[i] + Gap;
                    }

                    top = lButtonsY;
                }

                if (lesson.HintRows.Count > 0)
                {
                    var maxHints = Math.Min(lesson.HintRows.Count, 2);
                    LessonHintRows = lesson.HintRows.Take(maxHints).ToList();
                    top -= 4 + (LessonHintRows.Count * LineHeight);
                    LessonHintY = top;
                }

                if (lesson.InstructionRows.Count > 0)
                {
                    var maxInst = Math.Min(lesson.InstructionRows.Count, compact ? 2 : 3);
                    LessonInstructionRows = lesson.InstructionRows.Take(maxInst).ToList();
                    top -= 4 + (LessonInstructionRows.Count * LineHeight);
                    LessonInstructionY = top;
                }
            }

            LessonButtons = lessonButtons;
            HeardY = top - 4 - LineHeight;
            LinesTop = Panel.Y + Header;
            LinesBottom = Math.Max(LinesTop, HeardY - 4);

            if (!compact || LinesBottom - LinesTop >= LineHeight)
            {
                break;
            }
        }
    }

    private static List<string> HintRowsFor(string hints, int width, Func<string, float> measure)
    {
        var rows = TextWrap.Wrap(hints, width, measure);
        if (rows.Count <= 2)
        {
            return rows.ToList();
        }

        return [rows[0], rows[1].TrimEnd() + "…"];
    }

    /// <summary>The panel.</summary>
    public PixelBox Panel { get; }

    /// <summary>The width inside the padding.</summary>
    public int InnerWidth { get; }

    /// <summary>The height of this panel's header band.</summary>
    public int Header { get; }

    /// <summary>Whether the panel is compact.</summary>
    public bool Compact => Header == CompactHeaderHeight;

    /// <summary>The top of the conversation's lines.</summary>
    public int LinesTop { get; }

    /// <summary>The bottom of the conversation's lines.</summary>
    public int LinesBottom { get; }

    /// <summary>The top of the persistent heard-versus-expected line.</summary>
    public int HeardY { get; }

    /// <summary>The top of the key hints line.</summary>
    public int HintsY { get; }

    /// <summary>The rows of the key hints.</summary>
    public IReadOnlyList<string> HintRows { get; }

    /// <summary>Whether the fixed buttons carry their English.</summary>
    public bool ButtonsGlossed { get; }

    /// <summary>Whether the key hints line is shown.</summary>
    public bool HasHints { get; }

    /// <summary>The text box, or <see langword="null"/> when not typing.</summary>
    public PixelBox? InputBox { get; }

    /// <summary>The five fixed speech buttons with their boxes.</summary>
    public IReadOnlyList<(SpeechAction Action, PixelBox Box)> Buttons { get; }

    /// <summary>The offered choices with their boxes.</summary>
    public IReadOnlyList<(SpeechAction Action, PixelBox Box)> Choices { get; }

    /// <summary>Inline lesson instruction rows inside the unified panel (ON03).</summary>
    public IReadOnlyList<string> LessonInstructionRows { get; }

    /// <summary>Top Y of the inline lesson instruction rows (ON03).</summary>
    public int LessonInstructionY { get; }

    /// <summary>Inline lesson hint rows inside the unified panel (ON03).</summary>
    public IReadOnlyList<string> LessonHintRows { get; }

    /// <summary>Top Y of the inline lesson hint rows (ON03).</summary>
    public int LessonHintY { get; }

    /// <summary>Inline lesson action buttons inside the unified panel (ON03).</summary>
    public IReadOnlyList<(LessonAction Action, PixelBox Box, string Label)> LessonButtons { get; }

    /// <summary>Toggle bar for the collapsible "Puedes decir" suggestions drawer (ON03), or <see langword="null"/> when no suggestions are visible.</summary>
    public PixelBox? SuggestionsToggleBox { get; }

    /// <summary>Available models, including those outside the visible window.</summary>
    public IReadOnlyList<SupportCard> Suggestions { get; }

    /// <summary>The keyboard selection in the complete list, clamped after prompt changes.</summary>
    public int SelectedSuggestion { get; }

    /// <summary>Expanded suggestion rows with their audio, favourite and practise hit boxes (ON03).</summary>
    public IReadOnlyList<SuggestionRowLayout> SuggestionRows { get; }

    /// <summary>The text drawn on a choice button.</summary>
    public static string ChoiceText(int index, string label) => $"[{index + 1}] {label}";

    /// <summary>Hit-tests the collapsible suggestions toggle bar and expanded suggestion buttons (ON03).</summary>
    public SuggestionHit? SuggestionActionAt(int x, int y)
    {
        if (SuggestionsToggleBox is { } toggle && toggle.Contains(x, y))
        {
            return new SuggestionHit(SuggestionActionKind.Toggle);
        }

        foreach (var row in SuggestionRows)
        {
            if (row.Card.AudioLineId is not null && row.PlayBox.Contains(x, y))
            {
                return new SuggestionHit(SuggestionActionKind.PlayNormal, row.Card.PhraseId);
            }

            if (row.Card.AudioLineId is not null && row.SlowBox.Contains(x, y))
            {
                return new SuggestionHit(SuggestionActionKind.PlaySlow, row.Card.PhraseId);
            }

            if (!row.Card.ListenOnly && row.FavBox.Contains(x, y))
            {
                return new SuggestionHit(SuggestionActionKind.ToggleFavourite, row.Card.PhraseId);
            }

            if (!row.Card.ListenOnly && row.PractiseBox.Contains(x, y))
            {
                return new SuggestionHit(SuggestionActionKind.Practise, row.Card.PhraseId);
            }
        }

        return null;
    }

    /// <summary>Hit-tests the inline lesson buttons inside the unified conversation panel (ON03).</summary>
    public LessonAction? LessonActionAt(int x, int y)
    {
        foreach (var (action, box, _) in LessonButtons)
        {
            if (box.Contains(x, y))
            {
                return action;
            }
        }

        return null;
    }

    /// <summary>The speech button or choice under a point, or <see langword="null"/>.</summary>
    public SpeechAction? ActionAt(int x, int y)
    {
        foreach (var (action, box) in Choices)
        {
            if (box.Contains(x, y))
            {
                return action;
            }
        }

        foreach (var (action, box) in Buttons)
        {
            if (box.Contains(x, y))
            {
                return action;
            }
        }

        return null;
    }
}
