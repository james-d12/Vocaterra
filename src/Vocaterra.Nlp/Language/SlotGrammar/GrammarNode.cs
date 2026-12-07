namespace Vocaterra.Nlp.Language.SlotGrammar;

/// <summary>A node of a parsed slot grammar.</summary>
internal abstract record GrammarNode;

/// <summary>A literal word matched by surface form or lemma, ignoring accents.</summary>
internal sealed record LiteralNode(string Word) : GrammarNode;

/// <summary>A typed token such as <c>[NOUN:item]</c>: a part-of-speech tag, an optional verb lemma and an optional slot name.</summary>
internal sealed record TypedNode(string Tag, string Pos, string? Lemma, string? Slot) : GrammarNode;

/// <summary>
/// A <c>[WORD]</c> or <c>[WORD:slot]</c> token: exactly one token made of letters that is not only closed-class words (a name; an adverb or pronoun is not one). The slot, when named, takes the token
/// as written in the normalized text. The analyzer does not report such a token as unknown, and the reading resolver gives it no word class for the checks.
/// A <c>[NAME]</c> or <c>[NAME:slot]</c> token (<see cref="NamesOnly"/>, Z01) is the stricter form for a place where a word that is a common adjective or verb must not pass
/// for a name (<c>soy james</c> but not <c>soy alto</c>): the token has no reading at all, or only noun readings (<c>maría</c>, <c>luz</c>).
/// </summary>
internal sealed record WordNode(string? Slot, bool NamesOnly = false) : GrammarNode;

/// <summary>
/// A parenthesized choice between sequences, such as <c>(quiero|necesito)</c>. With a slot name (<c>(frío|calor|buen tiempo):weather</c>, M74) the group fills the
/// slot with the words of the alternative that matched: each literal as the grammar writes it, any other element's token as written in the normalized text, joined
/// by single spaces.
/// </summary>
internal sealed record GroupNode(IReadOnlyList<IReadOnlyList<GrammarNode>> Alternatives, string? Slot = null) : GrammarNode;

/// <summary>The matcher's marker of where a group with a slot name ends: the slot and the token position where the group began. It consumes no token.</summary>
internal sealed record GroupSlotEndNode(string Slot, int Start) : GrammarNode;

/// <summary>A node followed by <c>?</c>: it may match or be skipped.</summary>
internal sealed record OptionalNode(GrammarNode Inner) : GrammarNode;

/// <summary>The implicit optional leading subject pronoun every grammar allows.</summary>
internal sealed record DefaultSubjectNode : GrammarNode;

/// <summary>The conjunction, and a name that is a word of the lexicon, of the implicit compound subject <c>Luz y Mar</c> (M113); the pronouns are <see cref="DefaultSubjectNode"/>.</summary>
internal sealed record DefaultCompoundSubjectNode : GrammarNode;

/// <summary>
/// The name after a leading greeting (M113, <c>buenas tardes, Luz</c>), bound by the implicit <see cref="DefaultGreetingNode"/>. It is a name, as a <see cref="WordNode"/>
/// is, and it counts as an explicit element that names its word, so a grammar that reads the line with the name as the greeting's does not lose it to one that reads the
/// same word as a literal subject (<c>luz quiero pan</c> in <c>state_want</c>).
/// </summary>
internal sealed record VocativeNode : GrammarNode;

/// <summary>The implicit optional leading greeting (and the name that may follow it) every grammar allows (M113).</summary>
internal sealed record DefaultGreetingNode : GrammarNode;

/// <summary>The implicit optional trailing <c>por favor</c> every grammar allows.</summary>
internal sealed record DefaultPoliteNode : GrammarNode;
