using Vocaterra.Authoring.Cli;

namespace Vocaterra.Authoring.Tests;

/// <summary>Each read-only command on the real bundle, checked against the outputs kept in <c>Expected/</c> (re-record with VOCATERRA_RECORD_GOLDEN=1).</summary>
public sealed class AuthoringCliTests
{
    [Fact]
    public async Task CheckSaysTheBundleHoldsTogether()
    {
        var (code, output, _) = await Support.RunAsync("check");

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Equal("ok: bundle game-v1, locale en: the files hold together\n", output);
    }

    [Fact]
    public async Task GraphPrintsMermaidByDefault()
    {
        var (code, output, _) = await Support.RunAsync("graph", "baker");

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.StartsWith("stateDiagram-v2\n    [*] --> idle\n", output, StringComparison.Ordinal);
        Support.MatchesExpected("graph-baker-mermaid", output);
    }

    [Fact]
    public async Task GraphTextListsTheTransitionsInTheOrderTheyAreTried()
    {
        var (code, output, _) = await Support.RunAsync("graph", "baker", "--format", "text");

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("state idle (initial), prompt baker.open", output, StringComparison.Ordinal);
        Support.MatchesExpected("graph-baker-text", output);
    }

    [Fact]
    public async Task GraphOfAnUnknownNpcListsTheNpcs()
    {
        var (code, output, _) = await Support.RunAsync("graph", "bakr");

        Assert.Equal(AuthoringCli.ExitProblem, code);
        Assert.Contains("there is no NPC 'bakr'", output, StringComparison.Ordinal);
        Assert.Contains("baker", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LessonPrintsTheScript()
    {
        var (code, output, _) = await Support.RunAsync("lesson", "en-la-panaderia");

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("accepted: Voy a hacer pan.", output, StringComparison.Ordinal);
        Support.MatchesExpected("lesson-en-la-panaderia", output);
    }

    [Fact]
    public async Task LessonWithNoIdListsTheLessons()
    {
        var (code, output, _) = await Support.RunAsync("lesson");

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("first-words  a1  guide", output, StringComparison.Ordinal);
        Support.MatchesExpected("lesson-list", output);
    }

    [Fact]
    public async Task RefsFindsAnIdUsedInSeveralKindsOfFile()
    {
        var (code, output, _) = await Support.RunAsync("refs", "en-la-panaderia");

        Assert.Equal(AuthoringCli.ExitOk, code);
        foreach (var area in new[] { "checks (8)", "lesson index (1)", "world (1)", "locale (" })
        {
            Assert.Contains("  " + area, output, StringComparison.Ordinal);
        }

        Assert.Contains("lesson: ", output, StringComparison.Ordinal); // its definition
        Support.MatchesExpected("refs-en-la-panaderia", output);
    }

    [Fact]
    public async Task RefsAllListsEveryUse()
    {
        var (_, limited, _) = await Support.RunAsync("refs", "en-la-panaderia");
        var (_, all, _) = await Support.RunAsync("refs", "en-la-panaderia", "--all");

        Assert.Contains("more (--all lists them)", limited, StringComparison.Ordinal);
        Assert.DoesNotContain("more (--all lists them)", all, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RefsOfAnUnknownIdListsCloseMatches()
    {
        var (code, output, _) = await Support.RunAsync("refs", "en-la-panadria");

        Assert.Equal(AuthoringCli.ExitProblem, code);
        Assert.StartsWith("en-la-panadria: not found\nclose matches:\n  en-la-panaderia  (lesson", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheIndexKnowsWhereAnNpcIsDefinedAndTheKindsOfItsDefinitions()
    {
        var workspace = Workspace.Open();
        var index = IdIndex.Build(workspace);

        var baker = index.Find("baker");

        Assert.Contains(baker.Definitions, static d => d.Kind == "agent" && d.Path == "$.agentId");
        Assert.Contains(baker.Definitions, static d => d.Kind == "npc" && d.Path == "$.id");
        Assert.Contains(baker.Uses, static g => g.Area == "scene");
        Assert.Contains(baker.Uses, static g => g.Area == "locale");
        Assert.True(index.IdCount > 1000);
    }

    [Fact]
    public async Task TalkReplaysAScriptWithAGreetingAPurchaseAndAHostEvent()
    {
        var (code, output, _) = await Support.RunAsync("talk", "baker", "--script", Support.Script("baker"));

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("verdict: greet, communicated", output, StringComparison.Ordinal);
        Assert.Contains("verdict: request_item, communicated", output, StringComparison.Ordinal);
        Assert.Contains("host event: baker.delivered", output, StringComparison.Ordinal);
        Assert.Contains("raises: baker.pay", output, StringComparison.Ordinal);
        Assert.Contains("no transition for baker.nothing", output, StringComparison.Ordinal);
        Support.MatchesExpected("talk-baker", output);
    }

    [Fact]
    public async Task TalkShowsAStateChange()
    {
        var script = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(script, "/event baker.offer_order\n/state\n");
            var (code, output, _) = await Support.RunAsync("talk", "baker", "--script", script);

            Assert.Equal(AuthoringCli.ExitOk, code);
            Assert.Contains("state: idle -> offering_order", output, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(script);
        }
    }

    [Fact]
    public async Task TheSameScriptGivesTheSameOutputTwice()
    {
        var (_, first, _) = await Support.RunAsync("talk", "farmer", "--script", Support.Script("baker"));
        var (_, second, _) = await Support.RunAsync("talk", "farmer", "--script", Support.Script("baker"));

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task ABadCommandLineIsUsageNotAProblem()
    {
        Assert.Equal(AuthoringCli.ExitUsage, (await Support.RunAsync("refs")).Code);
        Assert.Equal(AuthoringCli.ExitUsage, (await Support.RunAsync("nonsense")).Code);
        Assert.Equal(AuthoringCli.ExitUsage, (await Support.RunAsync("graph", "baker", "--format", "svg")).Code);
        Assert.Equal(AuthoringCli.ExitUsage, (await Support.RunAsync()).Code);
    }

    [Fact]
    public void AProblemLineIsSplitIntoItsFileAndMessage()
    {
        var problem = Problem.Parse("game/items.json: the item name 'x' is used twice.");

        Assert.Equal("game/items.json", problem.File);
        Assert.Equal("the item name 'x' is used twice.", problem.Message);
        Assert.Equal("(content): no file here", Problem.Parse("no file here").ToString());
    }

    [Fact]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public async Task CheckFindsAProblemInADamagedCopy()
    {
        using var copy = new TempBundle(full: true); // the light copy has no lexicon, so the validator would list problems of its own
        copy.EditJson("game/session.json", static node => node["closingPool"] = "no_such_pool");
        copy.Rehash();

        var (code, output, _) = await Support.RunAsync("check", "--content", copy.Directory, "--locale-dir", Support.RepoLocale);

        Assert.Equal(AuthoringCli.ExitProblem, code);
        Assert.Contains("no_such_pool", output, StringComparison.Ordinal);
        Assert.Matches(@"(?m)^game/\S+\.json: ", output);
        Assert.Matches(@"(?m)^\d+ problems?$", output);
    }

    [Fact]
    public async Task CheckReportsAFileThatDoesNotMatchItsManifest()
    {
        using var copy = new TempBundle();
        copy.Touch("game/session.json"); // not rehashed

        var (code, output, _) = await Support.RunAsync("check", "--content", copy.Directory, "--locale-dir", Support.RepoLocale);

        Assert.Equal(AuthoringCli.ExitProblem, code);
        Assert.Contains("game/session.json", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RefsStillWorksOnADamagedBundle()
    {
        using var copy = new TempBundle();
        copy.Touch("game/session.json");

        var (code, output, _) = await Support.RunAsync("refs", "camp", "--content", copy.Directory, "--locale-dir", Support.RepoLocale);

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("objective: game/objectives/camp.json", output, StringComparison.Ordinal);
    }

    [Fact]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public async Task CheckWatchRunsAgainOnAChangeAndLeavesOnCancel()
    {
        using var copy = new TempBundle();
        var output = new Support.SignalWriter();
        using var cancel = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var run = AuthoringCli.RunAsync(["check", "--watch", "--content", copy.Directory, "--locale-dir", Support.RepoLocale], TextReader.Null, output, TextWriter.Null, cancel.Token);

        await output.WaitForAsync("watching ").WaitAsync(TimeSpan.FromSeconds(90));
        copy.Touch("game/session.json");
        await output.WaitForAsync("== changed: game/session.json").WaitAsync(TimeSpan.FromSeconds(90));
        await output.WaitForAsync("game/session.json", 2).WaitAsync(TimeSpan.FromSeconds(90)); // the second check names the file that no longer matches its manifest
        await cancel.CancelAsync();
        var code = await run.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(AuthoringCli.ExitProblem, code);
    }
}
