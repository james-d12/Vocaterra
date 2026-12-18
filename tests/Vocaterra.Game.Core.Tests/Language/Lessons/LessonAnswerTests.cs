using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

public sealed class LessonAnswerTests
{
    [Theory]
    [InlineData("first-class", "q2-name-wood", "Es agua.")]
    [InlineData("first-class", "q2-name-water", "Es madera.")]
    [InlineData("first-class", "q5-want-water", "Quiero madera.")]
    [InlineData("first-class", "q5-want-wood", "Quiero agua.")]
    [InlineData("first-class", "q6-what", "Quiero pan, por favor.")]
    [InlineData("tengo-y-necesito", "t0-what", "Es agua.")]
    [InlineData("tengo-y-necesito", "t0-want", "Quiero agua, por favor.")]
    [InlineData("tengo-y-necesito", "t1-have-wood", "Tengo agua.")]
    [InlineData("tengo-y-necesito", "t1-no-water", "No tengo madera.")]
    [InlineData("tengo-y-necesito", "t3-need", "Necesito pan.")]
    [InlineData("tengo-y-necesito", "t3-have-wood", "Tengo agua.")]
    [InlineData("tengo-y-necesito", "t4-ask", "¿Tienes madera?")]
    [InlineData("una-botella", "water", "Quiero pan, por favor.")]
    [InlineData("en-la-tienda", "s2-ask", "¿Tienes madera?")]
    [InlineData("en-la-tienda", "s2-need", "Necesito agua.")]
    [InlineData("en-la-tienda", "s2-water", "Quiero pan, por favor.")]
    [InlineData("un-pan", "bread", "Quiero agua, por favor.")]
    [InlineData("numeros-y-pan", "b2-want", "Quiero agua, por favor.")]
    [InlineData("numeros-y-pan", "b4-two", "Quiero dos manzanas.")]
    [InlineData("tengo-y-necesito", "t2-chain-1", "Tengo madera.")]
    [InlineData("tengo-y-necesito", "t2-chain-1", "Tengo fruta.")]
    [InlineData("tengo-y-necesito", "t2-chain-2", "Tengo fruta, pero no tengo agua.")]
    [InlineData("tengo-y-necesito", "t2-chain-2", "Tengo madera, pero no tengo fruta.")]
    [InlineData("tengo-y-necesito", "t3-build", "Necesito monedas, pero no tengo.")]
    [InlineData("el-pueblo", "r3-buy", "Sí, quiero comprar agua.")]
    [InlineData("el-pueblo", "r6-where", "¿Dónde está la tienda?")]
    [InlineData("el-pueblo", "r10-plan", "Voy a comprar agua.")]
    [InlineData("vendo-madera", "sell", "Vendo fruta.")]
    [InlineData("numeros-y-pan", "b6-help", "Sí, puedo buscar fruta.")]
    [InlineData("numeros-y-pan", "b8-plan", "Voy a buscar agua.")]
    [InlineData("numeros-y-pan", "b13-next", "Voy a comprar agua.")]
    [InlineData("como-es", "c3-want", "Quiero pan, por favor.")]
    [InlineData("como-es", "c4-plan", "Voy a buscar madera.")]
    [InlineData("gente-del-pueblo", "g3-what", "Domingo quiere agua.")]
    [InlineData("gente-del-pueblo", "g5-want", "Quiero pan, por favor.")]
    [InlineData("gente-del-pueblo", "g5-plan", "Voy a buscar agua.")]
    [InlineData("personas", "p1-have", "Tenemos agua.")]
    [InlineData("personas", "p2-need", "Necesitamos agua.")]
    [InlineData("personas", "p2-must", "Tengo que comprar madera.")]
    [InlineData("personas", "p4-hay", "¿Hay agua?")]
    [InlineData("ayer", "y2-bought", "Ayer compré agua.")]
    [InlineData("ayer", "y2-more", "Compré pan.")]
    [InlineData("ayer", "y4-day", "Ayer fui a la panadería y compré agua.")]
    [InlineData("ayer-en-el-pueblo", "a1-luz", "Hizo madera.")]
    [InlineData("ayer-en-el-pueblo", "a3-ate", "Comieron fruta.")]
    [InlineData("ayer-en-el-pueblo", "a4-bought", "Domingo compró pan.")]
    [InlineData("manana-en-el-pueblo", "m1-buy", "Mañana compraré agua.")]
    [InlineData("manana-en-el-pueblo", "m2-wood", "Buscaré agua.")]
    [InlineData("manana-en-el-pueblo", "m3-make", "Haré madera.")]
    [InlineData("en-la-panaderia", "k1-answer", "Voy a hacer madera.")]
    [InlineData("en-la-panaderia", "k4-report", "Hice madera.")]
    [InlineData("el-mercado", "k1-loaves", "Tienes quince manzanas.")]
    [InlineData("el-mercado", "k1-more", "Tienes veinte manzanas.")]
    [InlineData("el-mercado", "k2-help", "Sí, puedo buscar fruta.")]
    public void SayingTheWrongItemIsNotCreditForTheRequestedOne(string id, string stepId, string wrong)
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find(id)!;
        var index = lesson.Steps.ToList().FindIndex(s => s.Id == stepId);
        var step = lesson.Steps[index];
        SessionSkip.ToLesson(session, id, index);
        _ = session.OpenTalk(lesson.NpcOf(step));
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current?.Id);
        Assert.DoesNotContain(session.Events.OfType<PhraseUse>(), u => u.PhraseId == step.Phrase && u.Correct);
        Assert.NotNull(session.Lessons.View?.Hint);

        _ = session.Say(LessonDriver.LineFor(session, step));
        Assert.Contains((stepId, StepOutcome.Done), session.Lessons.OutcomesOf(id));
    }

    [Fact]
    public void ResumingLunasClassUsesItsOwnPromptEvenWhenAnotherPhraseIsDue()
    {
        using var session = TengoNecesitoLessonTests.AtStep("t1-have-wood");
        session.EndTalk();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("Quiero agua, por favor.");
        session.EndTalk();
        session.SkipTime(11 * 60);
        Stage.TeleportToNpc(session, "guide");
        Assert.NotEmpty(session.Deck.Due());
        _ = session.OpenTalk("guide");
        Assert.Null(session.PhraseReview);
        // Also cover a review already on screen when a lesson is requested.
        _ = session.BeginTalk();
        Assert.NotNull(session.PhraseReview);
        Assert.True(session.Lessons.Start("tengo-y-necesito"));
        Assert.Null(session.PhraseReview);
        var turn = session.Say("Sí, tengo madera.");
        Assert.Equal("tengo-y-necesito.have", turn.Prompt);
        Assert.Equal("t1-no-water", session.Lessons.Current?.Id);
    }

    [Theory]
    [InlineData("Estoy bien, ¿y tú?")]
    [InlineData("Bien, gracias, ¿y tú?")]
    public void PabloAcceptsAGreetingWithAQuestionInReturn(string reply)
    {
        using var session = EnLaTiendaLessonTests.AtStep("s1-how");
        _ = session.Say("¿Y tú?");
        Assert.Equal("s1-how", session.Lessons.Current?.Id);
        _ = session.Say(reply);
        Assert.Equal("s1-name", session.Lessons.Current?.Id);
        Assert.Contains(("s1-how", StepOutcome.Done), session.Lessons.OutcomesOf("en-la-tienda"));
    }
}
