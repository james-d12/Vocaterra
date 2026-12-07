using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Z07c: the lesson step judges the person of every finite verb itself (core M105 flagged a second-person verb beside a first-person clause as <c>conj.person</c>; M107 removes that
/// error, because «les cargo un bailarín y nos archivas unas penas» is correct Spanish). The outcome is the same with the core's flag and without it.
/// </summary>
public sealed class PersonRuleTests(ITestOutputHelper output)
{
    private static VoxelSession Free()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        return session;
    }

    private static LessonStep Step(string lessonId, string stepId) => TestGame.Data.Lessons.Find(lessonId)!.Steps.Single(s => s.Id == stepId);

    // The turn as the core reads the line today, and the same turn with no conj.person (as after core M107).
    private static (GuideTurn Read, GuideTurn Bare) Turns(VoxelSession session, string said, string? prompt = null, string npc = "guide")
    {
        var turn = prompt is null
            ? session.Say(said)
            : session.Conversation.Say(npc, said, new GuideScene(TestGame.ViewpointOf(session), PromptOverride: prompt), session.StoredTime, session.Simulation.ComputeStateDigest()); // read at the step's own prompt, applied to nothing
        return (turn, turn with { Errors = [.. turn.Errors.Where(static e => e.Tag != "conj.person")] });
    }

    [Theory]
    [InlineData("en-la-tienda", "s3-buy", "quieres comprar pan, pero no tengo monedas", "2sg")]
    [InlineData("en-la-tienda", "s3-buy", "quiero comprar pan, pero no tienes monedas", "2sg")]
    [InlineData("en-la-tienda", "s3-buy", "quiero comprar pan pero no tienes monedas", "2sg")]
    [InlineData("el-pueblo", "r2-seek", "necesitas monedas, pero no tengo", "2sg")]
    [InlineData("el-pueblo", "r2-seek", "necesito monedas, pero no tienes", "2sg")]
    [InlineData("en-la-tienda", "s3-buy", "quiero comprar pan, pero no tiene monedas", "3sg")]
    public void AVerbOfAnotherPersonIsAPersonMissWithOrWithoutTheCoresFlag(string lessonId, string stepId, string said, string expectedSaid)
    {
        var session = Free();
        var (read, bare) = Turns(session, said);
        var step = Step(lessonId, stepId);

        Assert.Equal(expectedSaid, session.Lessons.WrongPerson(step, read, "1sg"));
        Assert.Equal(expectedSaid, session.Lessons.WrongPerson(step, bare, "1sg"));
    }

    [Theory]
    [InlineData("en-la-tienda", "s3-buy", "quiero comprar pan, pero no tengo monedas")]
    [InlineData("en-la-tienda", "s3-buy", "quiero comprar pan pero no tengo monedas")]
    [InlineData("el-pueblo", "r2-seek", "necesito monedas, pero no tengo")]
    public void TheCorrectLineHasNoPersonMiss(string lessonId, string stepId, string said)
    {
        var session = Free();
        var (read, bare) = Turns(session, said);
        var step = Step(lessonId, stepId);

        Assert.Null(session.Lessons.WrongPerson(step, read, "1sg"));
        Assert.Null(session.Lessons.WrongPerson(step, bare, "1sg"));
    }

    [Theory]
    [InlineData("quiero comprar pan, ¿tienes monedas?")] // a verb in a clause the player ended with a question mark is not judged
    [InlineData("quiero comprar pan ¿tienes monedas?")] // ¿ starts the question even with no preceding comma
    [InlineData("¿tienes monedas? quiero comprar pan")]
    [InlineData("quiero comprar pan, pero ¿tienes monedas?")]
    [InlineData("¿tienes dos monedas? quiero comprar pan")] // question clause survives number-word normalization
    [InlineData("¿vas al río? quiero comprar pan")] // question clause survives al/del contraction expansion
    public void AVerbInAClauseTheLineEndsWithAQuestionMarkIsNotJudged(string said)
    {
        var session = Free();
        var (read, bare) = Turns(session, said);
        var step = Step("en-la-tienda", "s3-buy");

        Assert.Null(session.Lessons.WrongPerson(step, read, "1sg"));
        Assert.Null(session.Lessons.WrongPerson(step, bare, "1sg"));
    }

    [Fact]
    public void StatementFollowedByInvertedQuestionMarksOnlyTheQuestionTokens()
    {
        var session = Free();
        var (read, _) = Turns(session, "quiero comprar pan ¿tienes monedas?");
        var words = read.Words!;

        Assert.False(words.Single(static w => w.Text == "quiero").InQuestion);
        Assert.True(words.Single(static w => w.Text == "tienes").InQuestion);
        Assert.True(words.Single(static w => w.Text == "monedas").InQuestion);
    }

    [Fact]
    public void ASpokenLineHasNoQuestionMarksSoItsVerbIsJudged()
    {
        var session = Free();
        var (read, bare) = Turns(session, "quiero comprar pan pero tienes monedas");
        var step = Step("en-la-tienda", "s3-buy");

        Assert.Equal("2sg", session.Lessons.WrongPerson(step, read, "1sg"));
        Assert.Equal("2sg", session.Lessons.WrongPerson(step, bare, "1sg"));
    }

    [Theory]
    [InlineData("yo quieres comprar pan")] // a subject pronoun the core flags stays the core's slip, not the step's retry
    [InlineData("yo quieres comprar pan, pero no tengo monedas")]
    public void AWrongPersonBesideASubjectPronounStaysTheCoresSlip(string said)
    {
        var session = Free();
        var turn = session.Say(said);

        Assert.Contains(turn.Errors, static e => e.Tag == "conj.person");
        Assert.Null(session.Lessons.WrongPerson(Step("en-la-tienda", "s3-buy"), turn, "1sg"));
    }

    // Every shipped 1sg step: its own phrase and every variant pass the person rule (with the core's reading and with no conj.person).
    [Fact]
    public void EveryShippedStepsOwnPhraseAndVariantsPassItsPersonRule()
    {
        var session = Free();
        var checkedLines = 0;
        foreach (var lesson in TestGame.Data.Lessons.Lessons)
        {
            foreach (var step in lesson.Steps.Where(static s => s.Person == "1sg" && s.Phrase is not null))
            {
                foreach (var text in session.Phrases.Find(step.Phrase!)!.Texts)
                {
                    var (read, bare) = Turns(session, text, step.Prompt, step.Npc ?? lesson.Npc ?? "guide");
                    Assert.True(session.Lessons.WrongPerson(step, read, step.Person!) is null, $"{lesson.Id}/{step.Id} «{text}» read: {session.Lessons.WrongPerson(step, read, step.Person!)} {string.Join(",", read.Words!.Select(w => $"{w.Text}/{w.Pos}/{w.Person}{w.Number}"))} {string.Join(",", read.Errors.Select(e => e.Tag))}");
                    Assert.True(session.Lessons.WrongPerson(step, bare, step.Person!) is null, $"{lesson.Id}/{step.Id} «{text}» bare");
                    checkedLines++;
                }
            }
        }

        output.WriteLine($"{checkedLines} lines");
        Assert.True(checkedLines > 50);
    }
}
