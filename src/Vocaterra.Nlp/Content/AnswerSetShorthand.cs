using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Language.Matching;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// A shared answer list (CL03, M110): answers that several answer sets repeat, kept once in <c>answer-sets/shared/&lt;listId&gt;.json</c> and included by name.
/// An answer of a list that leaves out <c>dialects</c> takes the dialects of the set that includes it, so in <see cref="Answers"/> an empty
/// <see cref="Answer.Dialects"/> means "the including set's".
/// </summary>
/// <param name="ListId">The list's id; it equals the file name.</param>
/// <param name="Answers">The answers, in order.</param>
public sealed record SharedAnswerList(string ListId, IReadOnlyList<Answer> Answers)
{
    /// <summary>Reads a list file with no include of its own: <c>{ "listId": "...", "answers": [ { "answerId", "canonical", "aliases"?, "dialects"? } ] }</c>.</summary>
    /// <exception cref="JsonException">The text is not a list, or holds an include (use <see cref="AnswerSetShorthand.Expand"/> for lists that include lists).</exception>
    public static SharedAnswerList FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (ShorthandJson.Parse(json) is not JsonObject root || ShorthandJson.AsString(root["listId"]) is not { Length: > 0 } listId || root["answers"] is not JsonArray answers)
        {
            throw new JsonException("A shared answer list is an object with listId and answers.");
        }

        if (answers.Any(static node => node is JsonObject obj && obj.ContainsKey("include")))
        {
            throw new JsonException("This reader takes a list without includes.");
        }

        var set = AnswerSet.FromJson(new JsonObject { ["answerSetId"] = listId, ["answers"] = answers.DeepClone() }.ToJsonString());
        return new SharedAnswerList(listId, set.Answers);
    }
}

/// <summary>
/// The answer-set shorthand (CL03, M110): an answer-set file that leaves out what repeats, and loads to exactly the set the long form loads to.
/// <list type="bullet">
/// <item><c>"dialects": [...]</c> beside <c>answerSetId</c> is the dialect list of every answer that writes none of its own; an answer's own <c>dialects</c>
/// (also an empty list) wins.</item>
/// <item>An element of <c>answers</c> may be <c>{ "include": "&lt;listId&gt;" }</c>: it stands for the answers of <c>answer-sets/shared/&lt;listId&gt;.json</c>, in place and in order.
/// An answer of the list without <c>dialects</c> takes the set's. A list may include lists.</item>
/// </list>
/// The answers after the expansion are checked as a set always is: an answer id used twice is refused.
/// </summary>
public static class AnswerSetShorthand
{
    /// <summary>Reads an answer-set file (long form, shorthand, or a mix) into its set.</summary>
    /// <param name="json">The text of the file.</param>
    /// <param name="lists">The text of each shared list file, by list id.</param>
    /// <param name="where">The file's path in the bundle, which every problem names.</param>
    /// <exception cref="ContentValidationException">A list is unknown or malformed, includes cycle, or the shorthand is malformed.</exception>
    /// <exception cref="JsonException">The text is not an answer set after the expansion (an answer id used twice among them).</exception>
    public static AnswerSet Expand(string json, IReadOnlyDictionary<string, string> lists, string where)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(where);
        return ExpandParsed(json, ParseLists(lists, []), where);
    }

    internal static AnswerSet ExpandParsed(string json, IReadOnlyDictionary<string, JsonArray> lists, string where)
    {
        var problems = new List<string>();
        var set = ExpandNode(json, lists, where, problems);
        if (problems.Count > 0 || set is null)
        {
            throw new ContentValidationException(problems);
        }

        return AnswerSet.FromJson(set.ToJsonString());
    }

    /// <summary>The problems of the lists on their own: a list that is not valid, an include of a list that does not exist and an include cycle, whether or not a set uses the list.</summary>
    /// <param name="lists">The text of each shared list file, by list id.</param>
    /// <returns>One problem per fault, each naming the list's file.</returns>
    public static IReadOnlyList<string> CheckLists(IReadOnlyDictionary<string, string> lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        var problems = new List<string>();
        var parsed = ParseLists(lists, problems);
        foreach (var id in parsed.Keys.Order(StringComparer.Ordinal))
        {
            Resolve(parsed[id], parsed, [id], ListPath(id), "answers", problems);
        }

        return problems;
    }

    /// <summary>
    /// Writes a set in the shorthand. The dialect list most answers share (the first on a tie, and only a list that is not empty) is written once beside the id;
    /// an answer with another list writes its own, and one with no dialects among others that have some writes an empty one. Each run of answers that equals a
    /// shared list (id, canonical, aliases, and dialects equal to the list's or, where the list has none, to the set's) becomes an include, the longest run
    /// first and the first list on a tie. It never invents a list and never writes a list the caller did not give. <see cref="Expand"/> of the result with the
    /// same lists gives back the set.
    /// </summary>
    /// <param name="set">The set as loaded.</param>
    /// <param name="shared">The lists that may be included.</param>
    /// <returns>The text of the answer-set file, indented.</returns>
    public static string Convert(AnswerSet set, IReadOnlyCollection<SharedAnswerList> shared)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(shared);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var list in shared)
        {
            if (!seen.Add(list.ListId))
            {
                throw new ArgumentException($"Two lists are called '{list.ListId}'.", nameof(shared));
            }
        }

        var common = set.Answers.Where(static answer => answer.Dialects.Count > 0).GroupBy(static answer => string.Join('\u0001', answer.Dialects))
            .OrderByDescending(static group => group.Count()).ThenBy(group => set.Answers.TakeWhile(answer => !ReferenceEquals(answer, group.First())).Count())
            .Select(static group => group.First().Dialects).FirstOrDefault();
        IReadOnlyList<string> setDialects = common ?? [];
        var root = new JsonObject { ["answerSetId"] = set.AnswerSetId };
        if (setDialects.Count > 0)
        {
            root["dialects"] = ShorthandJson.StringArray(setDialects);
        }

        var answers = new JsonArray();
        var i = 0;
        while (i < set.Answers.Count)
        {
            string? includeId = null;
            var length = 0;
            foreach (var list in shared)
            {
                if (list.Answers.Count > length && Matches(list, set.Answers, i, setDialects))
                {
                    includeId = list.ListId;
                    length = list.Answers.Count;
                }
            }

            if (includeId is not null)
            {
                answers.Add(new JsonObject { ["include"] = includeId });
                i += length;
                continue;
            }

            var answer = set.Answers[i];
            var node = new JsonObject { ["answerId"] = answer.AnswerId, ["canonical"] = answer.Canonical };
            if (answer.Aliases.Count > 0)
            {
                node["aliases"] = ShorthandJson.StringArray(answer.Aliases);
            }

            if (!answer.Dialects.SequenceEqual(setDialects, StringComparer.Ordinal))
            {
                node["dialects"] = ShorthandJson.StringArray(answer.Dialects);
            }

            answers.Add(node);
            i++;
        }

        root["answers"] = answers;
        return root.ToJsonString(ShorthandJson.Indented);
    }

    internal static string ListPath(string listId)
    {
        return ContentPaths.SharedAnswerFolder + listId + ".json";
    }

    /// <summary>The raw answers of each list by id; a list that is not valid is a problem and left out.</summary>
    internal static Dictionary<string, JsonArray> ParseLists(IReadOnlyDictionary<string, string> lists, List<string> problems)
    {
        var parsed = new Dictionary<string, JsonArray>(StringComparer.Ordinal);
        foreach (var (id, text) in lists.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
        {
            var path = ListPath(id);
            try
            {
                if (ShorthandJson.Parse(text) is not JsonObject root)
                {
                    problems.Add($"{path}: a shared answer list must be a JSON object.");
                    continue;
                }

                foreach (var key in root.Select(static pair => pair.Key))
                {
                    if (key is not ("listId" or "answers"))
                    {
                        problems.Add($"{path}: unknown key '{key}' (expected listId and answers).");
                    }
                }

                if (ShorthandJson.AsString(root["listId"]) is not { } listId || !string.Equals(listId, id, StringComparison.Ordinal))
                {
                    problems.Add($"{path}: listId '{ShorthandJson.AsString(root["listId"])}' must equal the file name '{id}'.");
                }
                else if (root["answers"] is not JsonArray answers)
                {
                    problems.Add($"{path}: answers must be an array.");
                }
                else
                {
                    parsed.Add(id, answers);
                }
            }
            catch (Exception ex) when (ContentLoader.IsContentError(ex))
            {
                problems.Add($"{path}: {ContentLoader.FirstLine(ex.Message)}");
            }
        }

        return parsed;
    }

    /// <summary>The normalised <c>{ answerSetId, answers }</c> of a set file, or null with the problems.</summary>
    internal static JsonObject? ExpandNode(string json, IReadOnlyDictionary<string, JsonArray> lists, string where, List<string> problems)
    {
        if (ShorthandJson.Parse(json) is not JsonObject root)
        {
            throw new JsonException("An answer set must be a JSON object.");
        }

        var before = problems.Count;
        foreach (var key in root.Select(static pair => pair.Key))
        {
            if (key is not ("answerSetId" or "answers" or "dialects"))
            {
                problems.Add($"{where}: unknown key '{key}' (expected answerSetId, dialects and answers).");
            }
        }

        List<string>? setDialects = null;
        if (root["dialects"] is { } dialectsNode)
        {
            setDialects = ShorthandJson.AsStrings(dialectsNode);
            if (setDialects is null)
            {
                problems.Add($"{where}: dialects must be an array of strings.");
            }
        }

        if (root["answers"] is not JsonArray answers)
        {
            // Not the shorthand's to word: the set's own parser says that answers is required.
            return problems.Count > before ? null : root;
        }

        var expanded = Resolve(answers, lists, [], where, "answers", problems);
        if (problems.Count > before)
        {
            return null;
        }

        foreach (var node in expanded)
        {
            if (setDialects is not null && node is JsonObject answer && !answer.ContainsKey("dialects"))
            {
                answer["dialects"] = ShorthandJson.StringArray(setDialects);
            }
        }

        var result = new JsonObject();
        if (root.TryGetPropertyValue("answerSetId", out var id))
        {
            result["answerSetId"] = id?.DeepClone();
        }

        result["answers"] = new JsonArray(expanded.ToArray());
        return result;
    }

    // The elements in order: an include becomes the answers of its list (recursively), any other element is copied.
    private static List<JsonNode?> Resolve(JsonArray elements, IReadOnlyDictionary<string, JsonArray> lists, List<string> stack, string where, string context, List<string> problems)
    {
        var result = new List<JsonNode?>();
        foreach (var element in elements)
        {
            if (element is not JsonObject obj || !obj.ContainsKey("include"))
            {
                result.Add(element?.DeepClone());
                continue;
            }

            var via = stack.Count > 0 ? $" (in list '{stack[^1]}')" : string.Empty;
            foreach (var key in obj.Select(static pair => pair.Key))
            {
                if (key != "include")
                {
                    problems.Add($"{where}: {context}{via}: an include has an unknown key '{key}' (expected include).");
                }
            }

            if (ShorthandJson.AsString(obj["include"]) is not { Length: > 0 } name)
            {
                problems.Add($"{where}: {context}{via}: an include must name an answer list as a string.");
                continue;
            }

            if (stack.Contains(name, StringComparer.Ordinal))
            {
                problems.Add($"{where}: {context}{via}: include cycle {string.Join(" -> ", stack.SkipWhile(item => !string.Equals(item, name, StringComparison.Ordinal)).Append(name))}.");
                continue;
            }

            if (!lists.TryGetValue(name, out var list))
            {
                problems.Add($"{where}: {context}{via}: unknown answer list '{name}' (expected {ListPath(name)}).");
                continue;
            }

            result.AddRange(Resolve(list, lists, [.. stack, name], where, context, problems));
        }

        return result;
    }

    private static bool Matches(SharedAnswerList list, IReadOnlyList<Answer> answers, int start, IReadOnlyList<string> setDialects)
    {
        if (start + list.Answers.Count > answers.Count)
        {
            return false;
        }

        for (var k = 0; k < list.Answers.Count; k++)
        {
            var given = list.Answers[k];
            var actual = answers[start + k];
            var dialects = given.Dialects.Count > 0 ? given.Dialects : setDialects;
            if (!string.Equals(given.AnswerId, actual.AnswerId, StringComparison.Ordinal)
                || !string.Equals(given.Canonical, actual.Canonical, StringComparison.Ordinal)
                || !given.Aliases.SequenceEqual(actual.Aliases, StringComparer.Ordinal)
                || !dialects.SequenceEqual(actual.Dialects, StringComparer.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
