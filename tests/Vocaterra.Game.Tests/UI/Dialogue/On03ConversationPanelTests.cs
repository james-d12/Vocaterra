using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Tests.TestSupport;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Dialogue;

namespace Vocaterra.Game.Tests.UI.Dialogue;

/// <summary>
/// ON03 acceptance checks: unified conversation panel at 1280x720, enlarged text scales (125%, 150%), and 1920x1080;
/// </summary>
public sealed class On03ConversationPanelTests
{
    private static float Measure(string text) => text.Length * 8.5f;

    private static bool Inside(PixelBox inner, PixelBox outer) =>
        inner.X >= outer.X && inner.Y >= outer.Y && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    private static bool Overlaps(PixelBox a, PixelBox b) =>
        a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;

    [Theory]
    [InlineData(533, 400)]
    [InlineData(1280, 720)]
    public void RepairChoicesWrapAboveTheShortcutsAndKeepTheirHitTargets(int width, int height)
    {
        var session = TestGame.NewSession();
        var layout = new DialogueLayout(width, height, Measure,
            ["Quiero agua, por favor.", "Quiero pan, por favor.", "Quiero fruta, por favor."],
            SpeechButtons.For(session.Data.Words.Buttons), typing: false,
            buttonText: button => DialoguePanel.ShortcutLabel(session.Locale, button),
            hints: "Hold V to speak · Esc close");

        Assert.Equal(3, layout.Choices.Count);
        Assert.Equal(width == 533, layout.Choices[2].Box.Y > layout.Choices[0].Box.Y);
        Assert.True(layout.Panel.Y >= DialogueLayout.LineHeight);
        foreach (var (action, box) in layout.Choices)
        {
            Assert.True(Inside(box, layout.Panel));
            Assert.True(box.Y >= layout.Panel.Y && box.Bottom <= layout.SpeakBox!.Value.Y);
            Assert.Equal(action, layout.ActionAt(box.X + 1, box.Y + 1));
            Assert.Equal(action, layout.ActionAt(box.Right - 1, box.Bottom - 1));
        }
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(853, 480)]
    [InlineData(533, 400)]
    public void ConversationShortcutsAreVisibleAndClickableUntilTyping(int width, int height)
    {
        var session = TestGame.NewSession();
        var dialogue = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        dialogue.Open(session.OpenTalk("baker"), "Luz");
        Assert.Equal(["Repeat", "Slower", "Help", "I don't know", "Type"],
            dialogue.Buttons.Select(b => DialoguePanel.ShortcutLabel(session.Locale, b)));
        foreach (var font in TestFonts.At(DialogueLayout.BodySize))
        {
            DialogueLayout Layout() => DialoguePanel.LayoutFor(dialogue, width, height, font, session);
            foreach (var unavailable in new[] { false, true })
            {
                dialogue.SpeechUnavailable = unavailable;
                var layout = Layout();
                Assert.Equal(!unavailable, layout.SpeakBox.HasValue);
                Assert.Equal("Esc close", layout.CloseLabel);
                Assert.Equal(dialogue.Buttons.Select(b => b.Action), layout.Buttons.Select(b => b.Action));
                var boxes = new List<PixelBox> { layout.CloseBox!.Value };
                if (layout.SpeakBox is { } speak)
                {
                    boxes.Add(speak);
                    Assert.Equal("Hold V to speak", layout.SpeakLabel);
                    Assert.Equal(width == 533, speak.Bottom <= layout.Buttons[0].Box.Y);
                }

                foreach (var (action, box) in layout.Buttons)
                {
                    Assert.Equal(action, layout.ActionAt(box.X + 1, box.Y + 1));
                    Assert.Equal(action, layout.ActionAt(box.Right - 1, box.Bottom - 1));
                    boxes.Add(box);
                }

                for (var i = 0; i < boxes.Count; i++)
                {
                    Assert.True(Inside(boxes[i], layout.Panel));
                    Assert.True(boxes[i].Y >= layout.Panel.Y);
                    Assert.DoesNotContain(boxes.Skip(i + 1), other => Overlaps(boxes[i], other));
                }
            }

            dialogue.BeginTyping();
            var typing = Layout();
            Assert.NotNull(typing.InputBox);
            Assert.Empty(typing.Buttons);
            Assert.Null(typing.SpeakBox);
            Assert.Null(typing.CloseBox);
            Assert.True(typing.HasHints);
            dialogue.EndTyping();
        }
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1024, 576)] // 1280x720 at 125% text scale
    [InlineData(853, 480)]  // 1280x720 at 150% text scale
    [InlineData(1920, 1080)]
    public void UnifiedPanelFitsInlineLessonControlsAndTypingWithNoClippingOrOverlap(int width, int height)
    {
        var session = TestGame.NewSession();
        var buttons = SpeechButtons.For(session.Data.Words.Buttons);
        var lesson = new InlineLessonInput(
            ["Ask Mar where the bakery or the smithy is in the village."],
            ["Say: ¿Dónde está la herrería?"],
            [(LessonAction.Continue, "[Enter] Continue"), (LessonAction.Skip, "[K] Skip")]);
        foreach (var typing in new[] { false, true })
        {
            var layout = new DialogueLayout(
                width,
                height,
                Measure,
                [],
                typing ? [] : buttons,
                typing,
                b => DialoguePanel.ShortcutLabel(session.Locale, b),
                DialoguePanel.HintsFor(session.Locale, session.Data.Words.Typing, typing, false),
                lesson);

            var viewport = new PixelBox(0, 0, width, height);
            Assert.True(Inside(layout.Panel, viewport), $"Panel clips viewport at {width}x{height}");
            Assert.True(layout.Panel.Y >= DialogueLayout.LineHeight);

            foreach (var (_, box) in layout.Buttons)
            {
                Assert.True(Inside(box, layout.Panel), "Speech button clipped");
            }

            foreach (var (_, box, _) in layout.LessonButtons)
            {
                Assert.True(Inside(box, layout.Panel), "Lesson button clipped");
                Assert.NotNull(layout.LessonActionAt(box.X + 1, box.Y + 1));
                Assert.True(box.Bottom <= (layout.SpeakBox?.Y ?? layout.HintsY - 7));
                if (layout.InputBox is { } input)
                {
                    Assert.False(Overlaps(box, input), "Lesson button overlaps input box");
                }
            }

            if (layout.InputBox is { } inputBox)
            {
                Assert.True(Inside(inputBox, layout.Panel));
            }
        }
    }

    [Fact]
    public void LongClassOffersCanBeReadToTheLastWordAndWrapBack()
    {
        var ui = TestGame.NewSession().Locale;
        var offer = new LessonOffer("bakery", "Bakery", string.Join(" ", Enumerable.Range(1, 45).Select(i => $"word{i}")), false);
        InlineLessonInput Page(int page) => DialoguePanel.BuildInlineLesson(ui, null, offer, 240, Measure, page, compact: true)!;
        var first = Page(0);
        Assert.Contains(first.Buttons, static b => b.Action == LessonAction.More);
        var words = new List<string>();
        for (var i = 0; i < 45; i++)
        {
            var next = Page(i);
            if (i > 0 && next.InstructionRows.SequenceEqual(first.InstructionRows))
            {
                break;
            }

            Assert.InRange(next.InstructionRows.Count, 1, 2);
            words.AddRange(next.InstructionRows);
        }

        Assert.Contains(offer.English, string.Join(" ", words), StringComparison.Ordinal);
    }

    [Fact]
    public void RecapShowsTheSummaryAndAllExamplesInsideTheConversation()
    {
        var step = new LessonView("one", "Greetings", 3, 3, LessonStepType.Recap, "Recap", "Finished", null, null, null, [], 0,
            true, false, false, ["Hola. = Hello.", "Adiós. = Goodbye.", "Gracias. = Thanks."]);
        var lesson = DialoguePanel.BuildInlineLesson(TestGame.NewSession().Locale, step, null, 800, Measure);
        Assert.NotNull(lesson);
        var caption = string.Join(" ", lesson.InstructionRows);
        Assert.Contains("Hola.", caption);
        Assert.Contains("Adiós.", caption);
        Assert.Contains("Finished", caption);
        Assert.Contains("Gracias.", caption);
        Assert.Contains(lesson.Buttons, static b => b.Action == LessonAction.Continue);
    }

    [Fact]
    public void SuggestionsDoNotAutoPlayOnArrivalAndStayHiddenDuringUnaidedRecall()
    {
        var session = TestGame.NewSession();
        _ = session.OpenTalk("shopkeeper");

        // Arrival must not auto-enqueue suggestion audio over the NPC's speech.
        Assert.Empty(session.Support.TakeCues());
        Assert.NotEmpty(session.Support.Cards);

        // During unaided recall (lesson answer step with Card: false), suggestions are hidden.
        _ = session.Support.Show("shopkeeper", "shopkeeper.need", lesson: new LessonFocus("pedir-agua", Card: false));
        Assert.Empty(session.Support.Cards);
        Assert.Empty(session.Support.Suggestions);
        Assert.Null(session.Support.SuggestionCue("pedir-agua"));
    }
}
