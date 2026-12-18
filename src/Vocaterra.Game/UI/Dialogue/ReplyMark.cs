using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;

namespace Vocaterra.Game.UI.Dialogue;

/// <summary>Feedback beside the player's latest Cinematic reply.</summary>
public enum ReplyMark
{
    /// <summary>No graded answer, including an unclear recording.</summary>
    None,

    /// <summary>The answer was accepted.</summary>
    Correct,

    /// <summary>The answer was understood with a correctable mistake.</summary>
    Partial,

    /// <summary>The player needs a different answer.</summary>
    Incorrect,
}

public sealed partial class DialoguePanel
{
    /// <summary>Use the verdict of the submitted turn even after the lesson has advanced or Help is open.</summary>
    public static ReplyMark MarkFor(GuideTurn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        if (turn.Uncertain || string.IsNullOrWhiteSpace(turn.Line) || turn.Input == InputKind.Button || turn.Choice)
        {
            return ReplyMark.None;
        }

        // "No sé" and "Otra vez" can themselves be the target of a lesson.
        if (turn.AnswerAccepted != true && turn.Intent is "ask_help" or "dont_know" or "ask_repeat" or "ask_slower")
        {
            return ReplyMark.None;
        }

        if (turn.OffPromptIntent is not null && turn.AnswerAccepted is null && turn.Naming != NameCheck.Wrong)
        {
            return ReplyMark.None;
        }

        if (turn.AnswerAccepted == false || !turn.Communicated || turn.Naming == NameCheck.Wrong)
        {
            return ReplyMark.Incorrect;
        }

        return turn.Errors.Count > 0 ? ReplyMark.Partial : ReplyMark.Correct;
    }
}
