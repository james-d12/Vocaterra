using Vocaterra.Nlp.Decision.ConversationAgents;

namespace Vocaterra.Authoring;

/// <summary>A state of an NPC's agent.</summary>
/// <param name="Id">The state's id.</param>
/// <param name="Prompt">The prompt the NPC waits on in this state (its file's table, else the initial state's), or <see langword="null"/>.</param>
/// <param name="IsInitial">Whether the agent starts here.</param>
public sealed record GraphState(string Id, string? Prompt, bool IsInitial);

/// <summary>
/// One transition of an agent, in the order the agent tries them.
/// </summary>
/// <param name="From">The state it leaves.</param>
/// <param name="To">The state it enters (the same state for a transition that stays).</param>
/// <param name="Order">The position among the state's transitions (the first that matches wins); a fallback comes last.</param>
/// <param name="Label">What triggers it: <c>intent ask_weather</c>, <c>host event baker.greet</c>, <c>fallback</c>, with any condition on the verdict.</param>
/// <param name="Pools">The dialogue pools the NPC says from when it fires (the action's variant pool, else its dialogue intent).</param>
/// <param name="HostEvents">The host events the actions raise.</param>
public sealed record GraphEdge(string From, string To, int Order, string Label, IReadOnlyList<string> Pools, IReadOnlyList<string> HostEvents);

/// <summary>An NPC's conversation as a state graph: its states and transitions, plain data a CLI or the Studio draws.</summary>
/// <param name="Npc">The NPC's id.</param>
/// <param name="Title">The NPC as the game shows it (<c>Luz (Panadera)</c>).</param>
/// <param name="Initial">The initial state's id.</param>
/// <param name="States">The states, the initial one first.</param>
/// <param name="Edges">The transitions, by state and order.</param>
public sealed record NpcGraph(string Npc, string Title, string Initial, IReadOnlyList<GraphState> States, IReadOnlyList<GraphEdge> Edges)
{
    /// <summary>Reads an NPC's agent and file from a loaded workspace, or <see langword="null"/> when the workspace has no such NPC.</summary>
    /// <param name="workspace">The workspace (its bundle and data must have loaded).</param>
    /// <param name="npc">The NPC's id.</param>
    public static NpcGraph? Of(Workspace workspace, string npc)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(npc);
        if (workspace.Bundle is not { } bundle || !bundle.Agents.TryGetValue(npc, out var machine))
        {
            return null;
        }

        var entry = workspace.Data?.Npcs.Find(npc);
        var definition = machine.Definition;
        var states = definition.States
            .Select(state => new GraphState(state.Id, entry?.PromptIn(state.Id, definition.InitialState), string.Equals(state.Id, definition.InitialState, StringComparison.Ordinal)))
            .OrderBy(static s => s.IsInitial ? 0 : 1)
            .ToList();
        var edges = new List<GraphEdge>();
        foreach (var state in definition.States)
        {
            var order = 0;
            foreach (var transition in state.Transitions)
            {
                edges.Add(new GraphEdge(state.Id, transition.To, ++order, LabelOf(transition), PoolsOf(transition.Actions), HostEventsOf(transition.Actions)));
            }

            if (state.Fallback is { } fallback)
            {
                edges.Add(new GraphEdge(state.Id, fallback.To ?? state.Id, ++order, "fallback", PoolsOf(fallback.Actions), HostEventsOf(fallback.Actions)));
            }
        }

        return new NpcGraph(npc, entry?.Title ?? npc, definition.InitialState, states, edges);
    }

    private static string LabelOf(AgentTransition transition)
    {
        if (transition.OnHostEvent is { } hostEvent)
        {
            return "host event " + hostEvent;
        }

        var on = transition.On;
        var parts = new List<string> { on.Intent is { } intent ? "intent " + intent : "any intent" };
        if (on.Communicated is { } communicated)
        {
            parts.Add(communicated ? "communicated" : "not communicated");
        }

        if (on.AnyErrorTag is { Count: > 0 } any)
        {
            parts.Add("any error " + string.Join("|", any));
        }

        if (on.NoErrorTag is { Count: > 0 } none)
        {
            parts.Add("no error " + string.Join("|", none));
        }

        return string.Join(", ", parts);
    }

    private static IReadOnlyList<string> PoolsOf(IReadOnlyList<AgentActionDefinition> actions) =>
        actions.Select(static a => a.VariantPoolId ?? a.DialogueIntent).ToList();

    private static IReadOnlyList<string> HostEventsOf(IReadOnlyList<AgentActionDefinition> actions) =>
        actions.Select(static a => a.HostEvent).OfType<string>().ToList();
}
