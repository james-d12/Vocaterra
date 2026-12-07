using Vocaterra.Nlp.Language.Intent;

namespace Vocaterra.Game.Core.Session;

public abstract partial class GuideSession
{
    // ---- The save (S10): what a save keeps of this session and a load puts back. Only the save module uses these.

    /// <summary>The NPCs whose key words were taught (the first panel opening on each; never again), in ordinal order.</summary>
    internal IReadOnlyList<string> KeyWordsTaughtBy => [.. _keyWordsTaught];

    /// <summary>Whether the NPC's key words were taught.</summary>
    /// <param name="npc">The NPC's id.</param>
    internal bool KeyWordsTaughtFor(string npc) => _keyWordsTaught.Contains(npc);

    /// <summary>Puts back the NPCs whose key words were taught (a load); the earlier ones are forgotten.</summary>
    /// <param name="npcs">Their ids.</param>
    internal void RestoreKeyWordsTaught(IEnumerable<string> npcs)
    {
        _keyWordsTaught.Clear();
        _keyWordsTaught.UnionWith(npcs);
    }

    /// <summary>The NPCs the player has met (L01): the panel opened on them once. A class opens on having met its teacher; an order is offered by its NPC at a talk (issue #54).</summary>
    public IReadOnlyList<string> MetNpcs => [.. _met];

    /// <summary>Whether the player has met the NPC (L01): talked to them.</summary>
    /// <param name="npc">The NPC's agent id.</param>
    public bool HasMet(string npc) => _met.Contains(npc);

    /// <summary>Marks an NPC as met without a talk (a session skip, a load).</summary>
    /// <param name="npc">The NPC's agent id.</param>
    internal void MarkMet(string npc) => _met.Add(npc);

    /// <summary>Puts back the NPCs met (a load); the earlier ones are forgotten.</summary>
    /// <param name="npcs">Their ids.</param>
    internal void RestoreMet(IEnumerable<string> npcs)
    {
        _met.Clear();
        _met.UnionWith(npcs);
    }

    /// <summary>Marks the NPC's key words as taught without the cards (a session skip).</summary>
    /// <param name="npc">The NPC's id.</param>
    internal void MarkKeyWordsTaught(string npc) => _keyWordsTaught.Add(npc);

    /// <summary>
    /// Whether the session can be saved now: no turn is on the worker, the key-word cards are not standing alone and no opening waits. A save
    /// taken in any other state would hold a half-applied turn.
    /// </summary>
    public bool CanSave => PendingTurns == 0 && !_keyWordsPending && _delayedOpening is null;

    /// <summary>The number the next submitted turn gets (turn ids are in the replay and the logs).</summary>
    internal long NextTurnId
    {
        get => _nextTurnId;
        set => _nextTurnId = value;
    }

    /// <summary>The learner-model steps of the cards shown that wait for the next collect (NPC, skill), in order.</summary>
    internal IReadOnlyList<(string Npc, string Skill)> DeferredSkills => _deferredSkills.ToArray();

    /// <summary>Puts the waiting learner-model steps back, in order.</summary>
    internal void RestoreDeferredSkills(IEnumerable<(string Npc, string Skill)> skills)
    {
        _deferredSkills.Clear();
        _deferredSkills.AddRange(skills);
    }

    /// <summary>The repair each NPC's last answered turn ended with (only those that ended with one), in ordinal NPC order.</summary>
    internal IReadOnlyList<(string Npc, RepairKind Repair)> LastRepairs() =>
        _lastRepair.Where(static pair => pair.Value is not null)
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
            .Select(static pair => (pair.Key, pair.Value!.Value))
            .ToArray();

    /// <summary>Puts back the repairs of the last answered turns.</summary>
    internal void RestoreLastRepairs(IEnumerable<(string Npc, RepairKind Repair)> repairs)
    {
        _lastRepair.Clear();
        foreach (var (npc, repair) in repairs)
        {
            _lastRepair[npc] = repair;
        }
    }

    /// <summary>The lemmas of the nouns whose word card has been shown, ordinal.</summary>
    internal IReadOnlyList<string> CardedLemmas() => CardedNouns.OrderBy(static lemma => lemma, StringComparer.Ordinal).ToArray();

    /// <summary>Puts back the nouns whose card was shown; each must be a catalogue noun.</summary>
    /// <exception cref="ArgumentException">A lemma is not a catalogue noun.</exception>
    internal void RestoreCarded(IEnumerable<string> lemmas)
    {
        CardedNouns.Clear();
        foreach (var lemma in lemmas)
        {
            if (Nouns.ForLemma(lemma) is null)
            {
                throw new ArgumentException($"'{lemma}' is not a catalogue noun.", nameof(lemmas));
            }

            _ = CardedNouns.Add(lemma);
        }
    }

    /// <summary>Puts back the stored seconds added by <see cref="SkipTime"/>.</summary>
    internal void RestoreSkippedSeconds(long seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        SkippedSeconds = seconds;
    }

    /// <summary>Puts back the arrow (a save keeps an arrow that is not a review question; the review is never saved).</summary>
    internal void RestorePointer(PointerMarker? pointer) => Pointer = pointer;

    /// <summary>
    /// Moves the stored time on by <paramref name="seconds"/> without stepping the world (the player waits, or the demo skips ahead). The
    /// next turn sees the later time.
    /// </summary>
    public void SkipTime(long seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        SkippedSeconds += seconds;
    }

}
