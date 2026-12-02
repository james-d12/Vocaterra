using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Speech.Download;

/// <summary>
/// G03: a player downloads the voice model while the game runs, and the turn worker loads it without a restart. The worker is given its own variable reader (no variable) and a
/// temporary default folder, so nothing here reads the process environment or the machine's models folder; the one test that needs a real Vosk model borrows it through the
/// usual <c>VOCATERRA_MODELS_DIR</c> gate and links it into the temporary folder.
/// </summary>
public sealed class SpeechReloadTests : IDisposable
{
    private readonly string _parent = Path.Combine(Path.GetTempPath(), "vocaterra-g03-reload-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_parent))
        {
            Directory.Delete(_parent, recursive: true);
        }
    }

    private string Folder => Path.Combine(_parent, "models");

    [Fact]
    public void GivenNoVoiceModelIsInstalled_WhenAReloadIsAsked_ThenTheWorkerKeepsRunningAndSaysWhereToDownloadIt()
    {
        var session = TestGame.NewSession();
        using var worker = new TurnWorker(session.Conversation, TestGame.Bundle, null, loadSpeech: true, 0, Folder, static _ => null);
        worker.Start();
        Assert.True(worker.WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));
        Assert.False(worker.CanHear);
        Assert.Equal(SpeechEngine.NoModelsFolder, worker.Load!.Problem);

        worker.ReloadSpeech();
        SettleQueue(worker, session);

        Assert.False(worker.CanHear);
        Assert.Equal(SpeechEngine.NoModelsFolder, worker.Load!.Problem);
        Assert.Equal(0, worker.Pending); // a reload is no turn: nothing to take
    }

    [Fact]
    public void GivenAWorkerThatLoadsNoSpeech_WhenAReloadIsAsked_ThenNothingHappens()
    {
        var session = TestGame.NewSession();
        using var worker = new TurnWorker(session.Conversation, TestGame.Bundle, null, loadSpeech: false, 0, Folder, static _ => null);

        worker.ReloadSpeech(); // not started: ignored
        worker.Start();
        Assert.True(worker.WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));
        worker.ReloadSpeech();
        SettleQueue(worker, session);

        Assert.False(worker.CanHear);
    }

    [ModelFact]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void GivenTheVoiceModelArrivesAfterTheWorkerLoaded_WhenAReloadIsAsked_ThenTheWorkerHearsWithoutARestart()
    {
        var real = SpeechEngine.FindModels(out var problem) ?? throw new InvalidOperationException(problem);
        var session = TestGame.NewSession();
        using var worker = new TurnWorker(session.Conversation, TestGame.Bundle, null, loadSpeech: true, 0, Folder, static _ => null);
        worker.Start();
        Assert.True(worker.WaitUntilReady((int)HangGuard.Scale(120000)), HangGuard.Hung("the worker was not ready", 120000));
        Assert.False(worker.CanHear);

        // The install: the model's folder appears in the games own models folder (a link to the real one stands in for the download).
        _ = Directory.CreateDirectory(Folder);
        Directory.CreateSymbolicLink(Path.Combine(Folder, SpeechEngine.VoskModelId), real.ModelDirectory(SpeechEngine.VoskModelId));
        worker.ReloadSpeech();

        var deadline = HangGuard.DeadlineAfter(120000);
        while (!worker.CanHear && !HangGuard.Passed(deadline))
        {
            Thread.Sleep(20);
        }

        Assert.True(worker.CanHear, HangGuard.Hung("the worker did not hear after the reload", 120000));
        Assert.Null(worker.Load!.Problem);
    }

    // A typed turn queued behind the reload comes out after it: once its outcome is there, the reload has run.
    private static void SettleQueue(TurnWorker worker, VoxelSession session)
    {
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        worker.Submit(new TurnRequest(
            1, TurnSource.Typed, "quiero agua, por favor", null, null, new GuideScene(TestGame.ViewpointOf(session)), session.StoredTime, session.Simulation.ComputeStateDigest(), null, 0, "shopkeeper"));
        Assert.True(worker.WaitForOutcomes((int)HangGuard.Scale(60000)), HangGuard.Hung("the queued turn did not finish", 60000));
        Assert.True(worker.TryTake(out _));
    }
}
