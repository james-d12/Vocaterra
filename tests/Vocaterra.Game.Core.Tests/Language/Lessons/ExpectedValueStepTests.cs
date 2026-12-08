using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// What a step (and a check item) asks of an answer beyond its intent (Z16): a slot value (<c>slot</c>: <c>qty=15</c>) or a word (<c>word</c>: the lemma <c>barato</c>), so that «Tienes veinte panes»
/// does not answer the step that asks for fifteen and «Es caro» does not answer «Es barato». The wrong value is a miss with the step's <c>valueRetry</c>, not a use of the phrase; the right answer
/// passes with and without «Sí,»; the validator holds a step to what its own phrase has.
/// </summary>
public sealed class ExpectedValueStepTests
{
    private static IEnumerable<PhraseUse> Uses(VoxelSession session, string phrase) =>
        session.Events.OfType<PhraseUse>().Where(e => e.PhraseId == phrase);

    // ---- Lesson 13, the four main steps and the sale

    [Theory]
    [InlineData("k1-loaves", "tienes veinte panes", "fifteen", "wrong value: said 20, expected qty=15")]
    [InlineData("k1-loaves", "sí, tienes veinte panes", "fifteen", "wrong value: said 20, expected qty=15")]
    [InlineData("k1-more", "tienes quince panes", "twenty", "wrong value: said 15, expected qty=20")]
    [InlineData("k4-cheap", "es caro", "cheap", "wrong word: without barato")]
    [InlineData("k4-cheap", "sí, es muy caro", "cheap", "wrong word: without barato")]
    [InlineData("k5-dear", "es barato", "expensive", "wrong word: without caro")]
    [InlineData("k5-dear", "sí, es barato", "expensive", "wrong word: without caro")]
    [InlineData("k3-sell", "quiero vender pan", "madera", "wrong value: said pan, expected item=madera")]
    [InlineData("k3-sell", "hola, quiero vender pan", "madera", "wrong value: said pan, expected item=madera")]
    public void TheRightIntentWithTheOtherValueIsAMissWithTheStepsValueRetry(string stepId, string said, string hint, string reason)
    {
        var session = MarketLessonTests.AtStep(stepId);
        var phrase = session.Lessons.Current!.Phrase!;
        var attempts = session.Lessons.Attempts;
        var uses = Uses(session, phrase).Count();

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // a miss: the step stays
        Assert.Equal(attempts + 1, session.Lessons.Attempts);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal); // the step's own valueRetry
        Assert.Equal(session.Lessons.Current.ValueRetry, session.Lessons.View.Hint);
        Assert.Contains(session.Events.OfType<LessonEvent>(), e => e.Kind == LessonEventKind.Retry && e.StepId == stepId && e.Detail!.StartsWith(reason, StringComparison.Ordinal));
        Assert.Equal(uses, Uses(session, phrase).Count()); // not a use of the phrase
    }

    [Theory]
    [InlineData("k1-loaves", "tienes quince panes")]
    [InlineData("k1-loaves", "sí, tienes quince panes")]
    [InlineData("k1-more", "tienes veinte panes")]
    [InlineData("k1-more", "sí, tienes veinte panes")]
    [InlineData("k4-cheap", "es barato")]
    [InlineData("k4-cheap", "sí, es barato")]
    [InlineData("k4-cheap", "es muy barato")]
    [InlineData("k4-cheap", "la manzana es barata")]
    [InlineData("k5-dear", "es caro")]
    [InlineData("k5-dear", "sí, es caro")]
    [InlineData("k5-dear", "el abrigo es caro")]
    [InlineData("k3-sell", "quiero vender madera")]
    [InlineData("k3-sell", "hola, quiero vender madera")]
    public void TheRightValueStillPassesWithAndWithoutSi(string stepId, string said)
    {
        var session = MarketLessonTests.AtStep(stepId);

        _ = session.Say(said);

        Assert.NotEqual(stepId, session.Lessons.Current?.Id);
        Assert.DoesNotContain(session.Events.OfType<LessonEvent>(), static e => e.Kind == LessonEventKind.Retry);
    }

    [Theory]
    [InlineData("no es caro")]
    [InlineData("no, no es caro")]
    public void ANegatedPriceAtTheDearStepIsNotCredited(string said)
    {
        var session = MarketLessonTests.AtStep("k5-dear");

        _ = session.Say(said);

        Assert.Equal("k5-dear", session.Lessons.Current!.Id); // M113 reads «no es caro» as describe with Negated: still a miss
    }

    [Fact]
    public void TheMissIsNotAUseOfThePhraseAndTheRightAnswerIs()
    {
        var session = MarketLessonTests.AtStep("k4-cheap");

        _ = session.Say("es caro");
        Assert.Empty(Uses(session, "es-barato"));

        _ = session.Say("es barato");
        Assert.Single(Uses(session, "es-barato"));
    }

    // ---- The lessons before it that teach a value

    [Theory]
    [InlineData("b4-two", "quiero tres panes, por favor")]
    [InlineData("b4-two", "quiero un pan")]
    public void ANumberSaidAtTheNumbersStepsIsAMiss(string stepId, string said)
    {
        var session = NumerosYPanLessonTests.AtStep(stepId);

        _ = session.Say(said);

        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Equal(session.Lessons.Current.ValueRetry, session.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("a1-mar", "fue al río")]
    [InlineData("a1-mar", "mar fue al río")]
    [InlineData("a2-went", "fuimos al río")]
    public void APlaceThatIsNotTheBakeryAtLessonElevensStepsIsAMiss(string stepId, string said)
    {
        var session = YesterdayLessonTests.AtStep(stepId);

        _ = session.Say(said);

        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Equal(session.Lessons.Current.ValueRetry, session.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("a1-mar", "fue a la panadería")]
    [InlineData("a1-mar", "mar fue a la panadería")]
    [InlineData("a2-went", "fuimos a la panadería")]
    public void TheBakeryAtLessonElevensStepsStillPasses(string stepId, string said)
    {
        var session = YesterdayLessonTests.AtStep(stepId);

        _ = session.Say(said);

        Assert.NotEqual(stepId, session.Lessons.Current?.Id);
    }

    [Fact]
    public void IWillGoToTheRiverAtLessonTwelvesGoStepIsAMiss()
    {
        var session = TomorrowLessonTests.AtStep("m2-go");

        _ = session.Say("iré al río");
        Assert.Equal("m2-go", session.Lessons.Current!.Id);

        _ = session.Say("iré a la panadería");
        Assert.NotEqual("m2-go", session.Lessons.Current?.Id);
    }

    // ---- The check bank

    [Theory]
    [InlineData("say.es-barato", "Es barato.", true)]
    [InlineData("say.es-barato", "Sí, es barato.", true)]
    [InlineData("say.es-barato", "Es caro.", false)]
    [InlineData("say.es-caro", "Es caro.", true)]
    [InlineData("say.es-caro", "Sí, es caro.", true)]
    [InlineData("say.es-caro", "Es barato.", false)]
    [InlineData("say.quiero-dos-panes", "Quiero dos panes.", true)]
    [InlineData("say.quiero-dos-panes", "Quiero tres panes.", false)]
    [InlineData("say.quiero-vender-madera", "Quiero vender pan.", false)]
    [InlineData("say.fue-a-la-panaderia", "Fue al río.", false)]
    [InlineData("say.fue-a-la-panaderia", "Fue a la panadería.", true)]
    public void ACheckGradesTheValueItsItemNames(string id, string said, bool correct)
    {
        var item = TestGame.Data.Checks.Single(i => i.Id == id);
        var grader = new Vocaterra.Game.Core.Language.Checks.CheckGrader(TestGame.Bundle, TestGame.Seed, TestGame.Data.Phrases);

        var grade = grader.GradeTyped(item, said, Vocaterra.Game.Core.Language.Words.InputKind.Typed, new(GuideSession.DefaultStartedAt), "hash");

        Assert.True(grade.Communicated, said);
        Assert.Equal(correct, grade.Correct);
    }

    // ---- The step's declaration

    private const string Lesson = """
        { "schemaVersion": 1, "lessons": [ { "id": "t", "npc": "guide", "level": "a2", "title": "T", "english": "E", "steps": [
          { "id": "a", "type": "repeat", "phrase": "tienes-quince-panes", "prompt": "el-mercado.loaves", "english": "E"__EXTRA__ } ] } ] }
        """;

    [Theory]
    [InlineData(", \"slot\": \"qty=15\"", "qty=15", null)]
    [InlineData(", \"word\": \"barato\"", null, "barato")]
    public void AStepMayDeclareASlotValueOrAWord(string extra, string? slot, string? word)
    {
        var step = Assert.Single(Assert.Single(TestGame.Lessons(Lesson.Replace("__EXTRA__", extra, StringComparison.Ordinal)).Lessons).Steps);

        Assert.Equal((slot, word), (step.Slot, step.Word));
    }

    [Theory]
    [InlineData(", \"slot\": \"qty\"")]
    [InlineData(", \"slot\": \"=15\"")]
    public void ASlotIsNameEqualsValue(string extra) =>
        Assert.Contains("slot", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson.Replace("__EXTRA__", extra, StringComparison.Ordinal))).Message, StringComparison.Ordinal);

    [Fact]
    public void ASlotOrAWordGoesWithASpeakingStepOnly()
    {
        const string Explain = """
            { "schemaVersion": 1, "lessons": [ { "id": "t", "npc": "guide", "level": "a2", "title": "T", "english": "E", "steps": [
              { "id": "a", "type": "explain", "english": "E", "word": "barato" } ] } ] }
            """;

        Assert.Contains("word", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Explain)).Message, StringComparison.Ordinal);
    }

    // ---- The validator holds a step and a check item to what its own phrase has

    [Fact]
    public void TheShippedContentDeclaresOnlyValuesItsPhrasesHave()
    {
        var steps = TestGame.Data.Lessons.Lessons.SelectMany(static l => l.Steps).Where(static s => s.Slot is not null || s.Word is not null).ToList();

        Assert.True(steps.Count >= 9, "the shipped lessons declare their values");
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
    }

    [Theory]
    [InlineData("slot", "qty=20", "expects the slot value qty=20")]
    [InlineData("slot", "item=manzana", "expects the slot value item=manzana")]
    [InlineData("word", "caro", "expects the word 'caro'")]
    public void AStepExpectingWhatItsPhraseLacksIsRejected(string field, string value, string problem)
    {
        var phrase = field == "word" ? "es-barato" : "tienes-quince-panes";
        var prompt = field == "word" ? "el-mercado.dear" : "el-mercado.loaves";
        var lesson = $$"""
            { "schemaVersion": 1, "lessons": [ { "id": "t", "npc": "guide", "level": "a2", "title": "T", "english": "E", "steps": [
              { "id": "a", "type": "repeat", "phrase": "{{phrase}}", "prompt": "{{prompt}}", "english": "E", "{{field}}": "{{value}}" } ] } ] }
            """;
        var data = TestGame.Data.WithLessons(TestGame.Lessons(lesson));

        Assert.Contains(GameDataValidator.Validate(data), p => p.Contains(problem, StringComparison.Ordinal) && p.Contains("'a'", StringComparison.Ordinal));
    }

    // ---- Vosotros is not taught (Latin American neutral, docs/game/decisions.md): no line or phrase of the bundle says it

    [Fact]
    public void NoLineOrPhraseOfTheBundleUsesAVosotrosForm()
    {
        var vosotros = new System.Text.RegularExpressions.Regex(@"\b(vosotros|vosotras|vuestr[oa]s?|vais|sois|estáis|tenéis|queréis|habéis|podéis|sabéis|\w+(?:asteis|isteis|áis))\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        var texts = TestGame.Bundle.Dialogue.Pools.Values.SelectMany(static pool => pool.Variants).Select(static v => v.Text)
            .Concat(TestGame.Data.Phrases.Rows.SelectMany(static row => row.Texts))
            .Where(text => vosotros.IsMatch(text))
            .ToList();

        Assert.Empty(texts);
    }
}
