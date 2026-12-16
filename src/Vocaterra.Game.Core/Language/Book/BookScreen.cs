using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Screens;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tip;
using Vocaterra.Nlp.Core.Audio;

namespace Vocaterra.Game.Core.Language.Book;

/// <summary>
/// The book (S20, S20b, S26): J or the book item opens it, Esc or J closes it; its pages turn with Tab and the arrows, its lists scroll with the
/// keys and the wheel, a click on a tab turns to that page, the rows with a speaker button play their recordings, and "Practise again" starts a
/// lesson over. The book's state is <see cref="BookModel"/>; the book takes the keyboard while it is open.
/// </summary>
public sealed class BookScreen : IScreen
{
    private readonly BookModel _book;
    private bool _returnToConversation;
    private readonly BookSpeechControls _controls;
    private readonly InputFocus _focus;
    private readonly VoxelSession _session;
    private readonly BookPage? _startPage;
    private readonly string? _startVerb;
    private readonly int _detailLines;
    private readonly bool _scripted;
    private readonly ToastQueue _toasts;
    private readonly SoundFrontend _sound;
    private readonly Func<BookGeometry> _geometry;
    private readonly Action _closeDialogue;
    private readonly Action<string> _console;
    private readonly DiaryScreen? _diary;
    private readonly ListenSession? _listen;

    /// <summary>Creates the book's behaviour.</summary>
    /// <param name="book">The book's state.</param>
    /// <param name="controls">The rows' speaker buttons, the verb tables and the practise buttons.</param>
    /// <param name="focus">Where the keyboard goes (the book takes it while open).</param>
    /// <param name="session">The session whose words and lessons the book shows.</param>
    /// <param name="startPage">The page a scripted run opens on (<c>--book-page</c>), or <see langword="null"/>.</param>
    /// <param name="startVerb">The verb whose table a scripted run opens (<c>--book-verb</c>), or <see langword="null"/>.</param>
    /// <param name="detailLines">The lines a scripted run scrolls the right page down (<c>--book-detail</c>).</param>
    /// <param name="scripted">Whether a script drives the run (it asks for the journal itself).</param>
    /// <param name="toasts">Where "Practise again" says where to go.</param>
    /// <param name="sound">Plays the clicks.</param>
    /// <param name="geometry">The book's geometry on the interface canvas now (from the game).</param>
    /// <param name="closeDialogue">Closes the dialogue panel when it is open.</param>
    /// <param name="console">Where the book's lines go.</param>
    /// <param name="diary">The diary controller for the book's Diary tab, or <see langword="null"/> in lightweight tests.</param>
    /// <param name="listen">Shared push-to-talk capture for spoken practice.</param>
    public BookScreen(
        BookModel book,
        BookSpeechControls controls,
        InputFocus focus,
        VoxelSession session,
        BookPage? startPage,
        string? startVerb,
        int detailLines,
        bool scripted,
        ToastQueue toasts,
        SoundFrontend sound,
        Func<BookGeometry> geometry,
        Action closeDialogue,
        Action<string> console,
        DiaryScreen? diary = null,
        ListenSession? listen = null)
    {
        _book = book;
        _controls = controls;
        _focus = focus;
        _session = session;
        _startPage = startPage;
        _startVerb = startVerb;
        _detailLines = detailLines;
        _scripted = scripted;
        _toasts = toasts;
        _sound = sound;
        _geometry = geometry;
        _closeDialogue = closeDialogue;
        _console = console;
        _diary = diary;
        _listen = listen;
    }

    /// <inheritdoc />
    public string Name => "book";

    /// <inheritdoc />
    public bool IsOpen => _book.IsOpen;

    /// <inheritdoc />
    public bool FreesMouse => true;

    /// <summary>Whether the book is actively taking typed characters (Diary tab, Journal Practice, or shared Search, ON02/ON04).</summary>
    public bool TakesText => _book.IsOpen && (_book.Practice.IsActive || _book.Filters.SearchFocused || (_book.Page == BookPage.Diary && (_diary?.TakesText ?? false)));

    /// <summary>Forwards a typed character to Journal Practice, shared Search, or the Diary tab's answer box while typing.</summary>
    /// <param name="character">The typed character.</param>
    /// <param name="alt">Whether Alt is held (Spanish accents).</param>
    public void Type(char character, bool alt)
    {
        if (!_book.IsOpen)
        {
            return;
        }

        if (_book.Practice.IsActive)
        {
            if (!_book.Practice.Listening && _book.Practice.Pending is null)
            {
                var mapped = _session.Data.Words.Typing.ForTyped(character, alt);
                _book.Practice.Entry.Insert(mapped);
            }
            return;
        }

        if (_book.Filters.SearchFocused)
        {
            var mapped = _session.Data.Words.Typing.ForTyped(character, alt);
            if (_book.Filters.Search.Insert(mapped))
            {
                _book.SelectRow(0);
            }

            return;
        }

        if (_book.Page == BookPage.Diary && (_diary?.TakesText ?? false))
        {
            _diary?.Type(character, alt);
        }
    }

    /// <summary>Practise a visible model over the current talk, preserving the NPC turn and lesson.</summary>
    public bool StartConversationPractice(string phraseId)
    {
        if (_book.IsOpen || !_session.TalkOpen || !_session.Support.CardUp(phraseId))
        {
            return false;
        }

        _book.Open(_session.Words);
        _book.Show(BookPage.Phrases, animate: false);
        _focus.BookOpen = true;
        _returnToConversation = true;
        if (StartPractice(phraseId, showHelp: true))
        {
            return true;
        }

        Close();
        return false;
    }

    /// <summary>Starts direct optional practice for a phrase inside the journal (ON02), preserving the current entry to return to.</summary>
    public bool StartPractice(string phraseId, bool showHelp = false)
    {
        ArgumentNullException.ThrowIfNull(phraseId);
        if (!_book.IsOpen || _book.Practice.IsActive || _session.Phrases.Find(phraseId) is not { IsLearnerPhrase: true } row)
        {
            return false;
        }

        var lines = _controls.Lines;
        var rows = BookSpeakers.Selectable(lines);
        var selected = _book.SelectedIndex(rows.Count);
        var entry = selected < 0 ? null : lines[rows[selected]];
        _book.Practice.Start(row, null, _book.Page, _book.Offset, Math.Max(0, selected), showHelp);
        _book.Practice.FromSelection = string.Equals(entry?.PhraseId, phraseId, StringComparison.Ordinal);
        _book.Practice.ReturnInputId = entry?.InputId;
        return true;
    }

    /// <summary>Submits the typed attempt in direct journal practice (ON02), isolated from live NPCs and world state.</summary>
    public PracticeOutcome? SubmitPracticeAttempt()
    {
        if (!_book.Practice.IsActive || _book.Practice.Listening || _book.Practice.Pending is not null || _book.Practice.PhraseId is not { } phraseId || string.IsNullOrWhiteSpace(_book.Practice.Entry.Text))
        {
            return null;
        }

        var outcome = _session.PractisePhrase(phraseId, _book.Practice.Entry.Text, _book.Practice.Assisted);
        _book.Practice.RecordOutcome(outcome);
        return outcome;
    }

    /// <summary>Closes direct journal practice and returns cleanly to the exact same entry (ON02).</summary>
    public void ClosePractice()
    {
        if (!_book.Practice.IsActive)
        {
            return;
        }

        if (_returnToConversation)
        {
            Close();
            return;
        }

        var page = _book.Practice.ReturnPage;
        var offset = _book.Practice.ReturnOffset;
        var selected = _book.Practice.ReturnSelected;
        CancelListening();
        _book.RestorePosition(page, offset, selected);
        if (_book.Practice.FromSelection && !RevealPracticeEntry() && page == BookPage.Phrases)
        {
            // A first use can remove the entry from "Not met". Keep search and the other filters.
            _book.Filters.Familiarity = PhraseFamiliarityFilter.All;
            _ = RevealPracticeEntry();
        }

        _book.Practice.Close();
    }

    private bool RevealPracticeEntry()
    {
        var lines = _controls.Lines;
        var rows = BookSpeakers.Selectable(lines);
        for (var index = 0; index < rows.Count; index++)
        {
            var line = lines[rows[index]];
            if (line.InputId == _book.Practice.ReturnInputId && string.Equals(line.PhraseId, _book.Practice.PhraseId, StringComparison.Ordinal))
            {
                _book.SelectRow(index);
                _book.Reveal(rows[index], _geometry().LinesVisible);
                return true;
            }
        }

        return false;
    }

    /// <summary>Toggles favourite on the currently selected phrase entry (ON02). Never earns speaking credit.</summary>
    public bool ToggleSelectedFavourite()
    {
        if (SelectedLine()?.PhraseId is not { } phraseId)
        {
            return false;
        }

        _ = _session.ToggleFavouritePhrase(phraseId);
        return true;
    }

    private BookLine? SelectedLine()
    {
        var lines = _controls.Lines;
        var selectable = BookSpeakers.Selectable(lines);
        var idx = _book.SelectedIndex(selectable.Count);
        return idx >= 0 && idx < selectable.Count ? lines[selectable[idx]] : null;
    }

    /// <summary>The journal key opens practice directly when the inn's closing card offers a phrase.</summary>
    public void OpenFromWorld(SessionEnding ending, long tick, OpenKeySwallow swallow)
    {
        ArgumentNullException.ThrowIfNull(ending);
        ArgumentNullException.ThrowIfNull(swallow);
        Open();
        if (!ending.Visible(tick))
        {
            return;
        }

        ending.Dismiss();
        if (ending.Highlight is { } highlight)
        {
            _book.Show(BookPage.Phrases, animate: false);
            // The player has just seen the model. Keep the attempt assisted and the opening keystroke out of the answer.
            if (StartPractice(highlight.Phrase.Id, showHelp: true))
            {
                swallow.Arm(char.ToLowerInvariant(InputKeys.Of("book").ToString()[0]));
            }
        }
    }

    /// <summary>Opens the book (J); a scripted run's <c>--book-page</c>, <c>--book-verb</c> and <c>--book-detail</c> apply.</summary>
    public void Open()
    {
        _book.Open(_session.Words);
        if (_startPage is { } start)
        {
            _book.Show(start, animate: false);
        }

        if (_startVerb is { } verb)
        {
            _console(_controls.SelectVerb(verb) ? $"book: the table of {verb}" : $"book: no verb '{verb}' in the book");
        }

        if (_detailLines > 0)
        {
            _book.ScrollDetail(_detailLines * BookGeometry.LineHeight); // a scripted run's right page, scrolled down (X03)
        }

        _focus.BookOpen = true;
        SyncDiary();
    }

    /// <summary>Opens the book directly on the Diary tab (bedtime offer or scripted <c>--diary</c> / <c>--diary-entries</c>).</summary>
    /// <param name="tab">Which sub-tab of the diary to show (Today or Entries).</param>
    /// <param name="force">Open even when a conversation or lesson holds focus (scripted runs).</param>
    public bool OpenDiary(DiaryTab tab = DiaryTab.Today, bool force = false)
    {
        if (!force && (_focus.TextEntryActive || _session.Lessons.Engaged))
        {
            return false;
        }

        if (!_book.IsOpen)
        {
            _book.Open(_session.Words);
        }

        _book.Show(BookPage.Diary, animate: false);
        _focus.BookOpen = true;
        _ = _diary?.Open(force: true, tab: tab);
        return true;
    }

    /// <summary>Closes the book (and stops any active practice, diary typing or recording).</summary>
    public void Close()
    {
        CancelListening();
        _book.Practice.Close();
        _diary?.Close();
        _book.Close();
        _focus.BookOpen = false;
        if (_returnToConversation)
        {
            _focus.TextEntryActive = _session.TalkOpen;
            _returnToConversation = false;
        }
    }

    /// <summary>
    /// The end of the lesson's recap (S17): the panel closes and the journal opens on its phrases page, where each phrase the lesson taught is listed
    /// with the help it has now. A scripted run goes on with its steps and asks for the journal itself (an overlay would cover its screenshots).
    /// </summary>
    public void ShowPhrases()
    {
        if (_scripted)
        {
            return;
        }

        _closeDialogue();
        _book.Open(_session.Words);
        _book.Show(BookPage.Phrases);
        _focus.BookOpen = true;
        SyncDiary();
    }

    /// <summary>
    /// The book's keys: Escape or J closes it; Tab (Shift and Tab turns back), Left and Right turn the page; Page Up and Page Down scroll. Up and Down
    /// move the selection among the rows with a speaker button (the selection is kept on screen); a page with none scrolls a line. Enter plays the
    /// selected row, Shift+Enter its slow recording; P practises the first lesson on offer. On the Diary page, typing/speaking takes precedence.
    /// </summary>
    public void HandleInput(IInputFrame input)
    {
        if (_book.Practice.IsActive)
        {
            HandlePracticeInput(input);
            return;
        }

        if (_book.Filters.SearchFocused)
        {
            HandleSearchInput(input);
            return;
        }

        if (_book.Page == BookPage.Diary && _diary is { } activeDiary && (activeDiary.TakesText || activeDiary.Listening))
        {
            activeDiary.HandleEmbeddedInput(input);
            return;
        }

        if (input.Pressed(GameKey.Escape) || input.Pressed(InputKeys.Of("book")))
        {
            Close();
            return;
        }

        if (input.Pressed(ControlTable.Key("bookTurn", 0)))
        {
            _book.Turn(forward: !input.Shift);
            SyncDiary();
            return;
        }

        if (input.Pressed(ControlTable.Key("bookTurn", 1)))
        {
            _book.Turn(forward: false);
            SyncDiary();
            return;
        }

        if (input.Pressed(ControlTable.Key("bookTurn", 2)))
        {
            _book.Turn(forward: true);
            SyncDiary();
            return;
        }

        if (_book.Page == BookPage.Diary && _diary is { } diary)
        {
            diary.HandleEmbeddedInput(input);
            return;
        }

        var geometry = _geometry();
        if (input.Shift && (input.Pressed(ControlTable.Key("bookSelect", 1)) || input.Pressed(ControlTable.Key("bookSelect", 0))))
        {
            // Shift with Up or Down scrolls the right page a line (X03); Shift with Page Up or Page Down, a page of it.
            _book.ScrollDetail(input.Pressed(ControlTable.Key("bookSelect", 1)) ? BookGeometry.LineHeight : -BookGeometry.LineHeight);
        }
        else if (input.Shift && (input.Pressed(ControlTable.Key("bookScroll", 1)) || input.Pressed(ControlTable.Key("bookScroll", 0))))
        {
            _book.ScrollDetail(input.Pressed(ControlTable.Key("bookScroll", 1)) ? geometry.DetailHeight : -geometry.DetailHeight);
        }
        else if (input.Pressed(ControlTable.Key("bookScroll", 1)))
        {
            _book.Scroll(geometry.LinesVisible);
        }
        else if (input.Pressed(ControlTable.Key("bookScroll", 0)))
        {
            _book.Scroll(-geometry.LinesVisible);
        }
        else if (input.Pressed(ControlTable.Key("bookSelect", 1)) || input.Pressed(ControlTable.Key("bookSelect", 0)))
        {
            _controls.Move(input.Pressed(ControlTable.Key("bookSelect", 1)) ? 1 : -1, geometry.LinesVisible);
        }
        else if (input.Pressed(ControlTable.Key("bookPlay")))
        {
            _ = _controls.Enter(input.Shift);
        }
        else if (input.Pressed(ControlTable.Key("bookPractise")))
        {
            if (_book.Page == BookPage.Objectives && SelectedLine()?.ObjectiveId is { } objId)
            {
                _ = _session.PinObjective(objId);
                _sound.QueueClick(SoundCue.UiClick);
            }
            else if (SelectedLine()?.PhraseId is { } phraseId && StartPractice(phraseId))
            {
                _sound.QueueClick(SoundCue.UiClick);
            }
            else if (_controls.PractiseFirst(geometry) is { } practise)
            {
                PractiseAgain(practise);
            }
        }
        else if (input.Pressed(GameKey.F) && ToggleSelectedFavourite())
        {
            _sound.QueueClick(SoundCue.UiClick);
        }
        else if (input.Pressed(GameKey.S) && SearchablePage(_book.Page))
        {
            _book.Filters.SearchFocused = true;
            _sound.QueueClick(SoundCue.UiClick);
        }
    }

    private static bool SearchablePage(BookPage page) => page is BookPage.Nouns or BookPage.Verbs or BookPage.Phrases or BookPage.Said;

    private void HandleSearchInput(IInputFrame input)
    {
        if (input.Pressed(GameKey.Escape))
        {
            if (_book.Filters.Query.Length > 0)
            {
                _book.Filters.ClearSearch();
            }
            else
            {
                _book.Filters.SearchFocused = false;
            }

            _sound.QueueClick(SoundCue.UiClick);
            return;
        }

        if (input.Pressed(GameKey.Enter))
        {
            _book.Filters.SearchFocused = false;
            return;
        }

        if (input.Pressed(GameKey.Back))
        {
            _book.Filters.Search.Backspace();
            _book.SelectRow(0);
        }
        else if (input.Pressed(GameKey.Delete))
        {
            _book.Filters.Search.Delete();
            _book.SelectRow(0);
        }
        else if (input.Pressed(GameKey.Left))
        {
            _book.Filters.Search.MoveLeft();
        }
        else if (input.Pressed(GameKey.Right))
        {
            _book.Filters.Search.MoveRight();
        }
    }

    /// <summary>Cancels only a recording started by this book.</summary>
    public void CancelListening()
    {
        if (_book.Practice.Listening)
        {
            _listen?.Cancel();
            _book.Practice.Listening = false;
        }
    }

    private void BeginListening()
    {
        var practice = _book.Practice;
        if (_session.Worker is not { CanHear: true } || _listen is null || _listen.Listening)
        {
            practice.Notice = _session.Locale.Ui("bookVoiceUnavailable");
            return;
        }

        practice.Listening = _listen.Begin(new ListenTarget(Heard), GameKey.F4);
        practice.Notice = practice.Listening ? null : _session.Locale.Ui("bookVoiceUnavailable");
    }

    private void Heard(PcmClip? clip)
    {
        var practice = _book.Practice;
        practice.Listening = false;
        if (clip is null || practice.PhraseId is not { } id)
        {
            practice.Notice = _session.Locale.Ui("bookVoiceRetry");
            return;
        }

        practice.Pending = _session.SubmitPractice(id, practice.Assisted, TurnSource.Clip, null, clip).Id;
    }

    /// <summary>A delayed result belongs only to its original practice card.</summary>
    public void CompletePractice(AppliedTurn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        var practice = _book.Practice;
        if (turn.Outcome.Request.Id != practice.Pending)
        {
            return;
        }

        practice.Pending = null;
        if (turn.Practice is { } outcome)
        {
            practice.RecordOutcome(outcome);
        }
        else
        {
            practice.Notice = _session.Locale.Ui("bookVoiceRetry");
        }
    }

    private void HandlePracticeInput(IInputFrame input)
    {
        if (input.Pressed(GameKey.Escape))
        {
            ClosePractice();
            _sound.QueueClick(SoundCue.UiClick);
            return;
        }

        if (_book.Practice.Listening)
        {
            _listen?.ReleaseIfUp(input);
            return;
        }

        if (_book.Practice.Pending is not null)
        {
            return;
        }

        if (input.Pressed(GameKey.F4))
        {
            BeginListening();
            return;
        }

        if (input.Pressed(GameKey.Enter))
        {
            if (SubmitPracticeAttempt() is not null)
            {
                _sound.QueueClick(SoundCue.UiClick);
            }

            return;
        }

        if (input.Pressed(GameKey.Tab))
        {
            _book.Practice.RevealHelp();
            _sound.QueueClick(SoundCue.UiClick);
            return;
        }

        if (input.Pressed(GameKey.Back))
        {
            _book.Practice.Entry.Backspace();
        }
        else if (input.Pressed(GameKey.Delete))
        {
            _book.Practice.Entry.Delete();
        }
        else if (input.Pressed(GameKey.Left))
        {
            _book.Practice.Entry.MoveLeft();
        }
        else if (input.Pressed(GameKey.Right))
        {
            _book.Practice.Entry.MoveRight();
        }
        else if (input.Pressed(GameKey.Home))
        {
            _book.Practice.Entry.Home();
        }
        else if (input.Pressed(GameKey.End))
        {
            _book.Practice.Entry.End();
        }
    }

    /// <summary>
    /// The book's mouse: the wheel scrolls the right page when the pointer is over it (X03) and the list otherwise (three lines a notch, up for a
    /// turn up); a click on a tab turns to that page, and a click on a row's speaker or a practise button presses it, and a click on a row selects it.
    /// </summary>
    public void HandleMouse(IInputFrame input)
    {
        var geometry = _geometry();
        var (x, y) = (input.PointerX, input.PointerY);
        if (!_book.Practice.IsActive && input.Wheel != 0)
        {
            var notchLines = -(int)Math.Round(input.Wheel / 40.0);
            if (_book.Page == BookPage.Diary && _diary is not null)
            {
                _diary.ScrollWheel(notchLines, geometry.RightPage.Contains(x, y));
            }
            else if (geometry.RightPage.Contains(x, y))
            {
                _book.ScrollDetail(notchLines * BookGeometry.LineHeight);
            }
            else
            {
                _book.Scroll(notchLines);
            }
        }

        if (!input.LeftClicked)
        {
            return;
        }

        if (!_book.Practice.IsActive && geometry.TabAt(x, y) is { } tab)
        {
            _book.Show(tab);
            SyncDiary();
            _sound.QueueClick(SoundCue.UiTab);
        }
        else if (_book.Practice.IsActive)
        {
            if (_book.Practice.BackHit.Contains(x, y))
            {
                ClosePractice();
                _sound.QueueClick(SoundCue.UiClick);
            }
            else if (!_book.Practice.Listening && _book.Practice.Pending is null && _book.Practice.HelpHit.Contains(x, y))
            {
                _book.Practice.RevealHelp();
                _sound.QueueClick(SoundCue.UiClick);
            }
            else if (_book.Practice.SubmitHit.Contains(x, y) && SubmitPracticeAttempt() is not null)
            {
                _sound.QueueClick(SoundCue.UiClick);
            }
        }
        else if (_book.Page == BookPage.Diary && _diary is not null)
        {
            _diary.Click(x, y, input.Shift);
        }
        else if (SearchablePage(_book.Page) && _book.SearchBoxHit.Contains(x, y))
        {
            _book.Filters.SearchFocused = true;
            _sound.QueueClick(SoundCue.UiClick);
        }
        else if (HitFilterChip(x, y))
        {
            _sound.QueueClick(SoundCue.UiClick);
        }
        else if (_book.Page == BookPage.Objectives && _book.DetailPinHit.Contains(x, y) && SelectedLine()?.ObjectiveId is { } pinId)
        {
            _ = _session.PinObjective(pinId);
            _sound.QueueClick(SoundCue.UiClick);
        }
        else if (_book.DetailPractiseHit.Contains(x, y) && SelectedLine()?.PhraseId is { } detailPhrase && StartPractice(detailPhrase))
        {
            _sound.QueueClick(SoundCue.UiClick);
        }
        else if (_book.DetailFavouriteHit.Contains(x, y) && ToggleSelectedFavourite())
        {
            _sound.QueueClick(SoundCue.UiClick);
        }
        else if (_controls.Click(geometry, x, y, input.Shift))
        {
            _sound.QueueClick(SoundCue.UiClick);
        }
        else if (_controls.ClickPractise(geometry, x, y) is { } practise)
        {
            _sound.QueueClick(SoundCue.UiClick);
            PractiseAgain(practise);
        }
        else if (_controls.ClickRow(geometry, x, y))
        {
            _sound.QueueClick(SoundCue.UiClick);
        }
    }

    /// <summary>The scripted run's book step (S26, <c>--book-practise</c>): opens the book on its Lessons page, then presses the lesson's button.</summary>
    public void PractiseFromScript(string lessonId)
    {
        if (!_book.IsOpen)
        {
            Open();
        }

        _book.Show(BookPage.Lessons);
        SyncDiary();
        if (_controls.Practise(lessonId) is { } asked)
        {
            PractiseAgain(asked);
        }
        else
        {
            _console($"book: '{lessonId}' cannot be practised again (it is not a completed lesson, or another lesson is under way)");
            Close();
        }
    }

    /// <summary>The scripted run's book step (S20b, <c>--book-play</c> and <c>--book-play-slow</c>): opens the book, then plays the target's row as Enter does.</summary>
    public void PlayTarget(string target, bool slow)
    {
        if (!_book.IsOpen)
        {
            Open();
        }

        _console(_controls.PlayTarget(target, slow));
    }

    // A completed lesson can be replayed with its teacher.
    private void PractiseAgain(string lessonId)
    {
        Close();
        var line = _session.Lessons.ReplayHud ?? lessonId;
        _toasts.Show(line);
        _console($"book: practise again {lessonId}; {line}");
    }

    private void SyncDiary()
    {
        if (_diary is null)
        {
            return;
        }

        if (_book.IsOpen && _book.Page == BookPage.Diary)
        {
            _ = _diary.Open(force: true, tab: DiaryTab.Today);
        }
        else if (_diary.IsOpen)
        {
            _diary.Close();
        }
    }

    private bool HitFilterChip(int x, int y)
    {
        foreach (var (key, rect) in _book.FilterHits)
        {
            if (!rect.Contains(x, y))
            {
                continue;
            }

            switch (key)
            {
                case "fav":
                    _book.Filters.FavouritesOnly = !_book.Filters.FavouritesOnly;
                    break;
                case "phrase-speaker":
                    CyclePhraseSpeaker();
                    break;
                case "familiarity":
                    _book.Filters.Familiarity = (PhraseFamiliarityFilter)(((int)_book.Filters.Familiarity + 1) % Enum.GetValues<PhraseFamiliarityFilter>().Length);
                    break;
                case "said-speaker":
                    CycleSaidSpeaker();
                    break;
                case "said-lesson":
                    CycleSaidLesson();
                    break;
                case "said-mistakes":
                    _book.Filters.SaidMistakesOnly = !_book.Filters.SaidMistakesOnly;
                    break;
                case "clear":
                    _book.Filters.ResetAll();
                    break;
            }

            _book.SelectRow(0);
            return true;
        }

        return false;
    }

    private void CyclePhraseSpeaker()
    {
        var ids = _session.Data.Npcs.Ids.ToList();
        var current = _book.Filters.PhraseSpeaker;
        var idx = current is null ? -1 : ids.IndexOf(current);
        _book.Filters.PhraseSpeaker = idx + 1 < ids.Count ? ids[idx + 1] : null;
    }

    private void CycleSaidLesson()
    {
        var ids = _session.Learner.Recent(LearnerRecord.SavedEntries)
            .Where(static entry => entry.Place == InputPlace.Lesson && !string.IsNullOrEmpty(entry.Unit))
            .Select(static entry => entry.Unit!.Split('/')[0])
            .Distinct(StringComparer.Ordinal)
            .Prepend("*").ToList();
        var current = _book.Filters.SaidLesson;
        var next = current is null ? 0 : ids.IndexOf(current) + 1;
        _book.Filters.SaidLesson = next < ids.Count ? ids[next] : null;
    }

    private void CycleSaidSpeaker()
    {
        var options = _session.Data.Npcs.Ids.Concat(["diary", "practice"]).ToList();
        var current = _book.Filters.SaidSpeaker;
        var idx = current is null ? -1 : options.IndexOf(current);
        _book.Filters.SaidSpeaker = idx + 1 < options.Count ? options[idx + 1] : null;
    }
}
