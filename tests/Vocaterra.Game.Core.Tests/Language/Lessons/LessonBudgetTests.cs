using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>The recycling check (Z05, curriculum-plan 2.2 and 3.2): each lesson the series has rewritten is held to the budget of its place.</summary>
public sealed class LessonBudgetTests(ITestOutputHelper output)
{
    /// <summary>The lessons the Z series has rewritten to the budget; each content milestone adds its lesson's id here.</summary>
    private static readonly string[] RewrittenLessons = ["first-words", "first-class", "tengo-y-necesito", "en-la-tienda", "el-pueblo", "numeros-y-pan", "gente-del-pueblo", "personas", "como-es", "ayer", "ayer-en-el-pueblo", "manana-en-el-pueblo", "el-mercado"];

    // Lesson 5 carries six new items (the brief of Z08: dónde está, la, panadería, voy a, del, pueblo); the budget of its place allows five, the rest is unchanged.
    // Lesson 7 carries six (Z10: cómo te llamas, Domingo, el, hacha, herrero, quiere): the owner's draft had eight; the sixth is the name Domingo in «Domingo quiere madera», which the third
    // person with a named subject needs (the owner allowed the sixth, 2026-12-04).
    // Lesson 10 carries eight (Z12: ayer, compré, fui, a, comí, tuve, que, ir): the five it teaches and the words they need (the owner's decision "Lesson 10's budget", 2026-12-07, MaxNewItems = 8);
    // Z14 part A gave it a twelfth step (y2-more, with no new item), the minimum of its place, so it is held to every other limit of the budget too.
    private static LessonBudget BudgetOf(LessonMeasure row) => row.Id switch
    {
        "el-pueblo" or "gente-del-pueblo" => LessonBudget.For(row.Position) with { MaxNewItems = 6 },
        "ayer" => LessonBudget.For(row.Position) with { MaxNewItems = 8 },
        _ => LessonBudget.For(row.Position),
    };

    [Fact]
    public void EveryRewrittenLessonKeepsTheBudgetOfItsPlace()
    {
        var rows = LessonMetrics.Measure(TestGame.Data.Lessons, TestGame.Phrases, TestGame.Locale.Player);
        output.WriteLine(LessonMetrics.Table(rows));
        var problems = rows
            .Where(row => RewrittenLessons.Contains(row.Id, StringComparer.Ordinal))
            .SelectMany(row => BudgetOf(row).Violations(row).Select(v => row.Id + ": " + v))
            .ToList();

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        Assert.All(RewrittenLessons, id => Assert.Contains(rows, row => row.Id == id)); // a name that is no lesson is a typo
    }

    [Fact]
    public void TheBuildColumnCountsTheBuildStepsOfALesson()
    {
        // Z02b: the build flag is in the lesson model, so the column counts the steps with build: true (and the budget's minimum applies to them).
        Assert.True(LessonMetrics.BuildFlagAvailable);
        var spanish = new Dictionary<string, string> { ["a"] = "Hola, me llamo {player}", ["b"] = "¿Qué tal?" };
        var built = Step("b1", LessonStepType.Repeat, "x", "a") with { Build = true };
        var answered = Step("b2", LessonStepType.Answer, "x", "b") with { Build = true };
        var plain = Step("p", LessonStepType.Repeat, "x", "a");
        var rows = LessonMetrics.Measure([Lesson("built", built, answered, plain), Lesson("none", plain)], id => spanish.GetValueOrDefault(id));

        Assert.Equal((2, 0), (rows[0].BuildSteps, rows[1].BuildSteps));
        Assert.Equal(0, LessonMetrics.Measure(TestGame.Data.Lessons, TestGame.Phrases, TestGame.Locale.Player).Count(row => row.BuildSteps is null));
    }

    [Fact]
    public void TheMeasureIsExactOnASmallLessonBook()
    {
        var spanish = new Dictionary<string, string>
        {
            ["a"] = "Hola, me llamo {player}",
            ["b"] = "¿Qué tal?",
            ["c"] = "Quiero pan, por favor",
            ["d"] = "Voy a comprar, tengo que ir",
        };
        var rows = LessonMetrics.Measure(
            [
                Lesson("one", Step("e", LessonStepType.Explain, "one two three four"), Step("r", LessonStepType.Repeat, "x", "a"), Step("s", LessonStepType.Answer, "x", "b"), Step("m", LessonStepType.Model, "one two")),
                Lesson("two", Step("r", LessonStepType.Repeat, "x", "c"), Step("v", LessonStepType.Review, "x", "a", "b"), Step("e", LessonStepType.Explain, "")),
                Lesson("three", Step("r", LessonStepType.Repeat, "x", "c"), Step("s", LessonStepType.Repeat, "x", "d")),
            ],
            id => spanish.GetValueOrDefault(id));

        var one = rows[0];
        Assert.Equal((4, 2, 2, 5, 3, 5, 0, 0, 4), (one.Steps, one.SpeakingSteps, one.PlayerLines, one.NewWordTypes, one.NewItems, one.WordTokens, one.ReusedTokens, one.SpineTokens, one.LongestText));
        Assert.Equal(["Hola, me llamo {player}", "¿Qué tal?"], one.Lines);

        var two = rows[1];
        Assert.Equal((3, 2, 1, 4, 3, 9, 5, 1, 1), (two.Steps, two.SpeakingSteps, two.PlayerLines, two.NewWordTypes, two.NewItems, two.WordTokens, two.ReusedTokens, two.SpineTokens, two.SpineVerbs));
        Assert.Equal(5.0 / 9, two.ReuseShare, 6);
        Assert.Equal(2.0 / 3, two.SpeakingShare, 6);

        var three = rows[2];
        Assert.Equal((6, 4, 10, 4, 3, 3), (three.NewWordTypes, three.NewItems, three.WordTokens, three.ReusedTokens, three.SpineTokens, three.SpineVerbs));
        Assert.Equal(Enumerable.Range(1, 3), rows.Select(r => r.Position));
    }

    [Fact]
    public void TheHolaLessonSaysSixLinesWithEightNewItemsAndTwelveNewWordTypesAndReusesNothing()
    {
        // Curriculum-plan 3.2 and 3.4 (Z03): «Hola» (first-words) says 6 lines (7 until Z04b cut the second «Me llamo»); its new items are hola, me llamo, bien, gracias, qué tal, otra vez, por favor and adiós (the plan's eight),
        // from 12 word types (the player's name is no word of the lesson); it is the first lesson, so nothing is reused, and one of its steps is a build step (two until Z04b).
        var first = LessonMetrics.Measure(TestGame.Data.Lessons, TestGame.Phrases, TestGame.Locale.Player).Single(row => row.Id == "first-words");

        Assert.Equal(6, first.PlayerLines);
        Assert.Equal(8, first.NewItems);
        Assert.Equal(12, first.NewWordTypes);
        Assert.Equal(0, first.ReusedTokens);
        Assert.Equal(1, first.BuildSteps);
        Assert.Equal(15, first.Steps);
        Assert.Equal(6, first.SpeakingSteps); // 6 of 15 is exactly the floor of 40%
        Assert.Empty(LessonBudget.For(1).Violations(first));
    }

    [Fact]
    public void LunasTwoClassesSayThirteenLinesEachWithinTheirBudgetAndReuseWhatLessonOneTaught()
    {
        // Z04, as Z04b left them: «¿Qué es esto?» (first-class) brings eight new items (¿qué es esto?, es, madera, agua, no sé, sí, no, quiero), reuses 34% of what the player says (bien gracias, qué tal and
        // the repeated phrase), says 13 lines in 18 steps (72%) and has six build steps; «Tengo y necesito» (tengo-y-necesito) brings eight (tengo, tienes, y, fruta, una, pero, necesito, más despacio:
        // «una» came with the fruit warm-up «Es una fruta.», which replaced a copy of lesson 2's «Es madera.»), says 13 lines in 17 steps (76%), three spine verbs and has seven build steps.
        var rows = LessonMetrics.Measure(TestGame.Data.Lessons, TestGame.Phrases, TestGame.Locale.Player);
        var second = rows.Single(row => row.Id == "first-class");
        var third = rows.Single(row => row.Id == "tengo-y-necesito");

        Assert.Equal((2, 18, 13, 13, 8, 8, 6, 1), (second.Position, second.Steps, second.SpeakingSteps, second.PlayerLines, second.NewItems, second.NewWordTypes, second.BuildSteps, second.SpineVerbs));
        Assert.InRange(second.ReuseShare, 0.30, 0.36);
        Assert.Equal((3, 17, 13, 13, 8, 9, 7, 3), (third.Position, third.Steps, third.SpeakingSteps, third.PlayerLines, third.NewItems, third.NewWordTypes, third.BuildSteps, third.SpineVerbs));
        Assert.InRange(third.ReuseShare, 0.40, 0.60);
        Assert.Empty(LessonBudget.For(2).Violations(second));
        Assert.Empty(LessonBudget.For(3).Violations(third));
    }

    [Fact]
    public void ThePabloLessonIsFourthSaysTenLinesWithFiveNewItemsAndReusesWhatTheThreeBeforeTaught()
    {
        // Z07: «En la tienda» (en-la-tienda): 16 steps, 10 of them the player's (63%; «¿Tienes agua?» is lesson 3's, asked here of Pablo, and so is one of the five spine verb tokens), five new items (mucho gusto, pan, cuánto cuesta, monedas, comprar: the question chunk counts as one, Z06b), reuse
        // above the 60% floor of lessons 4 and after (the greeting, the name, quiero, necesito, tengo, no, pero, por favor and gracias come back), five spine verb tokens of three verbs (necesito, quiero twice, tienes, tengo), five build steps.
        var rows = LessonMetrics.Measure(TestGame.Data.Lessons, TestGame.Phrases, TestGame.Locale.Player);
        var fourth = rows.Single(row => row.Id == "en-la-tienda");

        output.WriteLine(LessonMetrics.Table([fourth]));
        Assert.Equal((4, 16, 10, 10, 5, 5, 3, 5), (fourth.Position, fourth.Steps, fourth.SpeakingSteps, fourth.PlayerLines, fourth.NewItems, fourth.SpineTokens, fourth.SpineVerbs, fourth.BuildSteps));
        Assert.True(fourth.NewItems <= 5);
        Assert.True(fourth.ReuseShare >= 0.60, $"reuse {fourth.ReuseShare:P0}");
        Assert.True(fourth.SpeakingShare >= 0.40, $"speaking {fourth.SpeakingShare:P0}");
        Assert.Empty(LessonBudget.For(4).Violations(fourth));
    }

    [Fact]
    public void TheBudgetsFollowTheTableOfThePlan()
    {
        Assert.Equal(new LessonBudget(12, 16, 8, 0.40, 0, 0, 0, 45, 1), LessonBudget.For(1));
        Assert.Equal(new LessonBudget(12, 18, 8, 0.55, 0.30, 3, 0, 45, 3), LessonBudget.For(2)); // Z04: eight new items, and a reuse floor of 30% since lesson 1 leaves few words to reuse
        Assert.Equal(new LessonBudget(12, 18, 8, 0.55, 0.40, 3, 0, 45, 3), LessonBudget.For(3));
        Assert.Equal(new LessonBudget(12, 20, 5, 0.60, 0.60, 5, 3, 45, 4), LessonBudget.For(4));
        var bad = new LessonMeasure("x", 4, 10, 2, [], 2, 9, 9, 10, 1, 1, 1, 50, null);
        Assert.Equal(7, LessonBudget.For(bad.Position).Violations(bad).Count);
    }

    private static LessonDefinition Lesson(string id, params LessonStep[] steps) => new(id, "guide", id, "", false, null, steps);

    private static LessonStep Step(string id, LessonStepType type, string english, params string[] phrases) =>
        new(
            id,
            type,
            english,
            null,
            null,
            null,
            null,
            type is LessonStepType.Repeat or LessonStepType.Answer ? phrases[0] : null,
            null,
            [],
            0,
            null,
            [],
            LessonStep.DefaultAttempts,
            Candidates: type == LessonStepType.Review ? phrases.Select(p => new ReviewCandidate(p, "p", new SpeechLine("l", "guide", "t", default), "t")).ToList() : null);
}
