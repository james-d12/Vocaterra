using System.Text;

namespace Vocaterra.Nlp.Language.SlotGrammar;

using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Packs;

/// <summary>A parsed slot grammar pattern such as <c>[PRON]? [VERB:tener] [NUM:qty] [NOUN:item]</c>.</summary>
public sealed class SlotGrammar
{
    private SlotGrammar(string id, string pattern, IReadOnlyList<GrammarNode> nodes)
    {
        Id = id;
        Pattern = pattern;
        Nodes = nodes;
        MinTokens = MinTokensOf(nodes);
        MaxTokens = MaxTokensOf(nodes);
        MaxLiteralTokens = MaxCountOf(nodes, static node => node is LiteralNode);
        MaxNamedTokens = MaxCountOf(nodes, static node => node is LiteralNode or TypedNode { Lemma: not null });
        RequiredElements = [.. RequiredElementsOf(nodes)];
    }

    /// <summary>The grammar identifier reported as <c>MatchedGrammarId</c>; defaults to the canonical pattern text.</summary>
    public string Id { get; }

    /// <summary>The canonical pattern text (single spaces, upper-case tags, lower-case literals).</summary>
    public string Pattern { get; }

    internal IReadOnlyList<GrammarNode> Nodes { get; }

    /// <summary>The fewest tokens the pattern's own elements consume in a match (the implicit subject pronoun and polite phrase not counted).</summary>
    internal int MinTokens { get; }

    /// <summary>The most tokens the pattern's own elements consume in a match (the implicit subject pronoun and polite phrase not counted).</summary>
    internal int MaxTokens { get; }

    /// <summary>The most tokens a match binds to literal words (an upper bound of <see cref="SlotGrammarMatch.LiteralTokenCount"/>).</summary>
    internal int MaxLiteralTokens { get; }

    /// <summary>The most tokens a match binds to elements that name the word (an upper bound of <see cref="SlotGrammarMatch.NamedTokenCount"/>).</summary>
    internal int MaxNamedTokens { get; }

    /// <summary>
    /// The elements that consume a token in every match: the literal words, typed elements and names outside every optional element, and those every alternative of a
    /// group has; distinct, in pattern order.
    /// </summary>
    internal IReadOnlyList<GrammarNode> RequiredElements { get; }

    // The folded keys of the required elements' words (a literal's word, a typed element's lemma; null for the others) under the last folding asked for, in one
    // object so that a reader on another thread sees a folding with its own keys.
    private RequiredKeySet? _requiredKeys;

    /// <summary>The folded keys (<see cref="ILexiconFolding.LenientKey"/>) of <see cref="RequiredElements"/>: a literal's word, a typed element's lemma, null for the others.</summary>
    internal string?[] RequiredKeys(ILexiconFolding folding)
    {
        if (_requiredKeys is { } cached && ReferenceEquals(cached.Folding, folding))
        {
            return cached.Keys;
        }

        var keys = RequiredElements.Select(element => element switch
        {
            LiteralNode literal => folding.LenientKey(literal.Word),
            TypedNode { Lemma: { } lemma } => folding.LenientKey(lemma),
            _ => null,
        }).ToArray();
        _requiredKeys = new RequiredKeySet(folding, keys);
        return keys;
    }

    private sealed record RequiredKeySet(ILexiconFolding Folding, string?[] Keys);

    /// <summary>
    /// Parses a pattern. Tokens: literal words; <c>[ART]</c>, <c>[PRON]</c>, <c>[DET]</c>, <c>[NUM:slot]</c>, <c>[NOUN:slot]</c>,
    /// <c>[ADJ:slot]</c>, <c>[ADV]</c>, <c>[PREP]</c>, <c>[CONJ]</c>, <c>[INTERJ]</c> (each with an optional slot), <c>[VERB]</c>,
    /// <c>[VERB:lemma]</c> and <c>[VERB:lemma:slot]</c>, <c>[WORD]</c> and <c>[WORD:slot]</c> (one token of letters that is not only closed-class words; a name); a <c>?</c>
    /// suffix makes an element optional; <c>(a|b c)</c> lists alternatives, and <c>(a|b c):slot</c> fills the slot with the words of the alternative that matched
    /// (M74: <c>(frío|buen tiempo):weather</c> gives <c>weather=buen tiempo</c>; each literal as the grammar writes it, any other element's token as written).
    /// </summary>
    /// <param name="pattern">The pattern text.</param>
    /// <param name="id">The grammar id; the canonical pattern when null.</param>
    /// <param name="folding">
    /// The folding whose <see cref="ILexiconFolding.Key"/> lower-cases the literal words and lemmas (M34, additive); null for the language-neutral key (Unicode NFC
    /// and invariant lower case, which is the Spanish key).
    /// </param>
    public static SlotGrammar Parse(string pattern, string? id = null, ILexiconFolding? folding = null)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var nodes = new SlotGrammarParser(pattern, folding).Parse();
        var canonical = Render(nodes);
        return new SlotGrammar(id ?? canonical, canonical, nodes);
    }

    /// <summary>The literal words of the pattern (including those inside alternatives), accent-folded and lower-case, distinct, in ordinal order.</summary>
    public IReadOnlyList<string> LiteralWords()
    {
        var words = new SortedSet<string>(StringComparer.Ordinal);
        Walk(Nodes, node =>
        {
            if (node is LiteralNode literal)
            {
                words.Add(literal.Word);
            }
        });
        return [.. words];
    }

    /// <summary>The lemmas named by <c>[VERB:lemma]</c> elements, distinct, in ordinal order.</summary>
    public IReadOnlyList<string> VerbLemmas()
    {
        var lemmas = new SortedSet<string>(StringComparer.Ordinal);
        Walk(Nodes, node =>
        {
            if (node is TypedNode { Lemma: { } lemma })
            {
                lemmas.Add(lemma);
            }
        });
        return [.. lemmas];
    }

    /// <summary>
    /// Describes every optional <c>[WORD]</c> element that sits next to another optional element in the same sequence (before or after it), as text such as
    /// <c>[WORD:item]? next to [ART]?</c>; empty when there is none. An optional name beside an optional word can absorb a word the author meant for the
    /// other element or for no element at all (<c>ayer</c> read as the item), so the content lint reports it.
    /// </summary>
    public IReadOnlyList<string> OptionalWordNeighbours()
    {
        var found = new List<string>();
        FindOptionalWordNeighbours(Nodes, found);
        return found;
    }

    private static void FindOptionalWordNeighbours(IReadOnlyList<GrammarNode> sequence, List<string> found)
    {
        for (var i = 0; i < sequence.Count; i++)
        {
            if (sequence[i] is OptionalNode { Inner: WordNode })
            {
                foreach (var j in new[] { i - 1, i + 1 })
                {
                    if (j >= 0 && j < sequence.Count && sequence[j] is OptionalNode)
                    {
                        found.Add($"{Render([sequence[i]])} next to {Render([sequence[j]])}");
                    }
                }
            }

            switch (sequence[i])
            {
                case OptionalNode { Inner: GroupNode inner }:
                    foreach (var alternative in inner.Alternatives)
                    {
                        FindOptionalWordNeighbours(alternative, found);
                    }

                    break;
                case GroupNode group:
                    foreach (var alternative in group.Alternatives)
                    {
                        FindOptionalWordNeighbours(alternative, found);
                    }

                    break;
                default:
                    break;
            }
        }
    }

    private static int MinTokensOf(IReadOnlyList<GrammarNode> nodes) => nodes.Sum(static node => node switch
    {
        OptionalNode => 0,
        GroupNode group => group.Alternatives.Min(MinTokensOf),
        _ => 1,
    });

    private static int MaxTokensOf(IReadOnlyList<GrammarNode> nodes) => nodes.Sum(static node => node switch
    {
        OptionalNode optional => MaxTokensOf([optional.Inner]),
        GroupNode group => group.Alternatives.Max(MaxTokensOf),
        _ => 1,
    });

    private static int MaxCountOf(IReadOnlyList<GrammarNode> nodes, Func<GrammarNode, bool> counts) => nodes.Sum(node => node switch
    {
        OptionalNode optional => MaxCountOf([optional.Inner], counts),
        GroupNode group => group.Alternatives.Max(alternative => MaxCountOf(alternative, counts)),
        _ => counts(node) ? 1 : 0,
    });

    private static List<GrammarNode> RequiredElementsOf(IReadOnlyList<GrammarNode> nodes)
    {
        var required = new List<GrammarNode>();
        foreach (var node in nodes)
        {
            switch (node)
            {
                case LiteralNode or TypedNode or WordNode:
                    if (!required.Contains(node))
                    {
                        required.Add(node);
                    }

                    break;
                case GroupNode group:
                    var common = RequiredElementsOf(group.Alternatives[0]);
                    foreach (var alternative in group.Alternatives.Skip(1))
                    {
                        var other = RequiredElementsOf(alternative);
                        common.RemoveAll(element => !other.Contains(element));
                    }

                    required.AddRange(common.Where(element => !required.Contains(element)));
                    break;
                default:
                    break;
            }
        }

        return required;
    }

    private static void Walk(IReadOnlyList<GrammarNode> nodes, Action<GrammarNode> visit)
    {
        foreach (var node in nodes)
        {
            visit(node);
            switch (node)
            {
                case OptionalNode optional:
                    Walk([optional.Inner], visit);
                    break;
                case GroupNode group:
                    foreach (var alternative in group.Alternatives)
                    {
                        Walk(alternative, visit);
                    }

                    break;
                default:
                    break;
            }
        }
    }

    /// <summary>Returns the canonical pattern text.</summary>
    public override string ToString()
    {
        return Pattern;
    }

    private static string Render(IReadOnlyList<GrammarNode> nodes)
    {
        var builder = new StringBuilder();
        for (var i = 0; i < nodes.Count; i++)
        {
            if (i > 0)
            {
                builder.Append(' ');
            }

            Render(builder, nodes[i]);
        }

        return builder.ToString();
    }

    private static void Render(StringBuilder builder, GrammarNode node)
    {
        switch (node)
        {
            case LiteralNode literal:
                builder.Append(literal.Word);
                break;
            case TypedNode typed:
                builder.Append('[').Append(typed.Tag);
                if (typed.Lemma is not null)
                {
                    builder.Append(':').Append(typed.Lemma);
                }

                if (typed.Slot is not null)
                {
                    builder.Append(':').Append(typed.Slot);
                }

                builder.Append(']');
                break;
            case WordNode word:
                builder.Append(word.NamesOnly ? "[NAME" : "[WORD");
                if (word.Slot is not null)
                {
                    builder.Append(':').Append(word.Slot);
                }

                builder.Append(']');
                break;
            case OptionalNode optional:
                Render(builder, optional.Inner);
                builder.Append('?');
                break;
            case GroupNode group:
                builder.Append('(');
                for (var i = 0; i < group.Alternatives.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append('|');
                    }

                    builder.Append(Render(group.Alternatives[i]));
                }

                builder.Append(')');
                if (group.Slot is not null)
                {
                    builder.Append(':').Append(group.Slot);
                }

                break;
            default:
                throw new InvalidOperationException($"Unexpected grammar node {node.GetType().Name}.");
        }
    }
}

/// <summary>Recursive-descent parser for the slot grammar DSL.</summary>
internal sealed class SlotGrammarParser
{
    private static readonly Dictionary<string, string> TagToPos = new(StringComparer.Ordinal)
    {
        ["ART"] = LexiconSchema.Article,
        ["PRON"] = LexiconSchema.Pronoun,
        ["NUM"] = LexiconSchema.Numeral,
        ["NOUN"] = LexiconSchema.Noun,
        ["ADJ"] = LexiconSchema.Adjective,
        ["VERB"] = LexiconSchema.Verb,
        ["ADV"] = LexiconSchema.Adverb,
        ["PREP"] = LexiconSchema.Preposition,
        ["CONJ"] = LexiconSchema.Conjunction,
        ["INTERJ"] = LexiconSchema.Interjection,
        ["DET"] = TypedMatching.DeterminerPos,
    };

    private readonly string _text;
    private readonly ILexiconFolding? _folding;
    private int _index;

    public SlotGrammarParser(string text, ILexiconFolding? folding = null)
    {
        _text = text;
        _folding = folding;
    }

    private string Key(string text) => _folding is null ? TextKey.Of(text) : _folding.Key(text);

    public IReadOnlyList<GrammarNode> Parse()
    {
        var nodes = ParseSequence(inGroup: false);
        if (nodes.Count == 0)
        {
            throw Error("pattern is empty");
        }

        return nodes;
    }

    private static bool IsLiteralChar(char c)
    {
        return !char.IsWhiteSpace(c) && c is not ('(' or ')' or '[' or ']' or '|' or '?');
    }

    private static bool IsSlotName(string name)
    {
        if (name.Length == 0 || char.IsDigit(name[0]))
        {
            return false;
        }

        foreach (var c in name)
        {
            if (!(char.IsAsciiLetterOrDigit(c) || c == '_'))
            {
                return false;
            }
        }

        return true;
    }

    private List<GrammarNode> ParseSequence(bool inGroup)
    {
        var nodes = new List<GrammarNode>();
        while (true)
        {
            SkipWhitespace();
            if (_index >= _text.Length)
            {
                if (inGroup)
                {
                    throw Error("unterminated '('");
                }

                return nodes;
            }

            var c = _text[_index];
            if (c is ')' or '|')
            {
                if (inGroup)
                {
                    return nodes;
                }

                throw Error($"unexpected '{c}'");
            }

            nodes.Add(ParseItem());
        }
    }

    private GrammarNode ParseItem()
    {
        var c = _text[_index];
        GrammarNode node;
        if (c == '(')
        {
            node = ParseGroup();
        }
        else if (c == '[')
        {
            node = ParseTyped();
        }
        else if (IsLiteralChar(c))
        {
            var start = _index;
            while (_index < _text.Length && IsLiteralChar(_text[_index]))
            {
                _index++;
            }

            var word = _text[start.._index];
            if (word.StartsWith(':'))
            {
                // M74: a group's slot name follows its closing parenthesis directly, before any '?': (a|b):slot?.
                throw Error($"unexpected '{word}': a group's slot name follows its ')' before any '?'");
            }

            node = new LiteralNode(Key(word));
        }
        else
        {
            throw Error($"unexpected '{c}'");
        }

        if (_index < _text.Length && _text[_index] == '?')
        {
            _index++;
            node = new OptionalNode(node);
        }

        return node;
    }

    private GroupNode ParseGroup()
    {
        _index++;
        var alternatives = new List<IReadOnlyList<GrammarNode>>();
        while (true)
        {
            alternatives.Add(ParseSequence(inGroup: true));
            if (_text[_index] == '|')
            {
                _index++;
                continue;
            }

            _index++;
            return new GroupNode(alternatives, ParseGroupSlot());
        }
    }

    // M74: a group may name a slot right after its closing parenthesis, (frío|calor):weather.
    private string? ParseGroupSlot()
    {
        if (_index >= _text.Length || _text[_index] != ':')
        {
            return null;
        }

        var start = ++_index;
        while (_index < _text.Length && (char.IsAsciiLetterOrDigit(_text[_index]) || _text[_index] == '_'))
        {
            _index++;
        }

        var slot = _text[start.._index];
        if (!IsSlotName(slot))
        {
            throw Error($"invalid slot name '{slot}' after a group");
        }

        return slot;
    }

    private GrammarNode ParseTyped()
    {
        var close = _text.IndexOf(']', _index);
        if (close < 0)
        {
            throw Error("unterminated '['");
        }

        var content = _text[(_index + 1)..close];
        _index = close + 1;
        var parts = content.Split(':');
        var tag = parts[0].Trim().ToUpperInvariant();
        var args = parts.Skip(1).Select(static part => part.Trim()).ToArray();
        if (tag is "WORD" or "NAME")
        {
            if (args.Length > 1)
            {
                throw Error($"too many arguments in '[{content}]'");
            }

            var wordSlot = args.Length > 0 ? args[0] : null;
            if (wordSlot is not null && !IsSlotName(wordSlot))
            {
                throw Error($"invalid slot name '{wordSlot}' in '[{content}]'");
            }

            return new WordNode(wordSlot, tag == "NAME");
        }

        if (!TagToPos.TryGetValue(tag, out var pos))
        {
            throw Error($"unknown tag '[{content}]'");
        }

        string? lemma = null;
        string? slot = null;
        if (tag == "VERB")
        {
            if (args.Length > 2)
            {
                throw Error($"too many arguments in '[{content}]'");
            }

            lemma = args.Length > 0 ? Key(args[0]) : null;
            slot = args.Length > 1 ? args[1] : null;
            if (lemma is { Length: 0 })
            {
                throw Error($"empty lemma in '[{content}]'");
            }
        }
        else
        {
            if (args.Length > 1)
            {
                throw Error($"too many arguments in '[{content}]'");
            }

            slot = args.Length > 0 ? args[0] : null;
        }

        if (slot is not null && !IsSlotName(slot))
        {
            throw Error($"invalid slot name '{slot}' in '[{content}]'");
        }

        return new TypedNode(tag, pos, lemma, slot);
    }

    private void SkipWhitespace()
    {
        while (_index < _text.Length && char.IsWhiteSpace(_text[_index]))
        {
            _index++;
        }
    }

    private FormatException Error(string message)
    {
        return new FormatException($"Invalid slot grammar '{_text}' at position {_index}: {message}.");
    }
}
