namespace Vocaterra.Game.Core.Session;

/// <summary>The innkeeper's farewell after the room is granted.</summary>
public sealed class SessionEnding
{
    /// <summary>Whether the closing line has already played.</summary>
    public bool Begun { get; private set; }

    /// <summary>The agent id of the speaker of the closing line (the closing pool's NPC: the innkeeper, Y07), or empty before the moment.</summary>
    public string Speaker { get; private set; } = string.Empty;

    /// <summary>The Spanish closing line (the closing pool's, from the bundle), or empty before the moment.</summary>
    public string Spanish { get; private set; } = string.Empty;

    /// <summary>The English of the closing line.</summary>
    public string English { get; private set; } = string.Empty;

    /// <summary>The full session summary retained for the log.</summary>
    public IReadOnlyList<string> Summary { get; private set; } = [];

    /// <summary>Returns true once, after the room conversation closes.</summary>
    /// <param name="session">The 3D game.</param>
    public bool Update(VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Begun || !session.SessionComplete || session.TalkOpen)
        {
            return false;
        }

        Begun = true;
        Speaker = session.ClosingSpeaker;
        Spanish = session.ClosingLine;
        English = session.ClosingLineId is { } closing && session.Locale.Line(closing) is { } gloss ? gloss : session.Locale.Ui("sessionCompleteLine");
        var facts = SummaryFacts.Of(session);
        Summary = SessionSummary.Lines(facts, session.Locale);
        return true;
    }

    /// <summary>Puts the moment back as it was when a save was loaded: a session that was complete then does not play its ending again.</summary>
    /// <param name="session">The 3D game.</param>
    public void MarkSeen(VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.SessionComplete)
        {
            Begun = true;
            Speaker = session.ClosingSpeaker;
            Spanish = session.ClosingLine;
        }
    }
}
