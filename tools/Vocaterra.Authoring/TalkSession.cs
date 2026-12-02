using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Core.Determinism;

namespace Vocaterra.Authoring;

/// <summary>One thing an NPC said: the Spanish and its support-language gloss (<see langword="null"/> when the locale has none).</summary>
/// <param name="Text">The Spanish.</param>
/// <param name="English">The gloss, or <see langword="null"/>.</param>
public sealed record TalkLine(string Text, string? English);

/// <summary>The outcome of one turn of a talk: the verdict, the NPC's lines and the change of state.</summary>
/// <param name="Said">What was typed (or the host event, for an event).</param>
/// <param name="Intent">The intent the core read, or <see langword="null"/> for a host event.</param>
/// <param name="Communicated">Whether the line got its meaning across, or <see langword="null"/> for a host event.</param>
/// <param name="Correctness">0 to 1, how well the line was written, or <see langword="null"/> for a host event.</param>
/// <param name="Errors">The mistakes the core found, as their descriptions.</param>
/// <param name="Feedback">The correction line, or <see langword="null"/>.</param>
/// <param name="Lines">What the NPC said: its replies, the world line, a repair line and any follow-up, with glosses.</param>
/// <param name="HostEvents">The host events the agent raised.</param>
/// <param name="StateBefore">The agent's state before the turn.</param>
/// <param name="StateAfter">Its state after.</param>
/// <param name="Prompt">The prompt the NPC waits on after the turn.</param>
/// <param name="Handled">For a host event, whether the agent had a transition for it in its state; always true for a line.</param>
public sealed record TalkTurn(
    string Said,
    string? Intent,
    bool? Communicated,
    double? Correctness,
    IReadOnlyList<string> Errors,
    string? Feedback,
    IReadOnlyList<TalkLine> Lines,
    IReadOnlyList<string> HostEvents,
    string StateBefore,
    string StateAfter,
    string Prompt,
    bool Handled = true)
{
    /// <summary>Whether the state changed.</summary>
    public bool StateChanged => !string.Equals(StateBefore, StateAfter, StringComparison.Ordinal);
}

/// <summary>
/// A talk with one NPC on <see cref="NpcService"/>, with the fixed world seed and stored time of the host's <c>--transcript</c> run: a world with no blocks, no inventory and no
/// lesson, so what is tried is the NPC's agent, prompts and dialogue. Nothing reads the clock or draws a random number of its own, so a script replays to the same output.
/// </summary>
public sealed class TalkSession
{
    private const string HostStateHash = "authoring";

    private readonly NpcService _service;
    private readonly GameData _data;

    private TalkSession(NpcService service, GameData data, string npc)
    {
        _service = service;
        _data = data;
        Npc = npc;
    }

    /// <summary>The world seed of a talk: the host's default.</summary>
    public const ulong WorldSeed = 42;

    /// <summary>The stored time of a talk: the host's one-shot time (<see cref="GuideSession.DefaultStartedAt"/>).</summary>
    public static StoredTimestamp Now { get; } = new(GuideSession.DefaultStartedAt);

    /// <summary>The NPC talked to.</summary>
    public string Npc { get; }

    /// <summary>The NPC as the game shows it (<c>Luz (Panadera)</c>).</summary>
    public string Title => _data.Npcs.Find(Npc)?.Title ?? Npc;

    /// <summary>The NPC's agent state now.</summary>
    public string State => _service.StateOf(Npc);

    /// <summary>The prompt the NPC waits on now.</summary>
    public string Prompt => _service.PromptOf(Npc);

    /// <summary>What the NPC says as the prompt (its opening line in this state).</summary>
    public TalkLine PromptLine => Gloss(_service.PromptTextOf(Npc));

    /// <summary>The ids of the NPCs of the workspace.</summary>
    /// <param name="workspace">The workspace (its data must have loaded).</param>
    public static IReadOnlyList<string> NpcIds(Workspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        return workspace.Data?.Npcs.Ids ?? [];
    }

    /// <summary>Starts a talk, or returns <see langword="null"/> when the workspace has no such NPC.</summary>
    /// <param name="workspace">The workspace (its data must have loaded).</param>
    /// <param name="npc">The NPC's id.</param>
    public static TalkSession? Start(Workspace workspace, string npc)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(npc);
        if (workspace.Data is not { } data || data.Npcs.Find(npc) is null)
        {
            return null;
        }

        var service = new NpcService(data, new NoFacts(), WorldSeed, Now);
        return new TalkSession(service, data, npc);
    }

    /// <summary>Says one typed line to the NPC at the prompt it waits on.</summary>
    /// <param name="line">The line.</param>
    public TalkTurn Say(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var before = State;
        var turn = _service.Say(Npc, line, new GuideScene(new GuideCell(0, 0, 0)), Now, HostStateHash);
        var lines = new List<TalkLine>();
        lines.AddRange(turn.Replies.Select(Gloss));
        if (turn.WorldLine is { } world)
        {
            lines.Add(Gloss(world));
        }

        if (turn.Repair is { } repair)
        {
            lines.Add(Gloss(repair));
        }

        lines.AddRange((turn.FollowUp ?? []).Select(Gloss));
        return new TalkTurn(
            line,
            turn.Intent,
            turn.Communicated,
            turn.Correctness,
            turn.Errors.Select(static e => $"{e.Tag}: expected {e.Expected}, written {e.Actual}").ToList(),
            turn.Feedback,
            lines,
            turn.HostEvents,
            before,
            State,
            Prompt);
    }

    /// <summary>Raises a host event on the NPC, as the game does for a delivery or a teaching.</summary>
    /// <param name="hostEvent">The event (<c>baker.delivered</c>).</param>
    public TalkTurn Event(string hostEvent)
    {
        ArgumentNullException.ThrowIfNull(hostEvent);
        var before = State;
        var opening = _service.HostTurn(Npc, hostEvent, Now, HostStateHash);
        return new TalkTurn(
            hostEvent,
            null,
            null,
            null,
            [],
            null,
            opening?.Lines.Select(Gloss).ToList() ?? [],
            opening?.HostEvents ?? [],
            before,
            State,
            Prompt,
            Handled: opening is not null);
    }

    private TalkLine Gloss(string text) => new(text, _data.SupportForLine(Npc, text));

    private sealed class NoFacts : IGuideFacts
    {
        public GuideNearest? NearestOfNoun(GuideViewpoint from, string lemma) => null;

        public GuideNearest? NearestOfNounJoinedTo(GuideViewpoint from, string lemma, GuideCell body) => null;

        public GuideNearest Toward(GuideViewpoint from, GuideCell cell) => new(cell, 0, string.Empty, 0);

        public IReadOnlyList<string> NounsAt(GuideCell cell) => [];
    }
}
