using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vocaterra.Authoring.Migration;

/// <summary>
/// Writes a content file in the style the bundle's files are written in (CL08): two spaces an indent, <c>"key": value</c>, a list of scalars on one line
/// (<c>["a", "b"]</c>), an object of scalars on one line when it fits in <see cref="InlineWidth"/> columns (<c>{ "lineId": "x", "text": "y" }</c>), and every
/// other object or list on lines of its own. Deterministic: the same tree always gives the same text, so a second migration writes nothing.
/// </summary>
public static class ContentJsonWriter
{
    /// <summary>The widest line an object of scalars is written on, indent included.</summary>
    public const int InlineWidth = 120;

    private static readonly JsonSerializerOptions Scalars = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The file's text: the tree, then a line feed.</summary>
    public static string Write(JsonNode? node)
    {
        var text = new StringBuilder();
        Append(text, node, 0);
        return text.Append('\n').ToString();
    }

    private static void Append(StringBuilder text, JsonNode? node, int indent)
    {
        if (Inline(node) is { } inline && (node is not JsonObject || indent + inline.Length <= InlineWidth))
        {
            text.Append(inline);
            return;
        }

        var pad = new string(' ', indent + 2);
        switch (node)
        {
            case JsonObject obj:
                text.Append("{\n");
                var members = obj.ToList();
                for (var i = 0; i < members.Count; i++)
                {
                    text.Append(pad).Append(Scalar(members[i].Key)).Append(": ");
                    Append(text, members[i].Value, indent + 2);
                    text.Append(i < members.Count - 1 ? ",\n" : "\n");
                }

                text.Append(' ', indent).Append('}');
                return;
            case JsonArray array:
                text.Append("[\n");
                for (var i = 0; i < array.Count; i++)
                {
                    text.Append(pad);
                    Append(text, array[i], indent + 2);
                    text.Append(i < array.Count - 1 ? ",\n" : "\n");
                }

                text.Append(' ', indent).Append(']');
                return;
            default:
                throw new InvalidOperationException("A content file holds no value of this kind.");
        }
    }

    // The one-line form of a scalar, a list of scalars, or an object of scalars; null when the node needs lines of its own.
    private static string? Inline(JsonNode? node)
    {
        switch (node)
        {
            case null:
                return "null";
            case JsonArray array when array.All(IsScalar):
                return "[" + string.Join(", ", array.Select(static element => Inline(element))) + "]";
            case JsonObject obj when obj.Count == 0:
                return "{}";
            case JsonObject obj when obj.All(static pair => IsScalar(pair.Value)):
                return "{ " + string.Join(", ", obj.Select(static pair => Scalar(pair.Key) + ": " + Inline(pair.Value))) + " }";
            case JsonValue:
                return Scalar(node);
            default:
                return null;
        }
    }

    private static bool IsScalar(JsonNode? node) => node is null || node is JsonValue;

    private static string Scalar(JsonNode? node) => node?.ToJsonString(Scalars) ?? "null";

    private static string Scalar(string text) => JsonSerializer.Serialize(text, Scalars);
}
