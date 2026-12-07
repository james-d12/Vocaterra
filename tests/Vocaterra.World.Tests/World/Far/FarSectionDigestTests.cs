using System.Security.Cryptography;
using System.Text;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tests.World.Regions;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World.Far;
using Vocaterra.Game.Core.World.Lod;
using Vocaterra.Game.Core.World.Regions;

namespace Vocaterra.Game.Core.Tests.World.Far;

/// <summary>
/// The far model's output pinned byte for byte (B36): the packed sections of the model's stacks at levels 0 to 7 over land, a river, a coast, cliffs and open sea, for the seeds 42 and 2026 and for the valley's blended world, and the samples
/// of the sampler's grids, are hashed. They were recorded from the code before the sampler shared its work between columns, so any change to what the sampler answers fails here. B37 split each place's digest in three, recorded from the
/// B36 code: the levels 0 to 2 with the grids ("near"), level 3 and levels 4 to 7 ("far"), so that the far picture's change at the coarse levels (B37: levels 4 to 7 take the lattice point's climate for the cliff test's neighbours and no longer pool rivers; their digests were re-recorded, in a commit of their own) re-records the last and the others still pin the exact levels. All of them were re-recorded on 2026-12-01 when the world's top rose from 320 to 1024: the stacks gained only empty sections above 320 (checked against these
/// digests before the change, section by section).
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class FarSectionDigestTests
{
    // The recorded digests: "<world> <place> <part>" to the digest of the part: "near" (the stacks of levels 0 to 2 and the sample grids), "l3" (level 3's stacks) and "far" (levels 4 to 7).
    private static readonly Dictionary<string, string> Expected = new(StringComparer.Ordinal)
    {
        ["free2026 coast far"] = "B9CD0F8F23023DB97AABDF12",
        ["free2026 coast l3"] = "B6D54EC971A789C0393B7714",
        ["free2026 coast near"] = "C847DEFD22762E26B72B6880",
        ["free2026 forest far"] = "D8C3F577535828CF1BD8522C",
        ["free2026 forest l3"] = "0361D40AD2545BECFC58C355",
        ["free2026 forest near"] = "691FD464ADADAA0BF5C4678D",
        ["free2026 mountain far"] = "9081A384CF782C64ED326FBD",
        ["free2026 mountain l3"] = "CA95814B05FF99410B32A00B",
        ["free2026 mountain near"] = "AB6DB0D7753D6848E604FC6D",
        ["free2026 river far"] = "2BC7E90F71507533DE1A953C",
        ["free2026 river l3"] = "F0A10CB3A81AE01C6C373494",
        ["free2026 river near"] = "877E14032674087CAA701BA0",
        ["free2026 sea far"] = "B9CD0F8F23023DB97AABDF12",
        ["free2026 sea l3"] = "D95A01560B20D3600ED65003",
        ["free2026 sea near"] = "C393056CD0F9FDFBEB03CB25",
        ["free42 coast far"] = "6A86915D5AD92F1D8D919A9F",
        ["free42 coast l3"] = "C305FE4F8DB47CBDE2DD3CC1",
        ["free42 coast near"] = "0864270C2CF975E0E90AE388",
        ["free42 forest far"] = "97D0F2CF55218CDDB8A1F8CC",
        ["free42 forest l3"] = "5DE6F0362F977151A8B4081F",
        ["free42 forest near"] = "E22414C6254171945E9C8626",
        ["free42 mountain far"] = "06D1CC08A5A33877303B5CD8",
        ["free42 mountain l3"] = "EE502DEDA7B7FBFD4AF09590",
        ["free42 mountain near"] = "46EBE0E2CC2AFBB9E00F7E9A",
        ["free42 river far"] = "81210B8C74EBAE4283DE948A",
        ["free42 river l3"] = "7021F87824A06CE76ABE7360",
        ["free42 river near"] = "E2E91FA32BFF5BC69748754C",
        ["free42 sea far"] = "6A86915D5AD92F1D8D919A9F",
        ["free42 sea l3"] = "A2898D49DF551675F9117AF6",
        ["free42 sea near"] = "33CA919A7A684D79FA151A7D",
        ["valley42 edge far"] = "D2F93AA77D7E22E680578564",
        ["valley42 edge l3"] = "0B2600BBD9C7BBD936EC85C9",
        ["valley42 edge near"] = "23C3556300ADC34FC5591726",
        ["valley42 ridge far"] = "00587E2C7A1B0222611790CA",
        ["valley42 ridge l3"] = "1F88200328680F2A40BB2888",
        ["valley42 ridge near"] = "D9C04A4FD72B39468D77EDF8",
    };

    public static TheoryData<string> Places()
    {
        var data = new TheoryData<string>();
        foreach (var world in new[] { "free42", "free2026", "valley42" })
        {
            foreach (var place in world == "valley42" ? new[] { "edge", "ridge" } : new[] { "river", "coast", "mountain", "forest", "sea" })
            {
                data.Add($"{world} {place}");
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void Given_APlaceAndAWorld_When_TheModelsStacksAndGridsAreHashed_Then_TheyAreTheRecordedDigests(string name)
    {
        var (world, place) = (name.Split(' ')[0], name.Split(' ')[1]);
        var (sampler, cx, cz) = Locate(world, place);
        var failures = new List<string>();
        foreach (var part in new[] { "near", "l3", "far" })
        {
            var digest = Digest(sampler, cx, cz, part);
            if (!Expected.TryGetValue($"{name} {part}", out var expected) || expected != digest)
            {
                failures.Add($"[\"{name} {part}\"] = \"{digest}\",");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static (FarTerrainSampler Sampler, int Cx, int Cz) Locate(string world, string place)
    {
        if (world == "valley42")
        {
            // Just outside the valley's footprint (0 to 383), inside its blend margin, and a mountain range away from it.
            var composed = RegionTestWorld.Composition().World.Far;
            return place == "edge" ? (composed, 26, 8) : (composed, -30, 40);
        }

        var seed = world == "free42" ? 42UL : 2026UL;
        var sampler = new FarTerrainSampler(ProceduralTestWorld.Source(seed).World, RegionCatalog.Empty);
        var (cx, cz) = place switch
        {
            "river" => ProceduralTestWorld.Find(seed, Feature.River),
            "coast" => ProceduralTestWorld.Find(seed, Feature.Coast),
            "mountain" => ProceduralTestWorld.Find(seed, Feature.Mountain),
            "forest" => ProceduralTestWorld.Find(seed, Feature.Forest),
            _ => OpenSea(sampler),
        };
        return (sampler, cx, cz);
    }

    // The nearest chunk column to the origin, in rings of 7, whose centre is open sea.
    private static (int Cx, int Cz) OpenSea(FarTerrainSampler sampler)
    {
        for (var ring = 1; ring < 300; ring++)
        {
            for (var gz = -ring; gz <= ring; gz++)
            {
                for (var gx = -ring; gx <= ring; gx++)
                {
                    if (Math.Max(Math.Abs(gx), Math.Abs(gz)) == ring)
                    {
                        var s = sampler.At(((gx * 7) << 4) + 8, ((gz * 7) << 4) + 8);
                        if (s.IsWater && s.Height < sampler.SeaLevel - 8)
                        {
                            return (gx * 7, gz * 7);
                        }
                    }
                }
            }
        }

        throw new InvalidOperationException("no open sea");
    }

    private static string Digest(FarTerrainSampler sampler, int cx, int cz, string part)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var sections = new LodModelSections(sampler.Lod(4), sampler.MinY, sampler.MaxY);
        var (first, last) = part switch { "near" => (0, 2), "l3" => (3, 3), _ => (4, 7) };
        for (var level = first; level <= last; level++)
        {
            var (min, max) = LodWorld.SyRange(level, sampler.MinY, sampler.MaxY);
            var shift = LodSection.Shift + level;
            foreach (var section in sections.Stack(level, (cx << VoxelChunk.Shift) >> shift, (cz << VoxelChunk.Shift) >> shift, min, max))
            {
                hash.AppendData(section.Pack());
            }
        }

        if (part != "near")
        {
            return Convert.ToHexString(hash.GetHashAndReset())[..24];
        }

        var (x0, z0) = (cx << VoxelChunk.Shift, cz << VoxelChunk.Shift);
        var text = new StringBuilder();
        foreach (var step in new[] { 1, 2, 5 })
        {
            var grid = new FarSample[24 * 24];
            sampler.Fill(x0, z0, step, 24, 24, grid);
            foreach (var sample in grid)
            {
                text.Append(sample).Append(';');
            }
        }

        foreach (var cell in new[] { 6, 8, 32, 128 })
        {
            var grid = new FarSample[16 * 16];
            sampler.FillCells(x0, z0, cell, 16, 16, grid);
            foreach (var sample in grid)
            {
                text.Append(sample).Append(';');
            }
        }

        hash.AppendData(Encoding.UTF8.GetBytes(text.ToString()));
        return Convert.ToHexString(hash.GetHashAndReset())[..24];
    }
}
