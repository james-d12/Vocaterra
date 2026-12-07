namespace Vocaterra.Nlp.Language.Analysis;

/// <summary>One rule firing recorded during linguistic analysis when tracing is requested (never part of verdicts or replay records).</summary>
/// <param name="RuleId">Stable rule identifier (for example <c>R.np-head</c> or <c>C.subject-verb</c>).</param>
/// <param name="TokenIndex">Index of the primary token the rule acted on, or -1 for whole-sentence rules.</param>
/// <param name="Detail">Short human-readable description of the narrowing or error.</param>
public sealed record TraceEvent(string RuleId, int TokenIndex, string Detail);

/// <summary>
/// Optional collector for rule-level diagnostics and search telemetry on the winning pass of <see cref="LinguisticAnalyzer"/>.
/// Kept out of <see cref="Core.Stages.AnalysisResult"/> and <see cref="Core.Verdicts.Verdict"/> so replay and goldens do not move.
/// </summary>
public sealed class AnalysisTrace
{
    private readonly List<TraceEvent> _events = [];

    /// <summary>Rules that fired during resolution and the final agreement-check pass, in execution order.</summary>
    public IReadOnlyList<TraceEvent> Events => _events;

    /// <summary>Number of candidate class combinations evaluated by <c>ReadingResolver.ChooseCharitably</c>.</summary>
    public int SearchEvaluations { get; internal set; }

    /// <summary>Records one rule firing.</summary>
    public void Record(string ruleId, int tokenIndex, string detail)
    {
        ArgumentException.ThrowIfNullOrEmpty(ruleId);
        _events.Add(new TraceEvent(ruleId, tokenIndex, detail));
    }
}
