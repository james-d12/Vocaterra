using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Crafting;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Nlp.Asr;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Audio;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Decision.Learning;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Pipeline;

namespace Vocaterra.Game.Core.Npc;

/// <summary>
/// What the player sees when the panel opens on an NPC: the lines the NPC says first. When the NPC's state has a transition for the opening host
/// event the lines come from a core turn (<c>UtterancePipeline.Advance</c>, CR-015), which is in the replay record; otherwise the line is the
/// text of the prompt the NPC is waiting on.
/// </summary>
/// <param name="Npc">The NPC's agent id.</param>
/// <param name="Prompt">The prompt the NPC's next question is evaluated on.</param>
/// <param name="Lines">What the NPC says, in order.</param>
/// <param name="HostTurn">Whether the lines came from a core host turn (otherwise they are the prompt's text).</param>
/// <param name="HostEvents">The host events the host turn raised (<c>stall.give_water</c> for the fail-forward opening).</param>
/// <param name="FailForward">Whether the opening handed over the bottle without a request (the shopkeeper's second visit).</param>
/// <param name="Delivered">Whether the opening was the NPC's thanks for an order the player brought (village-plan V03, <c>&lt;npc&gt;.delivered</c>).</param>
public sealed record NpcOpening(string Npc, string Prompt, IReadOnlyList<string> Lines, bool HostTurn, IReadOnlyList<string> HostEvents, bool FailForward, bool Delivered = false);

/// <summary>Where a line sent to an NPC came from, when it was not recognized from speech.</summary>
public enum LineOrigin
{
    /// <summary>The player typed it.</summary>
    Typed,

    /// <summary>The player picked it among the choices the repair ladder offered (a recognition signal; S7).</summary>
    Choice,

    /// <summary>A speech button sent it: <c>Ayuda</c> sends "ayuda", <c>No sé</c> sends "no sé" (S7).</summary>
    Button,
}

/// <summary>
/// An NPC's conversation state at one moment, kept so that a turn the player cancelled can be undone: the turn ran on the worker (it cannot be
/// stopped half way), so when it finishes the worker rolls the NPC back and the turn never happened (S7). Opaque outside <see cref="NpcService"/>.
/// </summary>
public sealed class NpcCheckpoint
{
    internal NpcCheckpoint(string npc, ConversationContext context, int visits, int unproductive, int uncertain, bool helped, bool bottleGiven, bool offered, RepairKind? lastRepair, int records)
    {
        Npc = npc;
        Context = context;
        Visits = visits;
        Unproductive = unproductive;
        Uncertain = uncertain;
        Helped = helped;
        BottleGiven = bottleGiven;
        Offered = offered;
        LastRepair = lastRepair;
        Records = records;
    }

    internal string Npc { get; }

    internal ConversationContext Context { get; }

    internal int Visits { get; }

    internal int Unproductive { get; }

    internal int Uncertain { get; }

    internal bool Helped { get; }

    internal bool BottleGiven { get; }

    internal bool Offered { get; }

    internal RepairKind? LastRepair { get; }

    internal int Records { get; }
}

/// <summary>
/// The conversations with the NPCs, one agent each (the NPCs of <c>game/npcs.json</c>: the guide, the shopkeeper, the mayor and the village's fisher, baker,
/// smith and farmer, village-plan V10 to V12): a
/// <see cref="ConversationContext"/> per agent, the opening line through <c>pipeline.Advance</c> (CR-015), and the turn in two phases
/// (<c>Analyze</c> once, then <c>Complete</c> with the host's facts, CR-017). It generalises the guide's conversation of S3: her world lines
/// are in <c>NpcService.Guide.cs</c> and behave as they did. Which prompt an NPC waits on in each state and how it opens a talk are its NPC file's
/// (<see cref="NpcEntry.Prompts"/>, <see cref="NpcEntry.Opening"/>; village-plan V01), so a new NPC needs no code here.
/// </summary>
/// <remarks>
/// <para>
/// <b>A turn.</b> The line is analysed once (typed: the core's scripted recognizer; spoken: Vosk, one decode). The guide's turn then completes the
/// analysis once to see which host events the verdict raises, computes the facts of her answer (the place, the direction, the recipe) and
/// completes it again with those facts as host slots and the word skills as extra skills, so the learner is updated once and the replay record
/// holds the inputs of her line; the shopkeeper and the mayor say only slot-free lines and complete the analysis once. After <c>Next</c> the
/// agent's context takes the simulation's digest again, so the next turn starts from the state the world was in when the line was sent.
/// </para>
/// <para>
/// <b>The host decides what the world does with an event</b> (<see cref="NpcHostEvents"/>), never this class: it reports the events a turn raised
/// and the session applies them on the game's thread. What this class does decide is the shopkeeper's fail-forward (rule 8, nothing is gated
/// behind language): when the stall's exchange ends without a request (the repair ladder gives up, the learner has asked for help and then fails
/// again, or four lines in a row were no request) or the player walks away and comes back, the shopkeeper still hands over the bottle with the
/// core's own line, as a host turn (<c>shopkeeper.give</c>) that is in the replay record. And when an event asks for what the world of the turn cannot do
/// (village-plan V02: directions to a place the scene does not have; V03: a purchase the learner's coins do not cover), the NPC does not say the line of that
/// action and answers it with a host turn (<c>&lt;npc&gt;.unknown_place</c>, <c>&lt;npc&gt;.cant_pay</c>); the session then does nothing in the world for it. The
/// opening of a talk may also be the NPC's thanks for an order (<c>&lt;npc&gt;.delivered</c>, <see cref="Open"/>).
/// </para>
/// <para>
/// <b>Threads.</b> The turn worker is the only thread that calls <see cref="Say(string, GuideScene, StoredTimestamp, string)"/> and the
/// <c>SaySpoken</c> methods once the worker has started; <see cref="Open"/> runs on the game's thread when no turn is pending
/// (<c>GuideSession.OpenTalk</c> checks). Nothing here reads the clock or draws a random number of its own: the stored time and the state
/// hash come from the caller, and the variant of the game's own lines is drawn from the core's <see cref="SeededRng"/> keyed by the world seed
/// and the interaction counter.
/// </para>
/// </remarks>
public sealed partial class NpcService
{
    /// <summary>The guide's agent id in the bundle.</summary>
    public const string GuideAgent = "guide";

    /// <summary>The shopkeeper's agent id.</summary>
    public const string ShopkeeperAgent = "shopkeeper";

    /// <summary>The mayor's agent id.</summary>
    public const string MayorAgent = "mayor";

    /// <summary>The agent id of the NPC who gives the player a room (the innkeeper, Y06); she is in <see cref="LodgingState"/> once the room is given, whoever gave it (Y08).</summary>
    public const string LodgingAgent = "innkeeper";

    /// <summary>The state of <see cref="LodgingAgent"/> once the room is given: she greets with the goodnight line and no longer offers the room.</summary>
    public const string LodgingState = "given";

    // The bundle's prompts the code itself names: the guide's (her opening line, the warm-up, the transfer offer's log) and the stall's question (the
    // fail-forward counts misses at it). Which prompt an NPC waits on in a state is its NPC file's (NpcEntry.Prompts); the tests name the others.

    /// <summary>The bundle's prompt for talking to the guide.</summary>
    public const string GuidePrompt = "guide.open";

    /// <summary>The bundle's prompt for the guide's review question ("¿Qué es esto?"): the answer to a review is evaluated on it.</summary>
    public const string GuideReviewPrompt = "guide.review";

    /// <summary>The bundle's prompt for the guide's transfer offer ("¿Quieres agua?").</summary>
    public const string GuideOfferPrompt = "guide.offer";

    /// <summary>The bundle's prompt for the shopkeeper's opening question ("¿Qué necesitas?").</summary>
    public const string StallNeedPrompt = "shopkeeper.need";

    /// <summary>The bundle's prompt for the shopkeeper's bread offer ("¿Quieres pan?").</summary>
    public const string StallOfferPrompt = "shopkeeper.offer";

    /// <summary>The bundle's prompt for the mayor.</summary>
    public const string MayorPrompt = "mayor.open";

    /// <summary>The NPC agents, in the order of <c>game/npcs.json</c> (C08; the saves keep the NPCs in this order).</summary>
    public IReadOnlyList<string> AgentIds { get; }

    /// <summary>The random stream of the game's own lines is keyed by this id (the core's own draws use the agent's id).</summary>
    private const string HostLineStream = "guide.host";

    /// <summary>The random stream of the line an NPC says when the recognizer was not sure (S7), keyed by the agent's interaction counter and how many such lines it has said.</summary>
    private const string UncertainStream = "guide.uncertain";

    /// <summary>
    /// The bundle pool of the line an NPC says when the recognizer was not sure: "No te entendí bien. ¿Lo dices otra vez?". Every NPC says it, so the speech renderer
    /// records it in each NPC's own voice too (<see cref="Language.Speech.SpeechKind.NpcCopy"/>, issue #22).
    /// </summary>
    public const string UncertainPool = "guide.uncertain";

    /// <summary>The skill id prefix of a catalogue noun's learner skill (CR-005): <c>word.árbol</c>.</summary>
    private const string WordSkillPrefix = "word.";

    /// <summary>The skill id prefix of a phrase's learner skill (S8): <c>phrase.pedir-agua</c>.</summary>
    public const string PhraseSkillPrefix = "phrase.";

    private readonly ContentBundle _bundle;
    private readonly string _player; // Z02b: the player's name, which the recognizer hears in «me llamo {player}» at a prompt that allows ask_name
    private readonly Dictionary<string, NpcPatienceRule> _patience;
    private readonly TypedUtteranceEvaluator _typed;
    private readonly IGuideFacts _worldFacts;
    private readonly NounCatalog _nouns;
    private readonly RecipeBook _recipes;
    private readonly PhraseSheet _phrases;
    private readonly IReadOnlyList<string> _practised;
    private readonly IReadOnlyList<string> _names;
    private readonly GameWords _words;
    private readonly HostEventTable _hostEvents;
    private readonly ScenePlaces _places;
    private readonly Dictionary<string, Agent> _agents = new(StringComparer.Ordinal);
    private readonly List<ReplayEntry> _records = [];
    private volatile SpokenUtteranceEvaluator? _spoken;
    private IGuideFacts _facts;

    /// <summary>One NPC's conversation state: its context between turns and the small facts the host decisions use.</summary>
    private sealed class Agent(string id, ConversationContext context, NpcEntry npc, string initialState)
    {
        private volatile ConversationContext _context = context;

        public string Id { get; } = id;

        /// <summary>The NPC's data: the prompts it waits on and how it opens a talk.</summary>
        public NpcEntry Npc { get; } = npc;

        /// <summary>The agent's initial state: a state with no prompt of its own waits on this one's, and an opening "first" is raised only from it.</summary>
        public string InitialState { get; } = initialState;

        public ConversationContext Context
        {
            get => _context;
            set => _context = value;
        }

        public int Visits { get; set; }

        public int Unproductive { get; set; }

        public bool Helped { get; set; }

        public bool BottleGiven { get; set; }

        public bool Offered { get; set; }

        public int Uncertain { get; set; }

        public RepairKind? LastRepair { get; set; }
    }

    /// <summary>Starts the conversations: each NPC in its initial state, a learner model with no evidence and no repeat counts.</summary>
    /// <param name="data">The game's content; its bundle must hold the agent of every NPC of the roster and the prompts the NPC files name. The nouns a
    /// turn exercises get their learner skills, and the recipes give the crafting answers.</param>
    /// <param name="facts">The world the guide speaks of.</param>
    /// <param name="worldSeed">The world seed, which seeds every random draw with the agent id and the interaction counter.</param>
    /// <param name="start">The stored time before the first turn.</param>
    /// <param name="places">The places of the scene an NPC's directions can name (village-plan V02), or <see langword="null"/> for none (a catalogue noun's block is still found).</param>
    /// <exception cref="ArgumentException">The bundle lacks an NPC's agent or a prompt its file names, or an NPC has no prompt for its agent's initial state.</exception>
    public NpcService(GameData data, IGuideFacts facts, ulong worldSeed, StoredTimestamp start, ScenePlaces? places = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(facts);
        var bundle = data.Bundle;
        _bundle = bundle;
        _player = data.Locale.Player;
        _worldFacts = facts;
        _facts = facts;
        _nouns = data.Nouns;
        _recipes = data.Recipes;
        _typed = new TypedUtteranceEvaluator(bundle);
        _phrases = data.Phrases;
        _practised = [.. data.Npcs.Homes.Keys];
        _names = [.. data.Npcs.All.Select(static npc => npc.Name).OfType<string>()];
        _words = data.Words;
        _hostEvents = data.HostEvents;
        _patience = data.Npcs.All.Where(static npc => npc.Patience is not null).ToDictionary(static npc => npc.Id, static npc => npc.Patience!, StringComparer.Ordinal);
        _places = places ?? ScenePlaces.None;
        AgentIds = data.Npcs.Ids;
        foreach (var npc in data.Npcs.All)
        {
            if (!bundle.Agents.TryGetValue(npc.Id, out var machine))
            {
                throw new ArgumentException($"The bundle has no agent '{npc.Id}'.", nameof(data));
            }

            // The prompts an NPC waits on are its file's (village-plan V01; a fixed list of six before): each is the bundle's, and the initial state has one.
            var initial = machine.InitialState();
            if (npc.Prompts.Values.Append(npc.ReviewPrompt).OfType<string>().FirstOrDefault(prompt => !bundle.Prompts.ContainsKey(prompt)) is { } missing)
            {
                throw new ArgumentException($"The bundle has no prompt '{missing}' ({NpcRoster.Folder}{npc.Id}.json).", nameof(data));
            }

            if (npc.PromptIn(initial.StateId, initial.StateId) is null)
            {
                throw new ArgumentException($"The NPC '{npc.Id}' has no prompt for its initial state '{initial.StateId}' ({NpcRoster.Folder}{npc.Id}.json).", nameof(data));
            }

            var context = ConversationContext.Create(worldSeed, npc.Id, initial, start, LearnerModel.New(), new Dictionary<string, int>(StringComparer.Ordinal), SlotMap.Empty, []);
            _agents.Add(npc.Id, new Agent(npc.Id, context, npc, initial.StateId));
        }
    }

    /// <summary>The target-language words the game uses (<c>game/words.json</c>): the guide's units and joiner, the greeting.</summary>
    public GameWords Words => _words;

    /// <summary>How many replay entries the conversations have recorded so far (the session log numbers them; S11).</summary>
    public int RecordCount
    {
        get
        {
            lock (_records)
            {
                return _records.Count;
            }
        }
    }

    /// <summary>Whether spoken lines can be evaluated (<see cref="AttachSpeech"/> was called).</summary>
    public bool CanHear => _spoken is not null;

    /// <summary>
    /// Gives the NPCs the means to evaluate spoken lines. Call it once, from the thread that will call the <c>SaySpoken</c> methods, after the
    /// recognizer has loaded.
    /// </summary>
    /// <param name="evaluator">The spoken-line evaluator over the loaded recognizer.</param>
    public void AttachSpeech(SpokenUtteranceEvaluator evaluator)
    {
        ArgumentNullException.ThrowIfNull(evaluator);
        _spoken = evaluator;
    }

    /// <summary>A copy of the replay entries so far, in order: every utterance's envelope and every host turn's envelope (S11 writes them into the session log).</summary>
    public IReadOnlyList<ReplayEntry> Records
    {
        get
        {
            lock (_records)
            {
                return _records.ToArray();
            }
        }
    }

    /// <summary>The guide's context: the state she is in, the learner model and the repeat counts (the learner model is the guide's; each agent keeps its own).</summary>
    public ConversationContext Context => _agents[GuideAgent].Context;

    /// <summary>The guide's current state in her state machine.</summary>
    public AgentState GuideState => _agents[GuideAgent].Context.AgentState;

    /// <summary>Whether the guide has made her transfer offer (<c>¿Quieres agua?</c>, once the camp is done): the host decision a save keeps.</summary>
    public bool GuideOffered => _agents[GuideAgent].Offered;

    /// <summary>The context the next turn with an NPC starts from.</summary>
    /// <param name="npc">The NPC's agent id.</param>
    public ConversationContext ContextOf(string npc) => AgentOf(npc).Context;

    /// <summary>The line the guide says when the dialogue opens (<c>PromptSpec.Text</c> of her prompt).</summary>
    public string OpeningLine => _bundle.Prompts[GuidePrompt].Text ?? string.Empty;

    /// <summary>The prompt the NPC's next line is evaluated on, from its current state.</summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="review">Whether the guide's review question is open (her review prompt).</param>
    public string PromptOf(string npc, bool review = false) => PromptFor(AgentOf(npc), review);

    /// <summary>The text of the prompt the NPC is waiting on (what it says when nothing else opens the talk).</summary>
    /// <param name="npc">The NPC's agent id.</param>
    public string PromptTextOf(string npc) => _bundle.Prompts[PromptOf(npc)].Text ?? string.Empty;

    /// <summary>
    /// The guide's review question, drawn from the bundle's <c>guide.review.ask</c> pool: the variant depends on the world seed and the
    /// interaction counter, so the same conversation gives the same question. It is a host line outside the core's replay record.
    /// </summary>
    public string ReviewQuestion()
    {
        // The guide's review stays code, by id (content-plan 3.6): what is due comes from the learner's progress, not a file; only its prompt is data (prompts.review).
        var context = _agents[GuideAgent].Context;
        var rng = SeededRng.ForInteraction(context.WorldSeed, ReviewStream, context.AgentState.InteractionCounter);
        return Render(ReviewAsk, SlotMap.Empty, rng);
    }

    /// <summary>
    /// Runs one throwaway evaluation so that the first real turn does not pay for the pipeline's first-call costs (JIT, lazy tables) in the
    /// middle of a frame. It changes no state: the conversations, the learner model and the repeat counts stay as they were. Call it while a
    /// loading screen is up.
    /// </summary>
    public void WarmUp()
    {
        var context = _agents[GuideAgent].Context;
        var analysis = _typed.Analyze(_words.Greeting, _bundle.Prompts[GuidePrompt]);
        _ = _typed.CompleteTrace(analysis, context);
    }

    /// <summary>
    /// Runs one throwaway spoken evaluation of half a second of silence, so that the first real clip does not pay for Vosk's first decode and
    /// the pipeline's first spoken call. It changes no state. Call it from the speech thread, after <see cref="AttachSpeech"/>.
    /// </summary>
    public void WarmUpSpeech()
    {
        var spoken = _spoken ?? throw new InvalidOperationException("No speech is attached.");
        var analysis = spoken.Analyze(PcmClip.FromSamples(new short[AudioClips.SampleRate / 2]), _bundle.Prompts[GuidePrompt]);
        _ = spoken.CompleteTrace(analysis, _agents[GuideAgent].Context);
    }

    private static void ClearUnansweredOffer(Agent agent)
    {
        if (agent.Context.AgentState.StateId is "offering" or NpcHostEvents.OfferingState)
        {
            agent.Context = agent.Context with { AgentState = agent.Context.AgentState with { StateId = agent.InitialState } };
        }
    }

    /// <summary>
    /// The player starts talking to an NPC. When the NPC's state has a transition for the opening event the game picks (the shopkeeper's
    /// "¿Qué necesitas?", the mayor's "Hola.", the guide's transfer offer), the NPC takes it through <c>pipeline.Advance</c> and the opening is
    /// a core turn in <see cref="Records"/>; otherwise the opening is the prompt's text. Call it between turns, never while a turn is on the worker.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="objectiveComplete">Whether the camp objective is complete (the guide then makes her transfer offer, once).</param>
    /// <param name="now">The stored time.</param>
    /// <param name="hostStateHash">The simulation's state digest.</param>
    /// <param name="offer">
    /// The host event of an offer the NPC opens the talk with (W08, a teacher's <c>&lt;npc&gt;.offer_bake</c>; issue #54, an order's <c>&lt;npc&gt;.offer_order</c>), or <see langword="null"/>: when the
    /// state the NPC is in takes the event, the talk opens with the offer instead of the NPC's greeting; when it does not, the talk opens as usual.
    /// </param>
    /// <param name="delivered">
    /// The host event of an order the player has brought the goods of (village-plan V03, <c>&lt;npc&gt;.delivered</c>), or <see langword="null"/>: when the NPC's state
    /// takes it, it is the opening instead of the NPC's own (<see cref="NpcOpening.Delivered"/>); when it does not, the talk opens as usual.
    /// </param>
    /// <param name="firstMeeting">
    /// Whether this is the first talk the player has with the NPC (Z06c): the host event <c>&lt;npc&gt;.meet</c> is then tried before the offer and the NPC's own opening, and an agent
    /// whose state has no transition for it opens as usual.
    /// </param>
    /// <param name="lesson">Whether the player is visiting a teacher for an available or ongoing lesson.</param>
    public NpcOpening Open(string npc, bool objectiveComplete, StoredTimestamp now, string hostStateHash, string? delivered = null, string? offer = null, bool firstMeeting = false, bool lesson = false)
    {
        ArgumentNullException.ThrowIfNull(hostStateHash);
        var agent = AgentOf(npc);
        agent.Visits++;

        // Leave an unanswered free-talk offer behind so “sí” can accept the lesson alone.
        if (lesson)
        {
            ClearUnansweredOffer(agent);
        }

        if (delivered is not null)
        {
            var before = agent.Context with { Now = now, HostStateHash = hostStateHash };
            if (_typed.Advance(delivered, before) is { } thanks)
            {
                Record(new ReplayEntry(null, HostTurnEnvelope.From(thanks, before)));
                agent.Context = before.Next(thanks, now) with { HostStateHash = hostStateHash };
                var rewards = HostEventsOf(thanks.Agent.Actions);
                Note(agent, delivered, rewards);
                return new NpcOpening(npc, PromptFor(agent, false), thanks.Response.Lines.Select(static l => l.Text).ToList(), true, rewards, false, Delivered: true);
            }
        }

        foreach (var hostEvent in new[] { firstMeeting ? NpcHostEvents.Of(npc, NpcHostEvents.Meet) : null, offer, OpeningEvent(agent, objectiveComplete, lesson) })
        {
            if (hostEvent is null)
            {
                continue;
            }

            var before = agent.Context with { Now = now, HostStateHash = hostStateHash };
            var turn = _typed.Advance(hostEvent, before);
            if (turn is not null)
            {
                Record(new ReplayEntry(null, HostTurnEnvelope.From(turn, before)));
                agent.Context = before.Next(turn, now) with { HostStateHash = hostStateHash };
                var events = HostEventsOf(turn.Agent.Actions);
                Note(agent, hostEvent, events);
                return new NpcOpening(
                    npc,
                    PromptFor(agent, false),
                    turn.Response.Lines.Select(static l => l.Text).ToList(),
                    true,
                    events,
                    string.Equals(hostEvent, NpcHostEvents.ShopkeeperGive, StringComparison.Ordinal));
            }
        }

        var prompt = PromptFor(agent, false);
        return new NpcOpening(npc, prompt, [_bundle.Prompts[prompt].Text ?? string.Empty], false, [], false);
    }

    /// <summary>
    /// A host turn the game raises on an NPC that is in the middle of no talk (W08: <c>&lt;npc&gt;.teach_start</c> and <c>teach_end</c>): the agent takes the event through <c>pipeline.Advance</c>
    /// when its state has a transition for it, and the turn is a core record. Call it between turns, never while a turn is on the worker.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="hostEvent">The host event (<see cref="NpcHostEvents.Of"/>).</param>
    /// <param name="now">The stored time.</param>
    /// <param name="hostStateHash">The simulation's state digest.</param>
    /// <returns>The turn's lines and host events, or <see langword="null"/> when the agent has no transition for the event (nothing changed).</returns>
    public NpcOpening? HostTurn(string npc, string hostEvent, StoredTimestamp now, string hostStateHash)
    {
        ArgumentNullException.ThrowIfNull(hostEvent);
        ArgumentNullException.ThrowIfNull(hostStateHash);
        var agent = AgentOf(npc);
        var before = agent.Context with { Now = now, HostStateHash = hostStateHash };
        if (_typed.Advance(hostEvent, before) is not { } turn)
        {
            return null;
        }

        Record(new ReplayEntry(null, HostTurnEnvelope.From(turn, before)));
        agent.Context = before.Next(turn, now) with { HostStateHash = hostStateHash };
        var events = HostEventsOf(turn.Agent.Actions);
        Note(agent, hostEvent, events);
        return new NpcOpening(npc, PromptFor(agent, false), turn.Response.Lines.Select(static l => l.Text).ToList(), true, events, false);
    }

    /// <summary>The id of the state an NPC's agent is in now (W08: the session ends a <c>teaching</c> state a load left standing).</summary>
    /// <param name="npc">The NPC's agent id.</param>
    public string StateOf(string npc) => AgentOf(npc).Context.AgentState.StateId;

    /// <summary>
    /// Evaluates one typed line to the guide and returns the turn. The conversation moves on whatever the verdict: an unclear line also counts, as
    /// a repeated mistake or a not-communicated attempt.
    /// </summary>
    /// <param name="line">What the player typed.</param>
    /// <param name="scene">Where the player is and what the cursor is on.</param>
    /// <param name="now">The stored time of this turn (the game's start time plus its ticks; never the clock).</param>
    /// <param name="hostStateHash">The game's digest of the rest of its state, copied into the replay record (the simulation's state digest).</param>
    public GuideTurn Say(string line, GuideScene scene, StoredTimestamp now, string hostStateHash) => Say(GuideAgent, line, scene, now, hostStateHash);

    /// <summary>Evaluates one typed line to an NPC and returns the turn (see the guide's overload).</summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="line">What the player typed.</param>
    /// <param name="scene">Where the player is and what the cursor is on.</param>
    /// <param name="now">The stored time of this turn.</param>
    /// <param name="hostStateHash">The game's digest of the rest of its state.</param>
    /// <param name="origin">Where the line came from: typed (the default), a choice the repair ladder offered, or a speech button (S7).</param>
    public GuideTurn Say(string npc, string line, GuideScene scene, StoredTimestamp now, string hostStateHash, LineOrigin origin = LineOrigin.Typed)
    {
        ArgumentNullException.ThrowIfNull(line);
        return Take(npc, line, null, scene, now, hostStateHash, origin);
    }

    /// <summary>
    /// Recognizes and evaluates one spoken line to the guide and returns the turn, whose <see cref="GuideTurn.Line"/> is what the recognizer
    /// heard. The recognizer decodes the clip once. The conversation moves on whatever the verdict.
    /// </summary>
    /// <param name="clip">The recorded or synthesized clip, 16 kHz mono (see <see cref="AudioClips.Prepare"/>).</param>
    /// <param name="scene">Where the player is and what the cursor is on.</param>
    /// <param name="now">The stored time of this turn.</param>
    /// <param name="hostStateHash">The game's digest of the rest of its state.</param>
    /// <exception cref="InvalidOperationException">No speech is attached (<see cref="AttachSpeech"/>).</exception>
    public GuideTurn SaySpoken(PcmClip clip, GuideScene scene, StoredTimestamp now, string hostStateHash) => SaySpoken(GuideAgent, clip, scene, now, hostStateHash);

    /// <summary>Recognizes and evaluates one spoken line to an NPC and returns the turn (see the guide's overload).</summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="clip">The recorded or synthesized clip, 16 kHz mono.</param>
    /// <param name="scene">Where the player is and what the cursor is on.</param>
    /// <param name="now">The stored time of this turn.</param>
    /// <param name="hostStateHash">The game's digest of the rest of its state.</param>
    /// <exception cref="InvalidOperationException">No speech is attached (<see cref="AttachSpeech"/>).</exception>
    public GuideTurn SaySpoken(string npc, PcmClip clip, GuideScene scene, StoredTimestamp now, string hostStateHash)
    {
        ArgumentNullException.ThrowIfNull(clip);
        return Take(npc, null, clip, scene, now, hostStateHash);
    }

    private Agent AgentOf(string npc)
    {
        ArgumentNullException.ThrowIfNull(npc);
        return _agents.TryGetValue(npc, out var agent) ? agent : throw new ArgumentException($"There is no NPC '{npc}'.", nameof(npc));
    }

    private string PromptFor(Agent agent, bool review) => PromptIn(agent, agent.Context.AgentState.StateId, review);

    // The NPC file's prompt for the state (the constructor checked that the initial state has one, so a state with none of its own falls back to it).
    private static string PromptIn(Agent agent, string stateId, bool review) => agent.Npc.PromptIn(stateId, agent.InitialState, review)!;

    /// <summary>
    /// The prompt an NPC waits on when it is in a given state, from its NPC file (<see cref="NpcEntry.PromptIn"/>: the shopkeeper's bread offer and the
    /// guide's transfer offer in <c>offering</c>, the initial state's prompt in a state the file does not list). The session uses it to know the prompt after
    /// an applied turn (the turn carries the state it left the NPC in).
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="stateId">The NPC's state id (<see cref="GuideTurn.AgentState"/>).</param>
    /// <param name="review">Whether the guide's review question is open (her review prompt).</param>
    /// <exception cref="ArgumentException">There is no such NPC.</exception>
    public string PromptAfter(string npc, string stateId, bool review = false)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        return PromptIn(AgentOf(npc), stateId, review);
    }

    /// <summary>
    /// Steps learner skills of an NPC's learner model without an utterance (S8: "the player was shown this phrase's card", the core's
    /// <c>LearnerModel.StepSkills</c>). Call it between turns, never while a turn is on the worker.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="skills">The skill ids (<c>phrase.pedir-agua</c>).</param>
    /// <param name="correct">Whether the learner is credited with them.</param>
    public void StepSkills(string npc, IReadOnlyList<string> skills, bool correct)
    {
        ArgumentNullException.ThrowIfNull(skills);
        var agent = AgentOf(npc);
        agent.Context = agent.Context with { Learner = agent.Context.Learner.StepSkills(skills, correct) };
    }

    // The host event the NPC opens the talk with, or null when the prompt's text is the opening. The NPC file's rule decides (village-plan V01): the mayor's
    // "Hola." always, the shopkeeper's question at the first talk, the guide never.
    private static string? OpeningEvent(Agent agent, bool objectiveComplete, bool lesson)
    {
        var state = agent.Context.AgentState.StateId;

        // The guide's transfer offer stays code (content-plan 3.6): it waits on the camp objective and is made once, which the opening rule cannot say.
        if (!lesson && string.Equals(agent.Id, GuideAgent, StringComparison.Ordinal) && objectiveComplete && !agent.Offered)
        {
            return NpcHostEvents.GuideOffer;
        }

        // The shopkeeper's later visits stay code with his fail-forward (content-plan 3.6, rule 8): walking away and coming back, the bottle is never withheld.
        // He hands it over as a core turn; once it has been given, the talk picks up where the exchange was (the question again, or the pending bread offer).
        if (string.Equals(agent.Id, ShopkeeperAgent, StringComparison.Ordinal) && agent.Visits > 1)
        {
            if (!lesson && !agent.BottleGiven)
            {
                return NpcHostEvents.ShopkeeperGive;
            }

            return state switch
            {
                "done" => NpcHostEvents.ShopkeeperAsk,
                "offering" => NpcHostEvents.ShopkeeperOffer,
                _ => null,
            };
        }

        var opening = agent.Npc.Opening;
        return opening.When switch
        {
            OpeningWhen.Always => opening.Event,
            OpeningWhen.First => agent.Visits <= 1 && string.Equals(state, agent.InitialState, StringComparison.Ordinal) ? opening.Event : null,
            _ => null,
        };
    }

    // What the host remembers about the events a host turn or a turn raised.
    private static void Note(Agent agent, string hostEvent, IReadOnlyList<string> events)
    {
        if (events.Contains(NpcHostEvents.GiveWater, StringComparer.Ordinal))
        {
            agent.BottleGiven = true;
            agent.Unproductive = 0;
            agent.Helped = false;
        }

        if (string.Equals(hostEvent, NpcHostEvents.GuideOffer, StringComparison.Ordinal))
        {
            agent.Offered = true;
        }
    }

    private GuideTurn Take(string npc, string? typed, PcmClip? clip, GuideScene scene, StoredTimestamp now, string hostStateHash, LineOrigin origin = LineOrigin.Typed)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(hostStateHash);
        var agent = AgentOf(npc);
        var isGuide = string.Equals(npc, GuideAgent, StringComparison.Ordinal);
        // A water request during a lesson break can leave Pablo listening for a yes/no.
        // Restore the ordinary request grammar and the matching shop actions together.
        if (scene.Trade is not null)
        {
            ClearUnansweredOffer(agent);
        }

        var promptId = scene.PromptOverride ?? PromptFor(agent, scene.Review);
        var prompt = _bundle.Prompts[promptId];
        var utterance = agent.Context with { Now = now, HostStateHash = hostStateHash };
        if (isGuide)
        {
            _facts = scene.Facts ?? _worldFacts; // the world as it was when the player spoke, not as it is when the worker gets to the turn
        }

        // Phase 1: the line is read once. A spoken line is decoded here and nowhere else. The listener's name said as a vocative (Luz, quiero pan) is no part of
        // the sentence, so the core reads the line without it (V14); the turn keeps the line as it was said. A greeting that opens a line with something else to say
        // (hola, quiero dos panes) is answered by the rest, which the core reads as a line of its own (V15, Greeting). Both are LineReading's, as on the host (V19).
        UtteranceAnalysis analysis;
        string said;
        var heardOpen = false;
        if (clip is null)
        {
            said = typed!;
            analysis = LineReading.Read(_words, typed!, agent.Npc.Name, prompt, line => _typed.Analyze(line, prompt), static a => a.Verdict);
        }
        else
        {
            var spoken = _spoken ?? throw new InvalidOperationException("No speech is attached to the NPCs.");
            var hostPhrases = SpokenUtteranceEvaluator.HostPhrasesFor(prompt, _player); // Z02b: the name, at a prompt that allows ask_name; a retry passes them again
            var heard = spoken.Analyze(clip, prompt, scene.PromptOverride is null && !scene.Review, hostPhrases); // V31: the open decode only in free talk, at the seven prompts
            analysis = LineReading.Read(_words, heard, heard.OtherPass, static a => a.Asr, agent.Npc.Name, prompt, recognition => spoken.AnalyzeRecognized(recognition, clip, prompt, hostPhrases), static a => a.Verdict);
            heardOpen = prompt.Mode == RecognitionMode.Constrained && analysis.Asr.Mode == RecognitionMode.Open;
            said = heardOpen && heard.Asr.Mode != RecognitionMode.Open ? heard.OtherPass!.Transcript : heard.Asr.Transcript;
        }

        var line = CleanTranscript(said);
        // A learner can ask about the plot in free conversation. Grade the named plot question at its own
        // prompt without turning every question about a shop price into a land offer. Reuse the audio decode.
        if (promptId == MayorPrompt && scene.PromptOverride is null
            && LineReading.PhraseSaid(_words, _phrases, line, agent.Npc.Name, static id => id == "cuanto-cuesta-el-terreno")?.Prompt is { } pricePrompt)
        {
            promptId = pricePrompt;
            prompt = _bundle.Prompts[promptId];
            analysis = clip is null
                ? LineReading.Read(_words, typed!, agent.Npc.Name, prompt, text => _typed.Analyze(text, prompt), static a => a.Verdict)
                : _spoken!.AnalyzeRecognized(analysis.Asr, clip, prompt, SpokenUtteranceEvaluator.HostPhrasesFor(prompt, _player));
        }

        var verdict = analysis.Verdict;
        double? confidence = clip is null ? null : UncertaintyRule.MeanWordConfidence(analysis.Asr);
        // A partial request may match a greeting ("quiero hola por favor") or just a quantity
        // ("quiero un por favor"). Ask again before awarding credit or advancing the conversation.
        var partialRequest = npc == LodgingAgent && verdict.Intent.Value switch
        {
            Greeting.Intent => analysis.Words?.Any(static word => word.Reading?.Pos == "verb") == true,
            "request_item" => !verdict.Slots.ContainsKey(NpcEffect.ItemSlot),
            _ => false,
        };
        if (partialRequest || (confidence is { } sure && UncertaintyRule.IsTooUnsure(verdict.Communicated, sure)))
        {
            return Unsure(agent, npc, promptId, line, confidence, utterance, hostStateHash) with { HeardOpen = heardOpen };
        }

        // V27: in free talk a line the prompt does not take but the core understands (M72) gets the NPC's one off-prompt line and nothing else: it is no failed attempt. A
        // spoken line the recognizer was unsure of keeps the uncertain reply (D-game-9): what was heard is not known well enough to say it was understood.
        var offPromptPool = scene.PromptOverride is null && !verdict.Communicated && verdict.OffPromptIntent is not null && (confidence is null || confidence >= UncertaintyRule.ConfidenceThreshold)
            ? NpcTurnRules.OffPromptPoolOf(_bundle, npc)
            : null;
        var offPrompt = offPromptPool is not null;
        var facts = new Dictionary<string, string>(StringComparer.Ordinal);
        string? worldLine = null;
        GuidePointer? pointer = null;
        string? identified = null;
        var naming = NameCheck.None;
        string? nameTarget = null;
        if (isGuide && verdict.Communicated)
        {
            // The facts of the guide's answer depend on which of her host events the verdict raises, which only phase 2 shows: complete once
            // without facts to see them, then again with the facts. Phase 2 is pure, so this repeats nothing of the recognition or the analysis.
            var probe = Complete(clip is null, analysis, utterance).Result;
            var rng = SeededRng.ForInteraction(utterance.WorldSeed, HostLineStream, utterance.AgentState.InteractionCounter);
            foreach (var hostEvent in HostEventsOf(probe))
            {
                switch (hostEvent)
                {
                    case GuideEvents.Point:
                        (worldLine, pointer) = Point(verdict, scene, rng, facts);
                        break;
                    case GuideEvents.Craft:
                        worldLine = Craft(verdict, scene, rng, facts);
                        break;
                    case GuideEvents.Find:
                        (worldLine, pointer) = Find(verdict, scene, rng, facts);
                        break;
                    case GuideEvents.Identify:
                        (worldLine, identified) = Identify(scene, rng, facts);
                        break;
                    case GuideEvents.Help:
                        worldLine = Render(scene.PointerActive ? HelpWalk : HelpAsk, SlotMap.Empty, rng);
                        break;
                    case GuideEvents.Name:
                        (worldLine, naming, nameTarget) = Name(verdict, scene, rng, facts);
                        break;
                    default:
                        break;
                }
            }
        }

        // Phase 2: the decision, the response and the replay record, with the host's facts and the word skills in the context. The learner is
        // updated once, here. The digest covers the slots and skills (HostDigest, the core's contract); without them the context keeps the bare
        // digest, as the core does when no slots are given.
        var lessonPhrase = scene.PromptOverride is null && scene.Credited is { } credited ? LineReading.PhraseSaid(_words, _phrases, line, agent.Npc.Name, credited.Contains)?.Id : null; // V20
        var skills = offPrompt
            ? WordSkillsOf(GuideWord.From(analysis.Words), lessonPhrase is null ? null : [PhraseSkillPrefix + lessonPhrase]) // V27: the nouns used and a phrase of a lesson begun or done
            : verdict.Communicated ? WordSkillsOf(GuideWord.From(analysis.Words), PhraseSkillsOf(verdict, promptId, origin, scene.PromptOverride is null, lessonPhrase)) : [];
        var created = ConversationContext.Create(
            utterance.WorldSeed,
            utterance.AgentId,
            utterance.AgentState,
            now,
            utterance.Learner,
            utterance.RepeatCountsByTag,
            SlotMap.From(facts),
            skills);
        var digest = facts.Count == 0 && skills.Count == 0 ? hostStateHash : HostDigest.Of(hostStateHash, facts, skills);
        var carried = created with { HostStateHash = digest };
        var trace = Complete(clip is null, analysis, carried);
        var result = trace.Result;
        Record(new ReplayEntry(ReplayEnvelope.From(trace, carried), null));
        var uncertain = !offPrompt && confidence is not null && UncertaintyRule.IsUncertain(verdict.Communicated, confidence);
        agent.Context = carried.Next(result, now) with { HostStateHash = hostStateHash }; // the digest of the world again, not the core's hash of the values
        if (offPrompt)
        {
            // V27: not a failed attempt: the repeat counts are as they were before the turn (the next line not understood gets the ladder's first step), and the learner model
            // is not marked down; it keeps the skills the line used.
            agent.Context = agent.Context with { RepeatCountsByTag = utterance.RepeatCountsByTag, Learner = skills.Count == 0 ? utterance.Learner : utterance.Learner.StepSkills(skills, true) };
        }
        if (uncertain)
        {
            // A spoken line the NPC did not understand is the recognition's trouble before it is the language's (D-game-9): the repeat counts
            // move on (the repair ladder needs them) but the learner model is not marked down for it.
            agent.Context = agent.Context with { Learner = utterance.Learner };
            agent.Uncertain++;
        }

        var hostEvents = HostEventsOf(result);
        var followUp = new List<string>();
        var countedSlots = NpcEffect.CountedSlots(verdict.Slots, line, _words);

        // A wrong item or quantity prompts a retry. Avoid both the transaction and any new yes/no offer.
        var wrongTrade = scene.Trade?.Rejects(verdict.Intent.Value, countedSlots) == true;
        var unsaid = wrongTrade ? [] : AnswerMisses(agent, result, countedSlots, scene, scene.Facts ?? _worldFacts, now, hostStateHash, hostEvents, followUp);
        if (wrongTrade)
        {
            hostEvents.RemoveAll(e => _hostEvents.Of(npc, e).Kind is NpcEffectKind.GiveItem or NpcEffectKind.Sell or NpcEffectKind.Buy);
            ClearUnansweredOffer(agent);
        }

        if (scene.LessonHolds)
        {
            // Z10b: the one holdShop rule: a step that holds the shop takes the line as its answer, so no sale and no purchase of this NPC is made from it (its shop answers are not said either, AnswerMisses).
            hostEvents.RemoveAll(hostEvent => _hostEvents.Of(agent.Id, hostEvent).Kind is NpcEffectKind.Sell or NpcEffectKind.Buy);
        }

        Note(agent, string.Empty, hostEvents); // after the misses: a gift the NPC refused (V21) is not an event of the turn
        var understood = verdict.Communicated && !string.Equals(verdict.Intent.Value, "unknown", StringComparison.Ordinal);
        var composed = NpcTurnRules.Compose(
            result,
            understood,
            unsaid,
            _names,
            _words,
            NpcTurnRules.SkipLineOfBottleGift(scene.Inventory, hostEvents), // the player has the bottle already: nothing is given and the line is not said
            agent.Npc.FreeTalkPools,
            scene.PromptOverride is null,
            _bundle,
            agent.Npc,
            utterance.WorldSeed,
            utterance.AgentState.InteractionCounter,
            scene.WeatherKey);
        var feedback = offPrompt ? null : composed.Feedback;
        var replies = offPrompt
            ? [NpcTurnRules.OffPromptReply(_bundle, offPromptPool!, utterance.WorldSeed, utterance.AgentState.InteractionCounter)]
            : composed.Replies.ToList();

        // W08: "¿cómo hago pan?" asked of a teacher who could offer the bake (scene.Offer) is answered by the offer, not by the one off-prompt line: the agent takes the offer as a host turn.
        if (offPrompt && scene.Offer is { } offerEvent && string.Equals(verdict.OffPromptIntent!.Value.Value, "ask_craft", StringComparison.Ordinal))
        {
            var beforeOffer = agent.Context;
            if (_typed.Advance(offerEvent, beforeOffer) is { } offered)
            {
                Record(new ReplayEntry(null, HostTurnEnvelope.From(offered, beforeOffer)));
                agent.Context = beforeOffer.Next(offered, now) with { HostStateHash = hostStateHash };
                var offeredEvents = HostEventsOf(offered.Agent.Actions);
                Note(agent, offerEvent, offeredEvents);
                hostEvents.AddRange(offeredEvents);
                replies = offered.Response.Lines.Select(static l => l.Text).ToList();
            }
        }

        // An existing marker only needs placing. A player who already owns land needs no new stake.
        if (agent.Context.AgentState.StateId == NpcHostEvents.StakeOfferState && verdict.Intent.Value == "ask_price"
            && (scene.Land is { Owned: true } || scene.Inventory?.Count(ItemId.Stake) > 0))
        {
            var answer = NpcHostEvents.Of(npc, scene.Land is { Owned: true } ? NpcHostEvents.AlreadyOwned : NpcHostEvents.NoPlot);
            if (HostTurn(npc, answer, now, hostStateHash) is { } reminder)
            {
                replies = reminder.Lines.ToList();
            }
        }

        var failForward = false;

        // W03: the fail-forward is the NPC's own rule (patience in its file), counted at the prompt it names.
        if (!offPrompt && !wrongTrade && _patience.TryGetValue(npc, out var patience) && string.Equals(promptId, patience.Prompt, StringComparison.Ordinal))
        {
            // D-game-32: two genuine misses or an explicit "no sé" keep the bed accessible.
            // Social turns, refusals, help, partial requests and uncertain recognition never count.
            var lodgingMiss = !uncertain && (verdict.Communicated
                ? verdict.Intent.Value == "dont_know"
                : verdict.Intent.Value == "unknown" && result.Words?.Any(static word => word.Reading?.Pos == "verb") != true);
            if (npc != LodgingAgent || lodgingMiss)
            {
                failForward = FailForward(patience, agent, verdict, result, now, hostStateHash, hostEvents, followUp, productive: ExchangeMade(agent, hostEvents, countedSlots, scene));
            }
            else
            {
                agent.Unproductive = 0;
                agent.Helped = false;
            }
        }

        var step = offPrompt ? null : result.Repair; // V27: no repair line of any kind after an off-prompt reply
        agent.LastRepair = step?.Kind;
        IReadOnlyList<string>? choices = step is { Kind: RepairKind.OfferChoices, RetryRequest: { } retry } ? retry.GrammarPhrases : null;

        // V26: one reply per turn (V21). The core's first repair step, «¿Cómo?», only asks again, which the NPC's own reply to a line not understood
        // («No te entendí. ¿Me lo dices otra vez?») has said already; the later steps (the slow repeat, the choices, giving up) add something and stay.
        var repair = step is { Kind: RepairKind.AskAgain } && replies.Count > 0 ? null : step?.AgentLine;
        return new GuideTurn(
            line,
            verdict.Intent.Value,
            verdict.Communicated,
            verdict.Correctness,
            verdict.Errors.Select(static e => new GuideError(e.Tag, e.Expected, e.Actual, e.Span)).ToList(),
            feedback,
            wrongTrade ? [] : replies,
            repair,
            agent.Context.AgentState.StateId,
            hostEvents,
            worldLine,
            pointer,
            identified,
            result.Replay.HostStateHash,
            verdict.Slots,
            naming,
            nameTarget,
            GuideWord.From(result),
            clip is not null ? InputKind.Spoken : origin == LineOrigin.Typed ? InputKind.Typed : InputKind.Button,
            confidence,
            npc,
            promptId,
            step?.Kind,
            followUp,
            failForward,
            choices,
            uncertain,
            origin == LineOrigin.Choice)
        {
            EnglishNotes = wrongTrade && scene.Trade?.RequestHint is { } hint ? [hint] : [],
            AccentNotes = AccentNotesOf(result),
            OffPromptIntent = offPrompt ? verdict.OffPromptIntent!.Value.Value : null,
            HeardOpen = heardOpen,
            Negated = verdict.Negated,
            ClauseNegation = verdict.ClauseNegation,
        };
    }

    // The core's notes on verbs typed without the accent of their tense (M70), worded by the language pack: «compré», con tilde: es pasado.
    internal IReadOnlyList<string> AccentNotesOf(PipelineResult result) => [.. (result.Notes ?? []).Select(_bundle.Language.Orthography.Describe)];

    // The host events of a turn that the world of the turn cannot carry out, judged on the turn's own copy of the world, as the guide's answers are (village-plan
    // V02: directions to a place the scene does not have; V03: a purchase the coins the player carried do not cover; V15, V19: another item, none, no room). Each is
    // answered by the NPC as a host turn, <npc>.unknown_place, <npc>.cant_pay and the rest (Miss), whose lines follow the turn's and whose host events join it; the line
    // of the action that raised the missed event is not said. Returns the pools of those unsaid lines. An agent with no transition for the answer says its line as before.
    private List<string> AnswerMisses(
        Agent agent,
        PipelineResult result,
        IReadOnlyDictionary<string, string> slots,
        GuideScene scene,
        IGuideFacts facts,
        StoredTimestamp now,
        string hostStateHash,
        List<string> hostEvents,
        List<string> followUp)
    {
        var answers = NpcTurnRules.AnswerMisses(
            agent.Id,
            result,
            _hostEvents,
            _typed,
            agent.Context,
            now,
            hostStateHash,
            scene.OrderHeld,
            effect => scene.LessonHolds && effect.Kind is NpcEffectKind.Sell or NpcEffectKind.Buy ? null : Miss(agent.Id, effect, slots, scene, facts), // Z10: a lesson step holding the turn takes the line as its answer: the shop's answers to a purchase it cannot make (cant_pay, wont_sell) are not said
            hostEvents,
            (miss, turn, before) =>
            {
                Record(new ReplayEntry(null, HostTurnEnvelope.From(turn, before)));
                Note(agent, NpcHostEvents.Of(agent.Id, miss), HostEventsOf(turn.Agent.Actions));
            });
        agent.Context = answers.Context;
        followUp.AddRange(answers.Lines);
        return answers.Unsaid.ToList();
    }

    // What the world of the turn cannot do of an action, as the host event its NPC answers (NpcHostEvents.UnknownPlace; a purchase's or a sale's miss, NpcEffect.ExchangeMiss:
    // WontSell, NoneAsked, CantPay, WontBuy, CantSell, NoneOffered, NoRoom; a gift given already today, GiftUsed, N06), or null when it can. The coins, the goods and the room are the turn's copy of the
    // inventory: a scene with none carries none. The session asks the same of the bag itself before anything changes hands (VoxelSession.ApplyHostEvents).
    private string? Miss(string npc, NpcEffect effect, IReadOnlyDictionary<string, string> slots, GuideScene scene, IGuideFacts facts) => effect.Kind switch
    {
        NpcEffectKind.PointAtSlot when !slots.TryGetValue(effect.Slot, out var word) || _places.Resolve(word, scene.Player, facts) is null => NpcHostEvents.UnknownPlace,
        NpcEffectKind.Sell or NpcEffectKind.Buy or NpcEffectKind.GiveItem => effect.GiftMiss(npc, slots, scene.Inventory, _nouns, scene.ClosedGifts),
        NpcEffectKind.SellPlot => effect.PlotMiss(scene.Inventory, scene.Land),
        NpcEffectKind.GiveMissing => scene.Grant is { } grant ? grant.Miss : NpcHostEvents.NothingMissing, // W08: nothing to give with no run
        _ => null,
    };

    // Whether the turn's line asked for an exchange (a sale, a purchase, a gift) that the world of the turn can make (I10b): its host event is in the turn's list and no miss answers it. A sale reaches the list by the
    // miss path (the stall's «quiero una camisa» is the bottle's event answered by the sale), so the test is on the final events, each judged again as a miss is.
    private bool ExchangeMade(Agent agent, IReadOnlyList<string> hostEvents, IReadOnlyDictionary<string, string> slots, GuideScene scene)
    {
        foreach (var hostEvent in hostEvents)
        {
            var effect = _hostEvents.Of(agent.Id, hostEvent);
            if (effect.Kind is NpcEffectKind.Sell or NpcEffectKind.Buy or NpcEffectKind.GiveItem or NpcEffectKind.SellPlot && Miss(agent.Id, effect, slots, scene, scene.Facts ?? _worldFacts) is null)
            {
                return true;
            }
        }

        return false;
    }

    // The fail-forward (rule 8; the stall's, W03 made it data). A line at the rule's prompt that asked for something and got it (productive) resets the count (I10b). After a line at the rule's prompt that did not ask for anything (the repair ladder's next
    // step, a help request, a thanks), count it; when the exchange has run out of road the NPC raises the rule's event to its agent (the shopkeeper hands the
    // bottle over with the core's own line), as a host turn.
    private bool FailForward(
        NpcPatienceRule rule,
        Agent agent,
        Verdict verdict,
        PipelineResult result,
        StoredTimestamp now,
        string hostStateHash,
        List<string> hostEvents,
        List<string> followUp,
        bool productive)
    {
        if (rule.Once && agent.BottleGiven)
        {
            return false;
        }

        if (productive)
        {
            // I10b, QA-2026-11-19-progression-1: a line that asked for something and got it (a sale) is not a miss, and ends the run of misses: the fail-forward counts lines that asked for nothing.
            agent.Unproductive = 0;
            return false;
        }

        agent.Unproductive++;
        if (verdict.Communicated && (string.Equals(verdict.Intent.Value, "ask_help", StringComparison.Ordinal) || string.Equals(verdict.Intent.Value, "dont_know", StringComparison.Ordinal)))
        {
            agent.Helped = true;
        }

        var spent = (agent.Id != LodgingAgent && result.Repair?.Kind == RepairKind.GiveUp)
            || agent.Unproductive >= rule.Misses
            || (agent.Helped && agent.Unproductive >= rule.AfterHelp);
        if (!spent)
        {
            return false;
        }

        var before = agent.Context;
        var turn = _typed.Advance(rule.Event, before);
        if (turn is null)
        {
            return false;
        }

        Record(new ReplayEntry(null, HostTurnEnvelope.From(turn, before)));
        agent.Context = before.Next(turn, now) with { HostStateHash = hostStateHash };
        var events = HostEventsOf(turn.Agent.Actions);
        Note(agent, rule.Event, events);
        agent.BottleGiven |= rule.Once; // the bottle is the stall's "given"; any once-only rule remembers it fired
        agent.Unproductive = 0; // the counts start again (the shopkeeper's Note did so already)
        agent.Helped = false;
        followUp.AddRange(turn.Response.Lines.Select(static l => l.Text));
        hostEvents.AddRange(events);
        return true;
    }

    private void Record(ReplayEntry entry)
    {
        lock (_records)
        {
            _records.Add(entry);
        }
    }

    private PipelineTrace Complete(bool typed, UtteranceAnalysis analysis, ConversationContext context)
    {
        if (typed)
        {
            return _typed.CompleteTrace(analysis, context);
        }

        var spoken = _spoken ?? throw new InvalidOperationException("No speech is attached to the NPCs.");
        return spoken.CompleteTrace(analysis, context);
    }

    // The transcript as the player sees it: the recognizer's [unk] marks (speech outside the grammar) are not words.
    private static string CleanTranscript(string transcript) =>
        string.Join(' ', transcript.Replace(GrammarBuilder.UnknownToken, " ", StringComparison.Ordinal).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    // The turn for a spoken line the recognizer was not sure of: the NPC asks again from the bundle's guide.uncertain pool, nothing else happens.
    private GuideTurn Unsure(Agent agent, string npc, string promptId, string line, double? confidence, ConversationContext utterance, string hostStateHash)
    {
        var rng = SeededRng.ForInteraction(utterance.WorldSeed, UncertainStream, utterance.AgentState.InteractionCounter + agent.Uncertain);
        if (confidence is not null)
        {
            agent.Uncertain++;
        }

        return new GuideTurn(
            line,
            "unknown",
            false,
            0,
            [],
            null,
            [Render(UncertainPool, SlotMap.Empty, rng)],
            null,
            agent.Context.AgentState.StateId,
            [],
            null,
            null,
            null,
            hostStateHash,
            SlotMap.Empty,
            Input: confidence is null ? InputKind.Typed : InputKind.Spoken,
            Confidence: confidence,
            Npc: npc,
            Prompt: promptId,
            Uncertain: confidence is not null);
    }

    /// <summary>
    /// Takes a checkpoint of an NPC's conversation, for <see cref="Rollback"/>. The turn worker takes one before each turn it evaluates, so a turn
    /// the player cancels while it runs can be undone.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    public NpcCheckpoint Checkpoint(string npc)
    {
        var agent = AgentOf(npc);
        lock (_records)
        {
            return new NpcCheckpoint(npc, agent.Context, agent.Visits, agent.Unproductive, agent.Uncertain, agent.Helped, agent.BottleGiven, agent.Offered, agent.LastRepair, _records.Count);
        }
    }

    /// <summary>
    /// Puts an NPC back as it was at the checkpoint: its state, its learner model, its repeat counts, the host decisions it remembers (the bottle,
    /// the offer, the patience) and the replay records, so a cancelled turn leaves no trace in the conversation. Call it from the thread that
    /// evaluated the turn, before anything else is evaluated.
    /// </summary>
    /// <param name="checkpoint">The checkpoint taken before the turn.</param>
    public void Rollback(NpcCheckpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        var agent = AgentOf(checkpoint.Npc);
        agent.Context = checkpoint.Context;
        agent.Visits = checkpoint.Visits;
        agent.Unproductive = checkpoint.Unproductive;
        agent.Uncertain = checkpoint.Uncertain;
        agent.Helped = checkpoint.Helped;
        agent.BottleGiven = checkpoint.BottleGiven;
        agent.Offered = checkpoint.Offered;
        agent.LastRepair = checkpoint.LastRepair;
        lock (_records)
        {
            if (_records.Count > checkpoint.Records)
            {
                _records.RemoveRange(checkpoint.Records, _records.Count - checkpoint.Records);
            }
        }
    }

    private static List<string> HostEventsOf(PipelineResult result) => NpcTurnRules.HostEventsOf(result);

    private static List<string> HostEventsOf(IReadOnlyList<AgentAction> actions) =>
        actions.Where(static a => a.HostEvent is not null).Select(static a => a.HostEvent!).ToList();

    // The learner skills of the phrases in play in a turn (S8): the learner phrase the line used and the phrase of the prompt the NPC asked, both only
    // when the line was understood and had no mistake; a choice picked from the offered buttons is a recognition signal and exercises no skill; the
    // service words (help, "no sé") exercise none either. In free talk (the NPC's own prompt, no lesson step or review) a place the prompt's one row of the
    // intent does not name is the row practised elsewhere that names it (V14, PhraseSheet.ByPlace).
    private List<string> PhraseSkillsOf(Verdict verdict, string promptId, LineOrigin origin, bool freeTalk, string? said)
    {
        var skills = new List<string>();
        if (!verdict.Communicated || verdict.Errors.Count > 0 || origin == LineOrigin.Choice
            || string.Equals(verdict.Intent.Value, "ask_help", StringComparison.Ordinal) || string.Equals(verdict.Intent.Value, "dont_know", StringComparison.Ordinal))
        {
            return skills;
        }

        if (_phrases.PhraseFor(promptId, verdict.Intent.Value, verdict.Slots, _words.Noun("river"), freeTalk ? _practised : null, said) is { } used) // the prompt's own row first (V12b), then a lesson's (V20)
        {
            skills.Add(PhraseSkillPrefix + used);
        }

        foreach (var row in _phrases.Rows)
        {
            if (string.Equals(row.Says, "hears", StringComparison.Ordinal) && string.Equals(row.Prompt, promptId, StringComparison.Ordinal))
            {
                skills.Add(PhraseSkillPrefix + row.Id); // the learner understood what the NPC asked and answered it
            }
        }

        return skills;
    }

    // The learner skill of each catalogue noun the line's words are read as (CR-005), and any extra skills: one each, in ordinal order.
    private List<string> WordSkillsOf(IReadOnlyList<GuideWord> words, IReadOnlyList<string>? extra = null)
    {
        var skills = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var skill in extra ?? [])
        {
            skills.Add(skill);
        }

        foreach (var word in words)
        {
            var noun = _nouns.ForReading(word.Lemma, word.Pos);
            if (noun is not null)
            {
                skills.Add(WordSkillPrefix + noun.Lemma);
            }
        }

        return [.. skills];
    }
}
