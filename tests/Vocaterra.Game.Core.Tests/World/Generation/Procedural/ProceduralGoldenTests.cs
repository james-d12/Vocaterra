using System.Security.Cryptography;
using System.Text;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.World.Climate;
using Vocaterra.Game.Core.World.Generation.Procedural;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.World.Generation.Procedural;

/// <summary>
/// The procedural goldens (B03): the digest of a block of 3 x 3 chunk columns (the 68 chunk digests of each column's layers, from y -64 to 1024, hashed in order (24 layers, to 320, until 2026-12-01, when the taller world added only empty layers on top), the columns row by row) round a fixed
/// column of each of three seeds, which hold a mountain, a coast, a river, a lake, a forest and open plains (B02b moved the columns to where the tuned world has each, found by a search from the old ones; B02c moved the river and lake columns to where the drainage network has them, `ProceduralTestWorld.Find`'s first), so the borders between chunks, the crowns that cross them and the shores are in it. A change to any pass, strategy, species, data row or noise moves some of them, which is what they are for: when a change is meant, read the
/// new digests from the failure and put them here. Like <see cref="SceneTests.GoldenDigest"/> they are digests of blocks, so they hold across machines.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class ProceduralGoldenTests(ITestOutputHelper output)
{
    /// <summary>The golden columns: the seed, what is in the column, its chunk coordinates and its digest.</summary>
    public static TheoryData<ulong, string, int, int, string> Columns => new()
    {
        { 42, "river", 39, -15, "25672816946ae814d5d010f3f6d388c40265fea4cd5a4c19a0509d89269b9be4" },
        { 42, "lake", 9, -60, "860fcfd0372e1854450e90abaf4df843795afb65db8956dbd9618beed95ef346" },
        { 42, "coast", -20, 28, "16b227d2e4a6a049f0ef28df85747c5cb8614a7b573f561bcaa162a3d0d46467" },
        { 42, "forest", -40, 4, "c84485199e40c80c08f922e73baece2d43656d35086a2ed7b1580b881ec28c80" },
        { 42, "mountain", -4, -4, "db3fb5e5713c3009d0c02aa75835a9d93c401bfc8216ac020f2292c69941db64" },
        { 42, "plain", 12, 20, "99452aa222f4d729c3fe14ecc7ad9d75ef258332f680f495d8879b4104888e6a" },
        { 7, "river", -20, -28, "ff4d56991070794da46ce147e8ccdff0e9906fa33e66e4b715a6eccb5c086a0a" },
        { 7, "lake", 12, 75, "74d9c1334635569b8cb626288ea3b5cc8064facd0dd6b1a40d7ae91f0c0cf171" },
        { 7, "coast", 28, 20, "718aab9c559a4a27d85d284520535ce3e3262d046cd5c5a3688298f2a5cabbd9" },
        { 7, "forest", -24, 8, "d6c8845a5043241ffe21f3e49c8c490fc115c6d1cc71d1d43b83cd9dfbedf723" },
        { 7, "mountain", 132, 156, "5fdb5fea7c803e33a5d7e0b16dbad0de6052da89618a768b6d18dfbb94d6e49e" },
        { 7, "plain", 12, -20, "ae3fa34152494e1bba8dd1e447f162fdd5e20ceeaa319f15090f7bb7a43c5f28" },
        { 2026, "river", -41, 45, "d0655421dd6a479617d74fb760e078cdebca72ebebc07a613bb5226399a8e0b7" },
        { 2026, "lake", -38, 67, "e5fd9ac5837f8705a1a19902b04a430518e28c6e8ac572213c6e99aa36fb0ac9" },
        { 2026, "coast", -16, 20, "8643e7d81b68cf7f810699780c58590957fc86a794f823be8542d38f314848d8" },
        { 2026, "forest", -140, -188, "0ea78a7bb40d0854c19693ad7e44aa7689582a489357c7035f7428bf42706a7e" },
        { 2026, "mountain", -20, -20, "7ffe1be93e42001c394d0aa3aa85581b78526661d08813b4565997b816a2d328" },
        { 2026, "plain", 4, 16, "7590d78595bd582e123c22fa3245397b797fe934a20587d99929a63f4071f749" },
    };

    /// <summary>The digest of the 3 x 3 columns round a column: the chunk digests of their layers, bottom to top, row by row, hashed together.</summary>
    internal static string ColumnDigest(ulong seed, int chunkX, int chunkZ)
    {
        var builder = new StringBuilder();
        for (var z = chunkZ - 1; z <= chunkZ + 1; z++)
        {
            for (var x = chunkX - 1; x <= chunkX + 1; x++)
            {
                foreach (var chunk in ProceduralTestWorld.Source(seed).GenerateColumn(x, z))
                {
                    builder.Append(chunk.ComputeDigestHex());
                }
            }
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(builder.ToString()))).ToLowerInvariant();
    }

    [Theory]
    [MemberData(nameof(Columns))]
    public void Given_AGoldenColumn_When_ItIsGenerated_Then_ItsDigestIsTheRecordedOne(ulong seed, string what, int chunkX, int chunkZ, string expected)
    {
        if (what is "river" or "lake")
        {
            // B02c: the column holds what its name says: a river's or a lake's carve is in the middle chunk column.
            var climate = new ClimateSampler(TestGame.Data.WorldGen, seed);
            var model = new HeightModel(TestGame.Data.WorldGen, seed);
            var carved = false;
            for (var z = chunkZ * 16; z < (chunkZ * 16) + 16 && !carved; z++)
            {
                for (var x = chunkX * 16; x < (chunkX * 16) + 16 && !carved; x++)
                {
                    var shape = model.Shape(x, z, climate.At(x, z));
                    carved = shape.Water && (what == "river" ? shape.RiverWeight : shape.LakeWeight) > 2000;
                }
            }

            Assert.True(carved, $"the {what} column ({chunkX}, {chunkZ}) of seed {seed} holds no {what}");
        }

        var digest = ColumnDigest(seed, chunkX, chunkZ);

        output.WriteLine($"{{ {seed}, \"{what}\", {chunkX}, {chunkZ}, \"{digest}\" }},");
        Assert.Equal(expected, digest);
    }
}
