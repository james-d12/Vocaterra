using System.Globalization;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;

namespace Vocaterra.Game.Core.Dialogue;

/// <summary>An action inside the collapsible "Puedes decir" suggestions drawer (ON03).</summary>
public enum SuggestionActionKind
{
    /// <summary>Expand or fold the suggestions list.</summary>
    Toggle,

    /// <summary>Play one suggestion at normal speed in the current NPC's voice.</summary>
    PlayNormal,

    /// <summary>Play one suggestion at slow speed in the current NPC's voice.</summary>
    PlaySlow,

    /// <summary>Toggle favourite on one suggestion (earns no speaking credit).</summary>
    ToggleFavourite,

    /// <summary>Open direct practice in the journal for one suggestion.</summary>
    Practise,
}

/// <summary>A hit-tested action in the collapsible suggestions drawer (ON03).</summary>
/// <param name="Kind">Which button was hit.</param>
/// <param name="PhraseId">The target phrase id, or <see langword="null"/> for <see cref="SuggestionActionKind.Toggle"/>.</param>
public sealed record SuggestionHit(SuggestionActionKind Kind, string? PhraseId = null);

/// <summary>
/// The dialogue panel as plain state, with no engine type: whether it is open, the text box, the lines shown so far and a request to send.
/// The panel layer draws it and the game feeds it keys; keeping it here makes the typing, the focus and the turn flow testable without a window.
/// Opening it takes the keyboard from the player (<see cref="InputFocus"/>) and closing gives it back.
/// </summary>
public sealed class DialogueModel
{
    /// <summary>How many lines each NPC's page keeps (U06); older ones are dropped.</summary>
    public const int MaxLines = 200;

    // One page of lines per NPC id (U06), plain lists a later save (U08) can write; _lines is the open NPC's page.
    private readonly Dictionary<string, List<DialogueLine>> _pages = new(StringComparer.Ordinal);
    private List<DialogueLine> _lines = [];
    private readonly InputFocus _focus;
    private readonly string _openingLine;
    private readonly HashSet<string> _opened = new(StringComparer.Ordinal);
    private readonly PhraseSheet? _phrases;
    private readonly LocaleText? _locale;
    private readonly GameWords _words;
    private readonly NpcRoster _npcs;
    private readonly LocaleText _ui;
    private int _cancelled;

    /// <summary>The text of the hint line that offers typing (the watchdog, or two uncertain recognitions in a row): <c>¿Escribes?</c> (<c>game/words.json</c>).</summary>
    public string TypeOfferText => _words.TypeOffer;

    /// <summary>The speech buttons, left to right, with the target language's labels (<c>game/words.json</c>).</summary>
    public IReadOnlyList<SpeechButton> Buttons { get; }

    /// <summary>How many uncertain spoken lines in a row make the panel offer typing.</summary>
    public const int TypingOfferStreak = 2;

    /// <summary>Whether each turn adds its developer note (the verdict line); <c>--dev</c> starts it on and F3 toggles it (U01). The "Heard / Expected" line is not this note and stays.</summary>
    public bool ShowVerdictNotes { get; set; }

    /// <summary>Creates a closed panel.</summary>
    /// <param name="focus">Who has the keyboard; the model sets <see cref="InputFocus.TextEntryActive"/> while it is open.</param>
    /// <param name="openingLine">What the guide says the first time the panel opens (the prompt's text).</param>
    /// <param name="data">The game's content: the target-language words the panel draws (the buttons' labels, the offer to type) and the NPCs' labels.</param>
    /// <param name="phrases">The phrase sheet, for the heard-versus-expected line and the labels of the offered choices; without it neither is shown.</param>
    /// <param name="english">The game's English text, for the plain-English feedback after a turn (S16); without it no feedback line is added.</param>
    /// <param name="showVerdictNotes">Whether each turn adds its verdict line (the core's summary, the confidence and the milliseconds, for example
    /// <c>greet, understood, 100 %, 3.5 ms</c>). The game passes <c>--dev</c> (U01).</param>
    public DialogueModel(InputFocus focus, string openingLine, GameData data, PhraseSheet? phrases = null, LocaleText? english = null, bool showVerdictNotes = true)
    {
        ArgumentNullException.ThrowIfNull(focus);
        ArgumentNullException.ThrowIfNull(openingLine);
        ArgumentNullException.ThrowIfNull(data);
        _words = data.Words;
        _npcs = data.Npcs;
        _ui = data.Locale;
        NpcName = _npcs.TitleOf(NpcService.GuideAgent);
        Buttons = SpeechButtons.For(_words.Buttons);
        _focus = focus;
        _openingLine = openingLine;
        _phrases = phrases;
        _locale = english;
        ShowVerdictNotes = showVerdictNotes;
    }

    /// <summary>Whether the panel is open (and so has the keyboard).</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The current page of the inline lesson instructions or class offer.</summary>
    public int LessonPage { get; internal set; }

    /// <summary>Whether the opening is a delivery reply that should stand alone.</summary>
    public bool DeliveryReply { get; private set; }

    /// <summary>The NPC the panel is open on (its agent id); the guide until another NPC is opened.</summary>
    public string Npc { get; private set; } = NpcService.GuideAgent;

    /// <summary>The name of that NPC as the panel's title shows it (<c>Guía</c>, <c>Tendero</c>, <c>Aldeano</c>).</summary>
    public string NpcName { get; private set; }

    /// <summary>The text box.</summary>
    public TextEntry Entry { get; } = new();

    /// <summary>The lines sent in this conversation, typed or spoken, that Up and Down bring back into the text box; emptied when the panel opens.</summary>
    public SentLines Sent { get; } = new();

    /// <summary>The lines so far, oldest first.</summary>
    public IReadOnlyList<DialogueLine> Lines => _lines;

    /// <summary>The kept pages, one list of lines per NPC id (U06), for a later save (U08).</summary>
    public IReadOnlyDictionary<string, List<DialogueLine>> Pages => _pages;

    /// <summary>The last turn the guide took, or <see langword="null"/>.</summary>
    public GuideTurn? LastTurn { get; private set; }

    /// <summary>How long the last turn took to evaluate, in milliseconds (measured by the caller, shown in the note line); zero before any.</summary>
    public double LastTurnMilliseconds { get; private set; }

    /// <summary>The number of turns taken.</summary>
    public int TurnCount { get; private set; }

    /// <summary>Turns sent to the worker whose answer has not come back (the cancelled ones too, until their outcome arrives).</summary>
    public int Pending { get; private set; }

    /// <summary>Whether a turn that has not been cancelled is on the worker: the panel shows "Pensando…" and Esc cancels it.</summary>
    public bool IsThinking => Pending > _cancelled;

    /// <summary>Whether the panel shows the speech buttons or the text box.</summary>
    public PanelMode Mode { get; private set; } = PanelMode.Buttons;

    /// <summary>Whether the text box has the keyboard.</summary>
    public bool IsTyping => IsOpen && Mode == PanelMode.Typing;

    /// <summary>The persistent <c>Heard: «…» · Expected: «…»</c> line of the last spoken turn, or <see langword="null"/> (no spoken turn yet at this NPC, or the last turn was typed).</summary>
    public HeardLine? Heard { get; private set; }

    /// <summary>The heard line as the panel shows it, in the support language (<see cref="HeardLine.Text"/>), or <see langword="null"/>.</summary>
    public string? HeardText => Heard?.Text(_ui);

    /// <summary>Whether the collapsible "Puedes decir" suggestions list is currently expanded (ON03; folded by default).</summary>
    public bool SuggestionsExpanded { get; private set; }

    /// <summary>Selected suggestion index when the suggestions list is expanded (ON03).</summary>
    public int SelectedSuggestionIndex { get; private set; }

    /// <summary>Folds or expands the "Puedes decir" suggestions list (ON03).</summary>
    public void ToggleSuggestions()
    {
        SuggestionsExpanded = !SuggestionsExpanded;
        if (!SuggestionsExpanded)
        {
            SelectedSuggestionIndex = 0;
        }
    }

    /// <summary>Explicitly sets whether the "Puedes decir" suggestions list is expanded (ON03).</summary>
    public void SetSuggestionsExpanded(bool expanded)
    {
        SuggestionsExpanded = expanded;
        if (!expanded)
        {
            SelectedSuggestionIndex = 0;
        }
    }

    /// <summary>Moves keyboard selection across visible suggestions when expanded (ON03).</summary>
    public void MoveSuggestion(int delta, int count)
    {
        if (count <= 0)
        {
            SelectedSuggestionIndex = 0;
            return;
        }

        SelectedSuggestionIndex = Math.Clamp(SelectedSuggestionIndex + delta, 0, count - 1);
    }

    /// <summary>
    /// Whether the older lines show (U02): the panel starts each opening on the current exchange only, and the expand key (<see cref="ToggleExpanded"/>) shows the rest
    /// of the page (<see cref="MaxLines"/> lines). The book's "What I said" keeps the whole history either way.
    /// </summary>
    public bool Expanded { get; private set; }

    /// <summary>Shows or hides the older lines (U02). Opening the page starts at the newest lines.</summary>
    public void ToggleExpanded()
    {
        Expanded = !Expanded;
        ScrollBack = 0;
    }

    /// <summary>
    /// How many blocks the expanded page is scrolled back from its newest lines (U02b): 0 shows the newest, and the arrow keys change it (<see cref="ScrollOlder"/>,
    /// <see cref="ScrollNewer"/>). The panel clamps it to what fits.
    /// </summary>
    public int ScrollBack { get; private set; }

    /// <summary>Scrolls the expanded page one row towards its older lines (U02b); nothing when the page is not shown.</summary>
    public void ScrollOlder()
    {
        if (Expanded)
        {
            ScrollBack = Math.Min(ScrollBack + 1, Math.Max(0, PanelRows().Count - 1));
        }
    }

    /// <summary>Scrolls the expanded page one row towards its newest lines (U02b); nothing when the page is not shown.</summary>
    public void ScrollNewer()
    {
        if (Expanded)
        {
            ScrollBack = Math.Max(0, ScrollBack - 1);
        }
    }

    /// <summary>
    /// The one coaching line after the last turn (U02), or <see langword="null"/>: the microphone's trouble for an uncertain recognition ("ask again"), the NPC not
    /// understanding, the off-prompt note for a typed line the NPC took off its prompt, or the one recast of a slip (the turn's feedback text). Never two; it stays
    /// until the next turn.
    /// </summary>
    public string? CoachingLine { get; private set; }

    /// <summary>
    /// The index in <see cref="Lines"/> where the current exchange starts: the learner's last line (the lines before it, the prompt it answered included, are the older
    /// lines), or 0 while the learner has said nothing yet.
    /// </summary>
    public int ExchangeStart
    {
        get
        {
            for (var i = _lines.Count - 1; i >= 0; i--)
            {
                if (_lines[i].Speaker is DialogueSpeaker.Player or DialogueSpeaker.PlayerSpoken)
                {
                    return i;
                }
            }

            return 0;
        }
    }

    /// <summary>How many lines the collapsed panel leaves out (0 when expanded).</summary>
    public int HiddenLineCount => Expanded ? 0 : ExchangeStart;

    /// <summary>
    /// The rows the panel shows (U02). Expanded: every line, as they are. Collapsed: the current exchange, that is the learner's last line, the NPC's lines after it and
    /// the one <see cref="CoachingLine"/> in place of the correction, accent and plain-English feedback stack (those stay in <see cref="Lines"/>); the developer's verdict note
    /// only when <see cref="ShowVerdictNotes"/>. <see cref="PanelRow.Index"/> is the line's index in <see cref="Lines"/>, or -1 for the coaching line.
    /// </summary>
    public IReadOnlyList<PanelRow> PanelRows()
    {
        var rows = new List<PanelRow>();
        if (Expanded)
        {
            for (var i = 0; i < _lines.Count; i++)
            {
                rows.Add(new PanelRow(i, _lines[i]));
            }

            return rows;
        }

        var start = ExchangeStart;
        var spoke = start < _lines.Count && _lines[start].Speaker is DialogueSpeaker.Player or DialogueSpeaker.PlayerSpoken;
        for (var i = start; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (spoke && line.Speaker is DialogueSpeaker.Correction or DialogueSpeaker.Accent or DialogueSpeaker.English || (line.Speaker == DialogueSpeaker.Note && !ShowVerdictNotes))
            {
                continue;
            }

            rows.Add(new PanelRow(i, line));
        }

        if (CoachingLine is { } coaching)
        {
            rows.Add(new PanelRow(-1, new DialogueLine(DialogueSpeaker.Coaching, coaching)));
        }

        return rows;
    }

    /// <summary>The choices the repair ladder offered with the last turn, as buttons; empty when none.</summary>
    public IReadOnlyList<ChoiceOption> Choices { get; private set; } = [];

    /// <summary>Whether typing is on offer ("¿Escribes?"): the Escribir button is focused and Enter presses it.</summary>
    public bool TypingOffered { get; private set; }

    /// <summary>How many spoken lines in a row were uncertain recognitions.</summary>
    public int UncertainStreak { get; private set; }

    /// <summary>The index in <see cref="Lines"/> of the NPC line the Repetir or Más despacio button showed again, or -1.</summary>
    public int HighlightedLine { get; private set; } = -1;

    /// <summary>The simulation tick until which <see cref="HighlightedLine"/> is drawn highlighted.</summary>
    public long HighlightUntilTick { get; private set; }

    /// <summary>Whether the push-to-talk key is held and the microphone is recording: the panel shows "Listening…".</summary>
    public bool Listening { get; set; }

    /// <summary>Whether the speech models are not loaded, so the talk key does nothing and the hints say to type (S17b). The game sets it each frame.</summary>
    public bool SpeechUnavailable { get; set; }

    /// <summary>The English message about the microphone or the speech models (none present, silence heard), shown in the title bar until the next recording, or <see langword="null"/>.</summary>
    public string? SpeechNotice { get; set; }

    /// <summary>A scripted spoken line waiting to be submitted, or <see langword="null"/>.</summary>
    public SpeechRequest? PendingSpeech { get; private set; }

    /// <summary>The seconds of a scripted microphone recording (<c>--listen</c>) waiting to start, or <see langword="null"/>.</summary>
    public int? PendingListenSeconds { get; private set; }

    /// <summary>Whether Enter was pressed on a line: the game then evaluates it, between ticks, and calls <see cref="Submit"/>.</summary>
    public bool SubmitRequested { get; private set; }

    /// <summary>
    /// Opens the panel on the guide and gives it the keyboard. The first time, the guide's opening line is added; when the guide opens with a review
    /// question, that is added as her line (every time the panel opens with one).
    /// </summary>
    /// <param name="reviewQuestion">The review question ("¿Qué es esto?"), or <see langword="null"/> when no word is due.</param>
    public void Open(string? reviewQuestion = null)
    {
        if (IsOpen)
        {
            return;
        }

        SwitchTo(NpcService.GuideAgent, _npcs.TitleOf(NpcService.GuideAgent));
        IsOpen = true;
        Sent.Clear(); // a new conversation: Up brings back only its own lines
        Mode = PanelMode.Buttons;
        _focus.TextEntryActive = true;
        if (_opened.Add(NpcService.GuideAgent))
        {
            Add(DialogueSpeaker.Guide, _openingLine);
        }

        if (reviewQuestion is not null)
        {
            Add(DialogueSpeaker.Guide, reviewQuestion);
        }
    }

    /// <summary>
    /// Opens the panel on an NPC (S6) and gives it the keyboard. The NPC's lines are added when they came from a core host turn or delivery (every time) or
    /// when it is the first talk with this NPC or the page is empty (the prompt's text); each NPC keeps its own page (U06), so a talk with another NPC than the last shows that NPC's earlier lines. The guide's review
    /// question, when she asks one, follows her opening.
    /// </summary>
    /// <param name="opening">What the NPC says first (<c>GuideSession.OpenTalk</c>).</param>
    /// <param name="displayName">The NPC's name as the title shows it.</param>
    /// <param name="reviewQuestion">The guide's review question, or <see langword="null"/>.</param>
    /// <param name="englishNote">The English note above the review question (the second try, X04), or <see langword="null"/>.</param>
    public void Open(NpcOpening opening, string displayName, string? reviewQuestion = null, string? englishNote = null)
    {
        ArgumentNullException.ThrowIfNull(opening);
        ArgumentNullException.ThrowIfNull(displayName);
        if (IsOpen)
        {
            return;
        }

        SwitchTo(opening.Npc, displayName);
        DeliveryReply = opening.Delivered;
        LessonPage = 0;
        IsOpen = true;
        Sent.Clear(); // a new conversation: Up brings back only its own lines
        Mode = PanelMode.Buttons;
        _focus.TextEntryActive = true;
        var first = _opened.Add(opening.Npc);
        if (opening.HostTurn || opening.Delivered || first || _lines.Count == 0)
        {
            foreach (var line in opening.Lines)
            {
                Add(DialogueSpeaker.Guide, line);
            }
        }

        if (englishNote is not null)
        {
            Add(DialogueSpeaker.English, englishNote);
        }

        if (reviewQuestion is not null)
        {
            Add(DialogueSpeaker.Guide, reviewQuestion);
        }
    }

    /// <summary>
    /// Adds the lines of an opening that came after the panel was opened (S8: the shopkeeper's first question follows the key-word cards by itself).
    /// Does nothing when the panel is closed.
    /// </summary>
    /// <param name="opening">What the NPC says now.</param>
    public void AddOpening(NpcOpening opening)
    {
        ArgumentNullException.ThrowIfNull(opening);
        if (!IsOpen)
        {
            return;
        }

        foreach (var line in opening.Lines)
        {
            Add(DialogueSpeaker.Guide, line);
        }
    }

    /// <summary>
    /// Puts the NPCs' pages of a save back (U08), replacing every page: a name of a speaker this build does not know is skipped, and a page keeps its newest
    /// <see cref="MaxLines"/> lines. A <see langword="null"/> save leaves the pages empty. The first talk with an NPC after this still opens as a new session's
    /// greeting (what was opened is not saved).
    /// </summary>
    /// <param name="pages">The saved pages, or <see langword="null"/> for a save without them.</param>
    public void RestorePages(IReadOnlyList<Save.DialoguePageSave>? pages)
    {
        _pages.Clear();
        _lines = [];
        foreach (var saved in pages ?? [])
        {
            var page = new List<DialogueLine>();
            foreach (var line in saved.Lines)
            {
                if (Save.DialoguePageSave.SpeakerOf(line.Speaker) is { } speaker)
                {
                    page.Add(new DialogueLine(speaker, line.Text));
                }
            }

            if (page.Count > MaxLines)
            {
                page.RemoveRange(0, page.Count - MaxLines);
            }

            _pages[saved.Npc] = page;
        }
    }

    // A talk with another NPC than the last one switches to that NPC's page; what belongs to the last exchange resets.
    private void SwitchTo(string npc, string displayName)
    {
        if (!string.Equals(Npc, npc, StringComparison.Ordinal))
        {
            Heard = null;
            Choices = [];
            HighlightedLine = -1;
            UncertainStreak = 0;
            CoachingLine = null;
        }

        if (!_pages.TryGetValue(npc, out var page))
        {
            page = [];
            _pages[npc] = page;
        }

        _lines = page;
        Expanded = false; // each opening starts on the current exchange only (U02)
        SuggestionsExpanded = false; // ON03: suggestions start folded so the conversation stays clean
        SelectedSuggestionIndex = 0;
        Npc = npc;
        NpcName = displayName;
    }

    /// <summary>Adds a hint line from the game to the panel (for example <c>Bien. Repasa más tarde.</c>).</summary>
    public void AddHint(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Add(DialogueSpeaker.Hint, text);
    }

    /// <summary>Adds a line the open NPC says (S16: a lesson's model or question line), so it is shown, repeated and glossed like any other of the NPC's lines.</summary>
    /// <param name="text">The Spanish line.</param>
    public void AddNpcLine(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (IsOpen)
        {
            Add(DialogueSpeaker.Guide, text);
        }
    }

    /// <summary>Adds a line of English from the game (S16: a lesson's hint), drawn like the feedback after a turn.</summary>
    /// <param name="text">The English text.</param>
    public void AddEnglish(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Add(DialogueSpeaker.English, text);
    }

    /// <summary>Closes the panel, gives the keyboard back to the player and drops a pending send. The lines and the half-typed text stay.</summary>
    public void Close()
    {
        IsOpen = false;
        DeliveryReply = false;
        LessonPage = 0;
        Mode = PanelMode.Buttons;
        TypingOffered = false;
        SubmitRequested = false;
        PendingSpeech = null;
        PendingListenSeconds = null;
        Listening = false;
        SuggestionsExpanded = false;
        SelectedSuggestionIndex = 0;
        _focus.TextEntryActive = false;
    }

    /// <summary>Asks the game to record from the microphone for a number of seconds, as if the key were held (the demo's <c>--listen</c>). Does nothing when the panel is closed.</summary>
    public void RequestListen(int seconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(seconds, 1);
        if (IsOpen)
        {
            PendingListenSeconds = seconds;
        }
    }

    /// <summary>Takes the scripted recording waiting to start (and clears it), or returns <see langword="null"/>.</summary>
    public int? TakeListenRequest()
    {
        var seconds = PendingListenSeconds;
        PendingListenSeconds = null;
        return seconds;
    }

    /// <summary>Asks the game to send a scripted spoken line (the demo's <c>--wav</c> and <c>--speak</c>). Does nothing when the panel is closed.</summary>
    public void RequestSpeech(TurnSource source, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (IsOpen)
        {
            PendingSpeech = new SpeechRequest(source, value);
        }
    }

    /// <summary>Takes the scripted spoken line waiting to be sent (and clears it), or returns <see langword="null"/>.</summary>
    public SpeechRequest? TakeSpeechRequest()
    {
        var request = PendingSpeech;
        PendingSpeech = null;
        return request;
    }

    /// <summary>
    /// Takes the typed line for the worker: shows it as the player's line and counts the turn as pending. Returns <see langword="null"/>
    /// (and sends nothing) when the panel is closed or the box is blank. The answer comes back through <see cref="Complete"/>.
    /// </summary>
    public string? TakeLine()
    {
        SubmitRequested = false;
        if (!IsOpen || Entry.IsBlank)
        {
            return null;
        }

        var line = Entry.Take();
        Sent.Add(line);
        Add(DialogueSpeaker.Player, line);
        SpeechNotice = null;
        StartTurn();
        return line;
    }

    // A turn goes to the worker: the offered choices and the typing offer are answered, the panel thinks.
    private void StartTurn()
    {
        Pending++;
        Choices = [];
        TypingOffered = false;
    }

    /// <summary>Switches the panel to the text box (the Escribir button, W or Tab). The keyboard types until <see cref="EndTyping"/>.</summary>
    public void BeginTyping()
    {
        if (IsOpen)
        {
            Mode = PanelMode.Typing;
            TypingOffered = false;
        }
    }

    /// <summary>Switches the panel back to the speech buttons (Esc or Tab in the text box). What was typed stays in the box.</summary>
    public void EndTyping() => Mode = PanelMode.Buttons;

    /// <summary>
    /// Offers typing: adds the hint line <see cref="TypeOfferText"/> and focuses the Escribir button (Enter presses it). The watchdog calls it when
    /// a turn takes too long; two uncertain recognitions in a row call it too. Does nothing when the panel is closed or already typing.
    /// </summary>
    public void OfferTyping()
    {
        if (!IsOpen || Mode == PanelMode.Typing || TypingOffered)
        {
            return;
        }

        TypingOffered = true;
        Add(DialogueSpeaker.Hint, TypeOfferText);
    }

    /// <summary>
    /// Esc while "Pensando…": the turns on the worker are marked cancelled here, so the panel stops thinking at once. Their outcomes still arrive (the
    /// session dropped them) and are counted down by <see cref="Complete"/>. Returns whether there was a turn to cancel.
    /// </summary>
    public bool CancelPending()
    {
        if (!IsThinking)
        {
            return false;
        }

        _cancelled = Pending;
        TypingOffered = false;
        return true;
    }

    /// <summary>
    /// A button or a choice sent a line (the player's own line is shown as what they picked): shows it, counts the turn as pending and answers the
    /// offered choices.
    /// </summary>
    /// <param name="shown">What the panel shows as the player's line (the choice's label, "Ayuda", "No sé").</param>
    public void BeginLine(string shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        Add(DialogueSpeaker.Player, shown);
        SpeechNotice = null;
        StartTurn();
    }

    /// <summary>
    /// The text of the NPC's last line (what Repetir plays again), or <see langword="null"/> when the NPC has said nothing yet. Corrections and the
    /// game's world lines are not the NPC's speech and are skipped.
    /// </summary>
    public string? LastNpcLine
    {
        get
        {
            for (var i = _lines.Count - 1; i >= 0; i--)
            {
                if (_lines[i].Speaker == DialogueSpeaker.Guide)
                {
                    return _lines[i].Text;
                }
            }

            return null;
        }
    }

    /// <summary>Highlights the NPC's last line until the given tick (Repetir and Más despacio re-show it; S9 plays its audio).</summary>
    /// <param name="untilTick">The simulation tick the highlight ends at.</param>
    /// <returns>Whether there was a line to highlight.</returns>
    public bool HighlightLastNpcLine(long untilTick)
    {
        for (var i = _lines.Count - 1; i >= 0; i--)
        {
            if (_lines[i].Speaker == DialogueSpeaker.Guide)
            {
                HighlightedLine = i;
                HighlightUntilTick = untilTick;
                return true;
            }
        }

        return false;
    }

    /// <summary>Counts a spoken turn sent to the worker as pending (its line is shown when the answer comes back, as the recognizer heard it).</summary>
    public void BeginSpoken()
    {
        SpeechNotice = null;
        StartTurn();
    }

    /// <summary>
    /// Shows a finished turn: for a spoken one the transcript, then the verdict note and the guide's lines. A request that failed shows its
    /// problem as a hint. Returns the turn, or <see langword="null"/> when there was none.
    /// </summary>
    /// <param name="applied">What <c>GuideSession.Collect</c> returned for the request.</param>
    public GuideTurn? Complete(AppliedTurn applied)
    {
        ArgumentNullException.ThrowIfNull(applied);
        Pending = Math.Max(0, Pending - 1);
        if (applied.Outcome.Cancelled)
        {
            _cancelled = Math.Max(0, _cancelled - 1); // dropped by the session: nothing is shown, the turn never happened
            return null;
        }

        TypingOffered = false;
        if (applied.Turn is not { } turn)
        {
            Add(DialogueSpeaker.Hint, applied.Outcome.Problem ?? _ui.Ui("turnNotChecked"));
            return null;
        }

        if (turn.Input == InputKind.Spoken)
        {
            Sent.Add(turn.Line); // what was heard, for Up to bring back and correct
            Add(DialogueSpeaker.PlayerSpoken, turn.Line);
        }

        Show(turn, applied.Outcome.Timings.TotalMilliseconds);
        return turn;
    }

    /// <summary>Asks the game to send the typed line (Enter). Does nothing when the box is blank or the panel is closed.</summary>
    public void RequestSubmit()
    {
        if (IsOpen && !Entry.IsBlank)
        {
            SubmitRequested = true;
        }
    }

    /// <summary>
    /// Sends the typed line: shows it, calls <paramref name="say"/> for the guide's turn, and shows the verdict note and the guide's lines.
    /// Returns the turn, or <see langword="null"/> when the panel is closed or the box is blank.
    /// </summary>
    /// <param name="say">The game's call to the guide for one line.</param>
    /// <param name="elapsedMilliseconds">Reads how long the call took, after it returns (the caller owns the timer).</param>
    public GuideTurn? Submit(Func<string, GuideTurn> say, Func<double>? elapsedMilliseconds = null)
    {
        ArgumentNullException.ThrowIfNull(say);
        SubmitRequested = false;
        if (!IsOpen || Entry.IsBlank)
        {
            return null;
        }

        var line = Entry.Take();
        Sent.Add(line);
        Add(DialogueSpeaker.Player, line);
        var turn = say(line);
        Show(turn, elapsedMilliseconds?.Invoke() ?? 0);
        return turn;
    }

    private void Show(GuideTurn turn, double milliseconds)
    {
        LastTurn = turn;
        ScrollBack = 0;
        CoachingLine = CoachingFor(turn);
        LastTurnMilliseconds = milliseconds;
        TurnCount++;
        Heard = _phrases is null ? null : HeardLine.For(turn, _phrases);
        Choices = turn.Choices is { Count: > 0 } offered && _phrases is not null ? _phrases.OptionsFor(offered) : [];
        UncertainStreak = turn.Uncertain ? UncertainStreak + 1 : 0;
        var heard = turn.Confidence is { } confidence
            ? string.Create(CultureInfo.InvariantCulture, $"heard at {(int)Math.Round(confidence * 100, MidpointRounding.AwayFromZero)} %, ")
            : string.Empty;
        var summary = turn.Uncertain ? "not understood" : turn.Summary; // an unsure recognition has no verdict to summarize
        if (ShowVerdictNotes)
        {
            Add(DialogueSpeaker.Note, string.Create(CultureInfo.InvariantCulture, $"{heard}{summary}, {LastTurnMilliseconds:0.0} ms"));
        }

        if (turn.Feedback is not null)
        {
            Add(DialogueSpeaker.Correction, turn.Feedback);
        }

        // A turn the lesson took (S17) shows none of the guide's ordinary reply or world line: the lesson speaks for her (see GuideTurn.GuideLines).
        foreach (var reply in turn.LessonHandled ? [] : turn.Replies)
        {
            Add(DialogueSpeaker.Guide, reply);
        }

        if (turn.Repair is not null)
        {
            Add(DialogueSpeaker.Guide, turn.Repair);
        }

        if (turn.WorldLine is not null && !turn.LessonHandled)
        {
            Add(DialogueSpeaker.World, turn.WorldLine);
        }

        if (turn.FollowUp is not null)
        {
            foreach (var line in turn.FollowUp)
            {
                Add(DialogueSpeaker.Guide, line);
            }
        }

        foreach (var note in turn.AccentNotes)
        {
            Add(DialogueSpeaker.Accent, note); // under the reply: the accent the learner left out (M70)
        }

        if (_locale is not null)
        {
            foreach (var line in _locale.FeedbackFor(turn))
            {
                Add(DialogueSpeaker.English, line); // the plain-English feedback after the turn (S16, D-game-13)
            }
        }

        foreach (var note in turn.EnglishNotes)
        {
            Add(DialogueSpeaker.English, note); // the session's own note: how to hand an order over (issue #42)
        }

        if (UncertainStreak >= TypingOfferStreak)
        {
            OfferTyping();
        }
    }

    // The one coaching line of a turn (U02, U02b): the first case that applies, from the feedback text (LocaleText.FeedbackFor) or the turn's recast.
    private string? CoachingFor(GuideTurn turn)
    {
        var feedback = _locale?.FeedbackFor(turn);
        if (turn.Uncertain && turn.Input == InputKind.Spoken)
        {
            return feedback?.FirstOrDefault(); // ask again: the microphone, not your Spanish (D-game-9)
        }

        if (!turn.Taken)
        {
            return feedback?.FirstOrDefault(); // not understood
        }

        if (turn.OffPromptIntent is not null && turn.Input == InputKind.Typed && !turn.LessonHandled)
        {
            return _ui.Ui("coachOffPrompt");
        }

        if (turn.Feedback is not null)
        {
            return turn.Feedback; // a slip: the NPC's one recast
        }

        return turn.Errors.Count > 0 && feedback is { Count: > 1 } ? feedback[1] : null;
    }

    private void Add(DialogueSpeaker speaker, string text)
    {
        _lines.Add(new DialogueLine(speaker, text));
        if (_lines.Count > MaxLines)
        {
            var dropped = _lines.Count - MaxLines;
            _lines.RemoveRange(0, dropped);
            HighlightedLine = HighlightedLine < dropped ? -1 : HighlightedLine - dropped;
        }
    }
}
