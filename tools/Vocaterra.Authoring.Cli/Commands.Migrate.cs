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
}
