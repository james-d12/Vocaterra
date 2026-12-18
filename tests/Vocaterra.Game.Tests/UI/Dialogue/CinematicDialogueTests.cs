using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.UI.Dialogue;

namespace Vocaterra.Game.Tests.UI.Dialogue;

public sealed class CinematicDialogueTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 40)]
    [InlineData(8, 80)]
    public void HistoryThumbTracksTheVisibleEntries(int first, int offset)
    {
        Assert.Equal((offset, 20), DialoguePanel.HistoryThumb(100, first, 2, 10));
        Assert.Equal((0, 12), DialoguePanel.HistoryThumb(100, 0, 1, 100));
    }

    [Fact]
    public void CleanVoiceMatchesNeedOneLineButDifferentWordsStillAllowComparison()
    {
        var locale = RouteScene.Shipped.Locale;
        var voice = new HeardLine("si quiero agua", "Sí, quiero agua.", null);
        Assert.Equal("You: Sí, quiero agua.", DialoguePanel.VoiceFeedback(voice, ReplyMark.Correct, locale));
        Assert.Equal(voice.Text(locale), DialoguePanel.VoiceFeedback(voice, ReplyMark.None, locale));
        var different = voice with { Heard = "quiero agua" };
        Assert.Equal(different.Text(locale), DialoguePanel.VoiceFeedback(different, ReplyMark.Correct, locale));
    }

    [Fact]
    public void HelpOffersCompletePhrasesWithoutRepeatingTheNpcOrRevealingListenOnlyCards()
    {
        SupportCard[] cards =
        [
            new("water", "Quiero agua.", "", [], null),
            new("bread", "Quiero pan.", "", [], null),
            new("price", "¿Cuánto cuesta?", "", [], null) { ListenOnly = true },
        ];
        PanelRow[] exchange = [new(0, new DialogueLine(DialogueSpeaker.Guide, "Puedes decir «quiero agua»."))];
        var hints = DialoguePanel.PhraseHints("Puedes decir", cards, exchange, 60, s => s.Length);
        Assert.Equal("«Quiero pan.»", Assert.Single(hints));
        Assert.Empty(DialoguePanel.PhraseHints("Puedes decir", cards, exchange, 8, s => s.Length));
        Assert.Equal(2, DialoguePanel.PhraseHints("Puedes decir", cards, [], 30, s => s.Length).Count);
    }

    [Fact]
    public void EnglishDefaultsOnAndCanBeSwitchedOff()
    {
        var settings = PlayerSettings.Resolve(null);
        Assert.True(settings.EnglishTranslations);
        settings.Set(SettingId.EnglishTranslations, 0);
        var restored = PlayerSettings.Resolve(SettingsFile.Parse(SettingsFile.Serialize(settings.ToSave())));
        Assert.False(restored.EnglishTranslations);
        restored.Set(SettingId.EnglishTranslations, 1);
        Assert.True(restored.EnglishTranslations);
        Assert.False(restored.ToSave().EnglishTranslationsOff);
    }

    [Fact]
    public void HighlightOnlyTheRepliesInOffersAndLessons()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var offer = session.Locale.Ui("orderOfferAsk");
        Assert.Equal(["“Sí”", "“No, gracias”"], DialoguePanel.ReplyRanges(offer).Select(r => offer[r]));
        var lesson = "Say “Adiós” or “Hasta luego”. Both mean “goodbye”.";
        var accepted = session.Phrases.Find("adios")!.Texts;
        Assert.Equal(["“Adiós”", "“Hasta luego”"], DialoguePanel.ReplyRanges(lesson, accepted).Select(r => lesson[r]));
        Assert.Empty(DialoguePanel.ReplyRanges("Say “unfinished"));
    }

    [Fact]
    public void RecallEmphasisesTheMeaningUntilHelpSuppliesTheSpanish()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var step = session.Lessons.Book.Find("first-class")!.Steps.Single(s => s.Id == "q5-no-thanks");
        var target = session.Phrases.Find(step.Phrase!)!;
        var cue = DialoguePanel.ReplyRows([step.English], target);
        Assert.Equal("no, thank you", step.English[Assert.Single(cue[0])]);
        var hint = step.Help!;
        Assert.Equal("No, gracias", hint[Assert.Single(DialoguePanel.ReplyRows([hint], target)[0])]);
        Assert.Empty(DialoguePanel.ReplyRows(["No more fruit."], target)[0]);
    }

    [Fact]
    public void ASpokenHelpPromptReplacesTheOriginalCueWhileGenericRetryKeepsIt()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var hello = session.Lessons.Book.Find("first-words")!.Steps.Single(s => s.Id == "h3-say-hello");
        var view = new LessonView("first-words", "Hola", 3, 15, hello.Type, "Say it", hello.English,
            null, null, hello.Help, [], -1, false, true, false, [])
        { AnswerHint = true };
        InlineLessonInput Layout(LessonView step) =>
            DialoguePanel.BuildInlineLesson(session.Locale, step, null, 900, s => s.Length)!;
        var help = Layout(view);
        Assert.Empty(help.InstructionRows);
        Assert.Equal(hello.Help, Assert.Single(help.HintRows));
        Assert.Empty(Layout(view with { Hint = hello.Retry }).InstructionRows);
        Assert.Equal(hello.English, Assert.Single(Layout(view with { Hint = session.Locale.Ui("retry") }).InstructionRows));
        Assert.Equal(hello.English, Assert.Single(Layout(view with { AnswerHint = false }).InstructionRows));
    }

    [Fact]
    public void WrappedRepliesKeepTheEmphasisOnBothLinesAndLeaveExplanationsPlain()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        string[] lines = ["Say “Adiós” or “Hasta", "luego”. Both mean “goodbye”."];
        var replies = DialoguePanel.ReplyRows(lines, session.Phrases.Find("adios"));
        Assert.Equal(["“Adiós”", "“Hasta"], replies[0].Select(r => lines[0][r]));
        Assert.Equal("luego”", lines[1][Assert.Single(replies[1])]);
        string[] offer = ["Try «Sí» or “No,", "gracias”."];
        var choices = DialoguePanel.ReplyRows(offer);
        Assert.Equal(["«Sí»", "“No,"], choices[0].Select(r => offer[0][r]));
        Assert.Equal("gracias”", offer[1][Assert.Single(choices[1])]);
    }

    [Fact]
    public void SubtitlesKeepSentencesTogetherWhenThereIsRoom()
    {
        Assert.Equal(["¿Me ayudas?", "Te pago cuatro monedas."],
            DialoguePanel.WrapSubtitle("¿Me ayudas? Te pago cuatro monedas.", 25, s => s.Length));
    }

    [Fact]
    public void ClassOffersShowTheSameHighlightedAnswersAsQuestOffersWithoutAStartButton()
    {
        var locale = TestGame.NewSession().Locale;
        var offer = new LessonOffer("test", "Greetings", "A short offer.", false);
        var lesson = DialoguePanel.BuildInlineLesson(locale, null, offer, 32, text => text.Length);
        Assert.Equal(offer.English, Assert.Single(lesson!.InstructionRows));
        var prompt = string.Join(" ", lesson.HintRows);
        Assert.Equal(locale.Ui("orderOfferAsk"), prompt);
        Assert.Equal(["“Sí”", "“No, gracias”"], DialoguePanel.ReplyRanges(prompt).Select(r => prompt[r]));
        Assert.Empty(lesson.Buttons);
    }

    [Theory]
    [InlineData(720, 5)]
    [InlineData(400, 4)]
    public void HistoryHasABoundedReadingArea(int height, int limit)
    {
        Assert.Equal(limit, DialogueLayout.HistoryRows(height));
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(853, 480)]
    [InlineData(533, 400)]
    public void ShortLessonsLeaveRoomForTheSpeakerAndKeepWorkingHitTargets(int width, int height)
    {
        var lesson = new InlineLessonInput(["Say goodbye."], [], [(LessonAction.Skip, "[K] Skip")]);
        var buttons = SpeechButtons.For(RouteScene.Shipped.Words.Buttons);
        var layout = new DialogueLayout(width, height, t => t.Length * 7, [], buttons, false,
            lesson: lesson);
        Assert.True(layout.Panel.Y >= height * 0.36);
        foreach (var (action, box) in layout.Buttons)
        {
            Assert.Equal(action, layout.ActionAt(box.X + 1, box.Y + 1));
            Assert.True(box.Right <= layout.Panel.Right);
        }

        var skip = Assert.Single(layout.LessonButtons).Box;
        Assert.Equal(LessonAction.Skip, layout.LessonActionAt(skip.X + 1, skip.Y + 1));
        Assert.True(skip.Bottom <= layout.Buttons[0].Box.Y);
    }
}
