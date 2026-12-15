using Vocaterra.Game.Core.Input;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// The diary screen's state (DY01, DY03): whether it is open, scroll offsets for the left and right pages, the day's guided questions, the
/// current question index, and the typing/listening/thinking state for answering. Plain values; no clock.
/// </summary>
public sealed class DiaryModel
{
    private readonly List<DiaryQuestion> _questions = [];

    /// <summary>Whether the diary is on screen.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The first line of the left page on screen (lines, not pixels).</summary>
    public int Offset { get; private set; }

    /// <summary>The first line of the right page on screen (lines, not pixels).</summary>
    public int RightOffset { get; private set; }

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

    /// <summary>Opens the diary at the top of its list.</summary>
    public void Open()
    {
        IsOpen = true;
        Offset = 0;
        RightOffset = 0;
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
