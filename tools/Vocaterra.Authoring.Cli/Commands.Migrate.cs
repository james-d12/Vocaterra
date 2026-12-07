using Vocaterra.Game.Core.Content;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Authoring.Cli;

internal static partial class Commands
{
    // ---- migrate agents (CL07)

    /// <summary>
    /// <c>migrate agents [--check]</c>: writes every agent file in the shorthand, with the modules of <c>behaviours/</c>. With <c>--check</c> nothing is written and the exit code
    /// is 1 when a file would change. The manifest is stale after a write: run the hash command (scripts/rehash-bundle.sh).
    /// </summary>
    public static int MigrateAgents(Options options, TextWriter output, TextWriter error)
    {
        if (options.Positional.Count != 1 || options.Positional[0] != "agents")
        {
            return AuthoringCli.Fail(error, "migrate takes one kind of file: agents.");
        }

        IReadOnlyList<AgentFileMigration> plan;
        try
        {
            plan = AgentMigration.Plan(GameContentPaths.Open(options.Content));
        }
        catch (ContentValidationException ex)
        {
            foreach (var problem in ex.Problems)
            {
                output.WriteLine(problem);
            }

            return AuthoringCli.ExitProblem;
        }

        var changed = plan.Where(static file => file.Changed).ToList();
        foreach (var file in plan)
        {
            output.WriteLine($"{file.Path}: {(file.Changed ? "would change" : "unchanged")} ({file.LinesBefore} -> {file.LinesAfter} lines)");
        }

        output.WriteLine($"agents: {plan.Sum(static file => file.LinesBefore)} -> {plan.Sum(static file => file.LinesAfter)} lines in {plan.Count} files, {changed.Count} to change");
        if (options.Has("--check"))
        {
            return changed.Count == 0 ? AuthoringCli.ExitOk : AuthoringCli.ExitProblem;
        }

        var written = AgentMigration.Apply(plan);
        output.WriteLine($"wrote {written} files; the manifest is stale: run scripts/rehash-bundle.sh");
        return AuthoringCli.ExitOk;
    }

    // ---- migrate names (CL09)

    /// <summary>
    /// <c>migrate names [--check] [--map file]</c>: gives every pool, line, gloss, recording and prompt the name <c>&lt;owner&gt;.&lt;name&gt;</c>, merges the shared small talk, renames the
    /// NPC <c>mayor</c>, and rewrites every reference (see <see cref="Vocaterra.Authoring.Migration.NamesMigration"/>). With <c>--check</c> nothing is written and the exit code is 1
    /// when anything would change. The manifest is stale after a write: run the hash command.
    /// </summary>
    public static int MigrateNames(Options options, TextWriter output, TextWriter error)
    {
        var bundle = GameContentPaths.Open(options.Content).BundleDirectory;
        Vocaterra.Authoring.Migration.NamesPlan plan;
        try
        {
            plan = Vocaterra.Authoring.Migration.NamesMigration.Plan(bundle);
        }
        catch (Vocaterra.Authoring.Migration.NamesException ex)
        {
            foreach (var problem in ex.Problems)
            {
                error.WriteLine("migrate names: " + problem);
            }

            return AuthoringCli.ExitProblem;
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or System.Text.Json.JsonException or IOException)
        {
            error.WriteLine("migrate names: " + ex.Message);
            return AuthoringCli.ExitProblem;
        }

        var stats = plan.Statistics;
        output.WriteLine($"migrate names: {plan.Changes.Count} file(s) to write, {plan.Moves.Count} to move, {plan.Deletes.Count} to remove");
        output.WriteLine($"  pools renamed: {stats.Pools} ({stats.SharedPools} shared, taking in {stats.PoolsMerged}); lines in them: {stats.Lines}; glosses renamed: {stats.Glosses}, merged away: {stats.GlossesDropped}");
        output.WriteLine($"  prompts renamed: {stats.Prompts}; NPC ids renamed: {stats.Npcs}; lesson speakers written: {stats.Speakers}; recordings moved: {stats.Recordings}");
        foreach (var choice in plan.GlossChoices)
        {
            output.WriteLine("  gloss: " + choice);
        }

        if (options.Value("--map") is { } mapFile)
        {
            File.WriteAllText(mapFile, Vocaterra.Authoring.Migration.NamesMigration.MapJson(plan.Map), new System.Text.UTF8Encoding(false));
        }

        if (options.Has("--check"))
        {
            foreach (var change in plan.Changes)
            {
                output.WriteLine("would change: " + change.Path);
            }

            foreach (var move in plan.Moves.Take(20))
            {
                output.WriteLine($"would move: {move.From} -> {move.To}");
            }

            return plan.IsEmpty ? AuthoringCli.ExitOk : AuthoringCli.ExitProblem;
        }

        Vocaterra.Authoring.Migration.NamesMigration.Apply(bundle, plan);
        output.WriteLine("wrote the files; the manifest is stale: run scripts/rehash-bundle.sh");
        return AuthoringCli.ExitOk;
    }
}
