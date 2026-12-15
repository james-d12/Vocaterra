using Vocaterra.Game.Core.Input;

namespace Vocaterra.Game.Core.Diary;

/// <summary>The two tabs of the diary (DY05, diary-plan 3.6): today's log and guided questions, or past days' entries.</summary>
public enum DiaryTab
{
    /// <summary>Today's events on the left page and today's guided questions on the right page.</summary>
    Today,

    /// <summary>Past days newest first on the left page and the selected day's Q&amp;A entries with speaker buttons on the right page.</summary>
    Entries,
}

/// <summary>An engine-free rectangle on the interface canvas for diary hit testing (DY05).</summary>
/// <param name="X">Left edge in canvas pixels.</param>
/// <param name="Y">Top edge in canvas pixels.</param>
/// <param name="Width">Width in canvas pixels.</param>
/// <param name="Height">Height in canvas pixels.</param>
public readonly record struct DiaryBox(int X, int Y, int Width, int Height)
{
    /// <summary>Whether the point (<paramref name="x"/>, <paramref name="y"/>) lies inside this box.</summary>
    public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}

/// <summary>A clickable speaker button drawn on the diary's page (DY05): its screen box and recording line id.</summary>
/// <param name="Box">The button's rectangle on the interface canvas.</param>
/// <param name="LineId">The speech recording id (<c>prompt.diary.ate_today</c>, <c>diary.reply.true.1</c>).</param>
public sealed record DiarySpeakerHit(DiaryBox Box, string LineId);

/// <summary>A clickable tab or day row drawn on the diary's page (DY05).</summary>
/// <param name="Box">The target's rectangle on the interface canvas.</param>
/// <param name="Index">The tab index (0 = Today, 1 = Entries) or day index.</param>
public sealed record DiaryIndexHit(DiaryBox Box, int Index);

/// <summary>A clickable Spanish answer suggestion chip drawn on the diary's page.</summary>
/// <param name="Box">The chip's rectangle on the interface canvas.</param>
/// <param name="Text">The suggested Spanish answer text.</param>
public sealed record DiarySuggestionHit(DiaryBox Box, string Text);

/// <summary>
/// The diary screen's state (DY01, DY03, DY05): whether it is open, active tab (<see cref="DiaryTab"/>), scroll offsets, selected day on
/// the Entries tab, today's guided questions, typing/listening/thinking state, and clickable hit regions populated on draw. Plain values; no clock.
/// </summary>
public sealed class DiaryModel
{
    private readonly List<DiaryQuestion> _questions = [];

    /// <summary>Whether the diary is on screen.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Which tab is open: Today (write) or Entries (past days).</summary>
    public DiaryTab Tab { get; private set; } = DiaryTab.Today;

    /// <summary>The first line of the left page on screen (lines, not pixels).</summary>
    public int Offset { get; private set; }

    /// <summary>The first line of the right page on screen (lines, not pixels).</summary>
    public int RightOffset { get; private set; }

    /// <summary>The selected day index on the Entries tab (0 = newest day).</summary>
    public int SelectedDayIndex { get; private set; }

    /// <summary>Today's guided questions, chosen when the diary opened.</summary>
    public IReadOnlyList<DiaryQuestion> Questions => _questions;

    /// <summary>The zero-based index of the current question in <see cref="Questions"/>, or <c>Questions.Count</c> when all have been answered or skipped.</summary>
    public int QuestionIndex { get; private set; }

    /// <summary>The current unanswered question, or <see langword="null"/> when all questions for today are done.</summary>
    public DiaryQuestion? CurrentQuestion => QuestionIndex >= 0 && QuestionIndex < _questions.Count ? _questions[QuestionIndex] : null;

    /// <summary>The text box for typing a Spanish answer.</summary>
    public TextEntry Entry { get; } = new();

    /// <summary>Whether the player is typing into the answer box.</summary>
    public bool IsTyping { get; private set; }

    /// <summary>Whether the microphone is recording a spoken answer.</summary>
    public bool Listening { get; set; }

    /// <summary>Whether an answer is currently being graded on the turn worker.</summary>
    public bool Thinking => PendingRequestId is not null;

    /// <summary>The turn request id currently waiting on the worker, or <see langword="null"/>.</summary>
    public long? PendingRequestId { get; private set; }

    /// <summary>An English notice under the answer box (voice unavailable, line not understood), or <see langword="null"/>.</summary>
    public string? Notice { get; set; }

    /// <summary>Whether the English gloss of the current question is shown (after asking for help).</summary>
    public bool ShowEnglish { get; set; }

    /// <summary>The tab buttons drawn on the last frame (for mouse clicks).</summary>
    public List<DiaryIndexHit> TabHits { get; } = [];

    /// <summary>The day rows drawn on the Entries tab on the last frame (for mouse clicks).</summary>
    public List<DiaryIndexHit> DayHits { get; } = [];

    /// <summary>The speaker buttons drawn on the right page on the last frame (for mouse clicks).</summary>
    public List<DiarySpeakerHit> SpeakerHits { get; } = [];

    /// <summary>The clickable answer suggestion chips drawn on the right page on the last frame.</summary>
    public List<DiarySuggestionHit> SuggestionHits { get; } = [];

    /// <summary>The answer text box rectangle drawn on the last frame (clicking it starts typing), or <see langword="null"/> when not shown.</summary>
    public DiaryBox? InputBoxHit { get; set; }

    /// <summary>The skip-question button rectangle drawn on the last frame, or <see langword="null"/> when not shown.</summary>
    public DiaryBox? SkipButtonHit { get; set; }

    /// <summary>Opens the diary at the top of the requested tab.</summary>
    /// <param name="tab">Which tab to open on (default <see cref="DiaryTab.Today"/>).</param>
    public void Open(DiaryTab tab = DiaryTab.Today)
    {
        IsOpen = true;
        Tab = tab;
        Offset = 0;
        RightOffset = 0;
        SelectedDayIndex = 0;
        Notice = null;
        ShowEnglish = false;
    }

    /// <summary>Closes the diary and stops any typing or listening state.</summary>
    public void Close()
    {
        IsOpen = false;
        IsTyping = false;
        Listening = false;
        Notice = null;
        ShowEnglish = false;
        Entry.Clear();
    }

    /// <summary>Switches between the Today and Entries tabs, resetting scroll offsets.</summary>
    /// <param name="tab">The tab to show.</param>
    public void SwitchTab(DiaryTab tab)
    {
        if (Tab == tab)
        {
            return;
        }

        Tab = tab;
        Offset = 0;
        RightOffset = 0;
        IsTyping = false;
    }

    /// <summary>Selects a day on the Entries tab (clamped to available days) and resets right-page scroll.</summary>
    /// <param name="index">The zero-based day index (0 = newest).</param>
    /// <param name="count">How many days have entries.</param>
    public void SelectDay(int index, int count)
    {
        var clamped = count <= 0 ? 0 : Math.Clamp(index, 0, count - 1);
        if (clamped != SelectedDayIndex)
        {
            SelectedDayIndex = clamped;
            RightOffset = 0;
        }
    }

    /// <summary>Moves the selected day on the Entries tab by <paramref name="delta"/>.</summary>
    /// <param name="delta">Signed step (-1 older/up or +1 newer/down).</param>
    /// <param name="count">How many days have entries.</param>
    public void MoveDay(int delta, int count) => SelectDay(SelectedDayIndex + delta, count);

    /// <summary>Loads today's guided questions and positions the cursor at the first unanswered one.</summary>
    /// <param name="questions">The questions chosen for today.</param>
    /// <param name="startIndex">The index of the first unanswered question (or <c>questions.Count</c> if all are answered).</param>
    public void SetQuestions(IReadOnlyList<DiaryQuestion> questions, int startIndex)
    {
        ArgumentNullException.ThrowIfNull(questions);
        _questions.Clear();
        _questions.AddRange(questions);
        QuestionIndex = Math.Clamp(startIndex, 0, _questions.Count);
        ShowEnglish = false;
        Notice = null;
    }

    /// <summary>Moves to a specific question index (e.g. the next unanswered question).</summary>
    /// <param name="index">The new index, clamped to <c>[0, Questions.Count]</c>.</param>
    public void MoveToQuestion(int index)
    {
        QuestionIndex = Math.Clamp(index, 0, _questions.Count);
        ShowEnglish = false;
        Notice = null;
    }

    /// <summary>Opens the answer text box.</summary>
    public void BeginTyping()
    {
        IsTyping = true;
        Notice = null;
    }

    /// <summary>Fills the answer text box with <paramref name="text"/> and opens typing so the player can edit or send it.</summary>
    /// <param name="text">The suggested answer to place in the text box.</param>
    public void FillEntry(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Entry.Clear();
        foreach (var ch in text)
        {
            _ = Entry.Insert(ch);
        }

        BeginTyping();
    }

    /// <summary>Closes the answer text box without clearing its text.</summary>
    public void EndTyping() => IsTyping = false;

    /// <summary>Marks an answer as submitted to the worker.</summary>
    /// <param name="requestId">The submitted <see cref="Session.TurnRequest.Id"/>.</param>
    public void BeginThinking(long requestId)
    {
        PendingRequestId = requestId;
        IsTyping = false;
        Listening = false;
        Notice = null;
        Entry.Clear();
    }

    /// <summary>Clears the waiting state once the worker's grade arrives.</summary>
    public void FinishThinking() => PendingRequestId = null;

    /// <summary>Scrolls the left page by lines (negative is up); <see cref="ClampTo"/> keeps it on the list.</summary>
    /// <param name="lines">How many lines.</param>
    public void Scroll(int lines) => Offset = Math.Max(0, Offset + lines);

    /// <summary>Keeps the left page's scroll on the list: the offset never leaves the last full page.</summary>
    /// <param name="count">How many lines the page lists.</param>
    /// <param name="visible">How many fit on screen.</param>
    public void ClampTo(int count, int visible) => Offset = Math.Clamp(Offset, 0, Math.Max(0, count - Math.Max(1, visible)));

    /// <summary>Scrolls the right page by lines (negative is up); <see cref="ClampRightTo"/> keeps it on the list.</summary>
    /// <param name="lines">How many lines.</param>
    public void ScrollRight(int lines) => RightOffset = Math.Max(0, RightOffset + lines);

    /// <summary>Keeps the right page's scroll on the list.</summary>
    /// <param name="count">How many lines the page lists.</param>
    /// <param name="visible">How many fit on screen.</param>
    public void ClampRightTo(int count, int visible) => RightOffset = Math.Clamp(RightOffset, 0, Math.Max(0, count - Math.Max(1, visible)));
}
