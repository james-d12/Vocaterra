using Vocaterra.Game.Core.Activities;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Crafting;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tip;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.Morphology;

namespace Vocaterra.Game.Core.Session;

/// <summary>
/// An arrow the guide put out: it points at a place until the player gets there or closes it.
/// </summary>
/// <param name="Place">The word the arrow shows: the noun the player asked about (<c>árbol</c>), or the label of a place of the scene (<c>tienda</c>).</param>
/// <param name="Target">The tile or block it points at.</param>
/// <param name="Quiz">Whether it is the guide's review question: the front-end then hides the noun, which is the answer.</param>
/// <param name="Point">The scene's name of the place it points at (<c>stall</c>, village-plan V02), which its arrival is logged with; <see langword="null"/> for an arrow on a noun's block.</param>
public sealed record PointerMarker(string Place, GuideCell Target, bool Quiz = false, string? Point = null);

/// <summary>
/// The guide's review question in progress: she pointed at an example of a due word and asked what it is. The player's answer is graded
/// against <see cref="Target"/> (the pointed cell), not against the mouse cursor.
/// </summary>
/// <param name="Lemma">The due word whose example she pointed at.</param>
/// <param name="Target">The cell of the example (the nearest to the player when the dialogue opened).</param>
/// <param name="Question">What she asks (<c>¿Qué es esto?</c>).</param>
public sealed record GuideReview(string Lemma, GuideCell Target, string Question);

/// <summary>A turn the worker finished and <see cref="GuideSession.Collect"/> applied.</summary>
/// <param name="Outcome">The request, the turn (or why there is none) and the timings.</param>
/// <param name="Words">What the turn did to the learner's word counts, or <see langword="null"/> when there was no turn.</param>
public sealed record AppliedTurn(TurnOutcome Outcome, WordTurnResult? Words)
{
    /// <summary>Journal feedback, graded and credited once on collection.</summary>
    public PracticeOutcome? Practice { get; init; }

    /// <summary>The turn, or <see langword="null"/> when the request failed.</summary>
    public GuideTurn? Turn => Outcome.Turn;
}

/// <summary>
/// The part of a running game that the NPCs and the learner share, whatever the world is: the conversations (<see cref="NpcService"/>), the
/// word counts, the arrow, the review question, the stored time, the turn worker and the game events (<see cref="Events"/>). The 3D scene derives from it (<see cref="VoxelSession"/>):
/// a derived class says where the player is, what the facts are and what the state digest is; everything else is here.
/// </summary>
/// <remarks>
/// <para>
/// <b>Time.</b> The stored time the core sees is a fixed start (<see cref="StartedAt"/>, Unix seconds, passed in) plus the game's ticks
/// (<c>Tick / 60</c> seconds) plus the skipped seconds. Nothing here reads the clock, so a scripted run gives the same turns on every machine.
/// </para>
/// <para>
/// <b>Words.</b> Every turn is counted in <see cref="Words"/> (the learner's progress with the catalogue nouns, D-game-6) with the
/// <see cref="Credit"/> rules for the kind of input of the turn and the stored time of the turn (spaced uses, D-game-6 as amended).
/// </para>
/// <para>
/// <b>Talking to an NPC (S6).</b> <see cref="OpenTalk"/> starts a talk with any NPC of <c>game/npcs.json</c>: the NPC's opening is a core
/// host turn when its state has one, and what the NPC's host events mean in the world (an item, the arrow) is applied by the derived class
/// (<see cref="ApplyHostEvents"/>), in the order the turns were submitted. Every phrase of the phrase sheet a turn uses, every world event and every
/// voice event is appended to <see cref="Events"/> for the phrase progress (S8) and the session log (S11).
/// </para>
/// <para>
/// <b>Turns on a worker (P5).</b> After <see cref="StartWorker"/> a turn is <i>submitted</i> (<see cref="SubmitTyped"/>, <see cref="SubmitClip"/>,
/// <see cref="SubmitWav"/>, <see cref="SubmitSpeak"/>) and the frame goes on: the stored time, the state digest, a copy of the world around the
/// player and a copy of the inventory are captured at the submission; a dedicated thread (<see cref="TurnWorker"/>) evaluates, and
/// <see cref="Collect"/> applies the finished turns on the caller's thread, in the order they were submitted. Nothing here blocks.
/// <see cref="Say"/> is the synchronous path (tests and the console host's sibling): do not mix it with the worker.
/// </para>
/// </remarks>
public abstract partial class GuideSession : IDisposable
{
    /// <summary>The line the help button sends (<c>ayuda</c>, <c>game/words.json</c>; the intent <c>ask_help</c> is allowed at every prompt).</summary>
    public string HelpLine => Data.Words.HelpLine;

    /// <summary>The line the "I don't know" button sends (<c>no sé</c>, <c>game/words.json</c>; the intent <c>dont_know</c> is allowed at every prompt).</summary>
    public string DontKnowLine => Data.Words.DontKnowLine;

    /// <summary>The start time used when a caller gives none: 2025-10-09 08:53:20 UTC, the time the console host's one-shot runs use.</summary>
    public const long DefaultStartedAt = 1_760_000_000;

    private readonly NpcService _npcs;
    private readonly IGuideFacts _liveFacts;
    private readonly List<GameEvent> _events = [];
    private readonly Dictionary<string, RepairKind?> _lastRepair = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _lastLine = new(StringComparer.Ordinal);
    private readonly Dictionary<VoiceEventKind, int> _voiceCounts = [];
    private int _spokenTurns;
    private int _typedTurns;
    private readonly List<(string Npc, string Skill)> _deferredSkills = [];
    private TurnWorker? _worker;
    private long _nextTurnId = 1;
    private IReadOnlyList<WordCard> _keyWordCards = [];
    private bool _keyWordsPending;
    private readonly SortedSet<string> _keyWordsTaught = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _met = new(StringComparer.Ordinal);
    private long _keyWordsStart;
    private NpcOpening? _delayedOpening;
    private bool _meetPending; // Z06c: the talk just opened is the player's first with this NPC
    private bool _firstTalk; // Z11: the same, kept until the talk ends (a lesson step reads it; _meetPending is spent when the NPC has spoken)
    private bool _talkOpen;
    private PhraseReview? _retry;

    /// <summary>
    /// The shared part of a game, on the game's loaded content.
    /// </summary>
    /// <param name="data">The game's content (<see cref="GameData.Load"/>): the bundle and every game file read from it.</param>
    /// <param name="worldSeed">The world seed: it generates the world and seeds the conversation's random draws.</param>
    /// <param name="startedAt">The stored time at tick 0, in Unix seconds.</param>
    /// <param name="liveFacts">What the guide can say about the world as it is now (read on the simulation's thread).</param>
    /// <param name="playSession">The number of this play session (1 for a new game; the saves of S10 will bump it on each load).</param>
    /// <param name="credit">The credit per kind of input and the gaps; <see cref="CreditRules.Default"/> (typed half, spoken full) when <see langword="null"/>.</param>
    /// <param name="lessons">The lessons to run instead of the bundle's <c>game/lessons.json</c> (the tests' own), or <see langword="null"/> for the bundle's.</param>
    /// <param name="places">The places of the scene the NPCs' directions can name (village-plan V02), or <see langword="null"/> for none.</param>
    protected GuideSession(
        GameData data,
        ulong worldSeed,
        long startedAt,
        IGuideFacts liveFacts,
        int playSession,
        CreditRules? credit,
        LessonBook? lessons = null,
        ScenePlaces? places = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(liveFacts);
        Data = lessons is null ? data : data.WithLessons(lessons);
        Bundle = data.Bundle;
        Nouns = data.Nouns;
        Credit = credit ?? CreditRules.Default;
        WorldSeed = worldSeed;
        StartedAt = startedAt;
        Recipes = data.Recipes;
        Words = new WordProgress(Nouns, playSession);
        Phrases = data.Phrases;
        Locale = data.Locale;
        Glosses = data.Glosses;
        var book = Data.Lessons;
        PhraseProgress = new PhraseProgress(Phrases, playSession, data.Npcs.ScaffoldPhrases.Concat(book.TaughtPhrases).Concat(data.Procedures.Procedures.SelectMany(static p => p.Rows))); // W06: every instruction row of a procedure is a scaffold
        Procedures = new ProcedureRunner(data.Procedures, data.Stations, Nouns, PhraseProgress, Credit, worldSeed);
        Diary = new DayLog(() => Day);
        Lessons = new LessonRunner(this, book, Locale, new TypedUtteranceEvaluator(data.Bundle)); // Z02c: the phrases' own negation is read at the step's prompt
        Support = new PhraseSupport(Phrases, PhraseProgress, Bundle, data.Npcs, Locale, null); // every scaffold phrase has its card from rung 1, whether or not a class taught it (L01)
        Deck = new ReviewDeck(this);
        Tips = new TipFeed(this, Data.Tips);
        _liveFacts = liveFacts;
        _npcs = new NpcService(Data, liveFacts, worldSeed, new StoredTimestamp(startedAt), places);
    }

    /// <summary>Raised on the caller's thread after each finished turn is applied by <see cref="Collect"/>, once its events are in <see cref="Events"/> (the session log, S11).</summary>
    public event Action<AppliedTurn>? Applied;

    /// <summary>The game's content: the bundle and every game file read from it (the session's own lessons when a test gave some).</summary>
    public GameData Data { get; }

    /// <summary>
    /// The player's name (Z02): the one place the lesson and locale code read it from. It is the name <see cref="Data"/> was made for (<see cref="Content.GameData.ForPlayer"/>), set when the world starts and never changed after, so it is
    /// read-only; the save holds it.
    /// </summary>
    public string PlayerName => Data.Locale.Player;

    /// <summary>The content bundle.</summary>
    public ContentBundle Bundle { get; }

    /// <summary>The credit a correct use earns per kind of input, and the gaps between credited uses (D-game-6).</summary>
    public CreditRules Credit { get; private set; }

    /// <summary>
    /// Changes the credit rules for the turns and acts that follow (the menu's typed-credit test setting, <c>--typed-credit</c> at run time). The records already made are kept:
    /// only the credit a later use earns changes. The rules are not part of a save.
    /// </summary>
    /// <param name="credit">The new rules.</param>
    public void SetCredit(CreditRules credit)
    {
        ArgumentNullException.ThrowIfNull(credit);
        Credit = credit;
        Procedures.SetCredit(credit);
    }

    /// <summary>The worker that evaluates submitted turns, or <see langword="null"/> before <see cref="StartWorker"/>.</summary>
    public TurnWorker? Worker => _worker;

    /// <summary>Submitted turns not yet applied by <see cref="Collect"/> (the guide is thinking).</summary>
    public int PendingTurns => _worker?.Pending ?? 0;

    /// <summary>The noun catalogue: which tile or block is which noun, and each noun's article and gender.</summary>
    public NounCatalog Nouns { get; }

    /// <summary>The crafting recipes of the bundle.</summary>
    public RecipeBook Recipes { get; }

    /// <summary>The phrase sheet (<c>game/phrases.json</c>): the expected phrase of a prompt, the labels of the offered choices.</summary>
    public PhraseSheet Phrases { get; }

    /// <summary>The learner's progress with the catalogue nouns, fed from every turn.</summary>
    public WordProgress Words { get; }

    /// <summary>
    /// The learner's progress with the phrases of the phrase sheet (S8): the counts and the support level of each row, fed from every
    /// <see cref="PhraseUse"/> this session logs.
    /// </summary>
    public PhraseProgress PhraseProgress { get; }

    /// <summary>What the dialogue panel shows by way of support for the prompt it is on: the cards, the audio-only state and the sounds to play (S8).</summary>
    public PhraseSupport Support { get; }

    /// <summary>The learner's support language (S16, D-game-13; the locale bundle since C03): the controls, the tips, the bilingual objective, the glosses under the NPCs' lines and the feedback after a turn.</summary>
    public LocaleText Locale { get; }

    /// <summary>The lessons (S16): the data-driven sequences attached to the NPCs, and the runner that walks the learner through them.</summary>
    public LessonRunner Lessons { get; }

    /// <summary>What the player did today and yesterday (DY01, the diary's day log): fed by every event <see cref="Log"/> takes, kept by the save.</summary>
    public DayLog Diary { get; }

    /// <summary>The diary's answered questions and replies across days (DY03, DY05): kept in the save and shown on the diary's pages.</summary>
    public DiaryJournal DiaryJournal { get; } = new();

    /// <summary>The diary's one active plan (DY04): made from <c>diary.plan</c>, kept the next day for a toast and stamina top-up, and asked about in the preterite.</summary>
    public DiaryPlanTracker DiaryPlan { get; } = new();

    /// <summary>The verbs' English (S20, the book's Verbs page).</summary>
    public VerbGlosses Glosses { get; }

    /// <summary>The definite article of a noun from its gender and lemma (<c>el</c> for the feminine <c>agua</c>), as the bundle's morphology gives it (S20).</summary>
    /// <param name="gender">The lexicon's gender (<c>m</c> or <c>f</c>).</param>
    /// <param name="lemma">The noun.</param>
    public string DefiniteArticle(string gender, string lemma) => Bundle.LanguageMorphology.Article(Definiteness.Definite, gender, "sg", lemma);

    /// <summary>
    /// The learner's record (S19): every line the game took (a dialogue turn, a lesson line, a check answer), in order, and the word record folded from them.
    /// Fed on the caller's thread by <see cref="Apply"/>; the book reads it.
    /// </summary>
    public LearnerRecord Learner { get; } = new();

    /// <summary>
    /// The phrases said "no sé" to that wait for a second try in this session (X04, R02). Each is asked at most once, at the next talk with its NPC.
    /// </summary>
    public RetryQueue Retries { get; } = new();

    /// <summary>
    /// The English note for the second try asked at the talk just opened (<c>Let's try that one again: …</c>), or <see langword="null"/> when none was asked. The
    /// front-end shows it above the guide's request (English, never spoken).
    /// </summary>
    public string? RetryNote { get; private set; }

    /// <summary>The first-time tips (S16): English text shown once each when something happens for the first time.</summary>
    public TipFeed Tips { get; }

    /// <summary>
    /// The support language to draw under an NPC's line, or <see langword="null"/> when there is none or it is not due: the locale's gloss of the line (by its
    /// speech-line id, or the lesson's translation of it), shown while the phrase in play is at the support rung or the help key was pressed, and always for
    /// a line no phrase of the prompt is practising (S16, <see cref="PhraseSupport.EnglishForLines"/>).
    /// </summary>
    /// <param name="npc">The NPC that says the line.</param>
    /// <param name="spanish">The line as the panel shows it.</param>
    public string? SupportForNpcLine(string npc, string spanish)
    {
        ArgumentNullException.ThrowIfNull(npc);
        ArgumentNullException.ThrowIfNull(spanish);
        if (Lessons.HoldsEnglishOf(spanish))
        {
            return null; // a listen step's quiz (Z04b): the gloss waits for the answer
        }

        var support = Data.SupportForLine(npc, spanish) ?? Lessons.TranslationOf(spanish);
        return support is not null && Support.EnglishForLines ? support : null;
    }

    /// <summary>The guide's review of a due phrase in progress (S8), or <see langword="null"/>.</summary>
    public PhraseReview? PhraseReview { get; private set; }

    /// <summary>What the guide says to start a review: the word review's question, or the request line of the phrase review; <see langword="null"/> when none is open.</summary>
    public string? ReviewLine => Review?.Question ?? PhraseReview?.Request;

    /// <summary>
    /// The day of the village (V12c, V25): the session that lessons, objectives, orders, unlocks and the check battery follow. A save keeps it as it is and a load puts it
    /// back; only a sleep at the player's fire (or the test aids <c>--sleep</c> and <c>--skip-to-session</c>) moves it.
    /// </summary>
    public int Day { get; set; } = 1;

    /// <summary>
    /// The sitting (V25): the play session of the phrase-credit spacing rule, which a launch, a load and a sleep each begin (S10). Setting it sets the words' and the phrases'
    /// session, so a use in a new sitting bypasses the spacing gap. A save keeps it; a save from before V25 continues from its day.
    /// </summary>
    public int Sitting
    {
        get => Words.Session;
        set
        {
            Words.Session = value;
            PhraseProgress.Session = value;
        }
    }

    /// <summary>The learner asked to practise a lesson again from the book (S26): the 3D scene points the beacon at the lesson's NPC. The base game has no beacon.</summary>
    /// <param name="npc">The lesson's NPC.</param>
    internal virtual void LessonReplayAsked(string npc)
    {
    }

    /// <summary>The ticks the stall's key-word cards stand alone before the shopkeeper's first question (two and a half seconds).</summary>
    public const long KeyWordTicks = 150;

    // The prompt the support follows while a lesson step of the mayor or the shopkeeper asks for no phrase (S26): the guide's open prompt, which no phrase row uses.
    private const string QuietPrompt = "guide.open";

    /// <summary>
    /// The key words an NPC teaches before its first exchange (brief step 4), from its NPC file (village-plan V01; <c>game/words.json</c> before): the shopkeeper's are the
    /// nouns of the first request and the bread. Empty for an NPC that has none, or no such NPC.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    public IReadOnlyList<string> KeyWordsOf(string npc) => Data.Npcs.Find(npc)?.KeyWords ?? [];

    /// <summary>The key-word cards on show: from the first time the panel of an NPC with key words opens (S8) until that talk ends; empty otherwise.</summary>
    public IReadOnlyList<WordCard> KeyWordCards => _keyWordCards;

    /// <summary>Whether the key-word cards are on show alone, before the NPC's first question (the opening follows by itself after <see cref="KeyWordTicks"/>).</summary>
    public bool KeyWordsPending => _keyWordsPending;

    /// <summary>The nouns whose word card has been shown (a pickup, a craft or the key words): a card is shown once per noun.</summary>
    protected ISet<string> CardedNouns { get; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>What the last turn changed in the word counts: the nouns it credited and the nouns it made known (null before the first turn).</summary>
    public WordTurnResult? LastWordTurn { get; private set; }

    /// <summary>The world seed.</summary>
    public ulong WorldSeed { get; }

    /// <summary>The stored time at tick 0, in Unix seconds.</summary>
    public long StartedAt { get; }

    /// <summary>The conversations with the NPCs: each one's state, the learner model and the repeat counts (the guide's are <see cref="NpcService.Context"/>).</summary>
    public NpcService Conversation => _npcs;

    /// <summary>The phrase uses, voice events and world events so far, in the order they happened (an in-memory list for S8 and S11).</summary>
    public IReadOnlyList<GameEvent> Events => _events;

    /// <summary>The NPC the panel is open on (the one the next typed or spoken line goes to); the guide until <see cref="OpenTalk"/> says otherwise.</summary>
    public string CurrentNpc { get; private set; } = NpcService.GuideAgent;

    /// <summary>The arrow now on screen, or <see langword="null"/>.</summary>
    public PointerMarker? Pointer { get; protected set; }

    /// <summary>The stored seconds added by <see cref="SkipTime"/> on top of the stepped game time.</summary>
    public long SkippedSeconds { get; private set; }

    /// <summary>The stored time now: the start plus the seconds of game time that have been stepped plus the skipped seconds.</summary>
    public StoredTimestamp StoredTime => new(StartedAt + (Tick / VoxelSimulation.TicksPerSecond) + SkippedSeconds);

    /// <summary>The review question in progress, or <see langword="null"/>.</summary>
    public GuideReview? Review { get; private set; }

    /// <summary>The game's tick count now (the front-end stamps its highlights with it; the session logs its events at it).</summary>
    public long CurrentTick => Tick;

    /// <summary>The line the guide says when the dialogue opens (<c>PromptSpec.Text</c> of the prompt).</summary>
    public string OpeningLine => _npcs.OpeningLine;

    /// <summary>Whether the camp objective is complete (the guide then makes her transfer offer when the player talks to her). The 3D scene overrides it.</summary>
    protected virtual bool ObjectiveComplete => false;

    /// <summary>The game's tick count (the simulation's own tick: 60 per second of game time).</summary>
    protected abstract long Tick { get; }

    /// <summary>Where the player stands, for the guide's facts.</summary>
    protected abstract GuideViewpoint Viewpoint { get; }

    /// <summary>What the player carries now (read on the simulation's thread).</summary>
    protected abstract Inventory LiveInventory { get; }

    /// <summary>A copy of the world around the player as the facts of one turn (the worker reads it while the simulation goes on).</summary>
    protected abstract IGuideFacts SnapshotFacts();

    /// <summary>The game's digest of the rest of its state, copied into the replay record of a turn.</summary>
    protected abstract string StateDigest();

    /// <summary>The dialogue key of the weather now (E07): an NPC's answer to «¿Qué tiempo hace?» takes its pool from it. <see langword="null"/> for a session with no weather.</summary>
    protected virtual string? WeatherKey => null;

    /// <summary>The facts the guide was built with: the world as it is now.</summary>
    protected IGuideFacts LiveFacts => _liveFacts;

}
