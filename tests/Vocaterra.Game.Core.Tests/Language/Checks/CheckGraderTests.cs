using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Core.Determinism;

namespace Vocaterra.Game.Core.Tests.Language.Checks;

/// <summary>The production answers of a check, graded by the core at the row's prompt (S11): correct, incorrect, "no sé" and typed.</summary>
public sealed class CheckGraderTests
{
    private static readonly StoredTimestamp Now = new(GuideSession.DefaultStartedAt);

    private static CheckGrader Grader => new(TestGame.Bundle, TestGame.Seed);

    private static CheckGrader GraderWithPhrases => new(TestGame.Bundle, TestGame.Seed, TestGame.Data.Phrases); // the session's: the answer's negation is the phrase's (Z10b)

    private static CheckItem Item(string id) => RouteScene.DataOf(TestGame.Bundle).Checks.Single(i => i.Id == id);

    [Theory]
    [InlineData("say.no-tengo-cuatro-monedas", "No tengo cuatro monedas.", true)]
    [InlineData("say.no-tengo-cuatro-monedas", "Tengo cuatro monedas.", false)]
    [InlineData("say.no-tengo-agua", "Tengo agua.", false)]
    [InlineData("say.si-tengo-madera", "No tengo madera.", false)]
    [InlineData("say.si-tengo-madera", "Sí, tengo madera.", true)]
    [InlineData("say.si-quiero-agua", "No quiero agua.", false)]
    [InlineData("say.si-puedo-buscar-madera", "Sí, puedo buscar madera.", true)]
    [InlineData("say.si-puedo-buscar-madera", "Voy a buscar madera.", false)]
    [InlineData("say.voy-a-buscar-madera", "Voy a buscar madera.", true)]
    [InlineData("say.voy-a-buscar-madera", "Sí, puedo buscar madera.", false)]
    [InlineData("say.necesito-agua", "Quiero agua.", false)]
    [InlineData("say.quiero-pan-por-favor", "Necesito pan.", false)]
    public void ACheckToldApartByItsNegationOrVerbGradesTheRightAnswerCorrectAndTheOtherWrong(string id, string said, bool correct)
    {
        // Z10b: the intent alone could not tell «tengo» from «no tengo» or «puedo» from «voy a»: the answer has the negation of the phrase's own reading and, where the item names one, its verb's lemma.
        var grade = GraderWithPhrases.GradeTyped(Item(id), said, InputKind.Typed, Now, "hash");

        Assert.True(grade.Communicated, said);
        Assert.Equal(correct, grade.Correct);
    }

    [Fact]
    public void EveryProductionCheckGradesItsOwnPhraseCorrectAndNoItemOfALessonStepWithoutItsFormGradesTheWrongNegation()
    {
        // The rule must never fail the phrase it is the answer of (a wrong lemma on an item, a negation read otherwise), over the whole bank.
        var failed = new List<string>();
        foreach (var item in RouteScene.DataOf(TestGame.Bundle).Checks.Where(static i => i.Kind == CheckItemKind.Production))
        {
            var phrase = TestGame.Data.Phrases.Find(item.Phrase)!;
            var grade = GraderWithPhrases.GradeTyped(item, phrase.Spanish.Replace("{player}", "Mateo", StringComparison.Ordinal), InputKind.Typed, Now, "hash");
            var plain = Grader.GradeTyped(item, phrase.Spanish.Replace("{player}", "Mateo", StringComparison.Ordinal), InputKind.Typed, Now, "hash");
            if (grade.Correct != plain.Correct)
            {
                failed.Add($"{item.Id}: {plain.Correct} by intent, {grade.Correct} by form");
            }
        }

        Assert.Empty(failed);
    }

    [Fact]
    public void ACorrectTypedAnswerIsCorrectAtTheRowsPrompt()
    {
        var grade = Grader.GradeTyped(Item("say.pedir-agua"), "Quiero agua, por favor.", InputKind.Typed, Now, "hash");

        Assert.True(grade.Correct);
        Assert.True(grade.Communicated);
        Assert.Equal("request_item", grade.Intent);
        Assert.Equal(InputKind.Typed, grade.Input);
        Assert.False(grade.DontKnow);
        Assert.Null(grade.Confidence);
        Assert.Equal("stall-need", grade.Entry.Utterance!.Record.PromptId);
        Assert.Equal("Quiero agua, por favor.", grade.Transcript);
    }

    [Fact]
    public void AnAnswerOfAnotherIntentIsNotCorrect()
    {
        var grade = Grader.GradeTyped(Item("say.pedir-agua"), "¿Dónde está el río?", InputKind.Typed, Now, "hash");

        Assert.False(grade.Correct);
        Assert.NotEqual("request_item", grade.Intent);
    }

    [Fact]
    public void NoSeIsRecordedAsDontKnowAndIsNotAFailure()
    {
        var grade = Grader.GradeTyped(Item("say.pedir-agua"), "no sé", InputKind.Button, Now, "hash");

        Assert.True(grade.DontKnow);
        Assert.Equal("dont_know", grade.Intent);
        Assert.False(grade.Correct);
        Assert.Equal(InputKind.Button, grade.Input);
    }

    [Fact]
    public void ConfirmAndDenyAtTheStallAreCorrectWhenTyped()
    {
        Assert.True(Grader.GradeTyped(Item("say.si"), "Sí.", InputKind.Typed, Now, "hash").Correct); // Z04: the first class's «Sí.» (the stall's «Sí, por favor.» item left the bank)
        Assert.True(Grader.GradeTyped(Item("say.no-gracias"), "No, gracias.", InputKind.Typed, Now, "hash").Correct);
    }

    [Fact]
    public void AskingForTheRiverIsCorrectAtTheVillagersPrompt()
    {
        var grade = Grader.GradeTyped(Item("say.donde-esta-el-rio"), "¿Dónde está el río?", InputKind.Typed, Now, "hash");

        Assert.True(grade.Correct);
        Assert.Equal("ask_directions", grade.Intent);
        Assert.Equal("villager-open", grade.Entry.Utterance!.Record.PromptId);
    }

    [Fact]
    public void ErrorsAreRecordedAndTheRuleIsCommunicatedWithTheRowsIntent()
    {
        // The learner error the sheet lists for pedir-agua (conj.person): recorded, and the rule is the intent, not the error count.
        var grade = Grader.GradeTyped(Item("say.pedir-agua"), "yo quieres agua, por favor", InputKind.Typed, Now, "hash");

        Assert.Contains("conj.person", grade.ErrorTags);
        Assert.Equal(grade.Communicated && grade.Intent == "request_item", grade.Correct);
    }

    [Fact]
    public void TheRuleIsCommunicatedAndTheRowsIntentOnly()
    {
        Assert.True(CheckGrader.IsCorrect(communicated: true, intent: "request_item", expected: "request_item"));
        Assert.False(CheckGrader.IsCorrect(communicated: false, intent: "request_item", expected: "request_item"));
        Assert.False(CheckGrader.IsCorrect(communicated: true, intent: "dont_know", expected: "dont_know"));
        Assert.False(CheckGrader.IsCorrect(communicated: true, intent: "greet", expected: "request_item"));
    }

    [Fact]
    public void AComprehensionItemIsNotGradedByTheCore()
    {
        var comprehension = Item("hear.pedir-agua");

        Assert.Throws<ArgumentException>(() => Grader.GradeTyped(comprehension, "x", InputKind.Typed, Now, "hash"));
    }

    [Fact]
    public void TheThrowawayContextHasNoLearnerEvidenceAndNoHostFacts()
    {
        var grade = Grader.GradeTyped(Item("say.pedir-agua"), "Quiero agua, por favor.", InputKind.Typed, Now, "hash");
        var context = grade.Entry.Utterance!.Context;

        Assert.Empty(context.Learner.Skills);
        Assert.Equal("hash", context.HostStateHash);
        Assert.Equal(TestGame.Seed, context.WorldSeed);
    }
}
