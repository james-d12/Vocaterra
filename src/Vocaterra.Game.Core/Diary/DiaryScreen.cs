using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Screens;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Core.Audio;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// The diary (DY01, DY03, DY04, DY05): its own key (<c>diary</c> in <see cref="ControlTable"/>) opens it; Esc or its key
/// closes it. Two tabs: Today (day log + guided Spanish questions with typing, speaking, truth check, and tomorrow plans) and Entries (past
/// days newest first with speaker buttons). Takes the keyboard while open.
/// </summary>
public sealed class DiaryScreen : IScreen
{
    private readonly DiaryModel _diary;
    private readonly InputFocus _focus;
    private readonly Func<bool> _blocked;
    private readonly int _pageLines;
    private readonly GuideSession? _session;
    private readonly ListenSession? _listen;
    private readonly Action<string, bool>? _speakLine;
    private readonly OpenKeySwallow? _swallow;
    private readonly Action<string> _console;
    private TextEditKeys _textEdits = new();

    /// <summary>Creates the diary's behaviour.</summary>
    /// <param name="diary">The diary's state.</param>
    /// <param name="focus">Where the keyboard goes (the diary takes it while open).</param>
    /// <param name="blocked">Whether a lesson step or a conversation holds the keyboard, so the diary stays shut.</param>
    /// <param name="pageLines">How many lines a Page Up or Page Down moves.</param>
    /// <param name="session">The session whose day log, journal and worker back the diary's questions, or <see langword="null"/> for light UI-only tests.</param>
    /// <param name="listen">The push-to-talk recorder for spoken answers, or <see langword="null"/> when unavailable.</param>
    /// <param name="speakLine">Plays a guide speech line by recording id (<c>(lineId, slow)</c>), or <see langword="null"/>.</param>
    /// <param name="swallow">Swallows the key (<c>W</c>) that opened the text box from the platform's text event, or <see langword="null"/>.</param>
    /// <param name="console">Where diagnostic lines go, or <see langword="null"/>.</param>
    public DiaryScreen(
        DiaryModel diary,
        InputFocus focus,
        Func<bool> blocked,
        int pageLines = 8,
        GuideSession? session = null,
        ListenSession? listen = null,
        Action<string, bool>? speakLine = null,
        OpenKeySwallow? swallow = null,
        Action<string>? console = null)
    {
        ArgumentNullException.ThrowIfNull(diary);
        ArgumentNullException.ThrowIfNull(focus);
        ArgumentNullException.ThrowIfNull(blocked);
        _diary = diary;
        _focus = focus;
        _blocked = blocked;
        _pageLines = pageLines;
        _session = session;
        _listen = listen;
        _speakLine = speakLine;
        _swallow = swallow;
        _console = console ?? (static _ => { });
    }

    /// <summary>Raised after a diary answer is evaluated and added to <see cref="GuideSession.DiaryJournal"/>.</summary>
    public event Action<DiaryPageEntry, CheckGrade>? EntryRecorded;

    /// <inheritdoc />
    public string Name => "diary";

    /// <inheritdoc />
    public bool IsOpen => _diary.IsOpen;

    /// <inheritdoc />
    public bool FreesMouse => true;

    /// <summary>Whether the diary's answer text box is active and taking typed characters.</summary>
    public bool TakesText => _diary.IsOpen && _diary.IsTyping;

    /// <summary>Whether the diary is currently recording a spoken answer.</summary>
    public bool Listening => _diary.IsOpen && _diary.Listening;

    /// <summary>Opens the diary unless it is open already or the keyboard is a lesson step's or a conversation's. Returns whether it is open now.</summary>
    /// <param name="force">Open it whatever holds the keyboard (a scripted run's <c>--diary</c> asks for it once its steps are done).</param>
    /// <param name="tab">Which tab to open on (default <see cref="DiaryTab.Today"/>).</param>
    public bool Open(bool force = false, DiaryTab tab = DiaryTab.Today)
    {
        if (_diary.IsOpen)
        {
            _diary.SwitchTab(tab);
            return true;
        }

        if (!force && (_focus.TextEntryActive || _blocked()))
        {
            return false;
        }

        _diary.Open(tab);
        RefreshQuestions();
        _focus.DiaryOpen = true;
        return true;
    }

    /// <summary>Closes the diary and cancels any active recording or typing.</summary>
    public void Close()
    {
        CancelListening();
        _diary.Close();
        _focus.DiaryOpen = false;
        _focus.TextEntryActive = false;
    }

    /// <summary>Drops any in-progress microphone recording (Esc, closing the diary, or F8 report).</summary>
    public void CancelListening()
    {
        if (_diary.Listening)
        {
            _listen?.Cancel();
            _diary.Listening = false;
        }
    }

    /// <summary>Handles one typed character from the window's text event while the answer box is open.</summary>
    /// <param name="character">The typed character.</param>
    /// <param name="alt">Whether Alt is held (Spanish accents).</param>
    public void Type(char character, bool alt)
    {
        if (!TakesText)
        {
            return;
        }

        if (_swallow?.Take(character) == true)
        {
            return;
        }

        if (!char.IsControl(character))
        {
            var typed = _session?.Data.Words.Typing.ForTyped(character, alt) ?? character;
            _ = _diary.Entry.Insert(typed);
        }
    }

    /// <summary>Handles a left click on the diary (tab buttons, Entries day list, or speaker buttons).</summary>
    /// <param name="x">Pointer X on the interface canvas.</param>
    /// <param name="y">Pointer Y on the interface canvas.</param>
    /// <param name="slow">Whether Shift is held (plays slow recordings).</param>
    public void Click(int x, int y, bool slow)
    {
        if (!_diary.IsOpen)
        {
            return;
        }

        foreach (var hit in _diary.TabHits)
        {
            if (hit.Box.Contains(x, y))
            {
                _diary.SwitchTab(hit.Index == 0 ? DiaryTab.Today : DiaryTab.Entries);
                _focus.TextEntryActive = false;
                return;
            }
        }

        if (_diary.Tab == DiaryTab.Entries && _session is not null)
        {
            var days = _session.DiaryJournal.Days;
            foreach (var hit in _diary.DayHits)
            {
                if (hit.Box.Contains(x, y))
                {
                    _diary.SelectDay(hit.Index, days.Count);
                    return;
                }
            }
        }

        foreach (var hit in _diary.SpeakerHits)
        {
            if (hit.Box.Contains(x, y))
            {
                _speakLine?.Invoke(hit.LineId, slow);
                return;
            }
        }

        if (_diary.Tab == DiaryTab.Today && _diary.CurrentQuestion is not null && !_diary.Thinking && !_diary.Listening)
        {
            foreach (var hit in _diary.SuggestionHits)
            {
                if (hit.Box.Contains(x, y))
                {
                    _diary.FillEntry(hit.Text);
                    _textEdits = new TextEditKeys();
                    _focus.TextEntryActive = true;
                    return;
                }
            }

            if (_diary.SkipButtonHit is { } skipBox && skipBox.Contains(x, y))
            {
                SkipCurrent();
                return;
            }

            if (_diary.InputBoxHit is { } inputBox && inputBox.Contains(x, y) && !_diary.IsTyping)
            {
                _diary.BeginTyping();
                _textEdits = new TextEditKeys();
                _focus.TextEntryActive = true;
            }
        }
    }

    /// <summary>Submits a typed answer for the current question (from the keyboard or a scripted run). Returns whether it was sent.</summary>
    /// <param name="text">The Spanish answer.</param>
    public bool SubmitTyped(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (_session is null || _diary.CurrentQuestion is not { } question || _diary.Thinking || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        var request = _session.SubmitDiary(question.EffectiveGradePromptId, TurnSource.Typed, trimmed, null);
        _diary.BeginThinking(request.Id);
        _focus.TextEntryActive = false;
        _console($"diary: typed \"{trimmed}\" for {question.PromptId}");
        return true;
    }

    /// <summary>Whether this finished turn is a diary answer submitted by this screen.</summary>
    /// <param name="applied">A finished turn collected from the session.</param>
    public bool Takes(AppliedTurn applied)
    {
        ArgumentNullException.ThrowIfNull(applied);
        return applied.Outcome.Request.DiaryPrompt is not null;
    }

    /// <summary>Applies a graded diary answer: plays feedback, runs the truth check, records the entry and advances to the next question.</summary>
    /// <param name="applied">The finished turn collected from the session.</param>
    public void Complete(AppliedTurn applied)
    {
        ArgumentNullException.ThrowIfNull(applied);
        if (_diary.PendingRequestId == applied.Outcome.Request.Id)
        {
            _diary.FinishThinking();
        }

        if (applied.Outcome.Cancelled)
        {
            return;
        }

        if (applied.Outcome.Problem is { } problem)
        {
            _diary.Notice = problem;
            _console($"diary: problem: {problem}");
            return;
        }

        if (_session is null || applied.Outcome.Grade is not { } grade || applied.Outcome.Request.DiaryPrompt is not { } promptId)
        {
            return;
        }

        var question = FindQuestion(promptId);
        if (question is null)
        {
            return;
        }

        if (grade.Communicated && (string.Equals(grade.Intent, "ask_repeat", StringComparison.Ordinal) || string.Equals(grade.Intent, "ask_slower", StringComparison.Ordinal)))
        {
            var slow = string.Equals(grade.Intent, "ask_slower", StringComparison.Ordinal);
            if (question.RecordingId is { } rec)
            {
                _speakLine?.Invoke(rec, slow);
            }

            _console($"diary: {(slow ? "slower" : "repeat")} {question.PromptId}");
            return;
        }

        if (grade.Communicated && string.Equals(grade.Intent, "ask_help", StringComparison.Ordinal))
        {
            _diary.ShowEnglish = true;
            _console($"diary: help shown for {question.PromptId}");
            return;
        }

        var reply = DiaryTruthCheck.Evaluate(question, grade, _session.Diary, _session.Data, _session.Bundle, _session.Day, _diary.QuestionIndex, _session.DiaryPlan.ForToday(_session.Day));
        if (reply.Kind == DiaryReplyKind.NotUnderstood)
        {
            _diary.Notice = _session.Locale.Ui("diaryNotUnderstood");
            _console($"diary: not understood \"{grade.Transcript}\" for {question.PromptId}");
            return;
        }

        if (string.Equals(question.PromptId, DiaryQuestions.PlanPromptId, StringComparison.Ordinal) && reply.Kind == DiaryReplyKind.Plan)
        {
            _ = _session.RecordDiaryPlan(grade); // DY04: extract tomorrow's plan from the answer
        }

        var entry = new DiaryPageEntry(
            _session.Day,
            question.PromptId,
            question.Spanish,
            grade.Transcript,
            reply.Correction,
            reply.Spanish,
            question.RecordingId,
            reply.RecordingId);
        _session.DiaryJournal.Add(entry);
        if (reply.RecordingId is { } lineId)
        {
            _speakLine?.Invoke(lineId, false);
        }

        _diary.MoveToQuestion(NextUnansweredIndex(_diary.QuestionIndex + 1));
        _console($"diary: {question.PromptId} \"{grade.Transcript}\" -> {reply.Kind} \"{reply.Spanish}\"{(reply.Correction is { } c ? $" (recast: {c})" : string.Empty)}");
        EntryRecorded?.Invoke(entry, grade);
    }

    /// <summary>Skips the current question and moves to the next unanswered one.</summary>
    public void SkipCurrent()
    {
        if (_diary.CurrentQuestion is null || _diary.Thinking)
        {
            return;
        }

        _diary.MoveToQuestion(NextUnansweredIndex(_diary.QuestionIndex + 1));
    }

    /// <summary>Scrolls the diary's left or right page in response to mouse-wheel notches.</summary>
    /// <param name="notchLines">Signed line delta (positive scrolls down).</param>
    /// <param name="onRightPage">Whether the pointer is over the right page.</param>
    public void ScrollWheel(int notchLines, bool onRightPage)
    {
        if (!_diary.IsOpen || notchLines == 0)
        {
            return;
        }

        if (onRightPage)
        {
            _diary.ScrollRight(notchLines);
        }
        else
        {
            _diary.Scroll(notchLines);
        }
    }

    /// <summary>
    /// Handles Diary-page keyboard controls when hosted inside <see cref="Language.Book.BookScreen"/>: leaves Book page turning (Tab/Left/Right)
    /// and closing (Esc/J) to the Book while not typing or listening.
    /// </summary>
    /// <param name="input">The frame's input.</param>
    public void HandleEmbeddedInput(IInputFrame input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (_diary.IsTyping)
        {
            HandleTypingInput(input);
            return;
        }

        if (_diary.Listening)
        {
            if (input.Pressed(GameKey.Escape))
            {
                CancelListening();
                return;
            }

            _listen?.ReleaseIfUp(input);
            return;
        }

        if (input.Pressed(GameKey.D1))
        {
            _diary.SwitchTab(DiaryTab.Today);
            return;
        }

        if (input.Pressed(GameKey.D2))
        {
            _diary.SwitchTab(DiaryTab.Entries);
            return;
        }

        if (_diary.Tab == DiaryTab.Entries)
        {
            HandleEntriesInput(input);
            return;
        }

        HandleTodayInput(input, allowTabSkip: false);
    }

    /// <inheritdoc />
    public void HandleInput(IInputFrame input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (_diary.IsTyping)
        {
            HandleTypingInput(input);
            return;
        }

        if (_diary.Listening)
        {
            if (input.Pressed(GameKey.Escape))
            {
                CancelListening();
                return;
            }

            _listen?.ReleaseIfUp(input);
            return;
        }

        if (input.Pressed(GameKey.Escape) || input.Pressed(InputKeys.Of("book")))
        {
            Close();
            return;
        }

        // Switch tabs with Left/Right when used standalone.
        if (input.Pressed(GameKey.Left))
        {
            _diary.SwitchTab(DiaryTab.Today);
            return;
        }

        if (input.Pressed(GameKey.Right))
        {
            _diary.SwitchTab(DiaryTab.Entries);
            return;
        }

        if (_diary.Tab == DiaryTab.Entries)
        {
            HandleEntriesInput(input);
            return;
        }

        HandleTodayInput(input, allowTabSkip: true);
    }

    private void HandleTodayInput(IInputFrame input, bool allowTabSkip)
    {
        if (_diary.CurrentQuestion is { } question && !_diary.Thinking)
        {
            if (input.Pressed(GameKey.W))
            {
                _diary.BeginTyping();
                _textEdits = new TextEditKeys();
                _focus.TextEntryActive = true;
                _swallow?.Arm('w');
                return;
            }

            if (input.Pressed(GameKey.V) || input.Pressed(GameKey.Space))
            {
                BeginListening(input.Pressed(GameKey.Space) ? GameKey.Space : GameKey.V);
                return;
            }

            if (input.Pressed(GameKey.R))
            {
                if (question.RecordingId is { } rec)
                {
                    _speakLine?.Invoke(rec, false);
                }

                return;
            }

            if (input.Pressed(GameKey.S))
            {
                if (question.RecordingId is { } rec)
                {
                    _speakLine?.Invoke(rec, true);
                }

                return;
            }

            if (input.Pressed(GameKey.H))
            {
                _diary.ShowEnglish = !_diary.ShowEnglish;
                return;
            }

            if (input.Pressed(GameKey.K) || (allowTabSkip && input.Pressed(GameKey.Tab)))
            {
                SkipCurrent();
                return;
            }
        }

        if (input.Pressed(GameKey.PageDown) || input.Pressed(GameKey.Down))
        {
            var delta = input.Pressed(GameKey.Down) ? 1 : _pageLines;
            if (input.Shift)
            {
                _diary.ScrollRight(delta);
            }
            else
            {
                _diary.Scroll(delta);
            }
        }
        else if (input.Pressed(GameKey.PageUp) || input.Pressed(GameKey.Up))
        {
            var delta = input.Pressed(GameKey.Up) ? -1 : -_pageLines;
            if (input.Shift)
            {
                _diary.ScrollRight(delta);
            }
            else
            {
                _diary.Scroll(delta);
            }
        }
    }

    private void HandleEntriesInput(IInputFrame input)
    {
        var days = _session?.DiaryJournal.Days ?? [];
        if (input.Pressed(GameKey.Down) && !input.Shift)
        {
            _diary.MoveDay(1, days.Count);
            return;
        }

        if (input.Pressed(GameKey.Up) && !input.Shift)
        {
            _diary.MoveDay(-1, days.Count);
            return;
        }

        if (input.Pressed(GameKey.PageDown) || (input.Shift && input.Pressed(GameKey.Down)))
        {
            _diary.ScrollRight(input.Pressed(GameKey.Down) ? 1 : _pageLines);
            return;
        }

        if (input.Pressed(GameKey.PageUp) || (input.Shift && input.Pressed(GameKey.Up)))
        {
            _diary.ScrollRight(input.Pressed(GameKey.Up) ? -1 : -_pageLines);
            return;
        }

        if ((input.Pressed(GameKey.R) || input.Pressed(GameKey.S)) && days.Count > 0 && _session is not null)
        {
            var day = days[Math.Clamp(_diary.SelectedDayIndex, 0, days.Count - 1)];
            var firstLine = _session.DiaryJournal.ForDay(day)
                .SelectMany(static e => new[] { e.QuestionLineId, e.ReplyLineId })
                .FirstOrDefault(static id => !string.IsNullOrEmpty(id));
            if (firstLine is not null)
            {
                _speakLine?.Invoke(firstLine, input.Pressed(GameKey.S));
            }
        }
    }

    private void HandleTypingInput(IInputFrame input)
    {
        if (input.Pressed(GameKey.Escape))
        {
            _diary.EndTyping();
            _focus.TextEntryActive = false;
            return;
        }

        if (input.Pressed(GameKey.Enter))
        {
            if (!_diary.Entry.IsBlank)
            {
                _ = SubmitTyped(_diary.Entry.Text);
            }

            return;
        }

        var edits = _textEdits.Step(input);
        if (edits.Backspace)
        {
            _ = _diary.Entry.Backspace();
        }

        if (edits.Delete)
        {
            _ = _diary.Entry.Delete();
        }

        if (edits.Left)
        {
            _diary.Entry.MoveLeft();
        }

        if (edits.Right)
        {
            _diary.Entry.MoveRight();
        }

        if (input.Pressed(GameKey.Home))
        {
            _diary.Entry.Home();
        }
        else if (input.Pressed(GameKey.End))
        {
            _diary.Entry.End();
        }
    }

    private void BeginListening(GameKey key)
    {
        if (_session is null || _listen is null || _diary.CurrentQuestion is null)
        {
            return;
        }

        if (_session.Worker is not { CanHear: true })
        {
            _diary.Notice = _session.Worker?.Load?.Problem ?? _session.Locale.Ui("diaryVoiceOff");
            return;
        }

        if (_listen.Begin(new ListenTarget(Heard), key))
        {
            _diary.Listening = true;
            _diary.Notice = null;
        }
        else
        {
            _diary.Notice = _listen.Problem;
        }
    }

    private void Heard(PcmClip? clip)
    {
        _diary.Listening = false;
        if (clip is null)
        {
            _diary.Notice = _listen?.Problem;
            return;
        }

        if (_session is null || _diary.CurrentQuestion is not { } question || _diary.Thinking)
        {
            return;
        }

        var request = _session.SubmitDiary(question.EffectiveGradePromptId, TurnSource.Clip, null, clip);
        _diary.BeginThinking(request.Id);
        _console($"diary: listened {clip.DurationSeconds:0.00} s for {question.PromptId}");
    }

    private void RefreshQuestions()
    {
        if (_session is null)
        {
            return;
        }

        var questions = DiaryQuestions.Choose(_session);
        var start = 0;
        while (start < questions.Count && _session.DiaryJournal.HasAnswered(_session.Day, questions[start].PromptId))
        {
            start++;
        }

        _diary.SetQuestions(questions, start);
    }

    private int NextUnansweredIndex(int from)
    {
        if (_session is null)
        {
            return Math.Clamp(from, 0, _diary.Questions.Count);
        }

        var index = Math.Max(0, from);
        while (index < _diary.Questions.Count && _session.DiaryJournal.HasAnswered(_session.Day, _diary.Questions[index].PromptId))
        {
            index++;
        }

        return index;
    }

    private DiaryQuestion? FindQuestion(string promptId)
    {
        if (_diary.CurrentQuestion is { } current
            && (string.Equals(current.PromptId, promptId, StringComparison.Ordinal)
                || string.Equals(current.EffectiveGradePromptId, promptId, StringComparison.Ordinal)))
        {
            return current;
        }

        return _diary.Questions.FirstOrDefault(q =>
            string.Equals(q.PromptId, promptId, StringComparison.Ordinal)
            || string.Equals(q.EffectiveGradePromptId, promptId, StringComparison.Ordinal));
    }
}
