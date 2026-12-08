using System.Collections.Concurrent;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Fuzzing.Tests.Generation;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>
/// M128: the deterministic counterpart of the random content fuzz. The fuzz draws 500 mutations a run and so reaches a rarely drawn optional field only by
/// chance (CI failed on one gap at a time: the prompts' lists, an agent fallback's <c>to</c>). This sweep removes one representative of every property
/// pattern (the form <see cref="KnownTolerances"/> uses: array indexes as <c>*</c>) of every kind of file and fails listing each pattern whose removal the
/// loader accepts and the tolerance list does not name.
/// </summary>
public sealed class ContentSweepTests(ITestOutputHelper output)
{
    [Fact]
    public void RemovingAnyPropertyPattern_IsRefusedOrDocumentedInKnownTolerances()
    {
        var gaps = new ConcurrentBag<string>();
        var loaded = 0;
        var started = System.Diagnostics.Stopwatch.StartNew();
        foreach (var catalog in new[] { ContentMutationGen.Shared, ContentMutationGen.WithEffects })
        {
            var isFixture = catalog == ContentMutationGen.WithEffects;
            var representatives = catalog.RemovalPlaces
                .Where(place => !isFixture || place.File == ContentPaths.Effects)
                .GroupBy(static place => (Kind: FileKind(place.File), Pattern: Pattern(place.Path)))
                .Select(static group => group.First())
                .ToArray();
            output.WriteLine($"{(isFixture ? "effects fixture" : "game bundle")}: {representatives.Length} patterns");
            Parallel.ForEach(
                representatives,
                new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4) },
                place =>
                {
                    var mutation = new ContentMutation(ContentMutationKind.RemoveProperty, place.File, place.Path, string.Empty);
                    var directory = catalog.Materialize(mutation);
                    try
                    {
                        Interlocked.Increment(ref loaded);
                        try
                        {
                            _ = ContentLoader.Load(directory, ContentSchemaFuzzTests.SharedLoadOptions);
                        }
                        catch (ContentValidationException)
                        {
                            return;
                        }

                        if (ContentSchemaFuzzTests.ToleranceFor(mutation, catalog) is null)
                        {
                            gaps.Add($"{place.File} /{string.Join('/', place.Path)}");
                        }
                    }
                    finally
                    {
                        ContentSchemaFuzzTests.DeleteQuietly(directory);
                    }
                });
        }

        output.WriteLine($"{loaded} loads in {started.Elapsed.TotalSeconds:F0} s");
        Assert.True(gaps.IsEmpty, "The loader accepts the removal of these properties and KnownTolerances does not list them (add a row, or it is a loader gap):\n" + string.Join('\n', gaps.Order(StringComparer.Ordinal)));
    }

    // Array indexes are wildcards; so is the name of a dialogue pool below the pool itself (the pool's own removal is a pattern per pool: host-voiced pools
    // are tolerated by name, and the 400 pools' lines would otherwise cost 800 more loads for one pattern).
    private static string Pattern(IReadOnlyList<string> path)
    {
        return string.Join('/', path.Select((segment, index) => int.TryParse(segment, out _) || (index == 1 && path.Count > 2 && path[0] == "pools") ? "*" : segment));
    }

    // The directory of the file (agents/, answer-sets/, lexicon/ ...) or the file itself: the unit KnownTolerances rows are written for.
    private static string FileKind(string file)
    {
        var slash = file.IndexOf('/', StringComparison.Ordinal);
        return slash < 0 ? file : file[..slash];
    }
}
