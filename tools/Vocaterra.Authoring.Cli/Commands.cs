using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;

namespace Vocaterra.Authoring.Cli;

/// <summary>The five commands. Each writes to the writers it is given and returns its exit code.</summary>
internal static partial class Commands
{
    private const int DefaultUsesShown = 20;
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(400);

    // ---- check

    public static async Task<int> CheckAsync(Options options, TextWriter output, TextWriter error, CancellationToken cancel)
    {
        if (options.Positional.Count > 0)
        {
            return AuthoringCli.Fail(error, "check takes no argument.");
        }

        var workspace = Workspace.Open(options.Content, options.LocaleDirectory);
        var code = WriteCheck(workspace, output);
        if (!options.Has("--watch"))
        {
            return code;
        }

        output.WriteLine($"watching {workspace.BundleDirectory} and {workspace.LocaleDirectory}; Ctrl+C leaves");
        output.Flush();
        var changes = Channel.CreateUnbounded<string>();
        using var bundleWatcher = Watch(workspace.BundleDirectory, changes.Writer);
        using var localeWatcher = Watch(workspace.LocaleDirectory, changes.Writer);
        try
        {
            while (true)
            {
                var first = await changes.Reader.ReadAsync(cancel);
                var names = new SortedSet<string>(StringComparer.Ordinal) { first };
                // A save is several events: wait until nothing changes for a moment, then check once.
                while (true)
                {
                    using var quiet = CancellationTokenSource.CreateLinkedTokenSource(cancel);
                    quiet.CancelAfter(Quiet);
                    try
                    {
                        names.Add(await changes.Reader.ReadAsync(quiet.Token));
                    }
                    catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
                    {
                        break;
                    }
                }

                output.WriteLine($"== changed: {string.Join(", ", names)}");
                code = WriteCheck(Workspace.Open(options.Content, options.LocaleDirectory), output);
                output.Flush();
            }
        }
        catch (OperationCanceledException)
        {
            return code;
        }
    }

    private static FileSystemWatcher Watch(string directory, ChannelWriter<string> writer)
    {
        var watcher = new FileSystemWatcher(directory) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
        void Changed(object sender, FileSystemEventArgs e) => writer.TryWrite(Path.GetRelativePath(directory, e.FullPath).Replace(Path.DirectorySeparatorChar, '/'));
        watcher.Changed += Changed;
        watcher.Created += Changed;
        watcher.Deleted += Changed;
        watcher.Renamed += (s, e) => Changed(s, e);
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    private static int WriteCheck(Workspace workspace, TextWriter output)
    {
        foreach (var problem in workspace.Problems)
        {
            output.WriteLine(problem);
        }

        if (workspace.Problems.Count == 0)
        {
            output.WriteLine($"ok: {workspace.Summary}: the files hold together");
            return AuthoringCli.ExitOk;
        }

        output.WriteLine($"{workspace.Problems.Count} {(workspace.Problems.Count == 1 ? "problem" : "problems")}");
        return AuthoringCli.ExitProblem;
    }

    // ---- refs

    public static int Refs(Options options, TextWriter output, TextWriter error)
    {
        if (options.Positional.Count != 1)
        {
            return AuthoringCli.Fail(error, "refs takes one id.");
        }

        var workspace = Workspace.Open(options.Content, options.LocaleDirectory);
        var references = IdIndex.Build(workspace).Find(options.Positional[0]);
        var limit = options.Has("--all") ? int.MaxValue : DefaultUsesShown;
        if (!references.Found)
        {
            output.WriteLine($"{references.Id}: not found");
            if (references.CloseMatches.Count > 0)
            {
                output.WriteLine("close matches:");
                foreach (var close in references.CloseMatches)
                {
                    output.WriteLine($"  {close.Id}  ({close.Kind}, {close.File})");
                }
            }

            return AuthoringCli.ExitProblem;
        }

        output.WriteLine(references.Id);
        if (references.Definitions.Count > 0)
        {
            output.WriteLine("defined:");
            foreach (var definition in references.Definitions)
            {
                output.WriteLine($"  {definition.Kind}: {definition.File}  {definition.Path}");
            }
        }
        else
        {
            output.WriteLine("defined: nowhere (only mentioned)");
        }

        output.WriteLine($"used ({references.UseCount}):");
        foreach (var group in references.Uses)
        {
            output.WriteLine($"  {group.Area} ({group.Uses.Count})");
            foreach (var use in group.Uses.Take(limit))
            {
                output.WriteLine($"    {use.File}  {use.Path}");
            }

            if (group.Uses.Count > limit)
            {
                output.WriteLine($"    ... and {group.Uses.Count - limit} more (--all lists them)");
            }
        }

        return AuthoringCli.ExitOk;
    }

    // ---- graph

    public static int Graph(Options options, TextWriter output, TextWriter error)
    {
        if (options.Positional.Count != 1)
        {
            return AuthoringCli.Fail(error, "graph takes one NPC id.");
        }

        var format = options.Value("--format") ?? "mermaid";
        if (format is not ("mermaid" or "text"))
        {
            return AuthoringCli.Fail(error, $"--format is mermaid or text, not '{format}'.");
        }

        var workspace = Workspace.Open(options.Content, options.LocaleDirectory);
        if (NpcGraph.Of(workspace, options.Positional[0]) is not { } graph)
        {
            return NotFound(workspace, "NPC", options.Positional[0], workspace.Bundle is { } b ? b.Agents.Keys.Order(StringComparer.Ordinal) : [], output);
        }

        if (format == "text")
        {
            WriteGraphText(graph, output);
        }
        else
        {
            WriteGraphMermaid(graph, output);
        }

        return AuthoringCli.ExitOk;
    }

    private static void WriteGraphText(NpcGraph graph, TextWriter output)
    {
        output.WriteLine($"{graph.Npc}: {graph.Title}, starts in {graph.Initial}");
        foreach (var state in graph.States)
        {
            output.WriteLine($"state {state.Id}{(state.IsInitial ? " (initial)" : string.Empty)}{(state.Prompt is null ? string.Empty : ", prompt " + state.Prompt)}");
            foreach (var edge in graph.Edges.Where(e => e.From == state.Id))
            {
                output.WriteLine($"  {edge.Order}. {edge.Label} -> {edge.To}{Says(edge)}");
            }
        }
    }

    private static string Says(GraphEdge edge)
    {
        var parts = new List<string>();
        if (edge.Pools.Count > 0)
        {
            parts.Add("says " + string.Join(", ", edge.Pools));
        }

        if (edge.HostEvents.Count > 0)
        {
            parts.Add("raises " + string.Join(", ", edge.HostEvents));
        }

        return parts.Count == 0 ? string.Empty : "  [" + string.Join("; ", parts) + "]";
    }

    private static void WriteGraphMermaid(NpcGraph graph, TextWriter output)
    {
        output.WriteLine("stateDiagram-v2");
        foreach (var state in graph.States)
        {
            var alias = Alias(state.Id);
            if (alias != state.Id)
            {
                output.WriteLine($"    state \"{state.Id}\" as {alias}");
            }
        }

        output.WriteLine($"    [*] --> {Alias(graph.Initial)}");
        foreach (var edge in graph.Edges)
        {
            var says = new List<string>(edge.Pools);
            says.AddRange(edge.HostEvents.Select(static e => "raises " + e));
            var label = Clean(edge.Label) + (says.Count == 0 ? string.Empty : " / " + Clean(string.Join(", ", says)));
            output.WriteLine($"    {Alias(edge.From)} --> {Alias(edge.To)}: {label}");
        }
    }

    private static string Alias(string id) => NotIdentifier().Replace(id, "_");

    private static string Clean(string text) => MermaidUnsafe().Replace(text, " ");

    [GeneratedRegex("[^A-Za-z0-9_]", RegexOptions.CultureInvariant)]
    private static partial Regex NotIdentifier();

    [GeneratedRegex("[:;#{}\"]", RegexOptions.CultureInvariant)]
    private static partial Regex MermaidUnsafe();

    // ---- lesson

    public static int Lesson(Options options, TextWriter output, TextWriter error)
    {
        if (options.Positional.Count > 1)
        {
            return AuthoringCli.Fail(error, "lesson takes one lesson id.");
        }

        var workspace = Workspace.Open(options.Content, options.LocaleDirectory);
        if (options.Positional.Count == 0)
        {
            if (!Loaded(workspace, output))
            {
                return AuthoringCli.ExitProblem;
            }

            foreach (var id in LessonScript.Ids(workspace))
            {
                var script = LessonScript.Of(workspace, id)!;
                output.WriteLine($"{id}  {script.Level}  {script.Npc}  session {script.Session}  {script.Steps.Count} steps  {script.Title}");
            }

            return AuthoringCli.ExitOk;
        }

        if (LessonScript.Of(workspace, options.Positional[0]) is not { } lesson)
        {
            return NotFound(workspace, "lesson", options.Positional[0], LessonScript.Ids(workspace), output);
        }

        WriteLesson(lesson, output);
        return AuthoringCli.ExitOk;
    }

    private static void WriteLesson(LessonScript lesson, TextWriter output)
    {
        output.WriteLine($"lesson {lesson.Id}: {lesson.Title}");
        output.WriteLine($"  taught by {lesson.Npc}, level {lesson.Level}, session {lesson.Session}{(lesson.After is null ? string.Empty : ", after " + lesson.After)}{(lesson.AutoStart ? ", starts by itself" : string.Empty)}");
        if (lesson.Verbs.Count > 0)
        {
            output.WriteLine($"  verbs: {string.Join("; ", lesson.Verbs)}");
        }

        output.WriteLine($"  {lesson.English}");
        if (lesson.Summary is { } summary)
        {
            output.WriteLine($"  when done: {summary}");
        }

        var number = 0;
        foreach (var step in lesson.Steps)
        {
            output.WriteLine();
            output.WriteLine($"{++number}. {step.Id} [{step.Type}]{(step.Npc == lesson.Npc ? string.Empty : " at " + step.Npc)}");
            if (step.English.Length > 0)
            {
                output.WriteLine($"   text: {step.English}");
            }

            if (step.Spoken is { } spoken)
            {
                output.WriteLine($"   {spoken.Speaker} says: {spoken.Text}{(spoken.English is null ? string.Empty : "  (" + spoken.English + ")")}");
            }

            if (step.Prompt is not null)
            {
                output.WriteLine($"   prompt: {step.Prompt}");
            }

            if (step.Phrase is not null)
            {
                output.WriteLine($"   phrase: {step.Phrase}");
            }

            if (step.Accepted.Count > 0)
            {
                output.WriteLine($"   accepted: {string.Join(" | ", step.Accepted)}");
            }

            for (var i = 0; i < step.Options.Count; i++)
            {
                output.WriteLine($"   option {i + 1}: {step.Options[i]}{(step.Correct == i ? "  <- right" : string.Empty)}");
            }

            if (step.Wait is not null)
            {
                output.WriteLine($"   waits for: {step.Wait}");
            }

            foreach (var candidate in step.Candidates)
            {
                output.WriteLine($"   may ask: {candidate.Phrase} at {candidate.Prompt}, after {candidate.Line.Speaker} says: {candidate.Line.Text}");
            }

            if (step.Help is not null)
            {
                output.WriteLine($"   help: {step.Help}");
            }

            if (step.Retry is not null)
            {
                output.WriteLine($"   retry: {step.Retry}");
            }

            if (step.Notes.Count > 0)
            {
                output.WriteLine($"   notes: {string.Join("; ", step.Notes)}");
            }
        }
    }

    // ---- talk

    public static async Task<int> TalkAsync(Options options, TextReader input, TextWriter output, TextWriter error, CancellationToken cancel)
    {
        if (options.Positional.Count != 1)
        {
            return AuthoringCli.Fail(error, "talk takes one NPC id.");
        }

        var workspace = Workspace.Open(options.Content, options.LocaleDirectory);
        if (TalkSession.Start(workspace, options.Positional[0]) is not { } talk)
        {
            return NotFound(workspace, "NPC", options.Positional[0], TalkSession.NpcIds(workspace), output);
        }

        TextReader lines = input;
        var scripted = options.Value("--script") is not null;
        if (options.Value("--script") is { } script)
        {
            if (!File.Exists(script))
            {
                return AuthoringCli.Fail(error, $"the script {script} was not found.");
            }

            lines = new StringReader(await File.ReadAllTextAsync(script, Encoding.UTF8, cancel));
        }

        output.WriteLine($"talking to {talk.Npc}, {talk.Title}, seed {TalkSession.WorldSeed}, time {TalkSession.Now.UnixSeconds}; state {talk.State}, prompt {talk.Prompt}");
        output.WriteLine($"  {Said(talk.Npc, talk.PromptLine)}");
        while (!cancel.IsCancellationRequested)
        {
            if (!scripted)
            {
                output.Write("> ");
                output.Flush();
            }

            var line = await lines.ReadLineAsync(cancel);
            if (line is null)
            {
                break;
            }

            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith('#') && scripted)
            {
                continue;
            }

            if (scripted)
            {
                output.WriteLine("> " + text);
            }

            if (text == "/quit")
            {
                break;
            }

            if (text == "/state")
            {
                output.WriteLine($"  state {talk.State}, prompt {talk.Prompt}");
                output.WriteLine($"  {Said(talk.Npc, talk.PromptLine)}");
            }
            else if (text.StartsWith("/event", StringComparison.Ordinal))
            {
                var name = text.Length > 6 ? text[6..].Trim() : string.Empty;
                if (name.Length == 0)
                {
                    output.WriteLine("  /event needs a host event name, for example /event baker.delivered");
                }
                else
                {
                    WriteTurn(talk.Npc, talk.Event(name), output);
                }
            }
            else if (text.StartsWith('/'))
            {
                output.WriteLine("  commands: /event <name> raises a host event, /state shows the state, /quit leaves");
            }
            else
            {
                WriteTurn(talk.Npc, talk.Say(text), output);
            }
        }

        return AuthoringCli.ExitOk;
    }

    private static void WriteTurn(string npc, TalkTurn turn, TextWriter output)
    {
        if (turn.Intent is not null)
        {
            var errors = turn.Errors.Count == 0 ? string.Empty : ", errors: " + string.Join("; ", turn.Errors);
            output.WriteLine($"  verdict: {turn.Intent}, {(turn.Communicated == true ? "communicated" : "not communicated")}, correctness {AuthoringCli.Number(turn.Correctness ?? 0)}{errors}");
            if (turn.Feedback is { } feedback)
            {
                output.WriteLine($"  feedback: {feedback}");
            }
        }
        else if (!turn.Handled)
        {
            output.WriteLine($"  the agent has no transition for {turn.Said} in state {turn.StateBefore}; nothing changed");
            return;
        }
        else
        {
            output.WriteLine($"  host event: {turn.Said}");
        }

        foreach (var line in turn.Lines)
        {
            output.WriteLine($"  {Said(npc, line)}");
        }

        if (turn.HostEvents.Count > 0)
        {
            output.WriteLine($"  raises: {string.Join(", ", turn.HostEvents)}");
        }

        output.WriteLine(turn.StateChanged ? $"  state: {turn.StateBefore} -> {turn.StateAfter}, prompt {turn.Prompt}" : $"  state: {turn.StateAfter} (unchanged), prompt {turn.Prompt}");
    }

    private static string Said(string npc, TalkLine line) => $"{npc}: {line.Text}{(line.English is null ? string.Empty : "  (" + line.English + ")")}";

    // ---- shared

    private static bool Loaded(Workspace workspace, TextWriter output)
    {
        if (workspace.Data is not null)
        {
            return true;
        }

        foreach (var problem in workspace.Problems)
        {
            output.WriteLine(problem);
        }

        output.WriteLine("the content did not load; run check");
        return false;
    }

    private static int NotFound(Workspace workspace, string what, string id, IEnumerable<string> known, TextWriter output)
    {
        if (workspace.Data is null)
        {
            Loaded(workspace, output);
            return AuthoringCli.ExitProblem;
        }

        output.WriteLine($"there is no {what} '{id}'. The {what}s are: {string.Join(", ", known)}.");
        return AuthoringCli.ExitProblem;
    }
}
