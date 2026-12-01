namespace Vocaterra.Game.Core.Dialogue;

/// <summary>
/// The last lines the player sent in one conversation, typed or spoken, for the text box to bring back with Up and Down as a terminal does (the owner, 2026-12-01). It holds
/// at most <see cref="Capacity"/> lines, the newest last; a line the same as the newest is not stored twice. Walking back keeps the half-typed text, and walking forward past
/// the newest line gives it back. The dialogue empties it when a conversation opens, so it never brings back a line from another one.
/// </summary>
public sealed class SentLines
{
    /// <summary>How many lines are kept.</summary>
    public const int Capacity = 5;

    private readonly List<string> _lines = [];
    private int _position;
    private string _draft = string.Empty;

    /// <summary>The kept lines, the oldest first.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>Whether a walk is in progress: the box shows a kept line, not the player's own text.</summary>
    public bool Walking => _position < _lines.Count;

    /// <summary>Keeps a sent line (a blank one is ignored) and ends any walk.</summary>
    /// <param name="line">The line as it was sent.</param>
    public void Add(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var trimmed = line.Trim();
        if (trimmed.Length > 0 && (_lines.Count == 0 || !string.Equals(_lines[^1], trimmed, StringComparison.Ordinal)))
        {
            _lines.Add(trimmed);
            if (_lines.Count > Capacity)
            {
                _lines.RemoveAt(0);
            }
        }

        _position = _lines.Count;
        _draft = string.Empty;
    }

    /// <summary>The line one step older than the one shown (Up), or <see langword="null"/> when there is none. The first step keeps <paramref name="current"/> as the draft.</summary>
    /// <param name="current">The text the box holds now.</param>
    public string? Older(string current)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (_position == 0)
        {
            return null;
        }

        if (!Walking)
        {
            _draft = current;
        }

        _position--;
        return _lines[_position];
    }

    /// <summary>The line one step newer than the one shown (Down): past the newest it is the draft again; <see langword="null"/> when no walk is in progress.</summary>
    public string? Newer()
    {
        if (!Walking)
        {
            return null;
        }

        _position++;
        return Walking ? _lines[_position] : _draft;
    }

    /// <summary>Forgets every line (a new conversation).</summary>
    public void Clear()
    {
        _lines.Clear();
        _position = 0;
        _draft = string.Empty;
    }
}
