using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Graphics.Camera;
using Vocaterra.Game.Graphics.Gl;

namespace Vocaterra.Game.Graphics.Far;

/// <summary>What the far pass needs of the frame's light and haze: the fog's colour, where it starts and ends, and the tint that brings the day-baked land to the light of the moment.</summary>
/// <param name="FogColour">The haze colour.</param>
/// <param name="FogStart">Where the haze starts, in blocks of view depth.</param>
/// <param name="FogEnd">Where the land is wholly haze.</param>
/// <param name="Tint">The light of the moment as a colour multiplier (the day band's tint of <c>LightBands</c>).</param>
public readonly record struct FarDrawState(Vector3 FogColour, float FogStart, float FogEnd, Vector3 Tint);

/// <summary>
/// Draws the far view's tiles (B07, B07c; D-game-34 items 21 and 25): after the sky and before the voxel chunks, in a pass of its own with its own depth range (a near plane of a few blocks and a far plane at the
/// view's range, so the depth buffer's precision is spent on the distance and the land at 16 km does not fight itself), with the haze that blends it into the sky; then the depth buffer is cleared so the
/// voxel chunks, drawn over it with their own range, always stand in front of the far land that lies under them. The shader samples the shared atlas or repeating noise. Three passes over the tiles in view: the opaque land, the blocks that give light (in no tint, so lava glows at night) and the water, translucent and drawn from the far to the near.
/// A tile is uploaded the first frame it is drawn (a few a frame).
/// </summary>
public sealed class FarTerrainRenderer
{
    /// <summary>The far pass's least near plane in blocks.</summary>
    public const float NearPlane = 12f;

    /// <summary>The far pass's near plane for a voxel view distance: a seventh of it, at most 64 blocks (the land closer than this is the voxel chunks' for sure, and the depth precision at the horizon is five times better than at 12).</summary>
    /// <param name="voxelViewDistance">The voxel zone's radius in blocks.</param>
    public static float NearPlaneFor(int voxelViewDistance) => Math.Clamp(voxelViewDistance / 7f, NearPlane, 64f);

    // The most bytes of meshes one frame hands to the card: the coarse levels first, so a settled view reaches its horizon in a few frames, and a walk's few new tiles never make a hitch.
    private const long MaxUploadBytesPerFrame = 8L * 1024 * 1024;

    private readonly GraphicsDevice _device;
    private readonly FarView _view;
    private readonly GlChunkPass _pass;
    private readonly List<FarTile> _visible = [];
    private readonly List<FarTile> _uploads = [];
    private readonly BoundingFrustum _frustum = new(Matrix.Identity);
    private readonly List<(int First, int Count)> _runs = [];
    private int _drawn;

    /// <summary>Creates the renderer of a far view.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="view">The tiles to draw.</param>
    /// <param name="pass">The shared terrain pass, owned by the voxel renderer.</param>
    public FarTerrainRenderer(GraphicsDevice device, FarView view, GlChunkPass pass)
    {
        _device = device;
        _view = view;
        _pass = pass;
    }

    /// <summary>The tiles the last <see cref="Draw"/> drew.</summary>
    public int DrawnTiles => _drawn;

    /// <summary>The perspective projection the far pass uses: the camera's field of view and aspect, its own near and far plane.</summary>
    /// <param name="camera">The camera.</param>
    /// <param name="range">The far view's range in blocks.</param>
    /// <param name="near">The near plane.</param>
    public static Matrix ProjectionFor(FirstPersonCamera camera, float range, float near = NearPlane)
    {
        var aspect = camera.Projection.M22 / camera.Projection.M11;
        return Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(camera.FieldOfView), aspect, near, (range * 1.05f) + 64f);
    }

    /// <summary>What the far range is multiplied by for the choice of tiles: the fog is planar and the choice radial, so at the side of the picture land needs a reach of range over the cosine of the angle to end in full fog.</summary>
    /// <param name="camera">The camera.</param>
    public static double ReachFor(FirstPersonCamera camera)
    {
        var halfWidth = camera.Projection.M11 > 0 ? 1.0 / camera.Projection.M11 : 1.0; // tan of the half horizontal field of view
        return Math.Sqrt(1 + (halfWidth * halfWidth));
    }

    /// <summary>Draws the tiles in view from the camera, then clears the depth buffer for the voxel pass.</summary>
    /// <param name="camera">The camera of the frame.</param>
    /// <param name="state">The light and the haze.</param>
    /// <param name="light">The current scene lighting.</param>
    /// <param name="farLight">Whether to relight the day-baked faces and apply height fog.</param>
    /// <param name="hidden">Whether nothing is drawn this frame (the fog is complete before the far land begins, or the eye is buried in a cave): the tiles the workers made are still uploaded, so the view is whole when it is drawn again.</param>
    public void Draw(FirstPersonCamera camera, in FarDrawState state, in GlLightFrame light, bool farLight, bool hidden)
    {
        _drawn = 0;
        _visible.Clear();
        var settings = _view.Settings;
        if (!settings.Enabled)
        {
            return;
        }

        if (UploadPending(settings.TopLevel)) // before the empty check: with nothing on the card yet the draw list is empty, and only an upload fills it
        {
            _view.Reassemble(); // B47: the tiles just uploaded are drawn in this frame, not the next
        }

        _view.ReachScale = ReachFor(camera);
        if (hidden || _view.Draw.Count == 0)
        {
            return; // nothing drawn, so the depth buffer is as the frame's clear left it
        }

        var projection = ProjectionFor(camera, settings.Range, NearPlaneFor(_view.VoxelViewDistance));
        _frustum.Matrix = camera.View * projection;
        for (var i = 0; i < _view.Draw.Count; i++)
        {
            var tile = _view.Draw[i];
            if (tile.GlBuffers is null || !tile.OnCard || !_frustum.Intersects(tile.Box))
            {
                continue;
            }

            _visible.Add(tile);
        }

        var pass = _pass;
        var lighting = farLight ? light : light with { HeightFogDensity = 0, PlayerLightRadius = 0 };
        using var scope = pass.Begin(camera.View, projection, state.FogColour, state.FogStart, state.FogEnd,
            _device.Viewport, _device.PresentationParameters.BackBufferHeight, _device.RenderTargetCount > 0, lighting, farLight);
        pass.Use(GlPassKind.FarLand);
        pass.SetDiffuse(state.Tint);
        foreach (var tile in _visible)
        {
            if (tile.Runs.Opaque > 0)
            {
                tile.RunsOf(FarBucket.Opaque, _runs); // B42, B47: a stand-in is drawn inside the footprints of the leaves that wait under it only
                if (_runs.Count > 0)
                {
                    pass.SetFarTexture(tile.Textured);
                    foreach (var (first, count) in _runs)
                    {
                        pass.DrawFar(tile.GlBuffers!, first, count);
                    }

                    _drawn++;
                }
            }
        }

        pass.Use(GlPassKind.FarLit);
        pass.SetDiffuse(Vector3.One);
        foreach (var tile in _visible)
        {
            if (tile.Runs.Lit > 0)
            {
                tile.RunsOf(FarBucket.Lit, _runs);
                if (_runs.Count > 0)
                {
                    pass.SetFarTexture(tile.Textured);
                    foreach (var (first, count) in _runs)
                    {
                        pass.DrawFar(tile.GlBuffers!, first, count);
                    }
                }
            }
        }

        pass.Use(GlPassKind.FarWater);
        pass.SetDiffuse(state.Tint);
        for (var i = _visible.Count - 1; i >= 0; i--)
        {
            var tile = _visible[i];
            if (tile.Runs.Water > 0)
            {
                tile.RunsOf(FarBucket.Water, _runs);
                foreach (var (first, count) in _runs)
                {
                    pass.DrawFar(tile.GlBuffers!, first, count);
                }
            }
        }

        pass.ClearDepth();
    }

    // Uploads what the workers made, within the frame's bytes (see FarUploads.Choose).
    private bool UploadPending(int topLevel)
    {
        FarUploads.Choose(_view.PendingTiles, topLevel, MaxUploadBytesPerFrame, _uploads);
        foreach (var tile in _uploads)
        {
            Upload(tile);
        }

        return _uploads.Count > 0;
    }

    /// <summary>Frees a tile's buffers.</summary>
    /// <param name="tile">The tile.</param>
    public static void Release(FarTile tile)
    {
        tile.GlBuffers?.Dispose();
        tile.GlBuffers = null;
        tile.Pending?.Release();
        tile.Pending = null;
        tile.OnCard = false;
    }

    private void Upload(FarTile tile)
    {
        var mesh = tile.Pending!;
        var buffers = _pass.UploadFar(mesh.VertexArray, mesh.VertexCount, mesh.Index16Array, mesh.Index32Array, mesh.IndexCount);
        tile.GlBuffers?.Dispose();
        tile.GlBuffers = buffers;
        tile.Adopt(mesh);
        mesh.Release();
        tile.Pending = null;
        tile.OnCard = true;
    }
}
