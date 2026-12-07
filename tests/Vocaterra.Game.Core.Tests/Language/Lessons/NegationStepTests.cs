using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// The negation of a step's phrase (Z02c): a repeat step credits a line only when the core reads it with the phrase's own negation, as well as its intent. The
/// phrases «No tengo agua.», «Tengo agua.» and «Tengo madera, pero no tengo agua.» are built here (not in <c>content/game-v1</c>); «No.», «No sé.» and «no quiero»
/// are the shipped phrases, whose intents answer a question with a particle, so they are not compared. Free talk credits the same match: «Tengo agua» is not a use of
/// «No tengo agua».
/// </summary>
public sealed class NegationStepTests
{
    private const string NegationRetry = "Say the negation: No tengo agua.";

    private const string Retry = "Retry line.";

    // The phrases the tests add to the shipped sheet: the learner says them at tengo-y-necesito.have, where the core reads state_have.
    private static readonly (string Id, string Spanish)[] Extra =
    [
        ("tengo-agua", "Tengo agua."),
        ("madera-pero-no-agua", "Tengo madera, pero no tengo agua."),
    ];

    private static string Lesson(string phrase, string prompt = "tengo-y-necesito.have") => $$"""
        { "schemaVersion": 1, "lessons": [ { "id": "neg", "npc": "guide", "level": "a1", "title": "Negation", "english": "Negation.", "autoStart": false, "steps": [
          { "id": "say", "type": "repeat", "phrase": "{{phrase}}", "prompt": "{{prompt}}", "attempts": 3, "english": "Say it.", "retry": "{{Retry}}" },
          { "id": "end", "type": "explain", "english": "Done." } ] } ] }
        """;

    // The session at the lesson's first step, with the extra phrases in the sheet, and the step's negationRetry line in the locale when it is given.
    private static VoxelSession Session(string lesson, string? negationRetry = NegationRetry)
    {
        var strings = new Dictionary<string, string>(StringComparer.Ordinal);
        var root = JsonNode.Parse(GameData.HostText(TestGame.Bundle, GameFiles.Phrases))!;
        var rows = root["phrases"]!.AsArray();
        foreach (var (id, spanish) in Extra)
        {
            rows.Add(JsonNode.Parse($$"""{ "id": "{{id}}", "says": "says", "spanish": "{{spanish}}", "intent": "state_have", "prompt": "tengo-y-necesito.have", "variants": [], "audioLineIds": [] }"""));
            strings[LocaleIdOf(id, "meaning")] = spanish;
            strings[LocaleIdOf(id, "card")] = spanish + " = I have";
        }

        var locale = TestGame.Locale.With(strings);
        var sheet = PhraseSheet.Parse(root.ToJsonString(), locale);
        var data = TestGame.Data.WithLocale(locale).WithPhrases(sheet);
        var (file, lessonStrings) = LocaleFixture.SplitLessons(lesson);
        if (negationRetry is not null)
        {
            lessonStrings[LessonBook.StepId("neg", "say", "negationRetry")] = negationRetry;
        }

        var book = LessonBook.Parse(file, sheet, data.Speech, TestGame.Bundle.Prompts, locale.With(lessonStrings), data.Npcs.Ids);
        var session = new VoxelSession(data, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped, book);
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        Assert.True(session.Lessons.Start("neg"));
        return session;
    }

    private static string LocaleIdOf(string id, string field) => "phrase." + id + "." + field;

    // The step has been said right: the lesson moved to its explain step.
    private static bool Credited(VoxelSession session) => session.Lessons.Current is { Id: "end" };

    // ---- The phrase «No tengo agua.»

    [Theory]
    [InlineData("no tengo agua")]
    [InlineData("no no tengo agua")] // the first «no» is the answer, the second negates «tengo»
    [InlineData("No, no tengo agua.")] // typed: the comma makes the first «no» an answer
    public void ANegatedPhraseIsCreditedByItsNegatedLines(string said)
    {
        var session = Session(Lesson("no-tengo-agua"));

        var turn = session.Say(said);

        Assert.True(turn.Negated, said);
        Assert.True(Credited(session), said);
    }

    [Fact]
    public void AnAffirmativeLineMissesANegatedPhraseWithItsNegationRetry()
    {
        var session = Session(Lesson("no-tengo-agua"));

        var turn = session.Say("tengo agua");

        Assert.Equal("state_have", turn.Intent); // the same intent: only the negation differs
        Assert.False(turn.Negated);
        Assert.False(Credited(session));
        Assert.Equal("say", session.Lessons.Current!.Id);
        Assert.Equal(NegationRetry, session.Lessons.View!.Hint);
    }

    [Fact]
    public void WithoutANegationRetryTheMissShowsTheOrdinaryRetry()
    {
        var session = Session(Lesson("no-tengo-agua"), negationRetry: null);

        _ = session.Say("tengo agua");

        Assert.Equal(Retry, session.Lessons.View!.Hint);
    }

    // ---- The phrase «Tengo agua.»

    [Fact]
    public void ANegatedLineMissesAnAffirmativePhrase()
    {
        var session = Session(Lesson("tengo-agua"));

        _ = session.Say("no tengo agua");

        Assert.False(Credited(session));
        Assert.Equal("say", session.Lessons.Current!.Id);
    }

    [Theory]
    [InlineData("tengo agua")]
    [InlineData("No, tengo agua.")] // typed: the comma makes «no» an answer, so the line is affirmative
    public void AnAffirmativeLineCreditsAnAffirmativePhrase(string said)
    {
        var session = Session(Lesson("tengo-agua"));

        _ = session.Say(said);

        Assert.True(Credited(session), said);
    }

    // ---- The phrase «Tengo madera, pero no tengo agua.» (two clauses)

    [Fact]
    public void TheSecondClauseNegatedLineCreditsTheTwoClausePhrase()
    {
        var session = Session(Lesson("madera-pero-no-agua"));

        _ = session.Say("tengo madera pero no tengo agua");

        Assert.True(Credited(session));
    }

    [Theory]
    [InlineData("tengo madera y tengo agua")] // two clauses, none negated: the list differs
    [InlineData("no tengo madera pero tengo agua")] // the first clause negated: the list is [true, false]
    public void AListOfClauseNegationsThatDiffersMissesTheTwoClausePhrase(string said)
    {
        var session = Session(Lesson("madera-pero-no-agua"));

        _ = session.Say(said);

        Assert.False(Credited(session), said);
        Assert.Equal("say", session.Lessons.Current!.Id);
        Assert.Equal(NegationRetry, session.Lessons.View!.Hint);
    }

    // ---- The yes and no step: «No.» and «no quiero» answer no

    [Theory]
    [InlineData("no")]
    [InlineData("no quiero")] // an answer particle followed by a want: a «no» whatever its negation
    public void ANoStepCreditsNoAndNoQuiero(string said)
    {
        var session = Session(Lesson("no", prompt: "first-class.yesno"));

        _ = session.Say(said);

        Assert.True(Credited(session), said);
    }

    // ---- «No sé.» is not compared

    [Fact]
    public void ANoSeStepCreditsNoSe()
    {
        var session = Session(Lesson("no-se", prompt: "mayor.open"));

        _ = session.Say("no sé");

        Assert.True(Credited(session));
    }

    // ---- The phrase's own reading, and the free talk match

    [Fact]
    public void APhraseWithNoIntentIsNotCompared()
    {
        // «No, está cerca. La montaña está lejos.» (esta-cerca, shipped at fisher.lesson_far) has no intent, so the core's reading of it is not compared: any line agrees.
        // «No tengo agua.» is compared at its own prompt, where the affirmative line differs.
        var session = Session(Lesson("no-tengo-agua"));
        var turn = session.Say("tengo agua");

        Assert.True(session.Lessons.NegationAgrees(turn, "esta-cerca", "fisher.lesson_far"));
        Assert.False(session.Lessons.NegationAgrees(turn, "no-tengo-agua", "tengo-y-necesito.have"));
    }

    [Fact]
    public void FreeTalkTengoAguaIsNotAUseOfNoTengoAgua()
    {
        // The lesson teaches «No tengo agua.» and is begun: free talk credits its phrase, the same way the step does.
        var session = Session(Lesson("no-tengo-agua"));
        _ = session.Say("no tengo agua");
        Assert.True(Credited(session));

        _ = session.Say("no tengo agua"); // the control: the free talk line that is the phrase is a use of it
        var afterControl = Uses(session, "no-tengo-agua");
        Assert.True(afterControl > 1, "free talk did not credit the phrase said in full");

        _ = session.Say("tengo agua");

        Assert.Equal(afterControl, Uses(session, "no-tengo-agua"));
    }

    private static int Uses(VoxelSession session, string phrase) =>
        session.Events.OfType<PhraseUse>().Count(use => string.Equals(use.PhraseId, phrase, StringComparison.Ordinal));
}
