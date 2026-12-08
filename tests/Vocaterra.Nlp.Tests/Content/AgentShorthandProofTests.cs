using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// Read-only over the real bundle <c>content/game-v1</c>: for each of its agents, the committed file text, expanded by <see cref="AgentShorthand.Expand"/> with
/// the bundle's behaviour modules and dialogue, is the <see cref="AgentDefinition"/> the loader gives, as canonical JSON. The order of an agent's
/// <c>variantPools</c> list does not reach any behaviour (the machine only looks pools up by id), so the comparison reads the lists sorted by id.
/// </summary>
public class AgentShorthandProofTests
{
    private static readonly ContentBundle Bundle = TestSupport.Bundle;

    public static TheoryData<string> AgentIds()
    {
        var data = new TheoryData<string>();
        foreach (var id in TestSupport.Bundle.Agents.Keys)
        {
            data.Add(id);
        }

        return data;
    }

    private static string Canon(AgentDefinition definition)
    {
        return CanonicalJson.Serialize(definition with { VariantPools = definition.VariantPools?.OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList() });
    }

    private static Dictionary<string, BehaviourModule> Modules()
    {
        var folder = Path.Combine(TestSupport.BundleDir, ContentPaths.BehaviourFolder);
        return Directory.GetFiles(folder, "*.json")
            .Select(static path => BehaviourModule.FromJson(File.ReadAllText(path)))
            .ToDictionary(static module => module.ModuleId, StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(AgentIds))]
    public void EveryCommittedAgentExpandsToTheLoadedDefinition(string agentId)
    {
        var path = Path.Combine(TestSupport.BundleDir, ContentPaths.AgentFolder + agentId + ".json");
        var text = File.ReadAllText(path);

        var expanded = AgentShorthand.Expand(text, Modules(), Bundle.Dialogue, $"agents/{agentId}.json");

        Assert.Equal(Canon(Bundle.Agents[agentId].Definition), Canon(expanded));
    }
}
