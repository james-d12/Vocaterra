using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Language.Packs;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content;

// The catalogs that may be spread over several files, and the defaults and includes inside them (CL03, M121).
//
// Order. The files of a kind are read in ordinal path order, and the entries of a file in file order. Nothing the catalogs hold depends on it: the intents,
// the prompts, the answer sets and the dialogue pools are keyed by id and enumerate in ordinal id order (an intent's own grammars and rules keep the order
// they are written in, inside the intent, which is one entry of one file). The order shows in the order of the problems reported, and in nothing else.
public static partial class ContentLoader
{
    private static List<string> CatalogPaths(BundleFiles files, string folder, string single, List<string> problems)
    {
        var paths = files.InFolder(folder, ".json").ToList();
        if (paths.Count == 0)
        {
            problems.Add($"{single}: required file is missing.");
        }

        return paths;
    }

    private static IntentCatalog? ParseIntentFiles(BundleFiles files, ILanguagePack language, List<string> problems)
    {
        var paths = CatalogPaths(files, ContentPaths.IntentFolder, ContentPaths.Intents, problems);
        if (paths.Count == 0)
        {
            return null;
        }

        if (paths.Count == 1)
        {
            return ParseText(files, paths[0], json => IntentCatalog.Load(json, language.Folding), problems);
        }

        var before = problems.Count;
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        var entries = new JsonArray();
        foreach (var path in paths)
        {
            if (ParseText(files, path, ReadIntentFile, problems) is not { } array)
            {
                continue;
            }

            foreach (var entry in array.ToList())
            {
                array.Remove(entry);
                if (entry is JsonObject obj && ShorthandJson.AsString(obj["intentId"]) is { } id
                    && !owners.TryAdd(id, path) && !string.Equals(owners[id], path, StringComparison.Ordinal))
                {
                    problems.Add($"{path}: intentId '{id}' is already defined in {owners[id]}.");
                    continue;
                }

                entries.Add(entry);
            }
        }

        if (problems.Count > before)
        {
            return null;
        }

        try
        {
            return IntentCatalog.Load(new JsonObject { ["schemaVersion"] = IntentCatalog.CurrentSchemaVersion, ["intents"] = entries }.ToJsonString(), language.Folding);
        }
        catch (Exception ex) when (IsContentError(ex))
        {
            // Each file alone says which one is damaged; a fault only the whole has (an intent twice in one file) is named with the folder.
            foreach (var path in paths)
            {
                ParseText(files, path, json => IntentCatalog.Load(json, language.Folding), problems);
            }

            if (problems.Count == before)
            {
                problems.Add($"{ContentPaths.IntentFolder}: {FirstLine(ex.Message)}");
            }

            return null;
        }
    }

    // The entries of an intent file, checked as far as the join needs: the schema version and the list.
    private static JsonArray ReadIntentFile(string json)
    {
        if (ShorthandJson.Parse(json) is not JsonObject root)
        {
            throw new JsonException("An intent catalog must be a JSON object.");
        }

        if (root["schemaVersion"] is not JsonValue version || !version.TryGetValue<int>(out var number) || number != IntentCatalog.CurrentSchemaVersion)
        {
            throw new FormatException($"Unsupported intent catalog schemaVersion {root["schemaVersion"]?.ToJsonString()}; expected {IntentCatalog.CurrentSchemaVersion}.");
        }

        return root["intents"] as JsonArray ?? throw new FormatException("Intent catalog is missing 'intents'.");
    }

    private static DialogueCatalog? ParseDialogueFiles(BundleFiles files, List<string> problems)
    {
        var paths = CatalogPaths(files, ContentPaths.DialogueFolder, ContentPaths.Dialogue, problems);
        var read = new List<(string Path, JsonObject Pools)>();
        var before = problems.Count;
        foreach (var path in paths)
        {
            if (ParseText(files, path, DialogueShorthand.ReadPools, problems) is { } pools)
            {
                read.Add((path, pools));
            }
        }

        return problems.Count > before || paths.Count == 0 ? null : DialogueShorthand.Merge(read, problems);
    }

    private static ImmutableSortedDictionary<string, PromptSpec> ParsePromptFiles(BundleFiles files, List<string> problems)
    {
        var builder = ImmutableSortedDictionary.CreateBuilder<string, PromptSpec>(StringComparer.Ordinal);
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        var read = new List<(string Path, PromptFile File)>();
        foreach (var path in CatalogPaths(files, ContentPaths.PromptFolder, ContentPaths.Prompts, problems))
        {
            if (ParseText(files, path, PromptShorthand.Read, problems) is { } file)
            {
                read.Add((path, file));
            }
        }

        // An overlay file adds members (the prompt's text, in a course) to a prompt another file defines, by promptId; the composed prompt has no hash of its own,
        // each file keeps its own under its own virtual path (ADR 0013).
        PromptShorthand.Compose(read, problems);
        foreach (var (path, file) in read)
        {
            if (file.Overlay || ParseText(files, path, _ => PromptShorthand.ExpandEntries(file), problems) is not { } prompts)
            {
                continue;
            }

            foreach (var prompt in prompts)
            {
                if (builder.TryAdd(prompt.PromptId, prompt))
                {
                    owners.Add(prompt.PromptId, path);
                }
                else if (string.Equals(owners[prompt.PromptId], path, StringComparison.Ordinal))
                {
                    problems.Add($"{path}: Duplicate promptId '{prompt.PromptId}'.");
                }
                else
                {
                    problems.Add($"{path}: promptId '{prompt.PromptId}' is already defined in {owners[prompt.PromptId]}.");
                }
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableSortedDictionary<string, AnswerSet> ParseAnswerSets(BundleFiles files, List<string> problems)
    {
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        var listOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in files.InFolder(ContentPaths.SharedAnswerFolder, ".json"))
        {
            // Lists are found in subfolders too, so two files can share a stem: the second is a problem, not a silent overwrite.
            var listId = Path.GetFileNameWithoutExtension(path);
            if (!listOwners.TryAdd(listId, path))
            {
                problems.Add($"{path}: listId '{listId}' is already defined in {listOwners[listId]}.");
            }
            else if (files.Text(path) is { } text)
            {
                texts[listId] = text;
            }
            else
            {
                problems.Add($"{path}: the file is not valid UTF-8 text.");
            }
        }

        problems.AddRange(AnswerSetShorthand.CheckLists(texts));
        var lists = AnswerSetShorthand.ParseLists(texts, []);
        var builder = ImmutableSortedDictionary.CreateBuilder<string, AnswerSet>(StringComparer.Ordinal);
        var setOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in files.InFolder(ContentPaths.AnswerSetFolder, ".json").Where(static path => !path.StartsWith(ContentPaths.SharedAnswerFolder, StringComparison.Ordinal)))
        {
            var set = ParseText(files, path, text => AnswerSetShorthand.ExpandParsed(text, lists, path), problems);
            if (set is null)
            {
                continue;
            }

            var stem = Path.GetFileNameWithoutExtension(path);
            if (!string.Equals(set.AnswerSetId, stem, StringComparison.Ordinal))
            {
                problems.Add($"{path}: answerSetId '{set.AnswerSetId}' must equal the file name '{stem}'.");
            }
            else if (!setOwners.TryAdd(set.AnswerSetId, path))
            {
                problems.Add($"{path}: answerSetId '{set.AnswerSetId}' is already defined in {setOwners[set.AnswerSetId]}.");
            }
            else
            {
                builder.Add(set.AnswerSetId, set);
            }
        }

        return builder.ToImmutable();
    }
}
