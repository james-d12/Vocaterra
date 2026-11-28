using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World.Climate;
using Vocaterra.Game.Core.World.Generation.Procedural;

namespace Vocaterra.Game.Core.Tests.World.Generation.Procedural;

/// <summary>
/// <see cref="ColumnGroup.CopyWindowTo"/> cuts a column's window out of a group's (B53, review finding 13): a window inside the group's copies, and one that starts before the group's edge or ends past it throws, rather than copying
/// the neighbouring row's columns (the copy itself would not fail).
/// </summary>
public sealed class ColumnGroupWindowTests
{
    private const int Span = 4;

    [Fact]
    public void Given_AGroupAndWindowsInsideIt_When_TheyAreCopied_Then_TheyDoNotThrow()
    {
        var source = ProceduralTestWorld.Source(42);
        var group = source.ShapeGroup(0, 0, Span);
        var margin = source.World.Margin;
        var size = VoxelChunk.Size + (2 * margin);
        var (climate, shapes, heights, wet) = Arrays(size);

        group.CopyWindowTo(-margin, -margin, size, climate, shapes, heights, wet); // the group's first window
        group.CopyWindowTo(((Span - 1) * VoxelChunk.Size) - margin, ((Span - 1) * VoxelChunk.Size) - margin, size, climate, shapes, heights, wet); // its last
    }

    [Fact]
    public void Given_AWindowThatStartsBeforeTheGroup_When_TheWindowIsCopied_Then_ItThrows()
    {
        var source = ProceduralTestWorld.Source(42);
        var group = source.ShapeGroup(0, 0, Span);
        var margin = source.World.Margin;
        var size = VoxelChunk.Size + (2 * margin);
        var (climate, shapes, heights, wet) = Arrays(size);
        var (x, z) = (-(margin + 1), -margin);

        Assert.Throws<ArgumentOutOfRangeException>(() => group.CopyWindowTo(x, z, size, climate, shapes, heights, wet));
        Assert.Throws<ArgumentOutOfRangeException>(() => group.CopyWindowTo(-margin, -(margin + 1), size, climate, shapes, heights, wet));
        // One row down, the window's first row would copy the row before it without any exception (Array.Copy only sees the whole array).
        Assert.Throws<ArgumentOutOfRangeException>(() => group.CopyWindowTo(x, -margin + 1, size, climate, shapes, heights, wet));
    }

    [Fact]
    public void Given_AWindowThatEndsPastTheGroup_When_TheWindowIsCopied_Then_ItThrows()
    {
        var source = ProceduralTestWorld.Source(42);
        var group = source.ShapeGroup(0, 0, Span);
        var margin = source.World.Margin;
        var size = VoxelChunk.Size + (2 * margin);
        var (climate, shapes, heights, wet) = Arrays(size);
        var pastEdge = (Span * VoxelChunk.Size) - margin + 1; // the window's last column is one past the group's last

        Assert.Throws<ArgumentOutOfRangeException>(() => group.CopyWindowTo(pastEdge, -margin, size, climate, shapes, heights, wet));
        Assert.Throws<ArgumentOutOfRangeException>(() => group.CopyWindowTo(-margin, pastEdge, size, climate, shapes, heights, wet));
    }

    private static (ClimateSample[], ColumnShape[], int[], int[]) Arrays(int size) => (new ClimateSample[size * size], new ColumnShape[size * size], new int[size * size], new int[size * size]);
}
