using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Dialogue;

/// <summary>Draws the current exchange or transcript and the shared conversation controls.</summary>
public sealed partial class DialoguePanel : IFrameLayer
{
    /// <summary>
    /// The key hints under the text box while typing (S17b). V types a letter in the text box, so the talk key is named with the way back to the buttons: the
    /// talk key works from the buttons, and Tab or Esc returns there.
    /// </summary>
    /// <param name="ui">The support language (<c>ui.dialogueKeyHints</c>, C04).</param>
    public static string KeyHints(LocaleText ui, TypingMap typing) => Ui(ui).Ui("dialogueKeyHints", ("typing", typing.Hint()));

    /// <summary>The key hints while the speech buttons are shown (S17b): the talk key is named in both states.</summary>
    /// <param name="ui">The support language.</param>
    public static string ButtonHints(LocaleText ui) => Ui(ui).Ui("dialogueButtonHints");

    /// <summary>The key hints when speech is unavailable, while the speech buttons are shown (S17b): the typed answer is the way to answer.</summary>
    /// <param name="ui">The support language.</param>
    public static string SpeechOffButtonHints(LocaleText ui) => Ui(ui).Ui("dialogueSpeechOffButtonHints");

    /// <summary>The key hints when speech is unavailable, while typing (S17b).</summary>
    /// <param name="ui">The support language.</param>
    public static string SpeechOffKeyHints(LocaleText ui, TypingMap typing) => Ui(ui).Ui("dialogueSpeechOffKeyHints", ("typing", typing.Hint()));

    /// <summary>The status while the push-to-talk key is held and the microphone records.</summary>
    /// <param name="ui">The support language.</param>
    public static string ListeningText(LocaleText ui) => Ui(ui).Ui("dialogueListening");

    /// <summary>The status while a turn is on the worker (recognizing and evaluating).</summary>
    /// <param name="ui">The support language.</param>
    public static string ThinkingText(LocaleText ui) => Ui(ui).Ui("dialogueThinking");

    private static readonly Color Background = new(16, 16, 24, 236);
    private static readonly Color PanelEdge = new(112, 114, 136);

    /// <summary>The warm colour of the speaker's name over the line (S15, reference B).</summary>
    public static readonly Color NameColor = new(255, 204, 110);
    private static readonly Color Frame = new(255, 214, 64);
    private static readonly Color PlayerColor = new(150, 205, 255);
    private const int ScrollbarWidth = 4;
    private static readonly Color ScrollTrack = new(44, 46, 64);
    private static readonly Color NoteColor = UiPalette.Muted.ToColor();
    private static readonly Color CorrectionColor = new(255, 190, 110);
    private static readonly Color WorldColor = new(170, 255, 190);
    private static readonly Color HintColor = new(255, 214, 64);
    private static readonly Color ListeningColor = new(120, 255, 150);
    private static readonly Color NoticeColor = new(255, 150, 120);
    private static readonly Color HeardColor = new(190, 225, 255);

    /// <summary>The support colour for subtitle translations and the HUD.</summary>
    public static readonly Color EnglishColor = new(226, 176, 255);
    private static readonly Color ButtonBack = new(34, 34, 58, 235);
    private static readonly Color ButtonHover = new(60, 60, 96, 245);
    private static readonly Color ButtonText = new(236, 236, 246);
    private static readonly Color ChoiceBack = new(30, 52, 44, 240);
    private static readonly Color ChoiceBorder = new(120, 220, 130);

    // The lesson hint already covers retries, including unclear recordings.
    // Keep distinct corrections and leave the transcript intact for history.
    internal static IReadOnlyList<PanelRow> VisibleExchange(DialogueModel dialogue, LessonView? step, LessonOffer? offer)
    {
        var rows = dialogue.PanelRows();
        if (dialogue.Expanded || (step is null && offer is not { ShowButton: false }))
        {
            return rows;
        }

        var latest = rows.LastOrDefault(r => r.Line.Speaker == DialogueSpeaker.Guide);
        var retry = step?.AnswerHint == true && dialogue.LastTurn is { Taken: false } or { Uncertain: true };
        return rows.Where(r => r.Line.Speaker switch
        {
            DialogueSpeaker.Guide => r == latest,
            DialogueSpeaker.Coaching => !retry,
            _ => true,
        }).ToList();
    }

    /// <summary>The layout of the unified conversation panel (ON03), including inline lesson controls.</summary>
    public static DialogueLayout LayoutFor(
        DialogueModel dialogue,
        int viewportWidth,
        int viewportHeight,
        FontStashSharp.SpriteFontBase font,
        GuideSession? session = null,
        LessonView? lessonStep = null,
        LessonOffer? lessonOffer = null,
        FontProvider? fonts = null)
    {
        ArgumentNullException.ThrowIfNull(dialogue);
        ArgumentNullException.ThrowIfNull(font);
        var ui = session?.Locale ?? throw new ArgumentNullException(nameof(session));
        var inner = DialogueLayout.ContentWidth(viewportWidth, viewportHeight);
        var compact = DialogueLayout.IsCompact(viewportHeight);
        var inlineLesson = BuildInlineLesson(ui, lessonStep, lessonOffer, inner,
            text => DrawHelpers.Width(font, text), dialogue.LessonPage, compact);
        if (inlineLesson is null && !dialogue.Expanded && dialogue.Choices.Count == 0 && session.Support.HelpGiven)
        {
            var tag = session.Data.Words.Support.CardTag;
            var suggestions = PhraseHints(tag, session.Support.Cards, dialogue.PanelRows(),
                inner, text => DrawHelpers.Width(font, text));
            if (suggestions.Count > 0)
            {
                inlineLesson = new InlineLessonInput([], suggestions, []);
            }
        }

        return new DialogueLayout(
            viewportWidth,
            viewportHeight,
            text => DrawHelpers.Width(font, text),
            dialogue.Choices.Select(static c => c.Label).ToList(),
            dialogue.IsTyping ? [] : dialogue.Buttons,
            dialogue.IsTyping,
            button => ShortcutLabel(ui, button),
            HintsFor(ui, session.Data.Words.Typing, dialogue.IsTyping, dialogue.SpeechUnavailable),
            inlineLesson,
            speechUnavailable: dialogue.SpeechUnavailable,
            shortcutMeasure: fonts is null ? null : text => DrawHelpers.Width(fonts.Get(ControlSize(viewportWidth)), text));
    }

    /// <summary>Short action names for the keycaps, in the player's support language.</summary>
    public static string ShortcutLabel(LocaleText ui, SpeechButton button)
    {
        ArgumentNullException.ThrowIfNull(button);
        var label = Ui(ui).ButtonSupport(SpeechButtons.KeyOf(button.Action)!);
        return char.ToUpperInvariant(label[0]) + label[1..];
    }

    /// <summary>Builds the inline lesson instruction, hint and buttons for the unified conversation panel (ON03).</summary>
    public static InlineLessonInput? BuildInlineLesson(LocaleText ui, LessonView? step, LessonOffer? offer, int innerWidth, Func<string, float> measure, int page = 0, bool compact = false)
    {
        InlineLessonInput Paginate(IReadOnlyList<string> instructions, IReadOnlyList<string> hints, List<(LessonAction Action, string Label)> buttons)
        {
            var capacity = compact ? 2 : 3;
            var pages = Math.Max((instructions.Count + capacity - 1) / capacity, (hints.Count + 1) / 2);
            if (pages <= 1)
            {
                return new InlineLessonInput(instructions, hints, buttons);
            }

            var index = page % pages;
            var more = ui.Ui("lessonMore", ("page", (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)), ("pages", pages.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            buttons.Add((LessonAction.More, $"[{LessonActions.KeyLabel(LessonAction.More)}] {more}"));
            IReadOnlyList<string> Rows(IReadOnlyList<string> rows, int size) =>
                rows.Count <= size ? rows : rows.Skip(index * size).Take(size).ToList();
            return new InlineLessonInput(Rows(instructions, capacity), Rows(hints, 2), buttons);
        }

        if (step is not null)
        {
            // The journal opens on the phrases page after the recap.
            var instruction = step.English;
            // A dedicated retry or help prompt replaces the original speaking cue.
            // A generic "try again" still needs the question beside it.
            if ((step.Type == LessonStepType.Listen && step.CanContinue) ||
                (step.AnswerHint && step.Hint != ui.Ui("retry") && step.Hint != ui.Ui("helpDefault")))
            {
                instruction = string.Empty;
            }

            var inst = string.IsNullOrWhiteSpace(instruction)
                ? (IReadOnlyList<string>)[]
                : TextWrap.Wrap(instruction, innerWidth, measure);
            var hints = string.IsNullOrWhiteSpace(step.Hint)
                ? (IReadOnlyList<string>)[]
                : TextWrap.Wrap(step.Hint, innerWidth, measure);
            var buttons = new List<(LessonAction Action, string Label)>();
            if (step.Options.Count > 0 && !step.CanContinue)
            {
                for (var i = 0; i < step.Options.Count && i < 4; i++)
                {
                    var act = LessonAction.Option1 + i;
                    buttons.Add((act, $"[{LessonActions.KeyLabel(act)}] {step.Options[i]}"));
                }
            }

            if (step.CanContinue)
            {
                buttons.Add((LessonAction.Continue, $"[{LessonActions.KeyLabel(LessonAction.Continue)}] {ui.Ui("continue")}"));
            }

            return Paginate(inst, hints, buttons);
        }

        if (offer is not null)
        {
            if (offer.ShowButton)
            {
                var label = $"[{LessonActions.KeyLabel(LessonAction.Start)}] {ui.Ui(offer.ActionKey)}";
                return Paginate([], [], [(LessonAction.Start, label)]);
            }

            var inst = TextWrap.Wrap(offer.English, innerWidth, measure);
            var replies = TextWrap.Wrap(ui.Ui("orderOfferAsk"), innerWidth, measure);
            return Paginate(inst, replies, []);
        }

        return null;
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        var dialogue = view.Dialogue;
        if (!dialogue.IsOpen)
        {
            return;
        }

        var pixel = view.Pixel;
        var font = view.Fonts.Get(DialogueLayout.BodySize);
        var layout = LayoutFor(dialogue, view.ViewportWidth, view.ViewportHeight, font, view.Session, view.LessonStep, view.LessonOffer, view.Fonts);
        var mouse = view.Mouse;
        var controlFont = view.Fonts.Get(ControlSize(view.ViewportWidth));
        DrawCinematic(spriteBatch, view, layout);

        foreach (var (lessonAction, box, label) in layout.LessonButtons)
        {
            var primary = lessonAction == LessonAction.Continue;
            DrawButton(spriteBatch, view, font, box, label, mouse, null, ButtonBack, primary);
        }

        foreach (var (action, box) in layout.Buttons)
        {
            var button = dialogue.Buttons.First(b => b.Action == action);
            var primary = action == SpeechAction.Type && (dialogue.TypingOffered || dialogue.SpeechUnavailable);
            DrawShortcut(spriteBatch, view, controlFont, box, button.Key, ShortcutLabel(view.Session.Locale, button), mouse, primary, dialogue.Flashing(action, view.Tick));
        }

        for (var i = 0; i < layout.Choices.Count; i++)
        {
            DrawButton(spriteBatch, view, font, layout.Choices[i].Box, DialogueLayout.ChoiceText(i, dialogue.Choices[i].Label), mouse, ChoiceBorder, ChoiceBack, dialogue.Flashing(layout.Choices[i].Action, view.Tick));
        }

        if (layout.InputBox is { } inputBox)
        {
            DrawInput(spriteBatch, view, controlFont, dialogue, ToRectangle(inputBox));
        }

        if (layout.SpeakBox is { } speak)
        {
            var plate = ToRectangle(speak);
            var ink = Background;
            var label = dialogue.Listening ? view.Session.Locale.Ui("dialogueRelease") : layout.SpeakLabel;
            if (dialogue.Listening && DrawHelpers.Width(controlFont, label) > plate.Width - 32)
            {
                label = ListeningText(view.Session.Locale);
            }
            DrawHelpers.RoundedFill(spriteBatch, pixel, plate, 4, dialogue.Listening ? ListeningColor : NameColor);
            var mic = new Rectangle(plate.X + 11, plate.Y + 7, 6, 10);
            DrawHelpers.RoundedFill(spriteBatch, pixel, mic, 3, ink);
            spriteBatch.Draw(pixel, new Rectangle(mic.X - 2, mic.Bottom - 4, 1, 5), ink);
            spriteBatch.Draw(pixel, new Rectangle(mic.Right + 1, mic.Bottom - 4, 1, 5), ink);
            spriteBatch.Draw(pixel, new Rectangle(mic.X - 1, mic.Bottom + 1, 8, 1), ink);
            spriteBatch.Draw(pixel, new Rectangle(mic.X + 2, mic.Bottom + 2, 2, 3), ink);
            spriteBatch.DrawString(controlFont, label, new Vector2(plate.X + 28, plate.Y + ((30 - controlFont.FontSize) / 2)), ink);
        }

        if (layout.CloseBox is { } close)
        {
            DrawHelpers.Text(spriteBatch, controlFont, layout.CloseLabel, new Vector2(close.X, close.Y + ((30 - controlFont.FontSize) / 2)), ButtonText);
        }

        for (var i = 0; i < layout.HintRows.Count; i++)
        {
            var hint = layout.HintRows[i];
            DrawHelpers.Text(spriteBatch, font, hint, new Vector2((view.ViewportWidth - DrawHelpers.Width(font, hint)) / 2, layout.HintsY + (i * DialogueLayout.LineHeight)), ButtonText);
        }
    }

    private static void DrawShortcut(SpriteBatch batch, FrameView view, SpriteFontBase font, PixelBox box, string key, string label, Point? mouse, bool primary, bool pressed)
    {
        var hovered = mouse is { } point && box.Contains(point.X, point.Y);
        var tint = pressed ? Background : hovered || primary ? NameColor : ButtonText;
        if (pressed)
        {
            DrawHelpers.RoundedFill(batch, view.Pixel, ToRectangle(box), 4, NameColor);
        }
        else if (hovered)
        {
            DrawHelpers.RoundedFill(batch, view.Pixel, ToRectangle(box), 4, ButtonHover);
        }

        var labelWidth = DrawHelpers.Width(font, label);
        var x = box.X + (int)((box.Width - DialogueLayout.KeySpace - labelWidth) / 2);
        var cap = new Rectangle(x, box.Y + 3, 22, 22);
        DrawHelpers.RoundedPanel(batch, view.Pixel, cap, 4, pressed ? Background : primary ? NameColor : Background * 0.7f, tint, 1);
        batch.DrawString(font, key, new Vector2(cap.Center.X - MathF.Round(DrawHelpers.Width(font, key) / 2), cap.Y + ((22 - font.FontSize) / 2)), pressed ? NameColor : primary ? Background : tint);
        var position = new Vector2(x + DialogueLayout.KeySpace, box.Y + ((28 - font.FontSize) / 2));
        if (pressed)
        {
            batch.DrawString(font, label, position, tint);
        }
        else
        {
            DrawHelpers.Text(batch, font, label, position, tint);
        }
    }

    /// <summary>
    /// The key hints line (S17b): it names the talk key in both states, and says that speech is off, with the typed answer, when the models are not loaded. It names the talk key in
    /// every conversation (the owner, 2026-12-01: the footer no longer drops it once the speak tip was shown, U01, since the buttons name every other way to answer).
    /// </summary>
    /// <param name="ui">The support language.</param>
    /// <param name="map">The language's typing map (the Alt keys the hints list).</param>
    /// <param name="typing">Whether the text box has the keys.</param>
    /// <param name="speechUnavailable">Whether the speech models are not loaded (the talk key does nothing).</param>
    public static string HintsFor(LocaleText ui, TypingMap map, bool typing, bool speechUnavailable) => (typing, speechUnavailable) switch
    {
        (true, false) => KeyHints(ui, map),
        (true, true) => SpeechOffKeyHints(ui, map),
        (false, false) => ButtonHints(ui),
        _ => SpeechOffButtonHints(ui),
    };

    /// <summary>The size the NPC's name is drawn at: the display size, or body size on a compact canvas.</summary>
    private static LocaleText Ui(LocaleText ui) => ui ?? throw new ArgumentNullException(nameof(ui));

    private static Rectangle ToRectangle(PixelBox box) => new(box.X, box.Y, box.Width, box.Height);

    private static void DrawButton(SpriteBatch spriteBatch, FrameView view, FontStashSharp.SpriteFontBase font, PixelBox box, string text, Point? mouse, Color? emphasis, Color back, bool primary = false)
    {
        var rect = ToRectangle(box);
        var hovered = mouse is { } at && box.Contains(at.X, at.Y);
        text = DrawHelpers.Fit(font, text, box.Width - 8);
        var position = new Vector2(rect.Left + MathF.Floor((rect.Width - DrawHelpers.Width(font, text)) / 2), rect.Top + ((rect.Height - font.FontSize) / 2));
        if (primary)
        {
            DrawHelpers.RoundedFill(spriteBatch, view.Pixel, rect, 4, hovered ? Color.White : NameColor);
            spriteBatch.DrawString(font, text, position, Background);
            return;
        }

        if (hovered || emphasis is not null)
        {
            var border = emphasis ?? PanelEdge;
            DrawHelpers.RoundedPanel(spriteBatch, view.Pixel, rect, 4, hovered ? ButtonHover : back * 0.8f, hovered ? Frame : border, emphasis is null && !hovered ? 1 : 2);
        }

        DrawHelpers.Text(spriteBatch, font, text, position, hovered ? NameColor : ButtonText);
    }

    private static void DrawInput(SpriteBatch spriteBatch, FrameView view, FontStashSharp.SpriteFontBase font, DialogueModel dialogue, Rectangle inputBox)
    {
        var pixel = view.Pixel;
        var prompt = view.Session.Locale.Ui("dialogueYou");
        var entry = dialogue.Entry;
        var promptWidth = DrawHelpers.Width(font, prompt);
        var origin = new Vector2(inputBox.Left + 4, inputBox.Top + ((inputBox.Height - font.FontSize) / 2) - 2);
        var innerWidth = inputBox.Width - 8 - promptWidth;
        spriteBatch.Draw(pixel, new Rectangle(inputBox.X, inputBox.Bottom - 1, inputBox.Width, 1), PlayerColor * 0.7f);
        var (visible, caretOffset) = TextWrap.Window(entry.Text, entry.Caret, innerWidth, t => DrawHelpers.Width(font, t));
        var caretX = DrawHelpers.Width(font, visible[..caretOffset]);
        DrawHelpers.Text(spriteBatch, font, prompt, origin, PlayerColor);
        DrawHelpers.Text(spriteBatch, font, visible, origin + new Vector2(promptWidth, 0), Color.White);
        if ((view.Tick / 30) % 2 == 0)
        {
            spriteBatch.Draw(pixel, new Rectangle((int)(origin.X + promptWidth + caretX), (int)origin.Y + 2, 2, (int)font.FontSize), Gold);
        }
    }

    // "Escuchando…" while the key is held, "Pensando…" while a turn is on the worker, else the last microphone message; right-aligned in the title bar.
    private static void DrawStatus(SpriteBatch spriteBatch, FrameView view, FontStashSharp.SpriteFontBase font, DialogueModel dialogue, Rectangle panel)
    {
        var (text, color) = dialogue.Listening
            ? (ListeningText(view.Session.Locale), ListeningColor)
            : dialogue.IsThinking
                ? (ThinkingText(view.Session.Locale), HintColor)
                : dialogue.SpeechNotice is { } notice ? (notice, NoticeColor) : (string.Empty, Color.White);
        if (text.Length == 0 || (text == PushToTalkSpeechCapture.Silence && dialogue.LastTurn is { Uncertain: true }
            && (dialogue.CoachingLine is not null || view.LessonStep?.Hint == view.Session.Locale.Ui("micFailed"))))
        {
            return;
        }

        var x = panel.Right - DialogueLayout.Padding - DrawHelpers.Width(font, text);
        if (dialogue.Listening && (view.Tick / 15) % 2 == 0)
        {
            spriteBatch.Draw(view.Pixel, new Rectangle((int)x - 16, panel.Top + 13, 8, 8), new Color(255, 70, 70));
        }

        DrawHelpers.Text(spriteBatch, font, text, new Vector2(x, panel.Top + 8), color);
    }

    // Keep lesson progress in the corner, away from the speaker.
    private static PixelBox? ProgressBox(FrameView view) =>
        view.LessonStep is not null && view.ViewportWidth >= 760
            ? new PixelBox(Math.Max(480, view.ViewportWidth - 460), 12, Math.Min(448, view.ViewportWidth - 492), 34) : null;

    private static void DrawLessonHeading(SpriteBatch spriteBatch, FrameView view, SpriteFontBase font)
    {
        if (ProgressBox(view) is { } progress && view.LessonStep is { StepCount: > 0 } current)
        {
            DrawHelpers.RoundedFill(spriteBatch, view.Pixel, ToRectangle(progress), 5, Background * 0.88f);
            var label = FormattableString.Invariant($"{current.StepNumber} / {current.StepCount}");
            var right = progress.Right - 12 - DrawHelpers.Width(font, label);
            DrawHelpers.Text(spriteBatch, font, label, new Vector2(right, progress.Y + 8), ButtonText);
            var track = new Rectangle((int)right - 100, progress.Y + 14, 88, 6);
            DrawHelpers.RoundedFill(spriteBatch, view.Pixel, track, 3, PanelEdge);
            track.Width = (track.Width * current.StepNumber) / current.StepCount;
            DrawHelpers.RoundedFill(spriteBatch, view.Pixel, track, 3, NameColor);
            var title = DrawHelpers.Fit(font, current.Title, track.Left - progress.X - 22);
            DrawHelpers.Text(spriteBatch, font, title, new Vector2(progress.X + 12, progress.Y + 8), ButtonText);
        }
    }

    private static void DrawBackground(SpriteBatch batch, FrameView view, int top, bool compact)
    {
        var pixel = view.Pixel;
        var start = Math.Max(0, top - (compact ? 42 : 96));
        for (var y = start; y < view.ViewportHeight; y += 3)
        {
            var t = (y - start) / (float)(view.ViewportHeight - start);
            batch.Draw(pixel, new Rectangle(0, y, view.ViewportWidth, 3), Color.Black * (0.92f * (1 - MathF.Pow(1 - t, 3))));
        }
    }
}
