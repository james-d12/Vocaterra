using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.UI.Dialogue;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Game.Tests.UI.Dialogue;

public sealed class ReplyMarkTests
{
    private static GuideTurn Reply => new("hola", "greet", true, 1, [], null, [], null, "idle", [], null, null, null, "", SlotMap.Empty);

    [Theory]
    [InlineData(InputKind.Typed)]
    [InlineData(InputKind.Spoken)]
    public void DistinguishesRejectedAnswersFromAcceptedRepliesWithSlips(InputKind input)
    {
        var reply = Reply with { Input = input };
        Assert.Equal(ReplyMark.Correct, DialoguePanel.MarkFor(reply));
        Assert.Equal(ReplyMark.Incorrect, DialoguePanel.MarkFor(reply with { Communicated = false }));
        Assert.Equal(ReplyMark.None, DialoguePanel.MarkFor(reply with { OffPromptIntent = "greet", Communicated = false }));
        Assert.Equal(ReplyMark.Incorrect, DialoguePanel.MarkFor(reply with { Naming = NameCheck.Wrong }));
        Assert.Equal(ReplyMark.Partial, DialoguePanel.MarkFor(reply with
        {
            Line = "quiero dos pan",
            Errors = [new GuideError("noun.number", "panes", "pan", default)],
        }));
    }

    [Fact]
    public void ATaskCanRejectAnUnderstoodSentenceEvenIfTheLessonMovesOn()
    {
        var wrongPerson = Reply with { Line = "te llamas Luna", LessonHandled = true, AnswerAccepted = false };
        Assert.True(wrongPerson.Taken);
        Assert.Equal(ReplyMark.Incorrect, DialoguePanel.MarkFor(wrongPerson));
        Assert.Equal(ReplyMark.Incorrect, DialoguePanel.MarkFor(wrongPerson with { FailForward = true }));
    }

    [Fact]
    public void UncertainOrMissingRecordingsNeverMarkTheLanguageWrong()
    {
        var voice = Reply with { Input = InputKind.Spoken, AnswerAccepted = false };
        Assert.Equal(ReplyMark.None, DialoguePanel.MarkFor(voice with { Uncertain = true }));
        Assert.Equal(ReplyMark.None, DialoguePanel.MarkFor(voice with { Line = "", Communicated = false }));
    }

    [Theory]
    [InlineData("ask_help")]
    [InlineData("ask_repeat")]
    [InlineData("ask_slower")]
    [InlineData("dont_know")]
    public void SupportRequestsAreNeutralUnlessTheyAreTheLessonAnswer(string intent)
    {
        var request = Reply with { Intent = intent };
        Assert.Equal(ReplyMark.None, DialoguePanel.MarkFor(request));
        Assert.Equal(ReplyMark.Correct, DialoguePanel.MarkFor(request with { AnswerAccepted = true }));
        Assert.Equal(ReplyMark.None, DialoguePanel.MarkFor(request with { Input = InputKind.Button }));
    }
}
