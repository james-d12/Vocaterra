using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Phrases;

namespace Vocaterra.Game.Core.Session;

public abstract partial class GuideSession
{
    /// <summary>Due phrases, favourites and isolated practice using the same learner progress as conversations.</summary>
    public ReviewDeck Deck { get; }

    internal void NoteReviewed(string phraseId, string how) =>
        Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.ReviewAnswered, CurrentNpc, $"{phraseId}, {how}"));
}
