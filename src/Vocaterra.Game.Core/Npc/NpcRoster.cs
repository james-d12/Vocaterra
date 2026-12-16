using System.Globalization;
using System.Text.Json;
using Vocaterra.Game.Core.Content;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Game.Core.Npc;

/// <summary>One NPC as the game's data gives it (content-plan 3.6, C08): only what no other file holds, and since schema 2 (village-plan V01) what it does that was code.</summary>
/// <param name="Id">The agent id (<c>guide</c>): the core's <c>agents/&lt;id&gt;.json</c> has the same id, the scene places it, and the saves name it.</param>
/// <param name="Label">The NPC's target-language role (<c>Guía</c>, <c>Tendero</c>), shown in brackets after its name (<see cref="Title"/>); an NPC with no name is called by it (<see cref="Called"/>).</param>
/// <param name="Name">The NPC's own name (<c>Luna</c>), or <see langword="null"/> for an NPC known by its label.</param>
/// <param name="Figure">The key of the NPC's figure (its colours, its geometry and its face are drawn by the game, keyed by it).</param>
/// <param name="Focus">The phrases each of the NPC's prompts practises, by prompt (<c>shopkeeper.need</c> gives <c>pedir-agua</c>): the phrases that are at home with this NPC.</param>
public sealed record NpcEntry(string Id, string Label, string? Name, string Figure, IReadOnlyDictionary<string, IReadOnlyList<string>> Focus)
{
    /// <summary>The key of <c>prompts</c> that names the review question's prompt; it is no state of an agent.</summary>
    public const string ReviewKey = "review";


    /// <summary>What the NPC is called: their name, or their label when they have none (the beacon shows it, C08; <c>{npc:&lt;id&gt;}</c> in the support language, C04).</summary>
    public string Called => Name ?? Label;

    /// <summary>What the NPC is shown as, over its head and on the dialogue panel: its name with its role in brackets (<c>Luz (Panadera)</c>), or its label alone when it has no name (#52).</summary>
    public string Title => Name is null ? Label : $"{Name} ({Label})";

    /// <summary>
    /// The prompt the NPC waits on in each state of its agent (<c>idle</c>: <c>shopkeeper.need</c>, <c>offering</c>: <c>shopkeeper.offer</c>); a state not listed waits on the
    /// initial state's (<see cref="PromptIn"/>). Empty for an NPC whose file names none, which the validator reports.
    /// </summary>
    public IReadOnlyDictionary<string, string> Prompts { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>The prompt of the guide's review question (<c>guide.review</c>; <c>prompts.review</c> in the file), or <see langword="null"/> for an NPC that asks none.</summary>
    public string? ReviewPrompt { get; init; }

    /// <summary>How the NPC opens a talk (<see cref="NpcOpeningRule.Never"/> when the file says nothing).</summary>
    public NpcOpeningRule Opening { get; init; } = NpcOpeningRule.Never;

    /// <summary>The NPC's fail-forward rule (<c>patience</c> in the file, W03), or <see langword="null"/> for an NPC that never fails forward.</summary>
    public NpcPatienceRule? Patience { get; init; }

    /// <summary>The voice its lines are recorded with, or <see langword="null"/> when the file gives none (a validation error).</summary>
    public NpcVoiceSpec? Voice { get; init; }

    /// <summary>
    /// The pools an NPC says only while a lesson step is answered, by the pool it says in free talk instead (V21b: <c>farmer.total</c>, fifteen apples for fifteen coins, is
    /// the table the market lesson teaches; outside it León says <c>farmer.unit</c>, the price of one). The agent's transition says both, and the game keeps the one that fits
    /// (<see cref="NpcTurnRules.Compose"/>). Empty for most.
    /// </summary>
    public IReadOnlyDictionary<string, string> FreeTalkPools { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// The pools of the NPC's bare acknowledgements, the ids its file declares (V29: <c>answer_accepted</c> and the NPC's own <c>&lt;npc&gt;_nice</c>): a recast is not said beside one
    /// (V21), and the one the NPC owns (<see cref="OwnsPool"/>) gives way to its «Sí, es verdad.» when the line was about the listener (V28). Empty for an NPC that says none.
    /// </summary>
    public IReadOnlyList<string> AcknowledgementPools { get; init; } = [];

    /// <summary>
    /// The replies that echo a word of the learner's line (V29), by the intent whose plain reply they replace (<c>state_weather</c>): see <see cref="SlotReply"/>.
    /// Empty for an NPC that echoes nothing.
    /// </summary>
    public IReadOnlyDictionary<string, SlotReply> SlotReplies { get; init; } = new Dictionary<string, SlotReply>(StringComparer.Ordinal);

    /// <summary>
    /// The intents whose plain reply is the weather's own answer (E07: <c>ask_weather</c>): the NPC says the pool its agent names on the host event <c>&lt;id&gt;.&lt;key&gt;</c> (<see cref="NpcTurnRules.WeatherEvent"/>), the key being the dialogue key of the
    /// weather now (<see cref="GuideScene.WeatherKey"/>), in place of the reply its transition names. Empty for an NPC that has no such answer.
    /// </summary>
    public IReadOnlyList<string> WeatherAnswers { get; init; } = [];

    /// <summary>The key words (catalogue nouns) whose cards the NPC shows alone before its first question (the shopkeeper's <c>agua</c>, <c>pan</c>); empty for most.</summary>
    public IReadOnlyList<string> KeyWords { get; init; } = [];

    /// <summary>
    /// The prompt the NPC waits on in a state: the review prompt while the review question is open (for an NPC that has one), else the state's own prompt, else the
    /// prompt of the agent's initial state; <see langword="null"/> when the file names neither.
    /// </summary>
    /// <param name="stateId">The agent's state.</param>
    /// <param name="initialState">The agent's initial state (<c>AgentStateMachine.InitialState</c>).</param>
    /// <param name="review">Whether the review question is open.</param>
    public string? PromptIn(string stateId, string initialState, bool review = false)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        ArgumentNullException.ThrowIfNull(initialState);
        if (review && ReviewPrompt is { } reviewPrompt)
        {
            return reviewPrompt;
        }

        return Prompts.TryGetValue(stateId, out var prompt) ? prompt : Prompts.GetValueOrDefault(initialState);
    }

    /// <summary>
    /// Whether a dialogue pool is this NPC's by its name, so its lines speak with its voice: <c>&lt;id&gt;.*</c> (<c>mayor.hello</c>, CL09's convention: the owner is the first level).
    /// A lesson's pool (<c>&lt;lesson&gt;.*</c>) is the speaker's by the lesson's <c>speakers</c> table, which <see cref="NpcRoster.OwnerOfPool"/> reads.
    /// </summary>
    /// <param name="poolId">The pool id.</param>
    public bool OwnsPool(string poolId)
    {
        ArgumentNullException.ThrowIfNull(poolId);
        return poolId.StartsWith(Id + ".", StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether an acknowledgement pool of this NPC's file (<see cref="AcknowledgementPools"/>) is its own and not the core's <c>answer_accepted</c>: the NPC's own «nice»
    /// (a shared small-talk pool, <c>small_talk.nice</c>, since CL09) gives way to «Sí, es verdad.» when the line was about the listener (V28).
    /// </summary>
    /// <param name="poolId">The pool id, one of the file's acknowledgement pools.</param>
    public static bool IsOwnAcknowledgement(string poolId)
    {
        ArgumentNullException.ThrowIfNull(poolId);
        return !string.Equals(poolId, ReservedAcknowledgement, StringComparison.Ordinal);
    }

    /// <summary>The core's own acknowledgement pool (the reserved <c>answer_accepted</c>), which no NPC owns.</summary>
    public const string ReservedAcknowledgement = "answer_accepted";
}

/// <summary>One row of a lesson's <c>speakers</c> table (CL09): the lesson, the pool it owns (<c>&lt;lesson&gt;.&lt;name&gt;</c>) and the NPC who says it.</summary>
/// <param name="Lesson">The lesson's id (its file's).</param>
/// <param name="Pool">The pool's id.</param>
/// <param name="Npc">The speaking NPC's id.</param>
public sealed record LessonSpeaker(string Lesson, string Pool, string Npc);

/// <summary>
/// A reply that says a word of the learner's line back (V29: «Sí, hace frío.»): when the verdict's <paramref name="Slot"/> holds one of <paramref name="Values"/>, the NPC says
/// the pool its agent names on <paramref name="Event"/> (a host event the game never fires, as <c>&lt;npc&gt;.true</c>), rendered with the slot, in place of the plain reply of the
/// intent's transition («¡Sí!»). The closed list of values is what the speech renderer records (one WAV per value); any other value, and a line with no slot, keeps the plain reply.
/// </summary>
/// <param name="Slot">The verdict's slot (<c>weather</c>).</param>
/// <param name="Event">The host event whose transition names the template pool (<c>smith.weather</c>).</param>
/// <param name="Values">The slot values the template can take.</param>
public sealed record SlotReply(string Slot, string Event, IReadOnlyList<string> Values);

/// <summary>
/// The game's NPCs (content-plan 3.6, C08): <c>game/npcs.json</c> lists their ids in order (the saves keep the NPCs in this order), and each NPC is its own file,
/// <c>game/npcs/&lt;id&gt;.json</c>. What the NPC is in the conversation (its states and prompts) stays the core's <c>agents/</c> and <c>prompts/</c>, where it is placed
/// stays the scene's, and its role in the support language is the locale's. Since schema 2 (village-plan V01) the file also says which prompt it waits on in each
/// state, the host event it opens a talk with, its voice, its key words and the name of its pools, so a new NPC needs no code; the behaviour the data cannot say
/// (the shopkeeper's fail-forward, the guide's review and transfer offer) stays code, by id.
/// </summary>
public sealed class NpcRoster
{
    /// <summary>The index of the NPC files inside the bundle folder.</summary>
    public const string IndexPath = GameFiles.Npcs;

    /// <summary>The folder of the NPC files inside the bundle folder.</summary>
    public const string Folder = GameFiles.NpcsFolder;

    /// <summary>The schema version of an NPC file.</summary>
    public const int SchemaVersion = 2;

    /// <summary>The largest gain a voice may take (<see cref="NpcVoiceSpec.Gain"/>, village-plan V11): a voice is brought down or up to the others' level, not made to clip.</summary>
    public const float MaxGain = 4.0f;

    private readonly Dictionary<string, NpcEntry> _byId;

    private NpcRoster(IReadOnlyList<NpcEntry> npcs, IReadOnlyDictionary<string, string>? lessonSpeakers = null, IReadOnlyList<LessonSpeaker>? entries = null)
    {
        LessonSpeakerEntries = entries ?? [];
        LessonSpeakers = lessonSpeakers ?? new Dictionary<string, string>(StringComparer.Ordinal);
        All = npcs;
        Ids = npcs.Select(static n => n.Id).ToList();
        _byId = npcs.ToDictionary(static n => n.Id, StringComparer.Ordinal);
        var homes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var npc in npcs)
        {
            foreach (var phrase in npc.Focus.Values.SelectMany(static phrases => phrases))
            {
                homes.TryAdd(phrase, npc.Id);
            }
        }

        Homes = homes;
        ScaffoldPhrases = homes.Keys.ToList();
    }

    /// <summary>
    /// The pools a lesson's file gives to a speaker (CL09): a lesson's pool is named <c>&lt;lesson&gt;.&lt;name&gt;</c>, and the NPC who says it is in the lesson's data
    /// (<c>"speakers": { "&lt;pool&gt;": "&lt;npc&gt;" }</c>), not in the pool's name. A pool of no lesson table and no NPC is the guide's.
    /// </summary>
    public IReadOnlyDictionary<string, string> LessonSpeakers { get; }

    /// <summary>Every row of every lesson's speakers table, in the lessons' order (the validator checks that a pool is in one lesson's table only, and starts with its id).</summary>
    public IReadOnlyList<LessonSpeaker> LessonSpeakerEntries { get; }

    /// <summary>The owner of the small-talk pools every NPC shares (<c>small_talk.sun</c>): no NPC and no lesson may have this id (<see cref="GameDataValidator"/>).</summary>
    public const string SharedPoolOwner = "small_talk";

    /// <summary>The NPCs, in the index's order.</summary>
    public IReadOnlyList<NpcEntry> All { get; }

    /// <summary>The NPCs' agent ids, in the index's order.</summary>
    public IReadOnlyList<string> Ids { get; }

    /// <summary>Each phrase some NPC's prompt practises, with that NPC (its home: the guide sends the learner back there to practise it).</summary>
    public IReadOnlyDictionary<string, string> Homes { get; }

    /// <summary>The phrases with a scaffold to fade: the ones an NPC's prompt practises (the four of the stall and the river).</summary>
    public IReadOnlyList<string> ScaffoldPhrases { get; }

    /// <summary>The NPC with this id, or <see langword="null"/>.</summary>
    /// <param name="id">The agent id.</param>
    public NpcEntry? Find(string id) => _byId.TryGetValue(id, out var npc) ? npc : null;

    /// <summary>The NPC whose dialogue pool this is (<see cref="NpcEntry.OwnsPool"/>, or the speaker a lesson's file gives it, <see cref="LessonSpeakers"/>), or <see langword="null"/> for a pool of no NPC.</summary>
    /// <param name="poolId">The pool id.</param>
    public NpcEntry? OwnerOfPool(string poolId)
    {
        ArgumentNullException.ThrowIfNull(poolId);
        return All.FirstOrDefault(npc => npc.OwnsPool(poolId)) ?? (LessonSpeakers.TryGetValue(poolId, out var speaker) ? Find(speaker) : null);
    }

    /// <summary>What an NPC is called (<see cref="NpcEntry.Called"/>: <c>Luz</c>), or the id itself for an NPC the data does not have: the name the English notes use.</summary>
    /// <param name="id">The agent id.</param>
    public string CalledOf(string id) => Find(id)?.Called ?? id;

    /// <summary>What an NPC is shown as (<see cref="NpcEntry.Title"/>: <c>Luz (Panadera)</c>), or the id itself for an NPC the data does not have (#52).</summary>
    /// <param name="id">The agent id.</param>
    public string TitleOf(string id) => Find(id)?.Title ?? id;

    /// <summary>The phrases a prompt practises (its NPC's focus at it), or none.</summary>
    /// <param name="prompt">The prompt's id.</param>
    public IReadOnlyList<string> FocusAt(string prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        foreach (var npc in All)
        {
            if (npc.Focus.TryGetValue(prompt, out var phrases))
            {
                return phrases;
            }
        }

        return [];
    }

    /// <summary>The NPC a phrase is at home with, or <see langword="null"/>.</summary>
    /// <param name="phraseId">The phrase sheet's id.</param>
    public string? HomeOf(string phraseId) => Homes.TryGetValue(phraseId, out var home) ? home : null;

    /// <summary>
    /// Whether a phrase is at home with an NPC: one of its prompts practises it. A phrase can be at home with two NPCs (the smith's and the farmer's
    /// <c>como-te-llamas</c>, village-plan V12b); <see cref="HomeOf"/> names the first of them in the index's order.
    /// </summary>
    /// <param name="npc">The agent id.</param>
    /// <param name="phraseId">The phrase sheet's id.</param>
    public bool IsHomeOf(string npc, string phraseId) =>
        Find(npc) is { } entry && entry.Focus.Values.Any(phrases => phrases.Contains(phraseId, StringComparer.Ordinal));

    /// <summary>Whether a phrase has a scaffold to fade (an NPC's prompt practises it).</summary>
    /// <param name="phraseId">The phrase sheet's id.</param>
    public bool HasScaffold(string phraseId) => Homes.ContainsKey(phraseId);

    /// <summary>Reads the NPCs from the bundle's verified host files.</summary>
    /// <param name="bundle">The bundle, loaded with hash verification.</param>
    /// <exception cref="InvalidDataException">A file is missing, malformed, not listed, or names another id.</exception>
    public static NpcRoster Load(ContentBundle bundle)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        List<string> ids;
        try
        {
            using var index = JsonDocument.Parse(GameData.HostText(bundle, IndexPath));
            if (index.RootElement.GetProperty("schemaVersion").GetInt32() != 1)
            {
                throw new InvalidDataException($"{IndexPath} must have schemaVersion 1.");
            }

            ids = index.RootElement.GetProperty("npcs").EnumerateArray().Select(static e => e.GetString() ?? string.Empty).ToList();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException($"{IndexPath} is malformed: {ex.Message}", ex);
        }

        if (ids.Count == 0 || ids.Distinct(StringComparer.Ordinal).Count() != ids.Count)
        {
            throw new InvalidDataException($"{IndexPath} must list each NPC once, and at least one.");
        }

        var unlisted = bundle.HostFilePaths.Where(path => path.StartsWith(Folder, StringComparison.Ordinal) && !ids.Contains(path[Folder.Length..^".json".Length], StringComparer.Ordinal)).ToList();
        if (unlisted.Count > 0)
        {
            throw new InvalidDataException($"{IndexPath} does not list the NPC file {string.Join(", ", unlisted)}.");
        }

        return new NpcRoster(ids.Select(id => Parse(Folder + id + ".json", GameData.HostText(bundle, Folder + id + ".json"), id)).ToList(), ReadLessonSpeakers(bundle, out var entries, out var suggestions), entries)
        {
            LessonSuggestions = suggestions,
        };
    }

    // Speech is built before LessonBook can resolve the lessons' line ids. Read model speakers alongside the pool speakers.
    internal IReadOnlySet<(string Npc, string Phrase)> LessonSuggestions { get; private init; } = new HashSet<(string, string)>();

    // The lessons' speakers tables (CL09): game/lessons/<id>.json "speakers": { "<pool>": "<npc>" }, in the book's order. A bundle with no lessons has none.
    private static Dictionary<string, string> ReadLessonSpeakers(ContentBundle bundle, out List<LessonSpeaker> entries, out HashSet<(string Npc, string Phrase)> suggestions)
    {
        var speakers = new Dictionary<string, string>(StringComparer.Ordinal);
        entries = [];
        suggestions = [];
        if (!bundle.HostFilePaths.Contains(GameFiles.Lessons, StringComparer.Ordinal))
        {
            return speakers;
        }

        try
        {
            using var index = JsonDocument.Parse(GameData.HostText(bundle, GameFiles.Lessons));
            foreach (var lesson in index.RootElement.GetProperty("lessons").EnumerateArray().Select(static e => e.GetString() ?? string.Empty))
            {
                var path = GameFiles.LessonsFolder + lesson + ".json";
                if (!bundle.HostFilePaths.Contains(path, StringComparer.Ordinal))
                {
                    continue;
                }

                using var file = JsonDocument.Parse(GameData.HostText(bundle, path));
                if (file.RootElement.TryGetProperty("steps", out var steps) && file.RootElement.TryGetProperty("npc", out var owner))
                {
                    foreach (var step in steps.EnumerateArray())
                    {
                        var npc = (step.TryGetProperty("npc", out var at) ? at : owner).GetString() ?? string.Empty;
                        if (step.TryGetProperty("phrase", out var phrase))
                        {
                            suggestions.Add((npc, phrase.GetString() ?? string.Empty));
                        }

                        if (step.TryGetProperty("candidates", out var candidates))
                        {
                            foreach (var candidate in candidates.EnumerateArray())
                            {
                                suggestions.Add((npc, candidate.GetProperty("phrase").GetString() ?? string.Empty));
                            }
                        }
                    }
                }

                if (file.RootElement.TryGetProperty("speakers", out var table))
                {
                    foreach (var pool in table.EnumerateObject())
                    {
                        speakers[pool.Name] = pool.Value.GetString() ?? string.Empty;
                        entries.Add(new LessonSpeaker(lesson, pool.Name, pool.Value.GetString() ?? string.Empty));
                    }
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException($"{GameFiles.Lessons} is malformed: {ex.Message}", ex);
        }

        return speakers;
    }

    /// <summary>
    /// Builds one NPC from its file's text: <c>{ "schemaVersion": 2, "id", "label", "name"?, "figure", "focus"?: { "&lt;prompt&gt;": [ "&lt;phrase&gt;" ] },
    /// "prompts": { "&lt;state&gt;" | "review": "&lt;prompt&gt;" }, "opening": { "event"?, "when": "always" | "first" | "never" }, "voice": { "speaker", "name", "speed"? },
    /// "keyWords"?: [ "&lt;noun&gt;" ] }</c>. What needs another file (a prompt that is no bundle prompt, an event no state takes) or is missing
    /// (no prompts, no voice, a voice with no name) is left to the validator, which reports every problem at once.
    /// </summary>
    /// <param name="path">The file's path, for the messages.</param>
    /// <param name="json">The file's text.</param>
    /// <param name="id">The id the file must have (its name).</param>
    /// <exception cref="InvalidDataException">The text is malformed, the id is not the file's name, or the opening or the voice is not of their shape.</exception>
    public static NpcEntry Parse(string path, string json, string id)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.GetProperty("schemaVersion").GetInt32() != SchemaVersion)
            {
                throw new InvalidDataException($"{path} must have schemaVersion {SchemaVersion}.");
            }

            if (!string.Equals(Text(root, "id", path), id, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"{path}: the NPC's id must be its file's name, '{id}'.");
            }

            var focus = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            if (root.TryGetProperty("focus", out var focusElement))
            {
                foreach (var prompt in focusElement.EnumerateObject())
                {
                    focus[prompt.Name] = prompt.Value.EnumerateArray().Select(static p => p.GetString() ?? string.Empty).ToList();
                }
            }

            var prompts = new Dictionary<string, string>(StringComparer.Ordinal);
            string? review = null;
            if (root.TryGetProperty("prompts", out var promptsElement))
            {
                foreach (var state in promptsElement.EnumerateObject())
                {
                    var prompt = state.Value.GetString() ?? string.Empty;
                    if (string.Equals(state.Name, NpcEntry.ReviewKey, StringComparison.Ordinal))
                    {
                        review = prompt;
                    }
                    else
                    {
                        prompts[state.Name] = prompt;
                    }
                }
            }

            var name = root.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
            var entry = new NpcEntry(id, Text(root, "label", path), string.IsNullOrWhiteSpace(name) ? null : name, Text(root, "figure", path), focus)
            {
                Prompts = prompts,
                ReviewPrompt = review,
                Opening = root.TryGetProperty("opening", out var opening) ? OpeningOf(opening, path) : NpcOpeningRule.Never,
                Patience = root.TryGetProperty("patience", out var patience) ? PatienceOf(patience, path) : null,
                Voice = root.TryGetProperty("voice", out var voice) ? VoiceOf(voice, path) : null,
                FreeTalkPools = root.TryGetProperty("freeTalkPools", out var freeTalk) ? freeTalk.EnumerateObject().ToDictionary(static p => p.Name, static p => p.Value.GetString() ?? string.Empty, StringComparer.Ordinal) : new Dictionary<string, string>(StringComparer.Ordinal),
                AcknowledgementPools = root.TryGetProperty("acknowledgementPools", out var acknowledgements) ? acknowledgements.EnumerateArray().Select(static p => p.GetString() ?? string.Empty).ToList() : [],
                SlotReplies = root.TryGetProperty("slotReplies", out var slotReplies) ? slotReplies.EnumerateObject().ToDictionary(static p => p.Name, p => SlotReplyOf(p.Value, path), StringComparer.Ordinal) : new Dictionary<string, SlotReply>(StringComparer.Ordinal),
                WeatherAnswers = root.TryGetProperty("weatherAnswers", out var weatherAnswers) ? weatherAnswers.EnumerateArray().Select(static p => p.GetString() ?? string.Empty).ToList() : [],
                KeyWords = root.TryGetProperty("keyWords", out var keyWords) ? keyWords.EnumerateArray().Select(static w => w.GetString() ?? string.Empty).ToList() : [],
            };
            return entry;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException($"{path} is malformed: {ex.Message}", ex);
        }
    }

    /// <summary>A roster of these NPCs (the tests' own).</summary>
    /// <param name="npcs">The NPCs, in order.</param>
    /// <param name="lessonSpeakers">The lessons' speakers tables, if the test has any.</param>
    /// <param name="entries">The rows of the lessons' speakers tables, if the test has any.</param>
    internal static NpcRoster Of(IReadOnlyList<NpcEntry> npcs, IReadOnlyDictionary<string, string>? lessonSpeakers = null, IReadOnlyList<LessonSpeaker>? entries = null) => new(npcs, lessonSpeakers, entries);

    // { "slot", "event", "values": [ "<value>" ] }
    private static SlotReply SlotReplyOf(JsonElement reply, string path) =>
        new(Text(reply, "slot", path), Text(reply, "event", path), reply.GetProperty("values").EnumerateArray().Select(static v => v.GetString() ?? string.Empty).ToList());

    // { "event"?, "when": "always" | "first" | "never" }: a rule that raises an event must name it.
    private static NpcOpeningRule OpeningOf(JsonElement opening, string path)
    {
        var when = Text(opening, "when", path) switch
        {
            "always" => OpeningWhen.Always,
            "first" => OpeningWhen.First,
            "never" => OpeningWhen.Never,
            var other => throw new InvalidDataException($"{path}: the opening's 'when' is '{other}', not always, first or never."),
        };
        if (when == OpeningWhen.Never)
        {
            return NpcOpeningRule.Never;
        }

        return new NpcOpeningRule(Text(opening, "event", path), when);
    }

    // { "misses", "afterHelp", "event", "prompt", "once"? }: the numbers are checked by the validator, which reports them with the rest of the file.
    private static NpcPatienceRule PatienceOf(JsonElement patience, string path) =>
        new(
            patience.GetProperty("misses").GetInt32(),
            patience.GetProperty("afterHelp").GetInt32(),
            Text(patience, "event", path),
            Text(patience, "prompt", path),
            patience.TryGetProperty("once", out var once) && once.GetBoolean());

    // { "speaker": <Kokoro id>, "name": "<voice>", "speed"?: 1.0, "gain"?: 1.0 }: the name may be missing here (the validator says so); the speaker, the speed
    // and the gain (V11) are numbers.
    private static NpcVoiceSpec VoiceOf(JsonElement voice, string path)
    {
        var speaker = voice.GetProperty("speaker").GetInt32();
        var speed = voice.TryGetProperty("speed", out var speedElement) ? speedElement.GetSingle() : 1.0f;
        var gain = voice.TryGetProperty("gain", out var gainElement) ? gainElement.GetSingle() : 1.0f;
        if (speaker < 0 || !(speed > 0) || !(gain > 0) || gain > MaxGain)
        {
            throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"{path}: the voice's speaker ({speaker}) must be 0 or more, its speed ({speed}) more than 0 and its gain ({gain}) more than 0 and at most {MaxGain}."));
        }

        var name = voice.TryGetProperty("name", out var nameElement) && nameElement.ValueKind == JsonValueKind.String ? nameElement.GetString()!.Trim() : string.Empty;
        return new NpcVoiceSpec(speaker, name, speed, gain);
    }

    private static string Text(JsonElement element, string name, string path) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!
            : throw new InvalidDataException($"{path}: the text '{name}' is missing or empty.");
}
