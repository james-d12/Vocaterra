using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Dialogue;

/// <summary>Inline lesson instruction, hint and action buttons rendered directly inside the unified conversation panel (ON03).</summary>
/// <param name="InstructionRows">Wrapped English instruction rows.</param>
/// <param name="HintRows">Wrapped hint rows (shown after Help or retry).</param>
/// <param name="Buttons">Inline lesson action buttons (Continue, Skip, Listen options).</param>
public sealed record InlineLessonInput(
    IReadOnlyList<string> InstructionRows,
    IReadOnlyList<string> HintRows,
    IReadOnlyList<(LessonAction Action, string Label)> Buttons);

/// <summary>Bottom-aligned controls and hit targets shared by speech, history and lessons.</summary>
public readonly record struct DialogueLayout
{
    /// <summary>The widest panel.</summary>
    public const int MaxWidth = 1128;

    /// <summary>Dialogue uses larger type than the rest of the HUD. Sizes are in canvas pixels, before interface scaling.</summary>
    public const int BodySize = 18;

    /// <summary>Size of the featured line and the speaker on a full-height canvas.</summary>
    public const int DisplaySize = 37;

    /// <summary>The gap between the panel and the window's edge.</summary>
    public const int Margin = 16;

    /// <summary>The padding inside the panel.</summary>
    public const int Padding = 12;

    /// <summary>The height of a line of text.</summary>
    public const int LineHeight = 23;

    /// <summary>Maximum wrapped rows in the scrollable transcript, including scroll hints.</summary>
    public static int HistoryRows(int viewportHeight) => IsCompact(viewportHeight) ? 4 : 5;

    /// <summary>The height of a button.</summary>
    public const int ButtonHeight = 28;

    /// <summary>The gap between buttons, in a row and between rows.</summary>
    public const int Gap = 8;

    /// <summary>The horizontal padding inside a button around its text.</summary>
    public const int ButtonPadding = 10;

    internal const int KeySpace = 28; // 22-pixel keycap and 6-pixel gap

    /// <summary>The height of the text box.</summary>
    public const int InputHeight = 28;

    /// <summary>The canvas height under which the panel is compact (X08).</summary>
    public const int CompactBelow = 540;

    /// <summary>The gap between the panel and the canvas's edge when the panel is compact.</summary>
    public const int CompactMargin = 8;

    /// <summary>Whether controls should use compact spacing.</summary>
    public static bool IsCompact(int viewportHeight) => viewportHeight < CompactBelow;

    /// <summary>Width available for lesson instructions, choices and shortcuts.</summary>
    public static int ContentWidth(int viewportWidth, int viewportHeight)
    {
        var margin = IsCompact(viewportHeight) ? CompactMargin : Margin;
        return Math.Min(MaxWidth, Math.Max(viewportWidth - (margin * 2), 200)) - (2 * Padding);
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
        bool speechUnavailable = false,
        Func<string, float>? shortcutMeasure = null)
    {
        ArgumentNullException.ThrowIfNull(measure);
        ArgumentNullException.ThrowIfNull(choiceLabels);
        ArgumentNullException.ThrowIfNull(buttons);

        var compact = IsCompact(viewportHeight);
        var rowGap = compact ? 4 : Gap;
        Compact = compact;
        InnerWidth = ContentWidth(viewportWidth, viewportHeight);
        var left = (viewportWidth - InnerWidth) / 2;
        var bottom = viewportHeight - (compact ? CompactMargin : Margin);
        LessonInstructionRows = lesson?.InstructionRows ?? [];
        LessonHintRows = lesson?.HintRows ?? [];
        LessonButtons = [];

        shortcutMeasure ??= measure;
        var footer = !typing ? hints?.Split('·', 2, StringSplitOptions.TrimEntries) : null;
        SpeakLabel = !speechUnavailable && footer is { Length: 2 } ? footer[0] : string.Empty;
        CloseLabel = footer?[^1] ?? string.Empty;

        var speechPadding = compact || InnerWidth < 640 ? 4 : ButtonPadding;
        var widths = buttons.Select(b => (int)Math.Ceiling(shortcutMeasure(buttonText?.Invoke(b) ?? b.Label)) + KeySpace + (speechPadding * 2)).ToList();
        HasHints = typing;
        HintRows = typing && hints is not null ? HintRowsFor(hints, InnerWidth, measure) : [];
        HintsY = bottom - Padding - (HintRows.Count * LineHeight) + 2;
        var floor = HasHints ? HintsY - (buttons.Count == 0 ? 14 : 6) : bottom - Padding;

        if (typing)
        {
            var width = Math.Min(InnerWidth, 760);
            InputBox = new PixelBox(left + (InnerWidth - width) / 2, floor - InputHeight, width, InputHeight);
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

            x += width + rowGap;
        }

        var buttonsY = widths.Count == 0 ? floor : floor - ButtonHeight - ((rowCount - 1) * (ButtonHeight + rowGap));
        var buttonsLeft = left;
        var top = buttonsY;
        var stacked = false;
        if (!typing)
        {
            const int spacing = 18;
            var speakWidth = SpeakLabel.Length == 0 ? 0 : (int)Math.Ceiling(shortcutMeasure(SpeakLabel)) + 40;
            var closeWidth = (int)Math.Ceiling(shortcutMeasure(CloseLabel));
            var actionsWidth = widths.Sum() + ((widths.Count - 1) * rowGap);
            var hintsWidth = closeWidth + (speakWidth > 0 ? speakWidth + spacing : 0);
            var total = hintsWidth + spacing + actionsWidth;
            stacked = total > InnerWidth;
            var start = left + ((InnerWidth - (stacked ? hintsWidth : total)) / 2);
            var y = stacked ? buttonsY - Gap - 30 : buttonsY - 1;
            if (speakWidth > 0)
            {
                SpeakBox = new PixelBox(start, y, speakWidth, 30);
                start += speakWidth + spacing;
            }

            if (!stacked)
            {
                buttonsLeft = start;
                start += actionsWidth + spacing;
            }

            CloseBox = new PixelBox(start, y, closeWidth, 30);
            top = y - 4;
        }

        var placed = new List<(SpeechAction Action, PixelBox Box)>();
        x = buttonsLeft;
        var rowY = buttonsY;
        for (var i = 0; i < widths.Count; i++)
        {
            if (x > left && x + widths[i] > left + InnerWidth)
            {
                rowY += ButtonHeight + rowGap;
                x = left;
            }

            placed.Add((buttons[i].Action, new PixelBox(x, rowY, Math.Min(widths[i], InnerWidth), ButtonHeight)));
            x += widths[i] + rowGap;
        }

        if (stacked)
        {
            for (var i = 0; i < placed.Count; i++)
            {
                var (action, box) = placed[i];
                var end = placed.Last(b => b.Box.Y == box.Y).Box.Right;
                placed[i] = (action, box with { X = box.X + ((left + InnerWidth - end) / 2) });
            }
        }

        Buttons = placed;

        var choiceBoxes = ButtonRows(choiceLabels.Take(3).Select((label, i) => ChoiceText(i, label)),
            left, InnerWidth, measure, ButtonHeight, rowGap, ref top);
        Choices = choiceBoxes.Select((box, i) => (SpeechButtons.ChoiceAt(i)!.Value, box)).ToList();

        if (lesson is not null)
        {
            var lessonBoxes = ButtonRows(lesson.Buttons.Select(b => b.Label),
                left, InnerWidth, measure, compact ? 24 : ButtonHeight, rowGap, ref top);
            LessonButtons = lessonBoxes.Select((box, i) => (lesson.Buttons[i].Action, box, lesson.Buttons[i].Label)).ToList();
        }

        Panel = new PixelBox(left - Padding, top, InnerWidth + (2 * Padding), bottom - top);
    }

    private static List<PixelBox> ButtonRows(IEnumerable<string> labels, int left, int width,
        Func<string, float> measure, int height, int rowGap, ref int top)
    {
        var boxes = new List<PixelBox>();
        var x = 0;
        var y = 0;
        foreach (var label in labels)
        {
            var buttonWidth = Math.Min((int)Math.Ceiling(measure(label)) + (ButtonPadding * 2), width);
            if (x > 0 && x + buttonWidth > width)
            {
                x = 0;
                y += height + rowGap;
            }

            boxes.Add(new PixelBox(x, y, buttonWidth, height));
            x += buttonWidth + Gap;
        }

        if (boxes.Count > 0)
        {
            top -= y + height + rowGap;
            for (var i = 0; i < boxes.Count; i++)
            {
                var box = boxes[i];
                var rowWidth = boxes.Last(b => b.Y == box.Y).Right;
                boxes[i] = box with { X = left + ((width - rowWidth) / 2) + box.X, Y = top + box.Y };
            }
        }

        return boxes;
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

    /// <summary>Whether controls use compact spacing.</summary>
    public bool Compact { get; }

    /// <summary>The hold-to-speak prompt, hidden while typing or when speech is unavailable.</summary>
    public PixelBox? SpeakBox { get; }

    /// <summary>Localized hold-to-speak text.</summary>
    public string SpeakLabel { get; }

    /// <summary>Close hint aligned with the active controls.</summary>
    public PixelBox? CloseBox { get; }

    /// <summary>Localized close hint.</summary>
    public string CloseLabel { get; }

    /// <summary>The top of the key hints line.</summary>
    public int HintsY { get; }

    /// <summary>The rows of the key hints.</summary>
    public IReadOnlyList<string> HintRows { get; }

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

    /// <summary>Inline lesson hint rows inside the unified panel (ON03).</summary>
    public IReadOnlyList<string> LessonHintRows { get; }

    /// <summary>Inline lesson action buttons inside the unified panel (ON03).</summary>
    public IReadOnlyList<(LessonAction Action, PixelBox Box, string Label)> LessonButtons { get; }

    /// <summary>The text drawn on a choice button.</summary>
    public static string ChoiceText(int index, string label) => $"[{index + 1}] {label}";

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
