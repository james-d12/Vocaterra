using CsCheck;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Fuzzing.Tests.Generation;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;
using Vocaterra.Nlp.Language.Packs;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>
/// O15: content schema violations. A structurally damaged copy of <c>content/game-v1</c> (a property removed, a value of another JSON kind, a reference to
/// an id that does not exist, an unknown enumeration value, an emptied required string, a duplicated id, a flipped byte) makes
/// <c>ContentLoader.Load</c> throw a <see cref="ContentValidationException"/> and nothing else, and the exception names the file that was damaged.
/// Damage to a value the loader must read (a dangling reference, an unknown enumeration value, an empty required string, a duplicated id, a flipped
/// byte) is never accepted; dropping or retyping a field the loader does not require may be, and is counted. A flipped byte changes the bundle hash.
/// The unmutated bundle always loads.
/// </summary>
public sealed class ContentSchemaFuzzTests(ITestOutputHelper output)
{
    private const string Oracle = "O15";

    private static readonly PipelineHarness Harness = PipelineHarness.Shared;

    // Every iteration writes, hashes and loads a whole copy of the bundle in a directory of its own, and the imported lexicon makes that a few
    // hundred milliseconds; the iterations share nothing, so a few of them run at the same time.
    private static readonly int Threads = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    // Almost every damaged copy has the lexicon files of the committed bundle byte for byte (the damage is elsewhere), so the merged lexicon is parsed once.
    // A copy whose lexicon file is damaged has other bytes and is parsed and checked in full; nothing is served from the cache for it.
    private static readonly ContentLoadOptions LoadOptions = new() { LexiconCache = new LexiconCache(), LanguagePacks = LanguagePacks.Default.WithSpanish() };

    [Fact]
    public void MutatedBundles_AreRejectedWithContentValidationExceptions_NamingTheMutatedFile()
    {
        var diagnostics = new FuzzDiagnostics();
        var iterations = FuzzOptions.Iterations(FuzzOptions.ContentVar, FuzzOptions.ContentDefault);

        // The bundle itself, then (a third as many draws) the same bundle with the effects fixture, whose effect table the loader checks and the game's is empty.
        foreach (var (catalog, draws) in new[] { (ContentMutationGen.Shared, iterations), (ContentMutationGen.WithEffects, Math.Max(1, iterations / 3)) })
        {
            catalog.Draws.Sample(
                mutation =>
                {
                    var directory = catalog.Materialize(mutation);
                    try
                    {
                        CheckMutation(mutation, directory, catalog, diagnostics);
                    }
                    finally
                    {
                        DeleteQuietly(directory);
                    }
                },
                writeLine: output.WriteLine,
                iter: draws,
                threads: Threads);
        }

        output.WriteLine("Content mutation diagnostics:\n" + diagnostics.Report());
        var minimum = Math.Max(1, Math.Min(15, iterations / 30));
        foreach (var kind in Enum.GetValues<ContentMutationKind>())
        {
            Assert.True(diagnostics.Sum($"{kind}:") >= minimum, $"The generator no longer reaches {kind}.\n{diagnostics.Report()}");
        }

        foreach (var kind in new[] { ContentMutationKind.DanglingReference, ContentMutationKind.UnknownEnum, ContentMutationKind.EmptyRequiredString, ContentMutationKind.DuplicateId, ContentMutationKind.FlipByte })
        {
            Assert.Equal(0, diagnostics.Get($"{kind}:accepted"));
        }
    }

    // The empty-string mutation drawn at random above reaches these places only by chance; each required non-empty field is also checked on its own. The effect
    // table of the game's bundle is empty, so its rows are applied to the bundle with the effects fixture.
    public static TheoryData<ContentMutation> EmptyRequiredFields()
    {
        return new TheoryData<ContentMutation>
        {
            new(ContentMutationKind.EmptyRequiredString, ContentPaths.Effects, ["effects", "0", "kind"], "\"\""),
            new(ContentMutationKind.EmptyRequiredString, ContentPaths.Effects, ["effects", "0", "effectId"], "\"\""),
            new(ContentMutationKind.EmptyRequiredString, ContentPaths.Effects, ["effects", "0", "intent"], "\"\""),
            new(ContentMutationKind.EmptyRequiredString, ContentPaths.Prompts, ["prompts", "0", "promptId"], "\"\""),
            new(ContentMutationKind.EmptyRequiredString, ContentPaths.Prompts, ["prompts", "0", "text"], "\"\""),
        };
    }

    [Theory]
    [MemberData(nameof(EmptyRequiredFields))]
    public void AnEmptyRequiredString_IsRefused_NamingTheDamagedFile(ContentMutation mutation)
    {
        var catalog = mutation.File == ContentPaths.Effects ? ContentMutationGen.WithEffects : ContentMutationGen.Shared;
        var directory = catalog.Materialize(mutation);
        try
        {
            var ex = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(directory, LoadOptions));
            Assert.Contains(ex.Problems, problem => problem.StartsWith(mutation.File + ":", StringComparison.Ordinal));
        }
        finally
        {
            DeleteQuietly(directory);
        }
    }

    // M120: `variantPools` is optional (the loader derives it from the dialogue), but a pool that is listed must have the size of its dialogue pool; the places
    // below it are not on the tolerance list, and these are checked on their own.
    [Theory]
    [InlineData("baker")]
    [InlineData("mayor")]
    public void DroppingVariantPools_IsAccepted_AndAListedPoolWithoutACountIsRefused(string agent)
    {
        var file = $"agents/{agent}.json";
        Assert.Equal(KnownTolerances.ContentFieldReason.Optional, KnownTolerances.AcceptedContentField(file, ["variantPools"]));
        Assert.Null(KnownTolerances.AcceptedContentField(file, ["variantPools", "0"]));
        Assert.Null(KnownTolerances.AcceptedContentField(file, ["variantPools", "0", "count"]));
        foreach (var (mutation, accepted) in new[]
        {
            (new ContentMutation(ContentMutationKind.RemoveProperty, file, ["variantPools"], string.Empty), true),
            (new ContentMutation(ContentMutationKind.RemoveProperty, file, ["variantPools", "0", "count"], string.Empty), false),
        })
        {
            var directory = ContentMutationGen.Shared.Materialize(mutation);
            try
            {
                if (accepted)
                {
                    Assert.Equal(agent, ContentLoader.Load(directory, LoadOptions).Agents[agent].AgentId);
                }
                else
                {
                    var ex = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(directory, LoadOptions));
                    Assert.Contains(ex.Problems, problem => problem.StartsWith(file + ":", StringComparison.Ordinal));
                }
            }
            finally
            {
                DeleteQuietly(directory);
            }
        }
    }

    // M110: the optional fields the content fuzz removed in CI (agents' transition `negated` from M106, an intent's `inherentNegation` from M103). The loader
    // accepts the removal by design, and the tolerance list documents the field; the oracle still rejects the removal of every required field.
    public static TheoryData<ContentMutation> OptionalFieldRemovals()
    {
        return new TheoryData<ContentMutation>
        {
            new(ContentMutationKind.RemoveProperty, "agents/fisher.json", ["states", "1", "transitions", "21", "on", "negated"], ""),
            new(ContentMutationKind.RemoveProperty, "agents/farmer.json", ["states", "0", "transitions", "28", "on", "negated"], ""),
            new(ContentMutationKind.RemoveProperty, "intents/intents.json", ["intents", "8", "inherentNegation"], ""),
        };
    }

    [Theory]
    [MemberData(nameof(OptionalFieldRemovals))]
    public void AnOptionalField_IsAcceptedWhenRemoved_AndDocumentedInKnownTolerances(ContentMutation mutation)
    {
        Assert.NotNull(KnownTolerances.AcceptedContentField(mutation.File, mutation.Path));
        var directory = ContentMutationGen.Shared.Materialize(mutation);
        try
        {
            var bundle = ContentLoader.Load(directory, LoadOptions);
            Assert.NotNull(bundle);
        }
        finally
        {
            DeleteQuietly(directory);
        }
    }

    [Fact]
    public void TheUnmutatedBundle_AlwaysLoads_WithTheCommittedHash()
    {
        foreach (var catalog in new[] { ContentMutationGen.Shared, ContentMutationGen.WithEffects })
        {
            var directory = catalog.Materialize(null);
            try
            {
                var bundle = ContentLoader.Load(directory, LoadOptions);
                Assert.Equal(catalog.BaseHash, bundle.ContentHash);
                Assert.Equal(catalog.BaseHash, ContentManifest.Compute(directory).BundleHash);
                Assert.Equal(catalog.Files.Count(static f => f != "manifest.json"), bundle.Manifest.Files.Count);
            }
            finally
            {
                DeleteQuietly(directory);
            }
        }

        // M125: the shared catalog carries the agents in long form, so its hash is no longer the repository bundle's (the first loop pins it to its own files).
        Assert.NotEmpty(ContentLoader.Load(ContentMutationGen.WithEffects.Directory, LoadOptions).Effects.Effects);
    }

    // M32: the manifest's language fields. An absent language keeps the committed hash; a present one is part of the hash; the loader resolves a pack for
    // a registered language and refuses an unregistered or malformed one with a ContentValidationException that names manifest.json.
    [Fact]
    public void TheLanguageField_IsPartOfTheHashOnlyWhenPresent_AndAnUnknownLanguageIsRefused()
    {
        foreach (var catalog in new[] { ContentMutationGen.Shared, ContentMutationGen.WithEffects })
        {
            var directory = catalog.Materialize(null);
            try
            {
                Assert.Equal(catalog.BaseHash, ContentManifest.Compute(directory).BundleHash);
                var hashes = new HashSet<string>(StringComparer.Ordinal) { catalog.BaseHash };
                foreach (var tag in new[] { "es", "es-MX", "ES", "de-DE", "xx" })
                {
                    var manifest = ContentManifest.Compute(directory, language: tag, supportLanguage: "en");
                    Assert.True(hashes.Add(manifest.BundleHash), $"language '{tag}' gave a hash that another language (or none) already gave.");
                    Assert.Equal(manifest, ContentManifest.FromJson(manifest.ToJson()));
                    Assert.Equal(manifest.BundleHash, ContentManifest.Compute(directory, language: tag).BundleHash);
                    File.WriteAllText(Path.Combine(directory, ContentPaths.Manifest), manifest.ToJson());
                    if (tag is "de-DE" or "xx")
                    {
                        var ex = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(directory, LoadOptions));
                        Assert.Contains(ex.Problems, static problem => problem.StartsWith(ContentPaths.Manifest + ": no language pack is registered", StringComparison.Ordinal));
                        continue;
                    }

                    var bundle = ContentLoader.Load(directory, LoadOptions);
                    Assert.Equal("es", bundle.LanguageId);
                    Assert.Equal(tag, bundle.Manifest.Language);
                    Assert.Equal(manifest.BundleHash, bundle.ContentHash);
                }
            }
            finally
            {
                DeleteQuietly(directory);
            }
        }
    }

    [Fact]
    public void ARandomLanguageTag_IsResolvedOnlyWhenWellFormedAndSpanish()
    {
        var alphabet = "abcxyzESXYZ019_- é".ToCharArray();
        var tags = Gen.OneOfConst(alphabet).List[0, 10].Select(static chars => new string([.. chars]));
        tags.Sample(
            tag =>
            {
                var resolved = LanguagePacks.Default.WithSpanish().TryResolve(tag, out var pack);
                var wellFormed = LanguagePacks.TryGetPrimarySubtag(tag, out var primary);
                if (resolved && (!wellFormed || primary != "es" || pack.LanguageId != "es"))
                {
                    throw Determinism.Fail(Oracle, $"The tag '{tag}' resolved to pack '{pack.LanguageId}' (well-formed: {wellFormed}, primary '{primary}').", tag);
                }

                if (wellFormed && primary == "es" && !resolved)
                {
                    throw Determinism.Fail(Oracle, $"The well-formed Spanish tag '{tag}' did not resolve.", tag);
                }

                var badSyntax = tag.Contains(' ') || tag.Contains('_') || tag.Contains('é') || tag.StartsWith('-') || tag.EndsWith('-') || tag.Contains("--", StringComparison.Ordinal);
                if (wellFormed && badSyntax)
                {
                    throw Determinism.Fail(Oracle, $"The malformed tag '{tag}' was accepted.", tag);
                }
            },
            writeLine: output.WriteLine,
            iter: 2000);
    }

    private static void CheckMutation(ContentMutation mutation, string directory, ContentMutationGen catalog, FuzzDiagnostics diagnostics)
    {
        if (mutation.Kind == ContentMutationKind.FlipByte && ContentManifest.Compute(directory).BundleHash == catalog.BaseHash)
        {
            throw Determinism.Fail(Oracle, $"Flipping a byte of {mutation.File} did not change the bundle hash.", mutation);
        }

        try
        {
            _ = ContentLoader.Load(directory, LoadOptions);
        }
        catch (ContentValidationException ex)
        {
            // Every problem starts with the bundle-relative path of a file. Removing or retyping a definition (an intent's grammars, an answer set's id)
            // is reported where the definition is used, so for those kinds a problem naming another bundle file is the actionable message; for every
            // other kind the damaged file itself must be named.
            var cascades = mutation.Kind is ContentMutationKind.RemoveProperty or ContentMutationKind.ChangeKind or ContentMutationKind.DuplicateId;
            var files = catalog.Files;
            if (ex.Problems.Count == 0 || ex.Problems.Any(problem => !files.Any(file => problem.StartsWith(file, StringComparison.Ordinal))))
            {
                throw Determinism.Fail(Oracle, $"A problem does not start with the path of a bundle file:\n{ex.Message}", mutation);
            }

            if (!cascades && !KnownTolerances.NamesPath(ex, mutation.File))
            {
                throw Determinism.Fail(Oracle, $"The loader rejected the bundle but no problem names {mutation.File}:\n{ex.Message}", mutation);
            }

            diagnostics.Count(cascades && !KnownTolerances.NamesPath(ex, mutation.File) ? $"{mutation.Kind}:reported-in-referring-file" : $"{mutation.Kind}:named-the-mutated-file");

            diagnostics.Count($"{mutation.Kind}:rejected");
            return;
        }
        catch (Exception ex)
        {
            throw Determinism.Fail(Oracle, $"The loader threw {ex.GetType().Name} instead of ContentValidationException: {ex.Message}\n{ex.StackTrace?.Split('\n').FirstOrDefault()}", mutation);
        }

        if (mutation.MustBeRejected)
        {
            throw Determinism.Fail(Oracle, $"The loader accepted a bundle with a {mutation.Kind} mutation in {mutation.File}.", mutation);
        }

        // Dropping or retyping a field the loader does not require may leave a loadable bundle, but only on the documented list of fields.
        var reason = ToleranceFor(mutation, catalog);
        if (reason is null)
        {
            throw Determinism.Fail(Oracle, $"The loader accepted a {mutation.Kind} mutation of {mutation.File} /{string.Join('/', mutation.Path)}, which is not a documented optional field (KnownTolerances).", mutation);
        }

        diagnostics.Count($"{mutation.Kind}:accepted");
        diagnostics.Count($"accepted-as:{reason}");
    }

    // Why an accepted mutation is tolerated (the documented optional fields, the host-voiced pools, the grammarless intents), or null when it is not.
    internal static KnownTolerances.ContentFieldReason? ToleranceFor(ContentMutation mutation, ContentMutationGen catalog)
    {
        return KnownTolerances.AcceptedContentField(mutation.File, mutation.Path)
            ?? (mutation.Kind == ContentMutationKind.RemoveProperty ? KnownTolerances.AcceptedHostVoicedPool(mutation.File, mutation.Path, Harness.Bundle.Agents.Values) : null)
            ?? (mutation.Kind == ContentMutationKind.RemoveProperty ? KnownTolerances.AcceptedGrammarlessIntent(mutation.File, mutation.Path, catalog.OriginalJson("intents/intents.json")) : null);
    }

    internal static ContentLoadOptions SharedLoadOptions => LoadOptions;

    internal static void DeleteQuietly(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temporary directory is not a test failure.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
