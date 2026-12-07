using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// The spine verb a step expects (Z06b, G3: <c>lemma</c> and <c>lemmaRetry</c>) and the other triggers that complete a <c>do</c> step (<c>alsoOn</c>). The lessons are built
/// here, not in <c>content/game-v1</c>; the lines are read at <c>lesson-plan</c>, where «quiero», «puedo» and «voy a» followed by an infinitive all read <c>state_action</c>.
/// </summary>
public sealed class LemmaAndAlsoOnStepTests
{
    private const string LemmaRetry = "Use the verb poder: Puedo comprar pan.";

    private const string Retry = "Retry line.";

    private static string Lesson(string? lemma) => $$"""
        { "schemaVersion": 1, "lessons": [ { "id": "spine", "npc": "guide", "level": "a1", "title": "Spine", "english": "Spine.", "autoStart": false, "steps": [
          { "id": "say", "type": "repeat", "phrase": "voy-a-comprar-pan", "prompt": "lesson-plan-there", "attempts": 3, "english": "Say it.", "retry": "{{Retry}}"{{(lemma is null ? string.Empty : $", \"lemma\": \"{lemma}\"")}} },
          { "id": "end", "type": "explain", "english": "Done." } ] } ] }
        """;

    private static VoxelSession Session(string lesson, string? lemmaRetry = LemmaRetry)
    {
        var data = TestGame.Data;
        var (file, strings) = LocaleFixture.SplitLessons(lesson);
        if (lemmaRetry is not null)
        {
            strings[LessonBook.StepId("spine", "say", "lemmaRetry")] = lemmaRetry;
        }

        var book = LessonBook.Parse(file, data.Phrases, data.Speech, TestGame.Bundle.Prompts, TestGame.Locale.With(strings), data.Npcs.Ids);
        var session = new VoxelSession(data, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped, book);
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        Assert.True(session.Lessons.Start("spine"));
        return session;
    }

    private static bool Credited(VoxelSession session) => session.Lessons.Current is { Id: "end" };

    [Theory]
    [InlineData("poder", "puedo comprar pan", true)]
    [InlineData("poder", "voy a comprar pan", false)]
    [InlineData("poder", "quiero comprar pan", false)]
    [InlineData("ir", "voy a comprar pan", true)]
    [InlineData("ir", "puedo comprar pan", false)]
    [InlineData("querer", "quiero comprar pan", true)]
    [InlineData("querer", "voy a comprar pan", false)]
    [InlineData("querer", "puedo comprar pan", false)]
    public void AStepWithALemmaCreditsOnlyThatSpineVerb(string lemma, string said, bool credited)
    {
        var session = Session(Lesson(lemma));

        var turn = session.Say(said);

        Assert.Equal("state_action", turn.Intent);
        Assert.Equal(credited, Credited(session));
    }

    [Fact]
    public void AWrongVerbShowsTheLemmaRetryOrTheOrdinaryRetry()
    {
        var session = Session(Lesson("poder"));
        _ = session.Say("voy a comprar pan");
        Assert.Equal(LemmaRetry, session.Lessons.View!.Hint);

        var plain = Session(Lesson("poder"), lemmaRetry: null);
        _ = plain.Say("voy a comprar pan");
        Assert.Equal(Retry, plain.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("puedo comprar pan")]
    [InlineData("voy a comprar pan")]
    [InlineData("quiero comprar pan")]
    public void AStepWithoutALemmaIsUnchanged(string said)
    {
        var session = Session(Lesson(null));

        _ = session.Say(said);

        Assert.True(Credited(session), said);
    }

    [Fact]
    public void ALemmaGoesWithASpeakingStepOnly()
    {
        var bad = """
            { "schemaVersion": 1, "lessons": [ { "id": "spine", "npc": "guide", "level": "a1", "title": "Spine", "english": "Spine.", "autoStart": false, "steps": [
              { "id": "say", "type": "explain", "english": "Say it.", "lemma": "poder" } ] } ] }
            """;

        var error = Assert.Throws<InvalidDataException>(() => TestGame.Lessons(bad));
        Assert.Contains("lemma", error.Message, StringComparison.Ordinal);
    }

    // ---- alsoOn

    private static string Walk(bool alsoOn) => $$"""
        { "schemaVersion": 1, "lessons": [ { "id": "walk", "npc": "villager", "level": "a1", "title": "A walk", "english": "Walk.", "autoStart": true, "steps": [
          { "id": "go", "type": "do", "trigger": { "event": "beacon_reached", "detail": "stall" }{{(alsoOn ? ", \"alsoOn\": [ { \"event\": \"talk_closed\", \"npc\": \"villager\" } ]" : string.Empty)}}, "english": "Walk.", "hud": "Walk" },
          { "id": "end", "type": "explain", "english": "Done." } ] } ] }
        """;

    [Fact]
    public void ADoStepIsAlsoDoneByAnAlsoOnTrigger()
    {
        var session = TestGame.NewSession(lessons: TestGame.Lessons(Walk(alsoOn: true)));
        Stage.TeleportToNpc(session, "villager");
        _ = session.OpenTalkForClass("villager");
        Assert.Equal("go", session.Lessons.Current!.Id);

        session.EndTalk();

        Assert.Equal("end", session.Lessons.Current!.Id);
    }

    [Fact]
    public void WithoutAlsoOnOnlyTheTriggerCompletesTheStep()
    {
        var session = TestGame.NewSession(lessons: TestGame.Lessons(Walk(alsoOn: false)));
        Stage.TeleportToNpc(session, "villager");
        _ = session.OpenTalkForClass("villager");

        session.EndTalk();

        Assert.Equal("go", session.Lessons.Current!.Id);
    }

    [Fact]
    public void AnAlsoOnTriggerNamesARealEventAndNpc()
    {
        var event_ = Walk(alsoOn: true).Replace("\"talk_closed\"", "\"no_such_event\"", StringComparison.Ordinal);
        Assert.Throws<InvalidDataException>(() => TestGame.Lessons(event_));

        var npc = Walk(alsoOn: true).Replace("\"npc\": \"villager\" }", "\"npc\": \"nobody\" }", StringComparison.Ordinal);
        Assert.Throws<InvalidDataException>(() => TestGame.Lessons(npc));
    }

    // ---- The three question chunks (Z06b)

    [Fact]
    public void TheQuestionFormulasEachCountAsOneNewItem()
    {
        var spanish = new Dictionary<string, string> { ["a"] = "¿Cuánto cuesta?", ["b"] = "¿Dónde está?", ["c"] = "¿Cómo te llamas?" };
        var lesson = new LessonDefinition("q", "guide", "q", "", false, null, [.. new[] { "a", "b", "c" }.Select(id => new LessonStep(id, LessonStepType.Repeat, "x", null, null, null, null, id, null, [], -1, null, [], 2))]);

        var row = Assert.Single(LessonMetrics.Measure([lesson], id => spanish.GetValueOrDefault(id)));

        Assert.Equal(3, row.NewItems);
        Assert.Equal(7, row.NewWordTypes);
    }
}
