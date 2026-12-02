using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vocaterra.Nlp.Content;

/// <summary>What the catalog shorthands (<see cref="DialogueShorthand"/>, <see cref="AnswerSetShorthand"/>, <see cref="PromptShorthand"/>) share.</summary>
internal static class ShorthandJson
{
    /// <summary>The options of every converter's output: indented, accents and punctuation written as they are.</summary>
    public static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // A property written twice is an error, as it is for the serializer the catalogs were read with before (the default of JsonNode.Parse keeps the last one).
    private static readonly JsonDocumentOptions NoDuplicates = new() { AllowDuplicateProperties = false };

    /// <summary>Parses the text; a duplicate property, a comment and a trailing comma are a <see cref="JsonException"/>.</summary>
    public static JsonNode? Parse(string text)
    {
        return JsonNode.Parse(text, nodeOptions: null, NoDuplicates);
    }

    /// <summary>The string value of the node, or null when it is not a string.</summary>
    public static string? AsString(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    /// <summary>The strings of an array node, or null when the node is not an array of strings.</summary>
    public static List<string>? AsStrings(JsonNode? node)
    {
        if (node is not JsonArray array)
        {
            return null;
        }

        var result = new List<string>(array.Count);
        foreach (var element in array)
        {
            if (AsString(element) is not { } text)
            {
                return null;
            }

            result.Add(text);
        }

        return result;
    }

    public static JsonArray StringArray(IEnumerable<string> values)
    {
        return new JsonArray(values.Select(static value => (JsonNode?)JsonValue.Create(value)).ToArray());
    }
}
