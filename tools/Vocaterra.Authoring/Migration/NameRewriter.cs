using System.Text.RegularExpressions;

namespace Vocaterra.Authoring.Migration;

/// <summary>
/// Rewrites the ids of a <see cref="NamesMap"/> inside text (CL09): the pools and their lines (<c>baker.greet</c>, <c>baker.greet.1</c>, <c>line.baker.greet.1</c>), the prompts
/// (<c>mayor.open</c>, <c>prompt.mayor.open</c>, <c>line.prompt.mayor.open</c>) and the NPC ids that change (<c>mayor.point</c>, <c>npc.mayor.role</c>, a bare
/// <c>"mayor"</c> value, <c>{npc:mayor}</c>). The unit is a word of letters, digits, <c>_</c>, <c>-</c> and <c>.</c>: its longest prefix up to a dot that is an id is replaced and
/// the rest (the line's number, the recording's slow mark and speaker) is kept, so a name that merely contains an id is not touched. An answer set's id (after `answer-sets/`: it may equal a prompt's) is not an id of the map. A bare NPC id is changed only where the caller says the
/// text is a value (no whitespace), so a sentence that says «the mayor» is left as it is.
/// </summary>
public sealed partial class NameRewriter
{
    private readonly Dictionary<string, string> _ids = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _npcs;

    /// <summary>Builds the rewriter of a map.</summary>
    public NameRewriter(NamesMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        foreach (var (old, @new) in map.Pools.Concat(map.Prompts).Concat(map.Aliases))
        {
            _ids[old] = @new;
        }

        _npcs = new Dictionary<string, string>(map.Npcs, StringComparer.Ordinal);
    }

    /// <summary>Whether the rewriter changes nothing.</summary>
    public bool IsIdentity => _ids.Count == 0 && _npcs.Count == 0;

    /// <summary>The new id of an id (a pool or a prompt), or the id itself.</summary>
    public string Id(string id) => _ids.GetValueOrDefault(id, id);

    /// <summary>The longest head of an id (up to a dot) that is a renamed pool or prompt: its new id and the rest (starting with the dot), or <see langword="null"/>.</summary>
    public (string New, string Tail)? Head(string id)
    {
        var cut = id.Length;
        while (true)
        {
            if (_ids.TryGetValue(id[..cut], out var renamed))
            {
                return (renamed, id[cut..]);
            }

            var dot = id.LastIndexOf('.', cut - 1);
            if (dot <= 0)
            {
                return null;
            }

            cut = dot;
        }
    }

    /// <summary>The new id of an NPC, or the id itself.</summary>
    public string Npc(string id) => _npcs.GetValueOrDefault(id, id);

    /// <summary>
    /// Rewrites every word of <paramref name="text"/>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="bareNpc">Whether a word that is an NPC id by itself is one (the text is a value), or may be an English word (prose).</param>
    public string Rewrite(string text, bool bareNpc)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (IsIdentity)
        {
            return text;
        }

        var result = Word().Replace(text, match => RewriteWord(match.Value, bareNpc));
        return _npcs.Count == 0 ? result : NpcPlaceholder().Replace(result, match => _npcs.TryGetValue(match.Groups[1].Value, out var npc) ? "{npc:" + npc + "}" : match.Value);
    }

    private string RewriteWord(string word, bool bareNpc)
    {
        var end = word.Length;
        while (end > 0 && word[end - 1] is '.' or '-')
        {
            end--;
        }

        return RewriteId(word[..end], bareNpc) + word[end..];
    }

    private string RewriteId(string id, bool bareNpc)
    {
        if (id.StartsWith("line.", StringComparison.Ordinal))
        {
            return "line." + RewriteId(id["line.".Length..], bareNpc);
        }

        if (id.StartsWith("prompt.", StringComparison.Ordinal))
        {
            return "prompt." + RewriteId(id["prompt.".Length..], bareNpc: false);
        }

        // The longest head up to a dot (or the whole word) that is an id; what follows it (the line's number, .slow, a speaker) is kept.
        var cut = id.Length;
        while (true)
        {
            if (_ids.TryGetValue(id[..cut], out var renamed))
            {
                var tail = id[cut..];
                return IsFileName(tail) ? id : renamed + RewriteSegments(tail, bareNpc: false);
            }

            var dot = id.LastIndexOf('.', cut - 1);
            if (dot <= 0)
            {
                break;
            }

            cut = dot;
        }

        return RewriteSegments(id, bareNpc);
    }

    // Whether the text after a dot is a file's extension (answer-sets/lesson-hello.json names a file, not the prompt).
    private static bool IsFileName(string tail) => tail.StartsWith(".json", StringComparison.Ordinal) || tail.StartsWith(".md", StringComparison.Ordinal) || tail.StartsWith(".wav", StringComparison.Ordinal);

    // An NPC id that is a whole segment of a dotted id (<npc>.<event>, npc.<npc>.role, <line>.<npc>), or the whole id when the caller says it is a value.
    private string RewriteSegments(string id, bool bareNpc)
    {
        if (_npcs.Count == 0)
        {
            return id;
        }

        if (!id.Contains('.', StringComparison.Ordinal))
        {
            return bareNpc && _npcs.TryGetValue(id, out var whole) ? whole : id;
        }

        var segments = id.Split('.');
        for (var i = 0; i < segments.Length; i++)
        {
            if (_npcs.TryGetValue(segments[i], out var npc))
            {
                segments[i] = npc;
            }
        }

        return string.Join('.', segments);
    }

    [GeneratedRegex(@"(?<!answer-sets/)[A-Za-z0-9_][A-Za-z0-9_.\-]*", RegexOptions.CultureInvariant)]
    private static partial Regex Word();

    [GeneratedRegex(@"\{npc:([A-Za-z0-9_\-]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex NpcPlaceholder();

    /// <summary>Whether a text has no whitespace: a value, not prose.</summary>
    public static bool IsValue(string text) => !text.Any(char.IsWhiteSpace);
}
