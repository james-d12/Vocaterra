using System.Text.Json.Nodes;
using Vocaterra.Authoring.Cli;
using Vocaterra.Authoring.Migration;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;

namespace Vocaterra.Authoring.Tests;

/// <summary>
/// CL08's guard (content-layers-plan 4.2): <c>content migrate defaults</c> gives the same catalogs (dialogue, answer sets, prompts, intents) as before, as canonical
/// JSON, and is a fixed point. The proof takes the committed bundle, writes it back in the long form (every default written out, no shared lists, no prompt
/// defaults), migrates the copy, and checks that the catalogs are unchanged and the files are byte-for-byte the committed ones.
/// </summary>
public class DefaultsMigrationTests
{
    /// <summary>The catalogs the core loads from the files the migration rewrites, as canonical JSON.</summary>
    private static string Snapshot(ContentBundle bundle)
    {
        return string.Join(
            "\n",
            [
                bundle.Dialogue.ToJson(),
                bundle.Intents.ToJson(),
                CanonicalJson.Serialize(bundle.Prompts.Values.ToList()),
                .. bundle.AnswerSets.Values.Select(static set => set.ToJson()),
            ]);
    }

    private static string CommittedText(string relative)
    {
        return File.ReadAllText(Path.Combine(GameBundleLocator.Directory, relative.Replace('/', Path.DirectorySeparatorChar)), System.Text.Encoding.UTF8)
            .Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    /// <summary>A copy of the committed bundle written back in the long form: every pool and line id, every answer's dialects, every prompt's values, no shared lists.</summary>
    private static TempBundle LongForm()
    {
        var copy = new TempBundle(rehash: false);
        var bundle = copy.Load();
        // The dialogue keeps the committed file's own pool order (the catalog's ToJson sorts it): each pool gets its poolId and each line its lineId.
        var dialogue = JsonNode.Parse(File.ReadAllText(copy.PathOf("dialogue/dialogue.json")))!;
        foreach (var (key, node) in dialogue["pools"]!.AsObject().ToList())
        {
            var pool = node!.AsObject();
            pool["poolId"] = key;
            var variants = pool["variants"]!.AsArray();
            for (var i = 0; i < variants.Count; i++)
            {
                variants[i]!.AsObject()["lineId"] = key + "." + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        copy.Write("dialogue/dialogue.json", dialogue.ToJsonString());
        foreach (var set in bundle.AnswerSets.Values)
        {
            copy.Write("answer-sets/" + set.AnswerSetId + ".json", set.ToJson());
        }

        // The prompts keep the committed file's order (the catalog sorts them), so they are read from the file before it is written.
        var inFileOrder = PromptShorthand.Expand(File.ReadAllText(copy.PathOf("prompts/prompts.json")));
        copy.Write("prompts/prompts.json", PromptShorthand.Convert(inFileOrder, null));
        foreach (var path in Directory.GetFiles(copy.PathOf("answer-sets/shared")))
        {
            File.Delete(path);
        }

        // The shared lists' provenance items go, one line each, and the comma the last kept item then has is taken off.
        var provenance = copy.PathOf("provenance.json");
        var lines = File.ReadAllLines(provenance).Where(static line => !line.Contains("\"path\": \"answer-sets/shared/", StringComparison.Ordinal)).ToList();
        for (var i = 0; i < lines.Count - 1; i++)
        {
            if (lines[i].TrimEnd().EndsWith(',') && !lines[i + 1].TrimStart().StartsWith("{ \"path\"", StringComparison.Ordinal))
            {
                lines[i] = lines[i].TrimEnd().TrimEnd(',');
            }
        }

        File.WriteAllText(provenance, string.Join('\n', lines) + "\n", new System.Text.UTF8Encoding(false));
        return copy;
    }

    [Fact]
    public void TheMigratedCopyLoadsToTheSameCatalogs()
    {
        using var copy = LongForm();
        var before = Snapshot(copy.Load());

        var plan = DefaultsMigration.Plan(copy.Directory);
        DefaultsMigration.Apply(copy.Directory, plan);

        Assert.Equal(before, Snapshot(copy.Load()));
        Assert.Equal(Snapshot(GameBundleLocator.Bundle), Snapshot(copy.Load()));
    }

    [Fact]
    public void TheMigrationWritesTheCommittedFilesByteForByte()
    {
        using var copy = LongForm();

        var plan = DefaultsMigration.Plan(copy.Directory);
        DefaultsMigration.Apply(copy.Directory, plan);

        Assert.NotEmpty(plan.Changes);
        // provenance.json is left out: the light copy has no lexicon or speech items, so its text differs; TheCommittedContentPlansNothing checks it exactly.
        foreach (var change in plan.Changes.Where(static change => change.Path != "provenance.json"))
        {
            Assert.Equal(CommittedText(change.Path), change.Text);
        }
    }

    [Fact]
    public void ASecondRunOverItsOwnOutputPlansNothing()
    {
        using var copy = LongForm();
        DefaultsMigration.Apply(copy.Directory, DefaultsMigration.Plan(copy.Directory));

        var again = DefaultsMigration.Plan(copy.Directory);

        Assert.Empty(again.Changes);
        Assert.Equal(0, again.Statistics.LineIdsLeftOut + again.Statistics.PoolIdsLeftOut + again.Statistics.AnswerDialectListsLeftOut + again.Statistics.SharedListsWritten);
    }

    [Fact]
    public void TheCommittedContentPlansNothing()
    {
        var plan = DefaultsMigration.Plan(GameBundleLocator.Directory);

        Assert.True(plan.Changes.Count == 0, "Would change: " + string.Join(", ", plan.Changes.Select(static change => change.Path)));
    }

    [Fact]
    public async Task TheCliCheckIsCleanOnTheCommittedContent()
    {
        var (code, output, error) = await Support.RunAsync("migrate", "defaults", "--check", "--content", GameBundleLocator.Directory);

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("0 file(s) to change", output, StringComparison.Ordinal);
        Assert.Equal(string.Empty, error);
    }

    [Fact]
    public async Task TheCliCheckFailsOnTheLongFormAndWritesNothing()
    {
        using var copy = LongForm();
        var before = File.ReadAllText(copy.PathOf("dialogue/dialogue.json"));

        var (code, output, _) = await Support.RunAsync("migrate", "defaults", "--check", "--content", copy.Directory);

        Assert.Equal(AuthoringCli.ExitProblem, code);
        Assert.Contains("would change: dialogue/dialogue.json", output, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllText(copy.PathOf("dialogue/dialogue.json")));
    }

    [Fact]
    public void ALineIdThatIsNotTheDefaultIsKeptAndTheDefaultIsLeftOut()
    {
        using var copy = LongForm();
        copy.EditJson("dialogue/dialogue.json", root => root["pools"]!.AsObject().Add("probe", JsonNode.Parse(
            """{ "poolId": "probe", "variants": [ { "lineId": "probe.1", "text": "Uno." }, { "lineId": "probe.9", "text": "Nueve." } ] }""")));
        var before = Snapshot(copy.Load());

        DefaultsMigration.Apply(copy.Directory, DefaultsMigration.Plan(copy.Directory));

        var text = copy.Read("dialogue/dialogue.json");
        Assert.Contains("\"probe\": {", text, StringComparison.Ordinal);
        Assert.Contains("\"lineId\": \"probe.9\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("probe.1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"poolId\": \"probe\"", text, StringComparison.Ordinal);
        Assert.Equal(before, Snapshot(copy.Load()));
    }

    [Fact]
    public void ThePromptDefaultsAreTheValuesMostPromptsShareAndTheEntriesEveryPromptLists()
    {
        PromptSpec Prompt(string id, params string[] intents) =>
            new(id, RecognitionMode.Constrained, Difficulty.Beginner, "yes-no", intents, "guide", [], "Hola.");

        var prompts = new[]
        {
            Prompt("a", "greet", "ask_help", "thank", "dont_know"),
            Prompt("b", "ask_help", "confirm", "dont_know"),
            Prompt("c", "ask_help", "deny", "dont_know"),
        };

        var defaults = DefaultsMigration.ChooseDefaults(prompts);

        Assert.NotNull(defaults);
        Assert.Equal(RecognitionMode.Constrained, defaults.Mode);
        Assert.Equal(Difficulty.Beginner, defaults.Difficulty);
        Assert.Equal(new[] { "ask_help", "dont_know" }, defaults.AllowedIntentIds);
        Assert.NotNull(defaults.SlotGrammarIds);
        Assert.Empty(defaults.SlotGrammarIds);
        Assert.Null(defaults.AnswerSetId);
        Assert.Null(defaults.AgentId);
    }

    [Fact]
    public void NothingSharedMeansNoDefaults()
    {
        var prompts = new[]
        {
            new PromptSpec("a", RecognitionMode.Open, Difficulty.Beginner, "x", ["greet"], null, [], "Hola."),
            new PromptSpec("b", RecognitionMode.Constrained, Difficulty.Intermediate, "y", ["thank"], "guide", ["slot"], "Gracias."),
        };

        Assert.Null(DefaultsMigration.ChooseDefaults(prompts));
    }
}
