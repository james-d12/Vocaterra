using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>The set-up of the tests that need the opening's journey with Luna done (ON06): meeting her, the one handover, and her walk to the cottage.</summary>
internal static class OpeningRig
{
    /// <summary>Walks up to Luna and opens and closes the talk: she is met (the first conversation), and no lesson is started by a session without lessons.</summary>
    public static void MeetLuna(VoxelSession session)
    {
        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        _ = session.OpenTalk(NpcService.GuideAgent);
        while (session.Lessons.Engaged)
        {
            _ = session.Lessons.Skip();
        }

        session.EndTalk();
    }

    /// <summary>Lets Luna walk to her cottage with the player ahead of her at the door (a shortcut: she never waits for a player who is already there), until she is settled. Requires the handover to be done.</summary>
    public static void WalkLunaHome(VoxelSession session)
    {
        Assert.Equal(LunaJourneyStage.WalkingToVillage, session.Journey.Stage);
        var cottage = session.Scene.Point(LunaJourney.CottagePoint);
        session.Simulation.TeleportTo(new BlockPos(cottage.X, cottage.Y + 1, cottage.Z));
        for (var tick = 0; tick < 3500 && session.Journey.Stage != LunaJourneyStage.SettledAtCottage; tick++)
        {
            session.Step([]);
        }

        Assert.Equal(LunaJourneyStage.SettledAtCottage, session.Journey.Stage);
    }
}
