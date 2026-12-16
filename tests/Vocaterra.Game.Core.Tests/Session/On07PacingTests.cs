using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Physics;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.Land;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>
/// ON07: crafting introduced later with a useful recipe, "Light the fire" objective and contextual prompt on player camp rings,
/// optional river bottle filling prompt without blocking the walk, and gentler needs until the first night's sleep.
/// </summary>
public sealed class On07PacingTests
{
    private static readonly IReadOnlyList<VoxelCommand> Idle = [];

    [Fact]
    public void CraftingATorchAndLightingPlayerCampFireShowsLightTheFirePromptAndCompletesObjective()
    {
        var session = CampRig.Owner();

        // Workbench exists in the village (not at an opening camp).
        var bench = session.Scene.Point("workbench");
        var village = session.Scene.Point("village");
        Assert.True(Math.Abs(bench.X - village.X) <= 24 && Math.Abs(bench.Z - village.Z) <= 24);

        // Craft a torch from wood at the village workbench (useful recipe when setting up camp).
        session.Simulation.TeleportTo(new BlockPos(bench.X, bench.Y + 1, bench.Z + 1));
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 4));
        var torchIndex = session.Recipes.Rules.ToList().FindIndex(static r => r.Output == ItemId.Torch);
        Assert.True(torchIndex >= 0);
        session.Step([VoxelCommand.Craft(torchIndex)]);
        Assert.True(session.Simulation.Inventory.Count(ItemId.Torch) >= 1);

        // Place the player camp on the owned meadow plot.
        var camp = CampRig.Place(session);
        Assert.NotNull(session.Camp);

        // Objectives page shows "Light the fire" for my-land.fire.
        var objectiveLines = BookPages.ForPage(session, BookPage.Objectives, BookRecordings.None);
        Assert.Contains(objectiveLines, static l => l.Text.Contains("Light the fire", StringComparison.Ordinal));

        // Aim at the unlit player camp fire ring while holding the crafted torch -> contextual prompt shows "Light the fire".
        var ring = camp.Fire;
        var rim = new BlockPos(ring.X + 1, ring.Y, ring.Z);
        SelectItem(session, ItemId.Torch);
        session.Simulation.TeleportTo(new BlockPos(ring.X + 2, ring.Y, ring.Z));
        AimAt(session, rim);
        Assert.True(session.AimedAtUnlitFireRing);
        Assert.Contains("Light the fire", session.ContextualActionPrompt ?? string.Empty, StringComparison.Ordinal);

        // Actually place the torch on the rim -> lights the player camp fire and completes my-land.fire!
        session.Step([VoxelCommand.Place(ItemId.Torch, rim.X, rim.Y + 1, rim.Z)]);
        Assert.True(session.CampFireIsLit);
        var myLand = session.Objectives.Single(static o => o.Id == "my-land");
        Assert.True(myLand.Step("fire")!.Done);
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.FireLit && e.Detail == VoxelSession.CampFireName);
    }

    [Fact]
    public void RiverOffersBottleFillingPromptWhenHoldingBottleWithoutBlockingLunaWalk()
    {
        var session = TestGame.NewSession();
        var water = Stage.NearestRiver(session);
        Stage.WalkToWater(session, water);

        // Without a bottle: no bottle prompt, and walking past the river does not block the walk with Luna.
        AimAt(session, water);
        Assert.False(session.AimedAtWaterWithBottle);

        // With an empty bottle selected aimed at the river: contextual prompt offers filling the bottle.
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Bottle, 1));
        SelectItem(session, ItemId.Bottle);
        AimAt(session, water);
        Assert.True(session.AimedAtWaterWithBottle);
        Assert.Contains("Fill bottle", session.ContextualActionPrompt ?? string.Empty, StringComparison.Ordinal);

        // Bottle fills cleanly at the river.
        Assert.True(Stage.Fill(session, water) > 0);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.WaterBottle));
    }

    [Fact]
    public void NeedsDrainGentlerBeforeFirstNightSoSlowReaderReachesInnComfortably()
    {
        var day1 = TestGame.NewSession();
        var day2 = TestGame.NewSession();
        day2.Day = 2;

        Assert.True(day1.BeforeFirstNight);
        Assert.False(day2.BeforeFirstNight);

        for (var i = 0; i < 600; i++) // 10 seconds active play
        {
            day1.Step(Idle);
            day2.Step(Idle);
        }

        var drop1 = 100 - day1.Needs.Value(NeedMeter.Hunger);
        var drop2 = 100 - day2.Needs.Value(NeedMeter.Hunger);
        Assert.InRange(day1.Data.Needs.FirstNightRateFactor, 0.01, 0.99);
        Assert.Equal(drop2 * day1.Data.Needs.FirstNightRateFactor, drop1, 6);

        // Even 10 full minutes of active play on Day 1 leaves a slow reader comfortably alive and above critical thresholds.
        for (var i = 0; i < 36000; i++)
        {
            day1.Step(Idle);
        }

        Assert.Equal(0, day1.DeathCount);
        Assert.True(day1.Needs.Value(NeedMeter.Hunger) > 50, $"expected comfortable Day 1 hunger, got {day1.Needs.Value(NeedMeter.Hunger)}");
        Assert.True(day1.Needs.Value(NeedMeter.Thirst) > 40, $"expected comfortable Day 1 thirst, got {day1.Needs.Value(NeedMeter.Thirst)}");
        Assert.True(day1.Needs.Value(NeedMeter.Sleep) > 75, $"expected comfortable Day 1 sleep, got {day1.Needs.Value(NeedMeter.Sleep)}");
    }

    private static void SelectItem(VoxelSession session, ItemId item)
    {
        for (var i = 0; i < session.Simulation.Inventory.Slots.Count; i++)
        {
            if (session.Simulation.Inventory.Slots[i].Item == item)
            {
                session.Step([VoxelCommand.SelectSlot(i)]);
                return;
            }
        }
    }

    private static void AimAt(VoxelSession session, BlockPos target)
    {
        var eyeX = session.Simulation.Player.CenterX / (double)VoxelPhysics.UnitsPerBlock;
        var eyeY = (session.Simulation.Player.FeetY / (double)VoxelPhysics.UnitsPerBlock) + 1.6;
        var eyeZ = session.Simulation.Player.CenterZ / (double)VoxelPhysics.UnitsPerBlock;
        var dx = (target.X + 0.5) - eyeX;
        var dy = (target.Y + 0.5) - eyeY;
        var dz = (target.Z + 0.5) - eyeZ;
        var horiz = Math.Sqrt((dx * dx) + (dz * dz));
        var yawRad = Math.Atan2(dx, -dz);
        if (yawRad < 0)
        {
            yawRad += Math.Tau;
        }

        var pitchRad = Math.Atan2(dy, horiz);
        var yaw = (int)Math.Round(yawRad * Angles.StepsPerTurn / Math.Tau) % Angles.StepsPerTurn;
        var pitch = (int)Math.Round(pitchRad * Angles.StepsPerTurn / Math.Tau);
        session.Step([VoxelCommand.Look(yaw, pitch)]);
    }
}
