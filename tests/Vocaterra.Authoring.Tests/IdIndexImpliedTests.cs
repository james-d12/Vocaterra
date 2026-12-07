using Vocaterra.Authoring.Cli;

namespace Vocaterra.Authoring.Tests;

/// <summary>
/// CL08's ids that the defaults imply are still defined where they now stand: a dialogue line's lineId, a pool's id (its key), a shared list's answer, and a
/// prompts file's default intent. The index reads the files, so these are its own checks, not the loader's.
/// </summary>
public class IdIndexImpliedTests
{
    private static IdIndex CommittedIndex() => IdIndex.Build(GameBundleLocator.Directory, Support.RepoLocale);

    [Fact]
    public async Task RefsShowsAnImpliedLineIdAtItsPlace()
    {
        var (code, output, _) = await Support.RunAsync("refs", "small_talk.sun.1", "--content", GameBundleLocator.Directory);

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("defined:\n  dialogue line (lineId implied): dialogue/dialogue.json  $.pools['small_talk.sun'].variants[0]\n", output, StringComparison.Ordinal);
        Assert.DoesNotContain("defined nowhere", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AnImpliedPoolIdIsDefinedByItsKey()
    {
        var found = CommittedIndex().Find("small_talk.sun");

        Assert.Contains(found.Definitions, static d => d.Kind == "dialogue pool" && d.File == "dialogue/dialogue.json" && d.Path == "$.pools['small_talk.sun']");
    }

    [Fact]
    public void ASharedListAnswerIsDefinedInItsListAndUsedByTheIncludingSet()
    {
        var found = CommittedIndex().Find("help");

        Assert.Contains(found.Definitions, static d => d.Kind == "shared answer" && d.File == "answer-sets/shared/help-dont-know.json" && d.Path == "$.answers[0].answerId");
        Assert.Contains(found.Uses.SelectMany(static group => group.Uses), static use => use.File == "answer-sets/baker-proc.json" && use.Path == "$.answers[1]");
    }

    [Fact]
    public void APromptDefaultIntentIsDefinedAtTheDefaultsObject()
    {
        var found = CommittedIndex().Find("ask_help");

        Assert.Contains(found.Definitions, static d => d.Kind == "prompt default" && d.File == "prompts/prompts.json" && d.Path == "$.defaults.allowedIntentIds[0]");
    }

    [Fact]
    public void EveryLoadedLineAndPromptIdHasADefinition()
    {
        var index = CommittedIndex();
        var bundle = GameBundleLocator.Bundle;
        var lines = bundle.Dialogue.Pools.Values.SelectMany(static pool => pool.Variants).Select(static variant => variant.LineId).ToList();
        var prompts = bundle.Prompts.Keys.ToList();

        var undefined = lines.Concat(prompts).Where(id => !index.Find(id).Definitions.Any()).ToList();

        Assert.Empty(undefined);
        Assert.True(lines.Count > 0 && prompts.Count > 0);
    }
}
