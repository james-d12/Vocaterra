using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// What a prompts file says once for all its prompts (CL03, M121): the members a prompt writes none of take these. Every member is optional. The core knows
/// no intent or answer-set id: the content names them here, so a game's own words never sit in the core.
/// </summary>
/// <param name="Mode">The recognition mode of a prompt that writes none.</param>
/// <param name="Difficulty">The difficulty of a prompt that writes none.</param>
/// <param name="AnswerSetId">The answer set of a prompt that writes none.</param>
/// <param name="AllowedIntentIds">Intents added to every prompt's own <c>allowedIntentIds</c> (those it does not list yet are put after its own).</param>
/// <param name="AgentId">The agent of a prompt that writes no <c>agentId</c> (a prompt writes <c>"agentId": null</c> for none).</param>
/// <param name="SlotGrammarIds">Slot grammars added to every prompt's own <c>slotGrammarIds</c>, like the intents.</param>
public sealed record PromptDefaults(
    RecognitionMode? Mode = null,
    Difficulty? Difficulty = null,
    string? AnswerSetId = null,
    IReadOnlyList<string>? AllowedIntentIds = null,
    string? AgentId = null,
    IReadOnlyList<string>? SlotGrammarIds = null)
{
    internal static readonly string[] Keys = ["mode", "difficulty", "answerSetId", "allowedIntentIds", "agentId", "slotGrammarIds"];

    /// <summary>Reads a <c>defaults</c> object.</summary>
    /// <exception cref="JsonException">The text is not an object of the members above.</exception>
    public static PromptDefaults FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return FromNode(ShorthandJson.Parse(json));
    }

    internal static PromptDefaults FromNode(JsonNode? node)
    {
        if (node is not JsonObject obj)
        {
            throw new JsonException("defaults must be an object.");
        }

        foreach (var key in obj.Select(static pair => pair.Key))
        {
            if (!Keys.Contains(key, StringComparer.Ordinal))
            {
                throw new JsonException($"defaults has an unknown key '{key}' (expected {string.Join(", ", Keys)}).");
            }
        }

        foreach (var key in new[] { "allowedIntentIds", "slotGrammarIds" })
        {
            if (obj[key] is { } list && ShorthandJson.AsStrings(list) is null)
            {
                throw new JsonException($"defaults.{key} must be an array of strings.");
            }
        }

        return CanonicalJson.Deserialize<PromptDefaults>(obj.ToJsonString());
    }

    /// <summary>The object of the members that are set.</summary>
    public JsonObject ToNode()
    {
        var node = new JsonObject();
        if (Mode is { } mode)
        {
            node["mode"] = mode.ToString();
        }

        if (Difficulty is { } difficulty)
        {
            node["difficulty"] = difficulty.ToString();
        }

        if (AnswerSetId is not null)
        {
            node["answerSetId"] = AnswerSetId;
        }

        if (AllowedIntentIds is not null)
        {
            node["allowedIntentIds"] = ShorthandJson.StringArray(AllowedIntentIds);
        }

        if (AgentId is not null)
        {
            node["agentId"] = AgentId;
        }

        if (SlotGrammarIds is not null)
        {
            node["slotGrammarIds"] = ShorthandJson.StringArray(SlotGrammarIds);
        }

        return node;
    }
}

/// <summary>
/// The prompt defaults (CL03, M121): a prompts file is today's array of prompts, or an object <c>{ "defaults": { ... }, "prompts": [ ... ] }</c>, and loads to
/// exactly the prompts the long form loads to. The <see cref="PromptDefaults"/> of a file apply to the prompts of that file only.
/// <list type="bullet">
/// <item>A member a prompt does not write (<c>mode</c>, <c>difficulty</c>, <c>answerSetId</c>, <c>agentId</c>) is the default's; a member it writes wins, <c>"agentId": null</c> included.</item>
/// <item>The lists <c>allowedIntentIds</c> and <c>slotGrammarIds</c> are added to, not replaced: the prompt's own entries come first, in the order written, then the
/// default's entries the prompt does not list (in the default's order). A prompt that writes no list gets the default's.</item>
/// <item><c>"defaults": false</c> in a prompt opts out of every default of the file: the prompt is read as written (this is how a list is replaced instead of added to).</item>
/// <item><c>promptId</c> and <c>text</c> have no default.</item>
/// <item>A file with <c>"overlay": true</c> (CL10, M123) holds no prompts of its own: its entries add members (the text, in a course) to the prompt of the same <c>promptId</c>
/// in another file, before that file's defaults apply (see <see cref="Compose"/>).</item>
/// </list>
/// </summary>
public static class PromptShorthand
{
    private static readonly string[] ListKeys = ["allowedIntentIds", "slotGrammarIds"];

    /// <summary>Reads a prompts file (the array, or the object with defaults) into its prompts, in file order.</summary>
    /// <exception cref="JsonException">The text is not a list of prompts after the defaults, or has a prompt without a member nothing supplies, or is an overlay file (which only a bundle load can complete).</exception>
    public static IReadOnlyList<PromptSpec> Expand(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var file = Read(json);
        if (file.Overlay)
        {
            throw new JsonException("An overlay prompts file adds members to prompts that another file defines; it loads only as part of a bundle.");
        }

        return ExpandEntries(file);
    }

    /// <summary>
    /// Reads the shape of a prompts file without expanding it: the array, or the object with <c>defaults</c> and <c>prompts</c> and, for an overlay file
    /// (CL10, M123), <c>"overlay": true</c>. An overlay file adds members to prompts that another file defines, by <c>promptId</c> (see <see cref="Compose"/>):
    /// it takes no <c>defaults</c>, and each entry names its <c>promptId</c> and the members it adds.
    /// </summary>
    internal static PromptFile Read(string json)
    {
        JsonArray prompts;
        PromptDefaults? defaults = null;
        var overlay = false;
        switch (ShorthandJson.Parse(json))
        {
            case JsonArray array:
                prompts = array;
                break;
            case JsonObject root:
                foreach (var key in root.Select(static pair => pair.Key))
                {
                    if (key is not ("defaults" or "prompts" or "overlay"))
                    {
                        throw new JsonException($"A prompts file has an unknown key '{key}' (expected defaults, prompts and overlay).");
                    }
                }

                if (root.ContainsKey("overlay"))
                {
                    overlay = root["overlay"] is JsonValue flag && flag.TryGetValue<bool>(out var on) ? on : throw new JsonException("A prompts file's 'overlay' must be true or false.");
                }

                prompts = root["prompts"] as JsonArray ?? throw new JsonException("A prompts file with defaults needs a 'prompts' array.");
                if (root["defaults"] is { } node)
                {
                    if (overlay)
                    {
                        throw new JsonException("An overlay prompts file takes no 'defaults': the defaults belong to the file that defines the prompt.");
                    }

                    defaults = PromptDefaults.FromNode(node);
                }

                break;
            default:
                throw new JsonException("A prompts file is an array of prompts, or an object with defaults and prompts.");
        }

        if (overlay)
        {
            foreach (var node in prompts)
            {
                if (node is not JsonObject entry || ShorthandJson.AsString(entry["promptId"]) is not { Length: > 0 })
                {
                    throw new JsonException("Every entry of an overlay prompts file needs a promptId.");
                }

                if (entry.ContainsKey("defaults"))
                {
                    throw new JsonException($"overlay prompt '{ShorthandJson.AsString(entry["promptId"])}': 'defaults' has no meaning in an overlay.");
                }
            }
        }

        return new PromptFile(defaults, prompts, overlay);
    }

    /// <summary>
    /// Adds the members of every overlay entry to the prompt of the same <c>promptId</c> in the other files (CL10, M123, ADR 0013): the prompt is one object
    /// put together from the layers before any default applies, so the defaults of the file that defines it still fill what neither gives. A member written
    /// in both is a problem, a prompt overlaid twice is a problem, and an overlay entry whose prompt no file defines is a problem; each names the file.
    /// </summary>
    /// <param name="files">The files read, in the order the problems should be reported; the overlay files are told apart by <see cref="PromptFile.Overlay"/>.</param>
    /// <param name="problems">Receives the problems.</param>
    internal static void Compose(IReadOnlyList<(string Path, PromptFile File)> files, List<string> problems)
    {
        var bases = new Dictionary<string, (string Path, JsonObject Entry)>(StringComparer.Ordinal);
        foreach (var (path, file) in files)
        {
            if (file.Overlay)
            {
                continue;
            }

            foreach (var node in file.Prompts)
            {
                if (node is JsonObject entry && ShorthandJson.AsString(entry["promptId"]) is { } id)
                {
                    bases.TryAdd(id, (path, entry));
                }
            }
        }

        var overlaid = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, file) in files)
        {
            if (!file.Overlay)
            {
                continue;
            }

            foreach (var entry in file.Prompts.OfType<JsonObject>())
            {
                var id = ShorthandJson.AsString(entry["promptId"])!;
                if (!bases.TryGetValue(id, out var target))
                {
                    problems.Add($"{path}: overlay prompt '{id}' has no prompt to add to: no other prompts file defines it.");
                    continue;
                }

                if (!overlaid.TryAdd(id, path))
                {
                    problems.Add($"{path}: prompt '{id}' is already overlaid by {overlaid[id]}.");
                    continue;
                }

                foreach (var (key, value) in entry.ToList())
                {
                    if (string.Equals(key, "promptId", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (target.Entry.ContainsKey(key))
                    {
                        problems.Add($"{path}: prompt '{id}' gives '{key}' twice: it is also in {target.Path}.");
                    }
                    else
                    {
                        target.Entry[key] = value?.DeepClone();
                    }
                }
            }
        }
    }

    /// <summary>The prompts of a read file (not an overlay), with its defaults applied, in file order.</summary>
    internal static IReadOnlyList<PromptSpec> ExpandEntries(PromptFile file)
    {
        var defaults = file.Defaults;
        var result = new List<PromptSpec>(file.Prompts.Count);
        foreach (var node in file.Prompts)
        {
            if (node is JsonObject prompt)
            {
                Apply(prompt, defaults);
            }

            var spec = node is null ? null : CanonicalJson.Deserialize<PromptSpec>(node.ToJsonString());
            if ((object?)spec is null
                || string.IsNullOrWhiteSpace(spec.PromptId)
                || (object?)spec.AnswerSetId is null
                || (object?)spec.AllowedIntentIds is null
                || (object?)spec.SlotGrammarIds is null)
            {
                throw new JsonException("Every prompt needs promptId, answerSetId, allowedIntentIds and slotGrammarIds.");
            }

            result.Add(spec);
        }

        return result;
    }

    /// <summary>
    /// Writes prompts in the shorthand against the defaults. A member equal to the default is left out. A list that ends with the default's entries is written
    /// without them, one that holds them elsewhere is written as it is; a prompt whose list lacks an entry of the default's cannot be written with the defaults,
    /// and is written in full with <c>"defaults": false</c>. It never invents defaults: they are the caller's choice. With no defaults the result is the
    /// plain array. <see cref="Expand"/> of the result gives back the prompts.
    /// </summary>
    /// <param name="prompts">The prompts as loaded.</param>
    /// <param name="defaults">What the file says once, or null for none.</param>
    /// <returns>The text of the prompts file, indented.</returns>
    public static string Convert(IReadOnlyList<PromptSpec> prompts, PromptDefaults? defaults)
    {
        ArgumentNullException.ThrowIfNull(prompts);
        var array = new JsonArray();
        foreach (var prompt in prompts)
        {
            array.Add(PromptNode(prompt, defaults));
        }

        if (defaults is null)
        {
            return array.ToJsonString(ShorthandJson.Indented);
        }

        return new JsonObject { ["defaults"] = defaults.ToNode(), ["prompts"] = array }.ToJsonString(ShorthandJson.Indented);
    }

    private static void Apply(JsonObject prompt, PromptDefaults? defaults)
    {
        var apply = true;
        if (prompt.TryGetPropertyValue("defaults", out var flag))
        {
            if (flag is JsonValue value && value.TryGetValue<bool>(out var on))
            {
                apply = on;
            }
            else
            {
                throw new JsonException($"prompt '{ShorthandJson.AsString(prompt["promptId"])}': 'defaults' must be false (to opt out) or left out.");
            }

            prompt.Remove("defaults");
        }

        if (!apply || defaults is null)
        {
            return;
        }

        var supplied = defaults.ToNode();
        foreach (var (key, value) in supplied.ToList())
        {
            if (ListKeys.Contains(key, StringComparer.Ordinal))
            {
                var added = ShorthandJson.AsStrings(value)!;
                if (!prompt.ContainsKey(key))
                {
                    prompt[key] = ShorthandJson.StringArray(added);
                }
                else if (ShorthandJson.AsStrings(prompt[key]) is { } own)
                {
                    prompt[key] = ShorthandJson.StringArray(own.Concat(added.Where(entry => !own.Contains(entry, StringComparer.Ordinal))));
                }
            }
            else if (!prompt.ContainsKey(key))
            {
                supplied.Remove(key);
                prompt[key] = value;
            }
        }
    }

    private static JsonObject PromptNode(PromptSpec prompt, PromptDefaults? defaults)
    {
        var node = new JsonObject { ["promptId"] = prompt.PromptId };
        var intents = ListNode(prompt.AllowedIntentIds, defaults?.AllowedIntentIds, out var intentsOk);
        var slots = ListNode(prompt.SlotGrammarIds, defaults?.SlotGrammarIds, out var slotsOk);
        if (!intentsOk || !slotsOk)
        {
            // A default the prompt does not hold would be added to it: read the prompt as written.
            defaults = null;
            node["defaults"] = false;
            intents = ListNode(prompt.AllowedIntentIds, null, out _);
            slots = ListNode(prompt.SlotGrammarIds, null, out _);
        }

        if (defaults?.Mode != prompt.Mode)
        {
            node["mode"] = prompt.Mode.ToString();
        }

        if (defaults?.Difficulty != prompt.Difficulty)
        {
            node["difficulty"] = prompt.Difficulty.ToString();
        }

        if (!string.Equals(defaults?.AnswerSetId, prompt.AnswerSetId, StringComparison.Ordinal))
        {
            node["answerSetId"] = prompt.AnswerSetId;
        }

        if (intents is not null)
        {
            node["allowedIntentIds"] = intents;
        }

        if (defaults?.AgentId is null || !string.Equals(defaults.AgentId, prompt.AgentId, StringComparison.Ordinal))
        {
            node["agentId"] = prompt.AgentId;
        }

        if (slots is not null)
        {
            node["slotGrammarIds"] = slots;
        }

        if (prompt.Text is not null)
        {
            node["text"] = prompt.Text;
        }

        return node;
    }

    // The list as the prompt writes it, null when it is left out; ok is false when the defaults cannot be used with this list.
    private static JsonArray? ListNode(IReadOnlyList<string> own, IReadOnlyList<string>? added, out bool ok)
    {
        ok = true;
        if (added is null)
        {
            return ShorthandJson.StringArray(own);
        }

        if (own.Count >= added.Count && own.Skip(own.Count - added.Count).SequenceEqual(added, StringComparer.Ordinal))
        {
            var rest = own.Take(own.Count - added.Count).ToList();
            return rest.Count == 0 ? null : ShorthandJson.StringArray(rest);
        }

        ok = added.All(entry => own.Contains(entry, StringComparer.Ordinal));
        return ShorthandJson.StringArray(own);
    }
}

/// <summary>A prompts file as written: its defaults, its entries (still unexpanded) and whether it is an overlay (see <see cref="PromptShorthand.Read"/>).</summary>
internal sealed record PromptFile(PromptDefaults? Defaults, JsonArray Prompts, bool Overlay);
