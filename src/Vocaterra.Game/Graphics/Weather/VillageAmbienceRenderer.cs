using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World.Layout;
using Vocaterra.Game.Graphics.Camera;

namespace Vocaterra.Game.Graphics.Weather;

/// <summary>
/// Subtle rising smoke wisps above village chimneys, the bakery oven and the smithy forge (ON05).
/// Uses one small reused dynamic vertex buffer with zero per-frame allocations, matching <see cref="PrecipitationRenderer"/>.
/// </summary>
public sealed class VillageAmbienceRenderer : IDisposable
{
    private const int WispsPerSource = 9;
    private const int MaxSources = 32;
    private const int MaxWisps = MaxSources * WispsPerSource;
    private const float MaxDistanceSquared = 76f * 76f;
    private const float CycleSeconds = 6.5f;
    private const float RiseHeight = 5.6f;

    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly DynamicVertexBuffer _vertices;
    private readonly IndexBuffer _indices;
    private readonly VertexPositionColor[] _scratch = new VertexPositionColor[MaxWisps * 4];
    private readonly List<Vector3> _sources = [];

    /// <summary>Creates the smoke pass.</summary>
    public VillageAmbienceRenderer(GraphicsDevice device)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
        _effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            TextureEnabled = false,
            LightingEnabled = false,
            FogEnabled = true,
        };
        _vertices = new DynamicVertexBuffer(device, VertexPositionColor.VertexDeclaration, _scratch.Length, BufferUsage.WriteOnly);
        var indices = new short[MaxWisps * 6];
        for (var q = 0; q < MaxWisps; q++)
        {
            var v = (short)(q * 4);
            var i = q * 6;
            indices[i] = v;
            indices[i + 1] = (short)(v + 1);
            indices[i + 2] = (short)(v + 2);
            indices[i + 3] = (short)(v + 2);
            indices[i + 4] = (short)(v + 1);
            indices[i + 5] = (short)(v + 3);
        }

        _indices = new IndexBuffer(device, IndexElementSize.SixteenBits, indices.Length, BufferUsage.WriteOnly);
        _indices.SetData(indices);
    }

    /// <summary>Replaces the world-space smoke emitter positions (top of chimneys, oven flue, forge).</summary>
    public void SetSources(IReadOnlyList<Vector3> sources)
    {
        _sources.Clear();
        if (sources is null)
        {
            return;
        }

        var limit = Math.Min(sources.Count, MaxSources);
        for (var i = 0; i < limit; i++)
        {
            _sources.Add(sources[i]);
        }
    }

    /// <summary>Extracts chimney, oven and forge smoke emitter positions from a scene layout and built grid.</summary>
    public static IReadOnlyList<Vector3> SmokeSourcesFrom(SceneLayout layout, VoxelGrid grid)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(grid);
        var list = new List<Vector3>();
        foreach (var prop in layout.Props)
        {
            if (prop.Type == "house")
            {
                var width = prop.Width > 0 ? prop.Width : 5;
                var depth = prop.Depth > 0 ? prop.Depth : 5;
                var wall = prop.Height > 0 ? prop.Height : 3;
                var layers = Math.Min((width + 1) / 2, (depth + 1) / 2);
                if (layers >= 2 && grid.InBounds(prop.X, 1, prop.Z))
                {
                    var draw = WorldRng.Mix(((ulong)(uint)prop.X << 20) ^ (uint)prop.Z ^ 0x68AB9D1UL);
                    var cx = (draw & 1) == 0 ? prop.X + width - 2 : prop.X + 1;
                    var cz = (draw & 2) == 0 ? prop.Z + 1 : prop.Z + depth - 2;
                    var top = grid.HighestBlock(cx, cz);
                    if (top > 0)
                    {
                        list.Add(new Vector3(cx + 0.5f, top + 1.05f, cz + 0.5f));
                    }
                }
            }
            else if (prop.Name == "oven" && grid.InBounds(prop.X, 1, prop.Z))
            {
                var top = grid.HighestBlock(prop.X, prop.Z);
                if (top > 0)
                {
                    list.Add(new Vector3(prop.X + 0.5f, top + 1.05f, prop.Z + 0.5f));
                }
            }
            else if (prop.Name == "forge" && grid.InBounds(prop.X, 1, prop.Z))
            {
                var top = grid.HighestBlock(prop.X, prop.Z);
                if (top > 0)
                {
                    list.Add(new Vector3(prop.X + 0.5f, top + 1.2f, prop.Z + 0.5f));
                }
            }
        }

        return list;
    }

    /// <summary>Draws sparse rising smoke wisps in the current alpha-blend, depth-read pass.</summary>
    public void Draw(FirstPersonCamera camera, long tick, Vector3 sunLight, Vector3 fogColour, float fogStart, float fogEnd, float underwater)
    {
        if (_sources.Count == 0 || underwater >= 0.99f)
        {
            return;
        }

        var visible = 1f - Math.Clamp(underwater, 0f, 1f);
        var time = tick / 60f;
        var eye = camera.Eye;
        var right = Vector3.Normalize(Vector3.Cross(camera.Forward, Vector3.Up));
        if (right.LengthSquared() < 0.001f)
        {
            right = Vector3.Right;
        }

        var up = Vector3.Up;
        var shade = new Vector3(
            0.78f * Math.Clamp(sunLight.X, 0.49f, 1f),
            0.78f * Math.Clamp(sunLight.Y, 0.49f, 1f),
            0.80f * Math.Clamp(sunLight.Z, 0.55f, 1f));
        var quads = 0;

        for (var s = 0; s < _sources.Count; s++)
        {
            var origin = _sources[s];
            if (Vector3.DistanceSquared(origin, eye) > MaxDistanceSquared)
            {
                continue;
            }

            var phaseSeed = (s * 0.37f) % 1f;
            for (var w = 0; w < WispsPerSource; w++)
            {
                var age = ((time / CycleSeconds) + phaseSeed + (w / (float)WispsPerSource)) % 1f;
                var y = origin.Y + (age * RiseHeight);
                var driftX = MathF.Sin((age * 4.2f) + (s * 1.7f)) * (0.14f + (age * 0.32f)) + (age * 0.45f);
                var driftZ = MathF.Cos((age * 3.1f) + (s * 2.3f)) * (0.12f + (age * 0.25f));
                // Break up the column as it disperses. The offset travels with each puff.
                var flutter = MathF.Sin((w * 2.4f) + (age * 5f) + s);
                var centre = new Vector3(origin.X + driftX + (flutter * age * 0.4f), y, origin.Z + driftZ);
                var size = (0.25f + (age * 0.42f)) * (1f + (flutter * 0.18f));
                var fadeIn = Math.Clamp(age / 0.08f, 0f, 1f);
                var fadeOut = Math.Clamp((1f - age) / 0.55f, 0f, 1f);
                var alpha = 0.44f * fadeIn * fadeOut * visible;
                if (alpha <= 0.01f)
                {
                    continue;
                }

                var colour = new Color(shade.X, shade.Y, shade.Z, alpha);
                var rx = right * size;
                var uy = up * size;
                var v = quads * 4;
                _scratch[v] = new VertexPositionColor(centre - rx - uy, colour);
                _scratch[v + 1] = new VertexPositionColor(centre + rx - uy, colour);
                _scratch[v + 2] = new VertexPositionColor(centre - rx + uy, colour);
                _scratch[v + 3] = new VertexPositionColor(centre + rx + uy, colour);
                quads++;
            }
        }

        if (quads == 0)
        {
            return;
        }

        _vertices.SetData(_scratch, 0, quads * 4, SetDataOptions.Discard);
        _effect.World = Matrix.Identity;
        _effect.View = camera.View;
        _effect.Projection = camera.Projection;
        _effect.FogColor = fogColour;
        _effect.FogStart = fogStart;
        _effect.FogEnd = fogEnd;
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SetVertexBuffer(_vertices);
        _device.Indices = _indices;
        _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, quads * 2);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _vertices.Dispose();
        _indices.Dispose();
        _effect.Dispose();
    }
}
