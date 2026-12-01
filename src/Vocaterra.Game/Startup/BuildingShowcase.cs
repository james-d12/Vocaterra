using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Startup;

/// <summary>One block of the building showcase: where it stands relative to the row's west end and the floor, what it is and its state byte.</summary>
/// <param name="Group">The group the piece belongs to (<see cref="BuildingShowcase.Groups"/>).</param>
/// <param name="Dx">East of the row's start.</param>
/// <param name="Dy">Above the floor (0 stands on it).</param>
/// <param name="Dz">South of the row's line.</param>
/// <param name="Block">The block.</param>
/// <param name="State">Its state byte.</param>
public readonly record struct ShowcasePiece(string Group, int Dx, int Dy, int Dz, BlockId Block, byte State);

/// <summary>
/// The developer's building showcase (K04, <c>--showcase building</c>): every oak piece in every interesting state, in one row of groups, written through the grid before the first frame so a screenshot run can look at them
/// (nothing places the oak blocks until K06). It lays a flat grass floor, clears the air above it and puts the pieces on it. Never on by default; it writes into the running world only, and a save keeps it only when the player plays on and saves.
/// </summary>
public static class BuildingShowcase
{
    /// <summary>The name <c>--showcase</c> takes for this set.</summary>
    public const string Name = "building";

    /// <summary>The gap between two groups, in blocks.</summary>
    public const int Gap = 3;

    /// <summary>Blocks cleared above the floor.</summary>
    public const int Clearance = 8;

    /// <summary>How far south of the row the floor reaches (and north of it, <see cref="Margin"/>).</summary>
    public const int Depth = 8;

    /// <summary>The floor's margin round the row, in blocks.</summary>
    public const int Margin = 4;

    /// <summary>The group name of the pillars to stand on for a view from above.</summary>
    public const string ViewpointGroup = "viewpoints";

    /// <summary>How many blocks high each viewpoint pillar is.</summary>
    public const int PillarHeight = 5;

    /// <summary>How far south of the row the pillars stand.</summary>
    public const int ViewpointDz = 7;

    /// <summary>The groups in the order they stand, west to east, with the x each starts at (relative to the row's start) and the width it takes.</summary>
    public static IReadOnlyList<(string Name, int Dx, int Width)> Groups { get; } = BuildGroups();

    /// <summary>The whole row's width in blocks.</summary>
    public static int Width => Groups[^1].Dx + Groups[^1].Width;

    /// <summary>Every piece of the showcase.</summary>
    public static IReadOnlyList<ShowcasePiece> Pieces { get; } = BuildPieces();

    /// <summary>
    /// Writes the showcase: a floor of grass at the ground height of the row's start column, the air above it, and the pieces. Through <see cref="DeveloperEdits"/>.
    /// </summary>
    /// <param name="grid">The world.</param>
    /// <param name="groundAt">The height of the highest block of a column.</param>
    /// <param name="startX">The x of the row's west end.</param>
    /// <param name="startZ">The z of the row's line.</param>
    /// <returns>The y of the floor.</returns>
    public static int Place(VoxelGrid grid, Func<int, int, int> groundAt, int startX, int startZ)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(groundAt);
        var floor = groundAt(startX, startZ);
        for (var x = startX - Margin; x < startX + Width + Margin; x++)
        {
            for (var z = startZ - Margin; z <= startZ + Depth; z++)
            {
                for (var y = floor - 4; y < floor; y++)
                {
                    DeveloperEdits.SetBlock(grid, x, y, z, BlockId.Dirt);
                }

                DeveloperEdits.SetBlock(grid, x, floor, z, BlockId.Grass);
                for (var y = floor + 1; y <= floor + Clearance; y++)
                {
                    DeveloperEdits.SetBlock(grid, x, y, z, BlockId.Air);
                }
            }
        }

        foreach (var piece in Pieces)
        {
            DeveloperEdits.SetBlock(grid, startX + piece.Dx, floor + 1 + piece.Dy, startZ + piece.Dz, piece.Block, piece.State);
        }

        return floor;
    }

    private static List<(string Name, int Dx, int Width)> BuildGroups()
    {
        (string, int)[] widths =
        [
            ("logs", 5), ("stairs", 7), ("stairs-upside-down", 7), ("slabs", 8), ("fences", 7), ("gates", 7), ("doors", 7), ("trapdoors", 7),
        ];
        var list = new List<(string, int, int)>();
        var x = 0;
        foreach (var (name, width) in widths)
        {
            list.Add((name, x, width));
            x += width + Gap;
        }

        return list;
    }

    private static List<ShowcasePiece> BuildPieces()
    {
        var pieces = new List<ShowcasePiece>();
        int Start(string group) => Groups.First(g => g.Name == group).Dx;
        void Put(string group, int dx, int dy, int dz, BlockId id, byte state = 0) => pieces.Add(new ShowcasePiece(group, Start(group) + dx, dy, dz, id, state));

        Put("logs", 0, 0, 0, BlockId.OakLog, BlockState.Log.Pack(LogAxis.Y));
        Put("logs", 2, 0, 0, BlockId.OakLog, BlockState.Log.Pack(LogAxis.X));
        Put("logs", 4, 0, 0, BlockId.OakLog, BlockState.Log.Pack(LogAxis.Z));

        foreach (var facing in Enum.GetValues<Facing>())
        {
            Put("stairs", (int)facing * 2, 0, 0, BlockId.OakStairs, BlockState.Stairs.Pack(facing, false));
            Put("stairs-upside-down", (int)facing * 2, 0, 0, BlockId.OakStairs, BlockState.Stairs.Pack(facing, true));
        }

        Put("slabs", 0, 0, 0, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom));
        Put("slabs", 2, 0, 0, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Top));
        Put("slabs", 4, 0, 0, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Double));
        Put("slabs", 6, 0, 0, BlockId.Stone);
        Put("slabs", 7, 0, 0, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom)); // a slab beside a stone block

        // A fence line east, a corner, and a run south; a lone post.
        Put("fences", 0, 0, 0, BlockId.OakFence);
        Put("fences", 1, 0, 0, BlockId.OakFence);
        Put("fences", 2, 0, 0, BlockId.OakFence);
        Put("fences", 2, 0, 1, BlockId.OakFence);
        Put("fences", 2, 0, 2, BlockId.OakFence);
        Put("fences", 4, 0, 0, BlockId.OakFence);

        // Two gates in a fence line: one closed, one open.
        Put("gates", 0, 0, 0, BlockId.OakFence);
        Put("gates", 1, 0, 0, BlockId.OakFenceGate, BlockState.Gate.Pack(Facing.North, false));
        Put("gates", 2, 0, 0, BlockId.OakFence);
        Put("gates", 4, 0, 0, BlockId.OakFence);
        Put("gates", 5, 0, 0, BlockId.OakFenceGate, BlockState.Gate.Pack(Facing.North, true));
        Put("gates", 6, 0, 0, BlockId.OakFence);

        // Four doors facing north (the player stood south of each): closed with the hinge left and right, then open the same.
        var door = 0;
        foreach (var open in new[] { false, true })
        {
            foreach (var hingeRight in new[] { false, true })
            {
                Put("doors", door, 0, 0, BlockId.OakDoor, BlockState.Door.Pack(Facing.North, open, hingeRight, false));
                Put("doors", door, 1, 0, BlockId.OakDoor, BlockState.Door.Pack(Facing.North, open, hingeRight, true));
                door += 2;
            }
        }

        Put("trapdoors", 0, 0, 0, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, false));
        Put("trapdoors", 2, 0, 0, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, true, false));
        Put("trapdoors", 4, 0, 0, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, true));
        Put("trapdoors", 6, 0, 0, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, true, true));

        // A stone pillar south of the middle of each group (the viewpoints): a screenshot run teleports onto its top and looks down at the group from about forty degrees above.
        foreach (var (name, dx, width) in Groups)
        {
            for (var y = 0; y < PillarHeight; y++)
            {
                pieces.Add(new ShowcasePiece(ViewpointGroup, dx + (width / 2), y, ViewpointDz, BlockId.Stone, 0));
            }
        }

        return pieces;
    }
}
