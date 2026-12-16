using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Dialogue;

namespace Vocaterra.Game.Tests.UI.Dialogue;

/// <summary>
/// ON03 acceptance checks: unified conversation panel at 1280x720, enlarged text scales (125%, 150%), and 1920x1080;
/// inline Continue/lesson instructions without a competing strip; collapsible "Puedes decir" suggestions with individual
/// normal/slow audio, favourite and practice hit-testing; no auto-play on arrival; answers hidden during unaided recall.
/// </summary>
public sealed class On03ConversationPanelTests
{
    private static float Measure(string text) => text.Length * 8.5f;

    private static bool Inside(PixelBox inner, PixelBox outer) =>
        inner.X >= outer.X && inner.Y >= outer.Y && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    private static bool Overlaps(PixelBox a, PixelBox b) =>
        a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1024, 576)] // 1280x720 at 125% text scale
    [InlineData(853, 480)]  // 1280x720 at 150% text scale
    [InlineData(1920, 1080)]
    public void UnifiedPanelFitsInlineLessonControlsSuggestionsAndTypingWithNoClippingOrOverlap(int width, int height)
    {
        var session = TestGame.NewSession();
        var buttons = SpeechButtons.For(session.Data.Words.Buttons);
        var lesson = new InlineLessonInput(
            ["English: Ask Mar where the bakery or the smithy is in the village."],
            ["Say: ¿Dónde está la herrería?"],
            [(LessonAction.Continue, "[Enter] Continue"), (LessonAction.Skip, "[K] Skip")]);
        var suggestions = new List<SupportCard>
        {
            new("donde-esta-la-panaderia", "¿Dónde está la panadería?", "Where is the bakery?", [], "phrase.donde-esta-la-panaderia.fisher", EnglishShown: true),
            new("donde-esta-la-herreria", "¿Dónde está la herrería?", "Where is the smithy?", [], "phrase.donde-esta-la-herreria.fisher", EnglishShown: true),
        };

        foreach (var typing in new[] { false, true })
        {
            foreach (var expanded in new[] { false, true })
            {
                var layout = new DialogueLayout(
                    width,
                    height,
                    Measure,
                    [],
                    buttons,
                    typing,
                    b => SpeechButtons.TextFor(b, session),
                    "Enter: send · Esc: back",
                    lesson,
                    suggestions,
                    expanded);

                var viewport = new PixelBox(0, 0, width, height);
                Assert.True(Inside(layout.Panel, viewport), $"Panel clips viewport at {width}x{height}");
                Assert.True(layout.LinesBottom >= layout.LinesTop, "Lines area must not invert");

                foreach (var (_, box) in layout.Buttons)
                {
                    Assert.True(Inside(box, layout.Panel), "Speech button clipped");
                }

                foreach (var (_, box, _) in layout.LessonButtons)
                {
                    Assert.True(Inside(box, layout.Panel), "Lesson button clipped");
                    if (layout.InputBox is { } input)
                    {
                        Assert.False(Overlaps(box, input), "Lesson button overlaps input box");
                    }
                }

                Assert.NotNull(layout.SuggestionsToggleBox);
                Assert.True(Inside(layout.SuggestionsToggleBox.Value, layout.Panel));
                Assert.Equal(SuggestionActionKind.Toggle, layout.SuggestionActionAt(layout.SuggestionsToggleBox.Value.X + 4, layout.SuggestionsToggleBox.Value.Y + 4)?.Kind);

                if (expanded)
                {
                    Assert.NotEmpty(layout.SuggestionRows);
                    foreach (var row in layout.SuggestionRows)
                    {
                        Assert.True(Inside(row.RowBox, layout.Panel));
                        Assert.Equal((SuggestionActionKind.PlayNormal, row.Card.PhraseId), (layout.SuggestionActionAt(row.PlayBox.X + 2, row.PlayBox.Y + 2)?.Kind, layout.SuggestionActionAt(row.PlayBox.X + 2, row.PlayBox.Y + 2)?.PhraseId));
                        Assert.Equal((SuggestionActionKind.PlaySlow, row.Card.PhraseId), (layout.SuggestionActionAt(row.SlowBox.X + 2, row.SlowBox.Y + 2)?.Kind, layout.SuggestionActionAt(row.SlowBox.X + 2, row.SlowBox.Y + 2)?.PhraseId));
                        Assert.Equal((SuggestionActionKind.ToggleFavourite, row.Card.PhraseId), (layout.SuggestionActionAt(row.FavBox.X + 2, row.FavBox.Y + 2)?.Kind, layout.SuggestionActionAt(row.FavBox.X + 2, row.FavBox.Y + 2)?.PhraseId));
                        Assert.Equal((SuggestionActionKind.Practise, row.Card.PhraseId), (layout.SuggestionActionAt(row.PractiseBox.X + 2, row.PractiseBox.Y + 2)?.Kind, layout.SuggestionActionAt(row.PractiseBox.X + 2, row.PractiseBox.Y + 2)?.PhraseId));
                    }
                }
                else
                {
                    Assert.Empty(layout.SuggestionRows);
                }

                if (layout.InputBox is { } inputBox)
                {
                    Assert.True(Inside(inputBox, layout.Panel));
                }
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
    public void RecapShowsTwoExamplesInsideTheConversation()
    {
        var step = new LessonView("one", "Greetings", 3, 3, LessonStepType.Recap, "Recap", "Finished", null, null, null, [], 0,
            true, false, false, ["Hola. = Hello.", "Adiós. = Goodbye.", "Gracias. = Thanks."]);
        var lesson = DialoguePanel.BuildInlineLesson(TestGame.NewSession().Locale, step, null, 800, Measure);
        Assert.NotNull(lesson);
        var caption = string.Join(" ", lesson.InstructionRows);
        Assert.Contains("Hola.", caption);
        Assert.Contains("Adiós.", caption);
        Assert.DoesNotContain("Gracias.", caption);
        Assert.Contains(lesson.Buttons, static b => b.Action == LessonAction.Continue);
    }

    [Fact]
    public void SelectedAudioOnlySuggestionScrollsIntoViewAndHasNoAnswerOrPracticeHit()
    {
        var session = TestGame.NewSession();
        var suggestions = Enumerable.Range(0, 14).Select(i => new SupportCard($"ask{i}", "", "", [], $"line{i}") { ListenOnly = true }).ToList();
        var layout = new DialogueLayout(853, 480, Measure, [], SpeechButtons.For(session.Data.Words.Buttons), false,
            suggestions: suggestions, suggestionsExpanded: true, selectedSuggestion: 13, ui: session.Locale);
        var row = layout.SuggestionRows.Last();
        Assert.Equal("ask13", row.Card.PhraseId);
        Assert.Equal(SuggestionActionKind.PlayNormal, layout.SuggestionActionAt(row.PlayBox.X + 1, row.PlayBox.Y + 1)?.Kind);
        Assert.Equal(SuggestionActionKind.PlaySlow, layout.SuggestionActionAt(row.SlowBox.X + 1, row.SlowBox.Y + 1)?.Kind);
        Assert.Null(layout.SuggestionActionAt(row.PractiseBox.X + 1, row.PractiseBox.Y + 1));
        Assert.Null(layout.SuggestionActionAt(row.FavBox.X + 1, row.FavBox.Y + 1));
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

    [Fact]
    public void SuggestionsStartFoldedAndToggleWithKeyboardModel()
    {
        var session = TestGame.NewSession();
        var model = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        var opening = session.OpenTalk("shopkeeper");
        model.Open(opening, "Pablo");

        Assert.False(model.SuggestionsExpanded);
        model.ToggleSuggestions();
        Assert.True(model.SuggestionsExpanded);
        model.MoveSuggestion(1, 2);
        Assert.Equal(1, model.SelectedSuggestionIndex);
        model.ToggleSuggestions();
        Assert.False(model.SuggestionsExpanded);
        Assert.Equal(0, model.SelectedSuggestionIndex);
    }
}
