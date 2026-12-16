using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Session;

namespace Vocaterra.Game.Core.Language.Book;

/// <summary>
/// Plain state for direct in-journal practice (ON02): started from a phrase, a correction in What I said, or a favourite;
/// returns cleanly to the exact same journal entry afterwards without opening a live NPC turn or affecting coins/items/quests.
/// </summary>
public sealed class JournalPracticeModel
{
    /// <summary>Whether push-to-talk is recording this answer.</summary>
    public bool Listening { get; internal set; }

    /// <summary>The submitted recording waiting for grading.</summary>
    public long? Pending { get; internal set; }

    /// <summary>Speech availability or capture feedback.</summary>
    public string? Notice { get; internal set; }

    /// <summary>Whether direct practice is currently active inside the open book.</summary>
    public bool IsActive { get; private set; }

    /// <summary>The phrase id being practised, or <see langword="null"/>.</summary>
    public string? PhraseId { get; private set; }

    /// <summary>The model Spanish text for the target phrase.</summary>
    public string Spanish { get; private set; } = string.Empty;

    /// <summary>The English cue shown to the player.</summary>
    public string English { get; private set; } = string.Empty;

    /// <summary>Optional speaker recording id for the target phrase.</summary>
    public string? SpeakId { get; private set; }

    /// <summary>Whether the player revealed the Spanish help before answering (keeps assisted and independent attempts distinct).</summary>
    public bool Assisted { get; private set; }

    /// <summary>The journal page to return to when practice closes.</summary>
    public BookPage ReturnPage { get; private set; }

    /// <summary>The scroll offset to restore on return.</summary>
    public int ReturnOffset { get; private set; }

    /// <summary>The selected entry index to restore on return.</summary>
    public int ReturnSelected { get; private set; }

    /// <summary>True when practising the selected row, which may move to another section on success.</summary>
    internal bool FromSelection { get; set; }

    /// <summary>The original history entry on What I said.</summary>
    internal long? ReturnInputId { get; set; }

    /// <summary>The text input buffer for typed practice.</summary>
    public TextEntry Entry { get; } = new();

    /// <summary>The outcome of the most recent attempt, or <see langword="null"/> before submitting.</summary>
    public PracticeOutcome? LastOutcome { get; private set; }

    /// <summary>Hit rectangle for the Submit button on the right page (updated on draw).</summary>
    public BookRect SubmitHit { get; set; }

    /// <summary>Hit rectangle for the Help toggle button on the right page (updated on draw).</summary>
    public BookRect HelpHit { get; set; }

    /// <summary>Hit rectangle for the Back/Done button on the right page (updated on draw).</summary>
    public BookRect BackHit { get; set; }

    /// <summary>Starts practicing a phrase directly in the journal, remembering the exact return entry.</summary>
    public void Start(PhraseRow row, string? speakId, BookPage returnPage, int returnOffset, int returnSelected, bool showHelp = false)
    {
        ArgumentNullException.ThrowIfNull(row);
        IsActive = true;
        PhraseId = row.Id;
        Spanish = row.Spanish;
        English = row.English;
        SpeakId = speakId;
        Assisted = showHelp;
        ReturnPage = returnPage;
        ReturnOffset = returnOffset;
        ReturnSelected = returnSelected;
        LastOutcome = null;
        Entry.Clear();
    }

    /// <summary>Reveals the Spanish model phrase (marks the attempt as assisted).</summary>
    public void RevealHelp()
    {
        if (IsActive)
        {
            Assisted = true;
        }
    }

    /// <summary>Records the graded outcome of one attempt and clears the input box for another try if desired.</summary>
    public void RecordOutcome(PracticeOutcome outcome)
    {
        LastOutcome = outcome ?? throw new ArgumentNullException(nameof(outcome));
        Notice = null;
        if (outcome.Correction is not null)
        {
            Assisted = true; // subsequent attempts now have a model
        }
        Entry.Clear();
    }

    /// <summary>Ends direct practice so the journal returns to the saved entry.</summary>
    public void Close()
    {
        IsActive = false;
        Listening = false;
        Pending = null;
        FromSelection = false;
        ReturnInputId = null;
        Notice = null;
        PhraseId = null;
        Spanish = string.Empty;
        English = string.Empty;
        SpeakId = null;
        Assisted = false;
        LastOutcome = null;
        Entry.Clear();
    }
}
