using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// CL25: two agents with no <c>game/npcs</c> entry yet (a new agent before its NPC file) that name the same small-talk pool. They are not roster NPCs, so the pool
/// is not shared small talk, and building the speech lines must not throw (it did: <c>BaseSpeaker</c> took the first roster NPC of the pool's users, and there was
/// none). The copy of the bundle is loaded by the core and its speech is built; the host's validator names each agent with no NPC file.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class SpeechNpcLessAgentsTests
{
    private const string PoolId = "small_talk.probe";

    private static readonly Lazy<(GameData Data, IReadOnlyList<SpeechLine> Lines, IReadOnlyList<string> Problems)> Built = new(BuildBundle);

    [Fact]
    public void TwoNpcLessAgentsNamingOnePoolLoadWithoutAnException()
    {
        var (data, lines, _) = Built.Value;

        Assert.DoesNotContain("alpha", data.Npcs.Ids);
        Assert.DoesNotContain("beta", data.Npcs.Ids);
        Assert.Contains(lines, static line => line.LineId == PoolId + ".1");
    }

    [Fact]
    public void ThePoolIsSaidByTheGuideWhenNoNpcOfItsUsersHasAFile()
    {
        var (_, lines, _) = Built.Value;

        // Not shared (no roster NPC or guide names it twice), so its one line is the guide's, and no copy is made in the agents' voices.
        var said = lines.Where(static line => line.LineId.StartsWith(PoolId + ".", StringComparison.Ordinal)).ToList();
        Assert.Equal(SpeechSpeakers.Guide, Assert.Single(said).Speaker);
    }

    [Fact]
    public void TheValidatorReportsTheMissingNpcFilesOfTheAgents()
    {
        // The host's --validate-content prints what GameDataValidator returns: each agent with no game/npcs file is a problem, named by its file.
        var (_, _, problems) = Built.Value;
        Assert.Contains("game/npcs.json: the agent 'alpha' has no NPC file.", problems);
        Assert.Contains("game/npcs.json: the agent 'beta' has no NPC file.", problems);
    }

    // The shipped bundle with two agents (alpha, beta) that name one pool and have no game/npcs entry. The speech folder is left out (no recording is needed here).
    private static (GameData Data, IReadOnlyList<SpeechLine> Lines, IReadOnlyList<string> Problems) BuildBundle()
    {
        var source = GameBundle.ResolveDirectory();
        var copy = Path.Combine(Path.GetTempPath(), "vocaterra-cl25-npcless-" + Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        try
        {
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(source, file).Replace('\\', '/');
                if (!relative.StartsWith(SpeechLines.FolderName + "/", StringComparison.Ordinal))
                {
                    var target = Path.Combine(copy, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file, target, overwrite: true);
                }
            }

            foreach (var agent in new[] { "alpha", "beta" })
            {
                File.WriteAllText(Path.Combine(copy, "agents", agent + ".json"), AgentFile(agent));
            }

            Edit(copy, "dialogue/dialogue.json", root => root["pools"]!.AsObject().Add(PoolId, new JsonObject
            {
                ["poolId"] = PoolId,
                ["variants"] = new JsonArray(new JsonObject { ["lineId"] = PoolId + ".1", ["text"] = "¿Qué tal?" }),
            }));
            Edit(copy, "provenance.json", root =>
            {
                var items = root["items"]!.AsArray();
                foreach (var speech in items.Where(static item => item!["path"]!.GetValue<string>().StartsWith(SpeechLines.FolderName + "/", StringComparison.Ordinal)).ToList())
                {
                    items.Remove(speech);
                }

                foreach (var agent in new[] { "alpha", "beta" })
                {
                    items.Add(new JsonObject { ["path"] = "agents/" + agent + ".json", ["generatedBy"] = "hand-authored", ["approvedBy"] = null, ["approvedOn"] = null });
                }
            });
            File.WriteAllText(Path.Combine(copy, ContentPaths.Manifest), ContentManifest.Compute(copy).ToJson());

            var bundle = GameBundle.Load(copy);
            var data = GameData.Read(bundle, TestGame.Locale);
            var problems = GameDataValidator.Validate(data);
            return (data, data.Speech, problems);
        }
        finally
        {
            if (Directory.Exists(copy))
            {
                Directory.Delete(copy, recursive: true);
            }
        }
    }

    private static string AgentFile(string id) => $$"""
        {
          "agentId": "{{id}}",
          "initialState": "idle",
          "variantPools": [ { "id": "{{PoolId}}", "count": 1 } ],
          "states": [ { "id": "idle", "transitions": [], "fallback": { "actions": [] } } ]
        }
        """;

    private static void Edit(string bundle, string path, Action<JsonNode> change)
    {
        var file = Path.Combine(bundle, path);
        var root = JsonNode.Parse(File.ReadAllText(file))!;
        change(root);
        File.WriteAllText(file, root.ToJsonString());
    }
}
