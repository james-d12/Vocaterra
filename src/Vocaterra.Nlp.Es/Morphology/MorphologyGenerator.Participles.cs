namespace Vocaterra.Nlp.Es.Morphology;

using Vocaterra.Nlp.Es.Normalization;
using Vocaterra.Nlp.Language.Lexicon;

// M141: the Spanish past participle, for the present perfect (he comido). Generated from the infinitive, not listed in the lexicon: the regular -ado / -ido, and the irregular
// participles of the table below with the verbs compounded on them (descubrir, deshacer, devolver, suponer). A word is read as a participle only where a lexicon verb has
// it, so the readings follow the lexicon of the bundle.
public sealed partial class MorphologyGenerator
{
    // The irregular participles: the ending of the infinitive, the participle that replaces it, and the prefixes the verb takes in this form (null: any). ver and
    // decir are short enough to end other verbs (mover, maldecir: regular), so they take a few prefixes only; romper, morir and satisfacer stand alone.
    private static readonly (string Infinitive, string Participle, string[]? Prefixes)[] IrregularParticiples =
    [
        ("scribir", "scrito", null),
        ("cubrir", "cubierto", null),
        ("abrir", "abierto", null),
        ("hacer", "hecho", null),
        ("poner", "puesto", null),
        ("volver", "vuelto", null),
        ("solver", "suelto", null),
        ("freír", "frito", null),
        ("decir", "dicho", ["", "pre", "contra", "des"]),
        ("ver", "visto", ["", "pre", "entre", "re"]),
        ("romper", "roto", [""]),
        ("morir", "muerto", [""]),
        ("satisfacer", "satisfecho", [""]),
    ];

    /// <inheritdoc />
    public string? PastParticiple(string lemma)
    {
        ArgumentNullException.ThrowIfNull(lemma);
        var verb = TextFolding.Normalize(lemma);
        foreach (var (infinitive, participle, prefixes) in IrregularParticiples)
        {
            if (verb.EndsWith(infinitive, StringComparison.Ordinal) && (prefixes is null || prefixes.Contains(verb[..^infinitive.Length], StringComparer.Ordinal)))
            {
                return verb[..^infinitive.Length] + participle;
            }
        }

        return RegularParticiple(verb);
    }

    /// <inheritdoc />
    public bool TryGetParticiple(string form, out ParticipleForm result)
    {
        ArgumentNullException.ThrowIfNull(form);
        result = null!;
        var written = TextFolding.Normalize(form);
        var key = TextFolding.StripAccents(form);

        // A word typed with an accent is the participle only where the accent is the participle's own (leído): rotó is the preterite of rotar, not roto without its accent.
        var unaccented = string.Equals(written, key, StringComparison.Ordinal);

        // The irregular participles first (dicho, abierto, descubierto, devuelto): the verb is the prefix before the ending and the infinitive of the table.
        foreach (var (infinitive, participle, prefixes) in IrregularParticiples)
        {
            var folded = TextFolding.StripAccents(participle);
            if (!unaccented || !key.EndsWith(folded, StringComparison.Ordinal))
            {
                continue;
            }

            var prefix = key[..^folded.Length];
            if (prefixes is not null && !prefixes.Contains(prefix, StringComparer.Ordinal))
            {
                continue;
            }

            if (LexiconVerb(prefix + infinitive, prefix + TextFolding.StripAccents(infinitive)) is { } lemma)
            {
                result = new ParticipleForm(lemma, PastParticiple(lemma)!, false);
                return true;
            }
        }

        // The regular formation: -ado of an -ar verb, -ido (-ído after a vowel) of an -er or -ir verb. The verb must be a lexicon verb; the participle it takes may
        // be another one, and then the word is the learner's regularization, unless the lexicon knows the word as something else (decido).
        foreach (var candidate in RegularVerbCandidates(key))
        {
            if (LexiconVerb(candidate.Lemma, candidate.Alternative) is not { } lemma || PastParticiple(lemma) is not { } expected)
            {
                continue;
            }

            if (!unaccented && !string.Equals(RegularParticiple(lemma), written, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(TextFolding.StripAccents(expected), key, StringComparison.Ordinal))
            {
                result = new ParticipleForm(lemma, expected, false);
                return true;
            }

            if (!IsKnownWord(written))
            {
                result = new ParticipleForm(lemma, expected, true);
                return true;
            }
        }

        return false;
    }

    private static string? RegularParticiple(string verb)
    {
        if (verb.Length < 2)
        {
            return null;
        }

        var stem = verb[..^2];
        if (verb.EndsWith("ar", StringComparison.Ordinal))
        {
            return stem + "ado";
        }

        if (verb.EndsWith("er", StringComparison.Ordinal) || verb.EndsWith("ir", StringComparison.Ordinal))
        {
            return stem + (stem.Length > 0 && "aeo".Contains(stem[^1], StringComparison.Ordinal) ? "ído" : "ido");
        }

        if (verb.EndsWith("ír", StringComparison.Ordinal))
        {
            return verb[..^2] + "ído";
        }

        return null;
    }

    // The infinitives a regular participle (accents stripped) may come from, with the spelling of the lexicon lemma where it has an accent (oír, reír).
    private static IEnumerable<(string Lemma, string Alternative)> RegularVerbCandidates(string key)
    {
        if (key.Length < 3)
        {
            yield break;
        }

        var stem = key[..^3];
        if (key.EndsWith("ado", StringComparison.Ordinal))
        {
            yield return (stem + "ar", stem + "ar");
        }
        else if (key.EndsWith("ido", StringComparison.Ordinal))
        {
            yield return (stem + "er", stem + "er");
            yield return (stem + "ir", stem + "ir");
            if (stem.Length > 0 && "aeo".Contains(stem[^1], StringComparison.Ordinal))
            {
                yield return (stem + "ír", stem + "ír");
            }
        }
    }

    // The lexicon lemma of a verb, trying the spelling with its accent too (the lexicon keeps oír, reír, freír), or null when no verb has it.
    private string? LexiconVerb(string lemma, string alternative)
    {
        foreach (var spelling in new[] { lemma, alternative, AccentedInfinitive(lemma) }.Distinct(StringComparer.Ordinal))
        {
            if (spelling is null)
            {
                continue;
            }

            foreach (var entry in _lexicon.EntriesForLemma(spelling))
            {
                if (entry.Pos == LexiconSchema.Verb)
                {
                    return entry.Lemma;
                }
            }
        }

        return null;
    }

    // oir -> oír, reir -> reír, freir -> freír: the -ir verbs whose stem ends in a vowel before the i (the accent marks the hiatus).
    private static string? AccentedInfinitive(string lemma)
    {
        return lemma.Length > 2 && lemma.EndsWith("ir", StringComparison.Ordinal) && "aeo".Contains(lemma[^3], StringComparison.Ordinal) ? lemma[..^2] + "ír" : null;
    }
}
