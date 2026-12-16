using Vocaterra.Game.Core.Language.Speech;

namespace Vocaterra.Game.Core.Session;

// World lines go through the same speech index as a conversation. The front end drains the queue once a frame.
public sealed partial class VoxelSession
{
    /// <summary>The directions Luna gives on arrival at her cottage.</summary>
    public const string InnLinePool = "guide.camp.inn";

    private readonly List<SpokenLine> _spoken = [];

    /// <summary>The lines the world had an NPC say since the last call, in order (the front-end plays each in its speaker's voice and prints it), and clears them.</summary>
    public IReadOnlyList<SpokenLine> TakeSpoken()
    {
        var lines = _spoken.ToArray();
        _spoken.Clear();
        return lines;
    }

    private SpokenLine? JourneyLine(string poolId)
    {
        if (!Bundle.Dialogue.TryGetPoolById(poolId, out var pool) || pool.Variants.Count == 0)
        {
            return null;
        }

        var variant = pool.Variants[0];
        // World lines have no prompt to mark them heard through PhraseSupport.
        if (Phrases.Rows.FirstOrDefault(row => row.Prompt is null && row.Says == "hears" && row.AudioLineIds.Contains(variant.LineId)) is { } heard)
        {
            PhraseProgress.NoteHeard(heard.Id);
        }

        return new SpokenLine(SpeechSpeakers.OfPool(poolId, Data.Npcs), variant.Text, Locale.Line(variant.LineId));
    }

    private void SayInWorld(SpokenLine line)
    {
        _spoken.Add(line);
        var name = Data.Npcs.Find(line.Speaker)?.Called ?? Locale.NpcName(line.Speaker);
        var words = line.English is null ? $"“{line.Spanish}”" : $"“{line.Spanish}” ({line.English})";
        _hints.Add($"{name}: {words}");
    }
}

/// <summary>A line an NPC says on the world's own account (Y07), not in a conversation.</summary>
/// <param name="Speaker">The NPC's agent id (the voice).</param>
/// <param name="Spanish">The Spanish text.</param>
/// <param name="English">The English gloss, or <see langword="null"/> when the locale has none.</param>
public sealed record SpokenLine(string Speaker, string Spanish, string? English);
