using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Diagnostics;
using Vocaterra.Game.Graphics.Camera;
using Vocaterra.Game.Graphics.Far;
using Vocaterra.Game.Graphics.Figures;
using Vocaterra.Game.Graphics.Gl;
using Vocaterra.Game.Graphics.Sky;
using Vocaterra.Game.Graphics.Water;

namespace Vocaterra.Game.Graphics.World;

public sealed partial class VoxelRenderer
{
    /// <summary>
    /// Draws the sky, far terrain, figures and highlights, nearby terrain, weather and overlays.
    /// </summary>
    /// <param name="camera">The camera for this frame.</param>
    /// <param name="highlight">The block to frame, or <see langword="null"/>.</param>
    /// <param name="beacon">The block the beacon column stands on, or <see langword="null"/>.</param>
    /// <param name="tick">The simulation tick (animates the beacon and the figures).</param>
    /// <param name="avatar">The player's own figure, drawn in the behind-the-shoulder view, or <see langword="null"/> in first person.</param>
    /// <param name="arm">The first-person arm and what it holds, drawn last over a cleared depth buffer, or <see langword="null"/> in the shoulder view.</param>
    /// <param name="plotOutlines">The outlines of the plots of land near the eye (<see cref="OverlayMeshes.PlotOutline"/>, Y10), drawn in the sun's light after the figures, or <see langword="null"/>.</param>
    /// <param name="overlay">Drawn after the figures, the water and the beacon and before the arm clears the depth buffer, so it can test against the scene (the NPCs' name plates, V22), or <see langword="null"/>.</param>
    public void DrawWorld(FirstPersonCamera camera, BlockPos? highlight, BlockPos? beacon, long tick, PlayerAvatar? avatar = null, ArmFrame? arm = null, Action? overlay = null, IReadOnlyList<MeshBuffer>? plotOutlines = null)
    {
        _sky.Draw(camera, tick, Preset.Clouds);

        if (_far is { Settings.Enabled: true } && _farRenderer is not null)
        {
            RefreshColumnReadiness();

            var farStarted = MonotonicClock.Milliseconds();
            _farCard?.NextFrame();
            _farCard?.Begin();
            try
            {
                var light = LightFrame(camera.Eye, tick);
                var state = new FarDrawState(_effect.FogColor, _effect.FogStart, _effect.FogEnd, _sunLight);
                _farRenderer.Draw(camera, state, light, _effects.FarLight, FarHidden);
            }
            finally
            {
                _farCard?.End();
            }

            if (_farRenderer.DrawnTiles > 0)
            {
                FarPassTimes.Record(MonotonicClock.Milliseconds() - farStarted);
            }
        }

        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullClockwise; // triangles run counter-clockwise seen from outside
        _device.BlendState = BlendState.Opaque;
        _device.SamplerStates[0] = AtlasSampler;
        _effect.World = Matrix.Identity;
        _effect.View = camera.View;
        _effect.Projection = camera.Projection;
        _effect.Texture = _atlas.Texture;
        _effect.FogEnabled = true;
        _solid.World = Matrix.Identity;
        _solid.View = camera.View;
        _solid.Projection = camera.Projection;
        _solid.Texture = _atlas.Texture;

        _visible.Clear();
        var firstSeen = 0;
        foreach (var coord in _wanted)
        {
            var chunk = GpuOf(coord);
            if (chunk.Visible(camera.Frustum))
            {
                _visible.Add(chunk);
                if (!chunk.SeenCounted)
                {
                    chunk.SeenCounted = true;
                    firstSeen++;
                }
            }
        }

        _counters?.Add(PipelineStage.Visible, firstSeen, MonotonicClock.Milliseconds());

        _drawnChunks = _visible.Count;

        _card?.NextFrame(); // the results of the card's earlier frames are collected here
        DrawFiguresAndOverlays(tick, highlight, avatar, plotOutlines);
        ChunkPassTimes.Record(DrawChunksGl(camera, tick));

        _device.BlendState = BlendState.NonPremultiplied;
        _device.DepthStencilState = DepthStencilState.DepthRead;

        // The clouds the eye is above: after the water, over the ground and the sea beneath them, reading the chunks' depth; they leave the water's blend and depth states for the rain.
        _sky.DrawCloudsOverWorld(camera);

        // ON05: sparse chimney/oven/forge smoke wisps in the same alpha-blend, depth-read pass as rain.
        _villageAmbience.Draw(camera, tick, _sunLight, _effect.FogColor, _effect.FogStart, _effect.FogEnd, Veiled);

        // The rain (E06): after the water, in the water's blend and depth states (alpha, depth read only), fogged like the world, and not under water.
        _rain.Draw(camera, tick, _precipitation, Preset.RainDrops, _sunLight, _effect.FogColor, _effect.FogStart, _effect.FogEnd, Veiled);
        _device.RasterizerState = RasterizerState.CullClockwise;

        _device.SamplerStates[0] = AtlasSampler;
        _effect.Texture = _atlas.Texture;
        _effect.DiffuseColor = Vector3.One;

        if (beacon is { } target)
        {
            // The beacon is a signal: it is not lost in the haze, however far the place is.
            _effect.FogEnabled = false;
            _effect.CurrentTechnique.Passes[0].Apply();
            DrawDynamic(OverlayMeshes.Beacon(target, tick));
            _effect.FogEnabled = true;
        }

        overlay?.Invoke();

        if (arm is { } held)
        {
            DrawArm(camera, held);
        }

        _device.DepthStencilState = DepthStencilState.None;
        _device.BlendState = BlendState.Opaque;
    }

    // Depth-tested figures and highlights precede the GL scope so chunk water blends over them.
    private void DrawFiguresAndOverlays(long tick, BlockPos? highlight, PlayerAvatar? avatar, IReadOnlyList<MeshBuffer>? plotOutlines)
    {
        // The figures and the player's avatar are lit by the look's sun light directly (their colours are not baked in a band) and, as before, warmed near a lantern.
        _effect.DiffuseColor = Vector3.One;
        _effect.CurrentTechnique.Passes[0].Apply();
        DrawnFigureQuads = 0;
        foreach (var figure in _figures)
        {
            var (fx, fy, fz) = figure.FeetPosition;
            _figureBuffer.Clear();
            var warm = ArmLight.Warmth(Lights, fx, fy + 1f, fz, GlowStrength);
            FigureMesher.Append(_figureBuffer, NpcFigures.PartsOf(figure.Look), FigureAnimation.For(figure, tick), fx, fy, fz, figure.FacingRadians, FigureLight(warm));
            DrawnFigureQuads += _figureBuffer.FaceCount;
            DrawDynamic(_figureBuffer);
        }

        if (avatar is { } player)
        {
            _figureBuffer.Clear();
            var warm = ArmLight.Warmth(Lights, player.X, player.Y + 1f, player.Z, GlowStrength);
            var pose = player.Moving ? FigureAnimation.Walking(player.WalkPhase) : FigureAnimation.Idle(tick, 3);
            pose = pose with { HeadPitch = Math.Clamp(-player.PitchRadians, -0.6f, 0.6f) };
            var light = FigureLight(warm);
            FigureMesher.Append(_figureBuffer, player.Gear?.Parts ?? NpcFigures.PartsOf(NpcFigures.PlayerName), pose, player.X, player.Y, player.Z, player.YawRadians, light);
            if (player.Gear?.OffHand is { } offHand)
            {
                FigureMesher.AppendAttached(_figureBuffer, offHand, FigureGroup.ArmLeft, PlayerGear.OffHandOrigin, pose, player.X, player.Y, player.Z, player.YawRadians, light);
            }

            DrawnFigureQuads += _figureBuffer.FaceCount;
            DrawDynamic(_figureBuffer);
        }

        if (plotOutlines is not null)
        {
            _effect.DiffuseColor = _sunLight;
            _effect.CurrentTechnique.Passes[0].Apply();
            foreach (var outline in plotOutlines)
            {
                DrawDynamic(outline);
            }
        }

        _effect.DiffuseColor = Vector3.One; // the block's frame is not dimmed by the night
        _effect.CurrentTechnique.Passes[0].Apply();
        if (highlight is { } block)
        {
            DrawDynamic(OverlayMeshes.Highlight(ChunkMesher.TargetBox(_source, block)));
        }
    }

    // The frame's light for the program (B17c), from the look of the moment and the effects in force: where the sun stands for the faces' shade and its colour, what the block light adds, the height fog and the water's movement. A few uniforms a frame:
    // the hour, the weather and the glow change with no mesh built again.
    private GlLightFrame LightFrame(Vector3 eye, long tick)
    {
        var direction = SunModel.ShadingDirection(_look, _effects.SunFollowsHour);
        var (glowR, glowG, glowB) = LanternGlow.PassColour(GlowStrength);
        var haze = _effects.HeightFog && Veiled <= 0f ? HeightFogDensity * (1f + (2f * _look.Fog)) : 0f; // thicker in fog and rain; none under water or in lava, where their own fog is
        var day = ChunkMesher.SunDirection;
        var player = ActivePlayerLight;
        var playerColour = PlayerLightGlow.Colour(player);
        return new GlLightFrame(
            eye,
            new Vector3(direction.X, direction.Y, direction.Z),
            _sunLight,
            new Vector3(day.X, day.Y, day.Z),
            new Vector3(glowR, glowG, glowB),
            haze,
            HeightFogBase,
            1f / HeightFogScale,
            _effects.WaterShader,
            tick / (float)Vocaterra.Game.Core.Atmosphere.DayClock.TicksPerSecond,
            WaterWave,
            _playerLightAt,
            player.IsOn ? player.Radius : 0f,
            new Vector3(playerColour.R, playerColour.G, playerColour.B));
    }

    /// <summary>The fog by height's density at its base height, per block (B17c): about 8 percent haze for a kilometre of the low land in the ray's way (half a percent at the near view's 60 blocks, 3 percent at its edge), more with distance: the far view lies in it.</summary>
    public const float HeightFogDensity = 0.00008f;

    /// <summary>The height, in blocks, at which the fog by height has its full density (the sea level and the valley floors; a ridge above it stands out of the haze).</summary>
    public const float HeightFogBase = 64f;

    /// <summary>How many blocks up the fog by height falls to a third of its density.</summary>
    public const float HeightFogScale = 64f;

    /// <summary>How far the water shader moves the surface, in blocks (B17c): a gentle swell.</summary>
    public const float WaterWave = 0.035f;

    // The chunk passes through the game's own GLSL program (B17a to B17c), in one state scope of the frame: the opaque faces and the lit pieces, the undergrowth and the grass (both sides showing), then the water from the farthest chunk to the nearest
    // (translucent, depth read only, its own frame of the animated art). The meshes carry their light as data and the program combines it with the frame's sun, glow and haze, so there are no bands, no tints and no glow pass: the glow is the block light
    // in the opaque faces' own vertices. The figures, the plots' outlines and the block's frame are drawn before it (MonoGame's, opaque, depth tested): no MonoGame call may stand inside the scope. Returns the processor time spent submitting.
    private double DrawChunksGl(FirstPersonCamera camera, long tick)
    {
        var pass = _glPass;
        var eye = camera.Eye;
        var viewport = _device.Viewport;
        var backBufferHeight = _device.PresentationParameters.BackBufferHeight;
        var renderTarget = _device.RenderTargetCount > 0;
        var started = MonotonicClock.Milliseconds();
        _card?.Begin();
        try
        {
            using var scope = pass.Begin(camera.View, camera.Projection, _effect.FogColor, _effect.FogStart, _effect.FogEnd, viewport, backBufferHeight, renderTarget, LightFrame(eye, tick));
            DrawTerrain(pass, eye, tick);
        }
        finally
        {
            _card?.End();
        }

        return MonotonicClock.Milliseconds() - started;
    }

    private void DrawTerrain(GlChunkPass pass, Vector3 eye, long tick)
    {
        foreach (var chunk in _visible)
        {
            if (chunk.GlOpaque is { } buffer)
            {
                pass.Draw(buffer);
            }
        }

        // The self-lit pieces (a lantern's glass, a torch's flame): their words are fixed, so no hour touches them.
        foreach (var chunk in _visible)
        {
            if (chunk.GlLit is { } buffer)
            {
                pass.Draw(buffer);
            }
        }

        // The undergrowth: crossed quads with both sides showing, only in the chunks near the eye.
        var plantReach = Preset.PlantDistance + VoxelChunk.Size;
        var plantReachSquared = (float)plantReach * plantReach;
        pass.Use(GlPassKind.Cutout);
        _drawnPlantQuads = 0;
        foreach (var chunk in _visible)
        {
            if (chunk.PlantQuads > 0 && chunk.GlPlants is { } buffer && Vector3.DistanceSquared(chunk.Centre, eye) <= plantReachSquared)
            {
                pass.Draw(buffer);
                _drawnPlantQuads += chunk.PlantQuads;
            }
        }

        // The decorative grass (B18): the tufts on the grass blocks' tops, in the same pass as the undergrowth, thinning out towards the edge of their distance.
        _drawnGrassQuads = 0;
        if (_grassPercent > 0)
        {
            var grassReach = (float)Preset.GrassDistance;
            var grassChunkReach = (grassReach + VoxelChunk.Size) * (grassReach + VoxelChunk.Size);
            var slider = _grassPercent / 100f;
            foreach (var chunk in _visible)
            {
                if (chunk.GlGrass is not null && Vector3.DistanceSquared(chunk.Centre, eye) <= grassChunkReach)
                {
                    DrawGrass(chunk, eye, grassReach, slider);
                }
            }
        }

        // The translucent pass: the water chunks from the farthest to the nearest (a sort by chunk, as the files say), reading depth but not writing it, in the water's own animated frame for this tick (H09).
        pass.Use(GlPassKind.Water);
        pass.SetWaterFrame(WaterFrames.IndexAt(tick));
        _visible.Sort((a, b) => Vector3.DistanceSquared(b.Centre, eye).CompareTo(Vector3.DistanceSquared(a.Centre, eye)));
        foreach (var chunk in _visible)
        {
            if (chunk.GlAlpha is { } buffer)
            {
                pass.Draw(buffer);
            }
        }
    }

    // The colour a lantern's warmth gives a figure on top of the sun: amber added to the three channels.
    private (float R, float G, float B) FigureLight(float warm) =>
        (_sunLight.X + (ChunkMesher.GlowColour.R * warm), _sunLight.Y + (ChunkMesher.GlowColour.G * warm), _sunLight.Z + (ChunkMesher.GlowColour.B * warm));

    // Where the arm's elbow end is in the view space (blocks) and how it is turned: at the bottom right, the hand forward and up towards the middle of the view.
    private const float ArmX = 0.42f;
    private const float ArmY = -0.56f;
    private const float ArmZ = -0.46f;
    private const float ArmPitch = 0.42f;
    private const float ArmYaw = 0.34f;

    // The first-person arm: the depth buffer is cleared so the arm never sinks into a wall, then the arm and the item in its hand are drawn in the view space with
    // the projection of the camera, tinted by the light of the scene (ArmLight), and the flame of a torch at full brightness.
    private void DrawArm(FirstPersonCamera camera, in ArmFrame frame)
    {
        _device.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullClockwise;
        _device.BlendState = BlendState.Opaque;
        var m = frame.Motion;
        // Rest the empty hand upright at the edge of the frame. Equipped items need the forward grip.
        _solid.World = frame.Held.Kind == HeldKind.None
            ? Matrix.CreateRotationX(0.78f + m.Pitch) * Matrix.CreateRotationY(-0.18f) * Matrix.CreateTranslation(0.26f + m.SwayX, -0.85f + m.SwayY, 0.03f - m.Forward)
            : Matrix.CreateRotationX(ArmPitch + m.Pitch) * Matrix.CreateRotationY(ArmYaw) * Matrix.CreateTranslation(ArmX + m.SwayX, ArmY + m.SwayY, ArmZ - m.Forward);
        _solid.View = Matrix.Identity;
        _solid.Projection = camera.Projection;
        _solid.FogEnabled = false;
        _solid.DiffuseColor = new Vector3(frame.Light.R, frame.Light.G, frame.Light.B);
        _solid.CurrentTechnique.Passes[0].Apply();
        DrawHand(ArmMeshes.Arm(frame.Sleeve), frame.Held, frame.Light);
        if (frame.OffHand is { } offHand)
        {
            // The left arm (I09): the mirror of the right at the bottom left, resting (no swing of the gather), holding the off-hand item.
            _solid.World = Matrix.CreateRotationX(ArmPitch) * Matrix.CreateRotationY(-ArmYaw) * Matrix.CreateTranslation(-ArmX - m.SwayX, ArmY + m.SwayY, ArmZ);
            DrawHand(ArmMeshes.Arm(frame.Sleeve), offHand, frame.Light);
        }

        _solid.DiffuseColor = Vector3.One;
        _solid.FogEnabled = true;
    }

    // One arm with what its hand holds: the body of the item lit like the arm, the flame of a torch at full brightness.
    private void DrawHand(MeshBuffer arm, HeldChoice held, (float R, float G, float B) light)
    {
        _solid.DiffuseColor = new Vector3(light.R, light.G, light.B);
        _solid.CurrentTechnique.Passes[0].Apply();
        DrawDynamic(arm);
        var (body, glow) = ArmMeshes.Item(held);
        DrawDynamic(body);
        if (glow.VertexCount > 0)
        {
            _solid.DiffuseColor = Vector3.One;
            _solid.CurrentTechnique.Passes[0].Apply();
            DrawDynamic(glow);
        }
    }

}
