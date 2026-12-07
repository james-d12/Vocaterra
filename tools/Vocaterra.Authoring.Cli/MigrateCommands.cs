using Vocaterra.Authoring.Migration;
using Vocaterra.Game.Core.Content;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Authoring.Cli;

/// <summary>
/// The <c>migrate</c> verb (CL08): <c>migrate defaults [--check]</c> rewrites the bundle's dialogue, answer sets and prompts to the defaults of CL03 (see
/// <see cref="DefaultsMigration"/>). It is the only verb that writes content: with <c>--check</c> it writes nothing and exits 1 when any file would change.
/// </summary>
internal static class MigrateCommands
{
    /// <summary>Runs the migrate verb; the exit codes are the authoring CLI's.</summary>
    public static int Run(Options options, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Positional.Count == 1 && options.Positional[0] == "agents")
        {
            return Commands.MigrateAgents(options, output, error);
        }

        if (options.Positional.Count == 1 && options.Positional[0] == "names")
        {
            return Commands.MigrateNames(options, output, error);
        }

        if (options.Positional.Count != 1 || options.Positional[0] != "defaults")
        {
            return AuthoringCli.Fail(error, "migrate needs a migration: migrate agents, migrate defaults or migrate names, each with [--check]");
        }

        var bundle = GameContentPaths.Open(options.Content).BundleDirectory;
        DefaultsPlan plan;
        try
        {
            plan = DefaultsMigration.Plan(bundle);
        }
        catch (Exception ex) when (ex is ContentValidationException or InvalidOperationException or System.Text.Json.JsonException or IOException)
        {
            error.WriteLine("migrate defaults: " + ex.Message);
            return AuthoringCli.ExitProblem;
        }

        WriteSummary(plan, output);
        if (options.Has("--check"))
        {
            foreach (var change in plan.Changes)
            {
                output.WriteLine("would change: " + change.Path);
            }

            return plan.Changes.Count == 0 ? AuthoringCli.ExitOk : AuthoringCli.ExitProblem;
        }

        DefaultsMigration.Apply(bundle, plan);
        foreach (var change in plan.Changes)
        {
            output.WriteLine("changed: " + change.Path);
        }

        return AuthoringCli.ExitOk;
    }

    private static void WriteSummary(DefaultsPlan plan, TextWriter output)
    {
        var stats = plan.Statistics;
        output.WriteLine($"migrate defaults: {plan.Changes.Count} file(s) to change; {Count(plan, "dialogue/")} dialogue, {Count(plan, "answer-sets/shared/")} shared list, "
            + $"{Count(plan, "answer-sets/") - Count(plan, "answer-sets/shared/")} answer set, {Count(plan, "prompts/")} prompt, {Count(plan, "provenance.json")} provenance");
        output.WriteLine($"  left out: {stats.PoolIdsLeftOut} poolId, {stats.LineIdsLeftOut} lineId, {stats.AnswerDialectListsLeftOut} answer dialect list(s)");
        output.WriteLine($"  shared: {stats.SharedListsWritten} list(s), {stats.IncludesWritten} include(s)");
        output.WriteLine($"  prompts: {stats.PromptsWithListEntriesLeftOut} with list entries left out, {stats.PromptFilesWithDefaults} file(s) given defaults");
    }

    private static int Count(DefaultsPlan plan, string prefix)
    {
        return plan.Changes.Count(change => change.Path.StartsWith(prefix, StringComparison.Ordinal) || (prefix == "provenance.json" && change.Path == prefix));
    }
}
