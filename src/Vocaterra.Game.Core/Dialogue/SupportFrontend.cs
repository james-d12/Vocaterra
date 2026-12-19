using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;

namespace Vocaterra.Game.Core.Dialogue;

/// <summary>
/// Plays phrase support cues, delivers pending replies and formats phrase progress.
/// </summary>
/// <param name="session">The running game.</param>
/// <param name="dialogue">The panel.</param>
/// <param name="actions">The speech actions, whose line player the sounds go through (S9 makes it audible).</param>
/// <param name="log">Where the console lines go.</param>
public sealed class SupportFrontend(GuideSession session, DialogueModel dialogue, SpeechActionRunner actions, Action<string> log)
{
    /// <summary>
    /// Plays queued audio and adds a completed handover reply to the conversation.
    /// </summary>
    /// <param name="onOpening">Queues the reply before any associated support cues.</param>
    public NpcOpening? Pump(Action<NpcOpening>? onOpening = null)
    {
        var opening = session.TakeOpening();
        if (opening is not null)
        {
            onOpening?.Invoke(opening);
        }

        string? previous = null;
        foreach (var cue in session.Support.TakeCues())
        {
            var key = cue.LineId ?? cue.Text;
            if (!string.Equals(key, previous, StringComparison.Ordinal))
            {
                if (cue.LineId is not null)
                {
                    _ = actions.Player.AppendLine(cue.LineId, false); // ON01: exact phrase + speaker line id; never substitutes speaker or phrase
                }
                else
                {
                    actions.Player.Append(cue.Npc, cue.Text, false);
                }
            }

            previous = key;
        }

        if (opening is null)
        {
            return null;
        }

        if (dialogue.IsOpen)
        {
            dialogue.AddOpening(opening);
        }

        log($"talk: {opening.Npc} ({(opening.HostTurn ? "host turn" : "prompt")}, {opening.Prompt}): {string.Join(" / ", opening.Lines)}");
        return opening;
    }

    /// <summary>
    /// The console lines that follow a game event: after a phrase use, one <c>phrase: pedir-agua, supported 1, unaided 0, ...</c> line for the phrase and
    /// for each phrase it was a "no sé" for. Empty for the other events.
    /// </summary>
    /// <param name="gameEvent">An event of <see cref="GuideSession.Events"/>.</param>
    public IReadOnlyList<string> LinesFor(GameEvent gameEvent)
    {
        ArgumentNullException.ThrowIfNull(gameEvent);
        if (gameEvent is not PhraseUse use)
        {
            return [];
        }

        var lines = new List<string> { session.PhraseProgress.ConsoleLine(use.PhraseId) };
        if (use.InPlay is { } inPlay)
        {
            lines.AddRange(inPlay.Where(id => !string.Equals(id, use.PhraseId, StringComparison.Ordinal)).Select(session.PhraseProgress.ConsoleLine));
        }

        return lines;
    }

    /// <summary>The summary at exit: the heading and one line per phrase seen (see <see cref="PhraseProgress.SummaryLines"/>).</summary>
    public IReadOnlyList<string> Summary()
    {
        var lines = new List<string> { $"phrases: summary at exit (session {session.PhraseProgress.Session}, stored time {session.StoredTime.UnixSeconds})" };
        lines.AddRange(session.PhraseProgress.SummaryLines());
        if (lines.Count == 1)
        {
            lines.Add("  no phrase was used or shown");
        }

        return lines;
    }
}
