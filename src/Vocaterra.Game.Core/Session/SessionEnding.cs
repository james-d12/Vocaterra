
namespace Vocaterra.Game.Core.Session;

/// <summary>The innkeeper's farewell after the room is granted. The card is shown once per game.</summary>
public sealed class SessionEnding
{
    /// <summary>How long the card stays up: forty-five seconds of game time (S17 showed it for twelve; the session summary of X04 needs time to read).</summary>
    public const long ShowTicks = 45 * 60;

    private long _since = -1;
    private bool _dismissed;

    /// <summary>Whether the moment has begun (the card was shown at least once).</summary>
    public bool Begun => _since >= 0;

    /// <summary>The agent id of the speaker of the closing line (the closing pool's NPC: the innkeeper, Y07), or empty before the moment.</summary>
    public string Speaker { get; private set; } = string.Empty;

    /// <summary>The Spanish closing line (the closing pool's, from the bundle), or empty before the moment.</summary>
    public string Spanish { get; private set; } = string.Empty;

    /// <summary>The English of the closing line.</summary>
    public string English { get; private set; } = string.Empty;

    /// <summary>The phrase on the card and the target of its journal shortcut.</summary>
    public SessionHighlight? Highlight { get; private set; }

    /// <summary>The full session summary retained for the log.</summary>
    public IReadOnlyList<string> Summary { get; private set; } = [];

    /// <summary>
    /// Checks the session once per tick. Returns <see langword="true"/> on the tick the moment begins (the session is complete for the first time and no conversation
    /// is open: Y07, the card waits until the talk that gave the room has closed), so the game can play the line and print it.
    /// </summary>
    /// <param name="session">The 3D game.</param>
    /// <param name="tick">The game's tick.</param>
    public bool Update(VoxelSession session, long tick)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Begun || !session.SessionComplete || session.TalkOpen)
        {
            return false;
        }

        _since = tick;
        Speaker = session.ClosingSpeaker;
        Spanish = session.ClosingLine;
        English = session.ClosingLineId is { } closing && session.Locale.Line(closing) is { } gloss ? gloss : session.Locale.Ui("sessionCompleteLine");
        var facts = SummaryFacts.Of(session);
        Highlight = SessionSummary.Highlight(facts);
        Summary = SessionSummary.Lines(facts, session.Locale);
        return true;
    }

    /// <summary>Whether the card is up at this tick.</summary>
    /// <param name="tick">The game's tick.</param>
    public bool Visible(long tick) => Begun && !_dismissed && tick - _since < ShowTicks;

    /// <summary>Takes the card down (a key was pressed).</summary>
    public void Dismiss() => _dismissed = true;

    /// <summary>Puts the moment back as it was when a save was loaded: a session that was complete then does not play its ending again.</summary>
    /// <param name="session">The 3D game.</param>
    public void MarkSeen(VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.SessionComplete)
        {
            _since = 0;
            _dismissed = true;
            Speaker = session.ClosingSpeaker;
            Spanish = session.ClosingLine;
        }
    }
}
