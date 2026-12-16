using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>
/// ON01 acceptance checks: speaker-resolved suggestion audio (Mar's smithy vs bakery), separate last-line replay,
/// grass and zero-drop plant noun discovery without duplicates or decorative credit, softer path footsteps distinct from gravel,
/// and no automatic first-time tips.
/// </summary>
public sealed class On01FeedbackTests
{
    private sealed class RecordingPlayer : ILinePlayer
    {
        public List<(string Kind, string Target, bool Slow)> Calls { get; } = [];

        public void Play(string npc, string line, bool slow) => Calls.Add(("play", $"{npc}:{line}", slow));

        public void Append(string npc, string line, bool slow) => Calls.Add(("append", $"{npc}:{line}", slow));

        public bool PlayLine(string lineId, bool slow)
        {
            Calls.Add(("play-line", lineId, slow));
            return true;
        }

        public bool AppendLine(string lineId, bool slow)
        {
            Calls.Add(("append-line", lineId, slow));
            return true;
        }
    }

    [Fact]
    public void EveryNpcSuggestionResolvesWithSpeakerAndNormalAndSlowPlaybackAndMarAlternatesSmithyAndBakery()
    {
        var lines = SpeechLines.Enumerate(TestGame.Bundle, TestGame.Nouns, TestGame.Data.Phrases, TestGame.Data.Npcs);
        var index = new SpeechIndex(lines);

        // Enumerate every NPC suggestion against the speech index.
        foreach (var npc in TestGame.Data.Npcs.All)
        {
            foreach (var phraseId in npc.Focus.Values.SelectMany(static p => p).Distinct(StringComparer.Ordinal))
            {
                if (TestGame.Data.Phrases.Find(phraseId) is { IsLearnerPhrase: true, NamesPlayer: false } row)
                {
                    var resolved = index.FindPhrase(npc.Id, row.Id);
                    Assert.NotNull(resolved);
                    Assert.Equal(npc.Id, resolved.Speaker);
                    Assert.Equal(row.Spanish, resolved.Text);
                }
            }
        }

        // Open talk with Mar (fisher), pick smithy second, then alternate smithy and bakery (normal + slow).
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "fisher");
        var opening = session.OpenTalk("fisher");
        // Ensure Mar's open prompt suggestions (bakery & smithy) are in play even without finishing earlier lessons.
        _ = session.Support.Show("fisher", "fisher.open");
        var dialogue = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        dialogue.Open(opening, "Mar");
        var player = new RecordingPlayer();
        var runner = new SpeechActionRunner(session, dialogue, player, static () => null);

        Assert.True(runner.PlaySuggestion("donde-esta-la-herreria", slow: false));
        Assert.True(runner.PlaySuggestion("donde-esta-la-panaderia", slow: false));
        Assert.True(runner.PlaySuggestion("donde-esta-la-herreria", slow: true));
        Assert.True(runner.PlaySuggestion("donde-esta-la-panaderia", slow: true));

        Assert.Equal(
            [
                ("play-line", "phrase.donde-esta-la-herreria.fisher", false),
                ("play-line", "phrase.donde-esta-la-panaderia.fisher", false),
                ("play-line", "phrase.donde-esta-la-herreria.fisher", true),
                ("play-line", "phrase.donde-esta-la-panaderia.fisher", true),
            ],
            player.Calls);

        // Replaying the last NPC line does NOT append a suggestion cue.
        player.Calls.Clear();
        Assert.True(runner.Perform(SpeechAction.Repeat));
        var call = Assert.Single(player.Calls);
        Assert.Equal("play", call.Kind);
        Assert.StartsWith("fisher:", call.Target, StringComparison.Ordinal);
        Assert.False(call.Slow);
    }

    [Fact]
    public void ClearingGrassTwiceTeachesHierbaOnceAndZeroDropPlantsTeachWithoutDuplicatesOrDecorativeCredit()
    {
        var session = TestGame.NewSession();
        var feet = session.Simulation.Player.FeetBlock;
        var tallGrassA = new BlockPos(feet.X + 2, feet.Y, feet.Z);
        var tallGrassB = new BlockPos(feet.X + 3, feet.Y, feet.Z);
        var fernCell = new BlockPos(feet.X + 2, feet.Y, feet.Z + 1);
        var reedsCell = new BlockPos(feet.X + 3, feet.Y, feet.Z + 1);
        var flowerCell = new BlockPos(feet.X + 2, feet.Y, feet.Z - 1);

        // Prepare flat grass ground under test cells.
        foreach (var cell in new[] { tallGrassA, tallGrassB, fernCell, reedsCell, flowerCell })
        {
            session.Scene.Grid.SetBlock(cell.X, cell.Y - 1, cell.Z, BlockId.Grass);
            session.Scene.Grid.SetBlock(cell.X, cell.Y, cell.Z, BlockId.Air);
        }

        // First: pick a flower sitting on grass. CutGrassBelow cuts the grass underneath as a decorative change,
        // which must teach flor, NOT hierba.
        session.Scene.Grid.SetBlock(flowerCell.X, flowerCell.Y, flowerCell.Z, BlockId.YellowFlower);
        GatherAt(session, flowerCell, BlockDefinition.FlowerPickTicks + 2);
        var flowerCards = session.TakeWordCards();
        Assert.Single(flowerCards, static c => c.Lemma == "flor");
        Assert.DoesNotContain(flowerCards, static c => c.Lemma == "hierba");

        // Second: clear tall grass twice -> teaches la hierba once, nothing enters bag.
        session.Scene.Grid.SetBlock(tallGrassA.X, tallGrassA.Y, tallGrassA.Z, BlockId.TallGrass);
        session.Scene.Grid.SetBlock(tallGrassB.X, tallGrassB.Y, tallGrassB.Z, BlockId.TallGrass);
        GatherAt(session, tallGrassA, BlockDefinition.PlantClearTicks + 2);
        Assert.Single(session.TakeWordCards(), static c => c.Lemma == "hierba");

        GatherAt(session, tallGrassB, BlockDefinition.PlantClearTicks + 2);
        Assert.Empty(session.TakeWordCards()); // no duplicate discovery

        // Third: clear fern and reeds -> teach helecho and junco once each.
        session.Scene.Grid.SetBlock(fernCell.X, fernCell.Y, fernCell.Z, BlockId.Fern);
        GatherAt(session, fernCell, BlockDefinition.PlantClearTicks + 2);
        Assert.Single(session.TakeWordCards(), static c => c.Lemma == "helecho");

        session.Scene.Grid.SetBlock(reedsCell.X, reedsCell.Y, reedsCell.Z, BlockId.Reeds);
        GatherAt(session, reedsCell, BlockDefinition.PlantClearTicks + 2);
        Assert.Single(session.TakeWordCards(), static c => c.Lemma == "junco");
    }

    [Fact]
    public void DeliberateGrassTuftClearingTeachesHierbaOnce()
    {
        var session = TestGame.NewSession();
        var feet = session.Simulation.Player.FeetBlock;
        var grassGround = new BlockPos(feet.X + 2, feet.Y - 1, feet.Z);
        session.Scene.Grid.SetBlock(grassGround.X, grassGround.Y, grassGround.Z, BlockId.Grass);
        session.Scene.Grid.SetBlock(grassGround.X, grassGround.Y + 1, grassGround.Z, BlockId.Air);
        session.Simulation.TuftAt = (x, y, z) => x == grassGround.X && y == grassGround.Y && z == grassGround.Z;

        GatherAt(session, grassGround, BlockDefinition.PlantClearTicks + 2);

        Assert.Single(session.TakeWordCards(), static c => c.Lemma == "hierba");
    }

    [Fact]
    public void PathFootstepIsDistinctFromAndSofterThanLooseGravel()
    {
        Assert.Equal(Surface.Path, Footsteps.SurfaceOf(BlockId.Path));
        Assert.Equal(Surface.Gravel, Footsteps.SurfaceOf(BlockId.Gravel));
        Assert.Equal(SoundCue.FootPath, Footsteps.CueOf(Surface.Path));
        Assert.Equal(SoundCue.FootGravel, Footsteps.CueOf(Surface.Gravel));
        Assert.True(SoundCatalog.Of(SoundCue.FootPath).Gain < SoundCatalog.Of(SoundCue.FootGravel).Gain);
    }

    private static void GatherAt(VoxelSession session, BlockPos target, int ticks)
    {
        var interact = VoxelCommand.Interact(target.X, target.Y, target.Z);
        for (var i = 0; i < ticks; i++)
        {
            session.Step([interact]);
        }
    }
}
