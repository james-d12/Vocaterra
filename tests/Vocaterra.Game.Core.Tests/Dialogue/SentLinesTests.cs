using Vocaterra.Game.Core.Dialogue;

namespace Vocaterra.Game.Core.Tests.Dialogue;

/// <summary>The lines Up and Down bring back into the text box, as a terminal does: the last five, newest first, the half-typed text kept for the way back.</summary>
public sealed class SentLinesTests
{
    [Fact]
    public void Given_SevenLinesSent_When_UpIsPressedOverAndOver_Then_TheLastFiveComeBackNewestFirstAndThenNothing()
    {
        var sent = new SentLines();
        foreach (var line in new[] { "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete" })
        {
            sent.Add(line);
        }

        Assert.Equal(["tres", "cuatro", "cinco", "seis", "siete"], sent.Lines);
        Assert.Equal("siete", sent.Older(string.Empty));
        Assert.Equal("seis", sent.Older("siete"));
        Assert.Equal("cinco", sent.Older("seis"));
        Assert.Equal("cuatro", sent.Older("cinco"));
        Assert.Equal("tres", sent.Older("cuatro"));
        Assert.Null(sent.Older("tres")); // the oldest kept line: Up does nothing more
    }

    [Fact]
    public void Given_AHalfTypedLine_When_UpThenDownPastTheNewest_Then_TheHalfTypedLineComesBack()
    {
        var sent = new SentLines();
        sent.Add("hola");
        sent.Add("quiero pan");

        Assert.Equal("quiero pan", sent.Older("una man"));
        Assert.Equal("hola", sent.Older("quiero pan"));
        Assert.Equal("quiero pan", sent.Newer());
        Assert.Equal("una man", sent.Newer()); // past the newest: the text the player was writing
        Assert.Null(sent.Newer());
        Assert.False(sent.Walking);
    }

    [Fact]
    public void Given_TheSameLineSentTwiceOrABlankOne_When_TheyAreKept_Then_TheRepeatAndTheBlankAreNotStored()
    {
        var sent = new SentLines();
        sent.Add("hola");
        sent.Add(" hola ");
        sent.Add("   ");

        Assert.Equal(["hola"], sent.Lines);
    }

    [Fact]
    public void Given_ALineSentDuringAWalk_When_UpIsPressed_Then_TheWalkStartsAgainFromTheNewLine()
    {
        var sent = new SentLines();
        sent.Add("uno");
        sent.Add("dos");
        _ = sent.Older(string.Empty);
        _ = sent.Older("dos");

        sent.Add("tres");

        Assert.Equal("tres", sent.Older(string.Empty));
    }
}
