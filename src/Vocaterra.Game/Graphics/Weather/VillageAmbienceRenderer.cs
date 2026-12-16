using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World.Layout;
using Vocaterra.Game.Graphics.Camera;

namespace Vocaterra.Game.Graphics.Weather;

/// <summary>
/// Rising smoke above village chimneys, the bakery oven and the smithy forge (ON05).
/// Uses one small reused dynamic vertex buffer with zero per-frame allocations, matching <see cref="PrecipitationRenderer"/>.
/// </summary>
public sealed class VillageAmbienceRenderer : IDisposable
{
    private const int WispsPerSource = 9;
    private const int MaxSources = 32;
    private const int MaxWisps = MaxSources * WispsPerSource;
    private const float MaxDistanceSquared = 76f * 76f;

    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly DynamicVertexBuffer _vertices;
    private readonly IndexBuffer _indices;
    private readonly VertexPositionColor[] _scratch = new VertexPositionColor[MaxWisps * 4];
    private readonly List<Plume> _sources = [];

    // Each flue has a stable draft, independent of the order in which houses load.
    private readonly record struct Plume(Vector3 Origin, float Phase, float Period, float Height, float Width, float Opacity, float Drift)
    {
        public static Plume At(Vector3 origin)
        {
            var bits = WorldRng.Mix(((ulong)(uint)(int)origin.X << 32) | (uint)(int)origin.Z);
            float Sample(int shift) => ((bits >> shift) & 255) / 255f;
            return new Plume(origin, Sample(0), 5.3f + (Sample(8) * 2.6f), 4.8f + (Sample(16) * 2.4f),
                0.94f + (Sample(24) * 0.28f), 0.54f + (Sample(32) * 0.14f), 0.35f + (Sample(40) * 0.85f));
        }
    }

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
            _sources.Add(Plume.At(sources[i]));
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

    /// <summary>Draws rising smoke in the current alpha-blend, depth-read pass.</summary>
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
            var plume = _sources[s];
            var origin = plume.Origin;
            if (Vector3.DistanceSquared(origin, eye) > MaxDistanceSquared)
            {
                continue;
            }

            var phase = plume.Phase * MathF.Tau;
            for (var w = 0; w < WispsPerSource; w++)
            {
                // Stagger the spacing without letting puffs overtake one another.
                var spacing = (w + (0.2f * MathF.Sin(phase + (w * 2.4f)))) / WispsPerSource;
                var age = ((time / plume.Period) + plume.Phase + spacing + 1f) % 1f;
                var y = origin.Y + (age * plume.Height);
                var flutter = MathF.Sin((w * 2.4f) + (age * 5f) + phase);
                var driftX = age * (plume.Drift + (MathF.Sin((age * 4.2f) + phase) * 0.52f) + (flutter * 0.38f));
                var driftZ = age * (MathF.Cos((age * 3.1f) + phase) * 0.51f);
                var centre = new Vector3(origin.X + driftX, y, origin.Z + driftZ);
                var size = (0.32f + (age * 0.50f)) * plume.Width * (1f + (flutter * 0.18f));
                var fadeIn = Math.Clamp(age / 0.08f, 0f, 1f);
                var fadeOut = Math.Clamp((1f - age) / 0.55f, 0f, 1f);
                var alpha = plume.Opacity * fadeIn * fadeOut * visible;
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
