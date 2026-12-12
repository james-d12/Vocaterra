using Vocaterra.Game.Graphics.Blocks;

namespace Vocaterra.Game.Tests.Graphics.Blocks;

/// <summary>The diary item's icon (DY01): drawn in code, found by the key <c>diary</c>, a picture that is neither empty nor a filled square and not the book's.</summary>
public sealed class DiaryIconTests
{
    [Fact]
    public void TheDiaryHasItsOwnIcon()
    {
        Assert.Equal(BlockCell.IconDiary, BlockAtlasLayout.IconForKey("diary"));
        var diary = BlockArt.Pixels(BlockCell.IconDiary);
        var painted = Enumerable.Range(0, diary.Length / 4).Count(i => diary[(i * 4) + 3] > 0);
        Assert.InRange(painted, 60, 230);
        Assert.NotEqual(BlockArt.Pixels(BlockCell.IconBook), diary);
    }
}
