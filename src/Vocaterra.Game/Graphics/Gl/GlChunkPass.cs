using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Silk.NET.OpenGL;
using GlPrimitive = Silk.NET.OpenGL.PrimitiveType;

namespace Vocaterra.Game.Graphics.Gl;

/// <summary>What a stretch of the chunk draws is, which sets the context's state for it (<see cref="GlChunkPass.Use"/>).</summary>
public enum GlPassKind
{
    /// <summary>The opaque faces and the lit pieces: depth test and write (less or equal), back faces culled, no blending, the alpha test on.</summary>
    Opaque,

    /// <summary>The cut-outs (the plants, the grass layer): as <see cref="Opaque"/> with both sides of a quad showing.</summary>
    Cutout,

    /// <summary>The water: translucent (source alpha over the picture), depth tested and not written, no alpha test, the water's own animated texture, the light as data with the water shader's tint, movement and edge.</summary>
    Water,

    /// <summary>The far view's land (B17c): opaque, back faces culled, the baked colour times the sun's light, brought from the day's sun to the moment's by each face's own direction; the atlas or the noise by <see cref="GlChunkPass.SetFarTexture"/>.</summary>
    FarLand,

    /// <summary>The far view's blocks that give light (lava): as <see cref="FarLand"/> with no light of the sun on them, so they glow at night.</summary>
    FarLit,

    /// <summary>The far view's water: translucent, depth tested and not written, the noise texture, the baked colour times the sun's light.</summary>
    FarWater,
}

/// <summary>
/// Draws near and distant terrain on MonoGame's context. Each mesh owns its vertex
/// array, chunks share quad indices, and all terrain shares the program and atlas.
/// Hold the scope returned by <see cref="Begin"/> for GL drawing only.
/// </summary>
public sealed unsafe partial class GlChunkPass : IDisposable
{
    /// <summary>The texture unit the pass samples from; MonoGame's samplers use the lowest ones, and the unit's own binding is saved and put back like the rest.</summary>
    public const int TextureUnit = 8;

    private const int VertexSize = World.MeshVertex.SizeInBytes;
    private const float AlphaReference = 110f / 255f;

    // The mesher's table of how much of its colour a corner keeps by its occlusion level (B17c), the shader's too.
    private static readonly float[] AoKeep = [World.ChunkMesher.AoKeepOf(0), World.ChunkMesher.AoKeepOf(1), World.ChunkMesher.AoKeepOf(2), World.ChunkMesher.AoKeepOf(3)];

    private readonly GL _gl;
    private readonly GlProgram _program;
    private readonly GlStateSaver _state;
    private readonly int _uWorldViewProjection;
    private readonly int _uFogVector;
    private readonly int _uDiffuse;
    private readonly int _uFogColour;
    private readonly int _uAlphaReference;
    private readonly int _uAtlas;
    private readonly int _uFlipY;
    private readonly int _uLightMode;
    private readonly int _uWater;
    private readonly int _uRelight;
    private readonly int _uEye;
    private readonly int _uSunDirection;
    private readonly int _uSunColour;
    private readonly int _uDayDirection;
    private readonly int _uGlowColour;
    private readonly int _uShadeTint;
    private readonly int _uSunTint;
    private readonly int _uBottomTint;
    private readonly int _uSunHeight;
    private readonly int _uAoKeep;
    private readonly int _uHeightFog;
    private readonly int _uWaterShader;
    private readonly int _uTime;
    private readonly int _uWaveAmount;
    private readonly int _uPlayerLight;
    private readonly int _uPlayerLightColour;
    private bool _inPass;
    private int _modeWanted;
    private int _modeSet = -1;
    private GlLightFrame _light;
    private GlPassKind? _kind;
    private Vector3 _fogColour;
    private int _drawCalls;
    private int _drawnQuads;
    private int _stateChanges;

    private GlChunkPass(GL gl, GlProgram program, GlInfo info)
    {
        _gl = gl;
        _program = program;
        Info = info;
        _state = new GlStateSaver(gl, TextureUnit, info.FixedRestartIndex);
        _uWorldViewProjection = program.Uniform("uWorldViewProjection");
        _uFogVector = program.Uniform("uFogVector");
        _uDiffuse = program.Uniform("uDiffuse");
        _uFogColour = program.Uniform("uFogColour");
        _uAlphaReference = program.Uniform("uAlphaReference");
        _uAtlas = program.Uniform("uAtlas");
        _uFlipY = program.Uniform("uFlipY");
        _uLightMode = program.Uniform("uLightMode");
        _uWater = program.Uniform("uWater");
        _uRelight = program.Uniform("uRelight");
        _uEye = program.Uniform("uEye");
        _uSunDirection = program.Uniform("uSunDirection");
        _uSunColour = program.Uniform("uSunColour");
        _uDayDirection = program.Uniform("uDayDirection");
        _uGlowColour = program.Uniform("uGlowColour");
        _uShadeTint = program.Uniform("uShadeTint");
        _uSunTint = program.Uniform("uSunTint");
        _uBottomTint = program.Uniform("uBottomTint");
        _uSunHeight = program.Uniform("uSunHeight");
        _uAoKeep = program.Uniform("uAoKeep");
        _uHeightFog = program.Uniform("uHeightFog");
        _uWaterShader = program.Uniform("uWaterShader");
        _uTime = program.Uniform("uTime");
        _uWaveAmount = program.Uniform("uWaveAmount");
        _uPlayerLight = program.Uniform("uPlayerLight");
        _uPlayerLightColour = program.Uniform("uPlayerLightColour");
    }

    /// <summary>The uniforms of the program the pass sets (a name here that the sources do not declare would be set to nothing, silently: a test holds the two lists together).</summary>
    public static IReadOnlyList<string> UniformNames { get; } =
    [
        "uWorldViewProjection", "uFogVector", "uEye", "uDiffuse", "uFlipY", "uLightMode", "uWater", "uSunDirection", "uSunColour", "uShadeTint", "uSunTint", "uBottomTint", "uSunHeight", "uAoKeep",
        "uGlowColour", "uHeightFog", "uWaterShader", "uTime", "uWaveAmount", "uAtlas", "uFogColour", "uAlphaReference", "uRelight", "uDayDirection",
        "uPlayerLight", "uPlayerLightColour",
    ];

    /// <summary>The vertex attributes of the program, by location: the position, the colour and the atlas coordinate from the 24-byte <see cref="World.MeshVertex"/> stream, and the light word of <see cref="World.LightData"/> from the 4-byte stream beside it.</summary>
    public static IReadOnlyList<(int Location, string Name, int Components, string Type)> Attributes { get; } =
    [
        (0, "aPosition", 3, "vec3"),
        (1, "aColour", 4, "vec4"),
        (2, "aUv", 2, "vec2"),
        (3, "aLight", 4, "uvec4"),
    ];

    /// <summary>What the driver says about the context (logged at the start).</summary>
    public GlInfo Info { get; }

    /// <summary>The binding's functions on MonoGame's context.</summary>
    public GL Gl => _gl;

    /// <summary>GL errors the pass raised and cleared so far (0 in a healthy run), and the first one.</summary>
    public (int Count, GLEnum First) Errors => (_state.ClearedErrors, _state.FirstError);

    /// <summary>The number of draw calls and quads of the last frame's scope (<see cref="Begin"/> to <see cref="End"/>), and how many times the state was set for another kind of draw.</summary>
    public (int DrawCalls, int Quads, int StateChanges) LastPass { get; private set; }

    /// <summary>Whether the scope is open (<see cref="Begin"/> was called and <see cref="End"/> has not been yet).</summary>
    public bool InScope => _inPass;

    /// <summary>Uploads a chunk part's quads to a buffer of the pass's own (the first <paramref name="quads"/> quads of the mesh), or returns <see langword="null"/> for none. Draws nothing and leaves MonoGame's bindings alone: it binds the copy-write target, which MonoGame does not use.</summary>
    public GlChunkBuffer? Upload(ReadOnlySpan<World.MeshVertex> vertices, int quads) => Upload(vertices, default, quads);

    /// <summary>
    /// Uploads a chunk part's quads and, when the mesh carries its light as data (B17c), the light words beside them in a buffer of their own (4 bytes a vertex: <see cref="World.LightData"/>), or returns <see langword="null"/> for no quads.
    /// A mesh with no light words (the lit pieces' finished colours are in a data mesh with the fixed word, so they have words too) is drawn in the baked mode.
    /// </summary>
    /// <param name="vertices">The vertices, four to a quad.</param>
    /// <param name="lights">The light word of each vertex, or empty for a mesh whose colours are baked.</param>
    /// <param name="quads">How many quads.</param>
    public GlChunkBuffer? Upload(ReadOnlySpan<World.MeshVertex> vertices, ReadOnlySpan<uint> lights, int quads)
    {
        if (quads <= 0)
        {
            return null;
        }

        var handle = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, handle);
        _gl.BufferData(BufferTargetARB.CopyWriteBuffer, vertices[..(quads * 4)], BufferUsageARB.StaticDraw);
        uint lightHandle = 0;
        if (lights.Length >= quads * 4)
        {
            lightHandle = _gl.GenBuffer();
            _gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, lightHandle);
            _gl.BufferData(BufferTargetARB.CopyWriteBuffer, lights[..(quads * 4)], BufferUsageARB.StaticDraw);
        }

        _gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, 0);
        return new GlChunkBuffer(_gl, handle, quads, lightHandle);
    }

    /// <summary>Uploads a far-view tile's mesh (B17c): the vertices (<c>VertexPositionColorTexture</c>, 24 bytes each) and the indices (16-bit, or 32-bit when <paramref name="indices16"/> is <see langword="null"/>) into buffers of the pass's own. The arrays may be longer than the counts (the mesher's pooled arrays). Binds the copy-write target only.</summary>
    /// <param name="vertices">The vertices' array.</param>
    /// <param name="vertexCount">How many of them are the tile's.</param>
    /// <param name="indices16">The 16-bit indices' array, or <see langword="null"/>.</param>
    /// <param name="indices32">The 32-bit indices' array when there are no 16-bit ones.</param>
    /// <param name="indexCount">How many indices the tile has.</param>
    public GlFarBuffers UploadFar(VertexPositionColorTexture[] vertices, int vertexCount, ushort[]? indices16, int[]? indices32, int indexCount)
    {
        var vertexHandle = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, vertexHandle);
        _gl.BufferData(BufferTargetARB.CopyWriteBuffer, new ReadOnlySpan<VertexPositionColorTexture>(vertices, 0, vertexCount), BufferUsageARB.StaticDraw);
        var indexHandle = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, indexHandle);
        if (indices16 is not null)
        {
            _gl.BufferData(BufferTargetARB.CopyWriteBuffer, new ReadOnlySpan<ushort>(indices16, 0, indexCount), BufferUsageARB.StaticDraw);
        }
        else
        {
            _gl.BufferData(BufferTargetARB.CopyWriteBuffer, new ReadOnlySpan<int>(indices32!, 0, indexCount), BufferUsageARB.StaticDraw);
        }

        _gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, 0);
        return new GlFarBuffers(_gl, vertexHandle, indexHandle, indices16 is null);
    }

    /// <summary>Draws a run of a far tile's triangle indices (B17c): <paramref name="indexCount"/> indices from the index <paramref name="firstIndex"/>, with the kind and the texture in force.</summary>
    /// <param name="tile">The tile's buffers.</param>
    /// <param name="firstIndex">The first index of the run.</param>
    /// <param name="indexCount">How many indices.</param>
    public void DrawFar(GlFarBuffers tile, int firstIndex, int indexCount)
    {
        if (indexCount <= 0)
        {
            return;
        }

        BindMesh(ref tile.VertexArray, tile.Vertices, tile.Indices, 0);
        if (_modeSet != 0)
        {
            _gl.Uniform1(_uLightMode, 0);
            _modeSet = 0;
        }

        var size = tile.Wide ? sizeof(int) : sizeof(ushort);
        _gl.DrawElements(GlPrimitive.Triangles, (uint)indexCount, tile.Wide ? DrawElementsType.UnsignedInt : DrawElementsType.UnsignedShort, (void*)(firstIndex * size));
        _drawCalls++;
        _drawnQuads += indexCount / 6;
    }

    /// <summary>Clears the depth buffer (the far view's pass ends with it, so the chunks drawn after it with their own depth range always stand in front of the far land under them): depth writes on, the scissor test is already off in the scope.</summary>
    public void ClearDepth()
    {
        _gl.DepthMask(true);
        _gl.Clear(ClearBufferMask.DepthBufferBit);
    }

    /// <summary>The sign the clip y is multiplied by, and the front face, for a draw to the back buffer (<paramref name="renderTarget"/> false) or to a render target (true): MonoGame's pictures are upside down in a target, and so is the winding.</summary>
    /// <param name="renderTarget">Whether a render target is bound.</param>
    public static (float FlipY, bool FrontIsClockwise) OrientationFor(bool renderTarget) => renderTarget ? (-1f, true) : (1f, false);

    /// <summary>
    /// Opens the frame's scope: saves the context's state (once), sets the program, the device's viewport and depth range, the uniforms of the frame and the opaque kind's states. No MonoGame call may be made until <see cref="End"/>.
    /// </summary>
    /// <param name="view">The camera's view matrix (the world matrix is the identity).</param>
    /// <param name="projection">The camera's projection matrix.</param>
    /// <param name="fogColour">The fog's colour.</param>
    /// <param name="fogStart">Where the fog starts, in blocks of view-space depth.</param>
    /// <param name="fogEnd">Where the fog is complete.</param>
    /// <param name="viewport">The device's viewport (read before the scope).</param>
    /// <param name="backBufferHeight">The back buffer's height in pixels (MonoGame's viewport y is from the top; OpenGL's is from the bottom).</param>
    /// <param name="renderTarget">Whether a render target is bound (the scene under water): the clip y and the front face turn over.</param>
    /// <param name="light">The frame's light (B17c): the sun, the glow, the height fog, the water shader; <see langword="null"/> for the midday's, with none of the extras.</param>
    /// <param name="farLight">Relight the far land using the current sun direction.</param>
    public DrawScope Begin(in Matrix view, in Matrix projection, Vector3 fogColour, float fogStart, float fogEnd, in Viewport viewport, int backBufferHeight, bool renderTarget, GlLightFrame? light = null, bool farLight = true)
    {
        if (_inPass)
        {
            throw new InvalidOperationException("A GL scope is already open.");
        }

        _state.Capture(drawing: true);
        _inPass = true;
        try
        {
            _farLight = farLight;
            SetUpFrame(view, projection, fogColour, fogStart, fogEnd, viewport, backBufferHeight, renderTarget, light);
            return new DrawScope(this);
        }
        catch
        {
            End();
            throw;
        }
    }

    /// <summary>Restores MonoGame's state even if a draw throws.</summary>
    public readonly ref struct DrawScope
    {
        private readonly GlChunkPass _pass;
        internal DrawScope(GlChunkPass pass) => _pass = pass;
        public void Dispose() => _pass.End();
    }

    private bool _farLight;
    private bool? _farTextured;

    private void SetUpFrame(in Matrix view, in Matrix projection, Vector3 fogColour, float fogStart, float fogEnd, in Viewport viewport, int backBufferHeight, bool renderTarget, GlLightFrame? light)
    {
        _drawCalls = 0;
        _drawnQuads = 0;
        _stateChanges = 0;
        _kind = null;
        _fogColour = fogColour;
        _light = light ?? GlLightFrame.Noon(Vector3.Zero);
        var (flipY, clockwise) = OrientationFor(renderTarget);
        _gl.Viewport(viewport.X, renderTarget ? viewport.Y : backBufferHeight - viewport.Y - viewport.Height, (uint)viewport.Width, (uint)viewport.Height);
        _gl.DepthRange(viewport.MinDepth, viewport.MaxDepth);
        _gl.Enable(EnableCap.DepthTest);
        _gl.DepthFunc(DepthFunction.Lequal);
        _gl.ColorMask(true, true, true, true);
        _gl.Disable(EnableCap.StencilTest);
        _gl.Disable(EnableCap.ScissorTest);
        _gl.Disable(EnableCap.PolygonOffsetFill);
        _gl.Disable(EnableCap.PrimitiveRestart); // the quad indices run to 65,535
        if (Info.FixedRestartIndex)
        {
            _gl.Disable((EnableCap)0x8D69);
        }

        _gl.CullFace(TriangleFace.Back);
        _gl.FrontFace(clockwise ? FrontFaceDirection.CW : FrontFaceDirection.Ccw); // MonoGame's CullClockwise: triangles run counter-clockwise seen from outside (clockwise in a render target)
        _gl.BlendEquationSeparate(BlendEquationModeEXT.FuncAdd, BlendEquationModeEXT.FuncAdd);
        _gl.UseProgram(_program.Handle);
        _gl.BindSampler(TextureUnit, 0);
        _gl.Uniform1(_uAtlas, TextureUnit);
        _gl.Uniform1(_uFlipY, flipY);
        SetFrameUniforms();
        var viewProjection = view * projection;
        Span<float> matrix = stackalloc float[16];
        Write(viewProjection, matrix);
        _gl.UniformMatrix4(_uWorldViewProjection, true, matrix); // transposed: the shader dots the position with the matrix's columns
        var scale = fogStart == fogEnd ? 0f : 1f / (fogStart - fogEnd);
        _gl.Uniform4(_uFogVector, view.M13 * scale, view.M23 * scale, view.M33 * scale, fogStart == fogEnd ? 1f : (view.M43 + fogStart) * scale);
        Use(GlPassKind.Opaque);
    }

    // The frame's light: the sun, the glow, the tints and the occlusion table of the mesher (so the CPU light model and the shader share their numbers), the fog by height, the water shader's switch, time and movement.
    private void SetFrameUniforms()
    {
        var l = _light;
        _gl.Uniform3(_uEye, l.Eye.X, l.Eye.Y, l.Eye.Z);
        _gl.Uniform3(_uSunDirection, l.SunDirection.X, l.SunDirection.Y, l.SunDirection.Z);
        _gl.Uniform3(_uSunColour, l.SunColour.X, l.SunColour.Y, l.SunColour.Z);
        _gl.Uniform3(_uDayDirection, l.DayDirection.X, l.DayDirection.Y, l.DayDirection.Z);
        _gl.Uniform3(_uGlowColour, l.GlowColour.X, l.GlowColour.Y, l.GlowColour.Z);
        var (sr, sg, sb) = World.ChunkMesher.ShadeTint;
        _gl.Uniform3(_uShadeTint, sr, sg, sb);
        var (ur, ug, ub) = World.ChunkMesher.SunTint;
        _gl.Uniform3(_uSunTint, ur, ug, ub);
        var (br, bg, bb) = World.ChunkMesher.BottomTint;
        _gl.Uniform3(_uBottomTint, br, bg, bb);
        _gl.Uniform1(_uSunHeight, World.ChunkMesher.SunDirection.Y);
        _gl.Uniform1(_uAoKeep, AoKeep);
        _gl.Uniform4(_uHeightFog, l.HeightFogDensity, l.HeightFogBase, l.HeightFogScale, 0f);
        _gl.Uniform1(_uWaterShader, l.WaterShader ? 1 : 0);
        _gl.Uniform1(_uTime, l.Time);
        _gl.Uniform1(_uWaveAmount, l.WaveAmount);
        _gl.Uniform4(_uPlayerLight, l.PlayerLightPosition.X, l.PlayerLightPosition.Y, l.PlayerLightPosition.Z, l.PlayerLightRadius);
        _gl.Uniform3(_uPlayerLightColour, l.PlayerLightColour.X, l.PlayerLightColour.Y, l.PlayerLightColour.Z);
    }

    /// <summary>Sets the context's state for a kind of draw (a no-op when the kind is the one in force). The water's frame is chosen with <see cref="SetWaterFrame"/>, the far view's texture with <see cref="SetFarTexture"/>.</summary>
    /// <param name="kind">The kind.</param>
    public void Use(GlPassKind kind)
    {
        if (_kind == kind)
        {
            return;
        }

        if (_kind is GlPassKind.FarLand or GlPassKind.FarLit)
        {
            _gl.BindSampler(TextureUnit, 0);
        }

        _farTextured = null;
        _kind = kind;
        _stateChanges++;
        var far = kind is GlPassKind.FarLand or GlPassKind.FarLit or GlPassKind.FarWater;
        _modeWanted = kind is GlPassKind.Opaque or GlPassKind.Cutout or GlPassKind.Water ? 1 : 0; // the chunks' meshes carry their light as data; the far view's and the glow's colours are baked (a mesh with no light words is drawn baked too: see Draw)
        _modeSet = -1;
        _gl.Uniform1(_uWater, kind == GlPassKind.Water ? 1 : 0);
        _gl.Uniform1(_uRelight, kind == GlPassKind.FarLand && _farLight ? 1 : 0);
        switch (kind)
        {
            case GlPassKind.Opaque or GlPassKind.Cutout:
                _gl.DepthMask(true);
                _gl.Disable(EnableCap.Blend);
                SetCull(kind == GlPassKind.Opaque);
                _gl.Uniform1(_uAlphaReference, AlphaReference);
                _gl.Uniform3(_uFogColour, _fogColour.X, _fogColour.Y, _fogColour.Z);
                _gl.BindTexture(TextureTarget.Texture2D, _atlas);
                break;
            case GlPassKind.FarLand or GlPassKind.FarLit:
                _gl.DepthMask(true);
                _gl.Disable(EnableCap.Blend);
                SetCull(true);
                _gl.Uniform1(_uAlphaReference, AlphaReference);
                _gl.Uniform3(_uFogColour, _fogColour.X, _fogColour.Y, _fogColour.Z);
                break;
            default:
                _gl.DepthMask(false);
                _gl.Enable(EnableCap.Blend);
                _gl.BlendFuncSeparate(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha, BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha); // MonoGame's NonPremultiplied
                SetCull(true);
                _gl.Uniform1(_uAlphaReference, -1f); // water has no alpha test
                _gl.Uniform3(_uFogColour, _fogColour.X, _fogColour.Y, _fogColour.Z);
                if (far)
                {
                    _gl.BindTexture(TextureTarget.Texture2D, _noise);
                }

                break;
        }
    }

    /// <summary>Binds the far view's texture for the far draws that follow (call after <see cref="Use"/> with a far kind): the block atlas, sampled as the far view's sampler does (to the level where a texel is a whole cell), or the noise of the flat-coloured tiles.</summary>
    /// <param name="textured">Whether the tile draws every face with its block's own atlas texture.</param>
    public void SetFarTexture(bool textured)
    {
        if (_farTextured != textured && _kind is GlPassKind.FarLand or GlPassKind.FarLit)
        {
            _farTextured = textured;
            _gl.BindTexture(TextureTarget.Texture2D, textured ? _atlas : _noise);
            _gl.BindSampler(TextureUnit, textured ? _farSampler : 0);
        }
    }

    /// <summary>Binds one frame of the water's art for the water draws that follow (call after <see cref="Use"/> with <see cref="GlPassKind.Water"/>).</summary>
    /// <param name="frame">The frame, 0 to the number of frames given at the start.</param>
    public void SetWaterFrame(int frame) => _gl.BindTexture(TextureTarget.Texture2D, _waterFrames[Math.Clamp(frame, 0, _waterFrames.Length - 1)]);

    private void SetCull(bool on)
    {
        if (on)
        {
            _gl.Enable(EnableCap.CullFace);
        }
        else
        {
            _gl.Disable(EnableCap.CullFace);
        }
    }

    /// <summary>Sets the tint for baked colours, including far terrain and self-lit pieces.</summary>
    public void SetDiffuse(Vector3 tint) => _gl.Uniform3(_uDiffuse, tint.X, tint.Y, tint.Z);

    /// <summary>Draws one buffer's quads, all of them or a range of them (the grass layer draws a quadrant at a time).</summary>
    /// <param name="buffer">The chunk part's buffer.</param>
    /// <param name="firstQuad">The first quad to draw.</param>
    /// <param name="quads">How many quads, or -1 for the rest.</param>
    public void Draw(GlChunkBuffer buffer, int firstQuad = 0, int quads = -1)
    {
        var count = quads < 0 ? buffer.Quads - firstQuad : quads;
        if (count <= 0)
        {
            return;
        }

        var mode = _modeWanted == 1 && buffer.LightHandle != 0 ? 1 : 0;
        if (mode != _modeSet)
        {
            _gl.Uniform1(_uLightMode, mode);
            _modeSet = mode;
        }

        BindMesh(ref buffer.VertexArray, buffer.Handle, _indexBuffer, buffer.LightHandle);
        _gl.DrawElementsBaseVertex(GlPrimitive.Triangles, (uint)(count * 6), DrawElementsType.UnsignedShort, (void*)0, firstQuad * 4); // offset 0 into the bound index buffer (this vertex array's)
        _drawCalls++;
        _drawnQuads += count;
    }

    // Configure a VAO on first draw, inside the saved scope. Uploads outside the
    // scope only touch COPY_WRITE_BUFFER, so they need no per-mesh state queries.
    private void BindMesh(ref uint vertexArray, uint vertices, uint indices, uint lights)
    {
        if (vertexArray != 0)
        {
            _gl.BindVertexArray(vertexArray);
            return;
        }

        _state.BeforeArrayBufferChange();
        vertexArray = _gl.GenVertexArray();
        _gl.BindVertexArray(vertexArray);
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, indices);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, vertices);
        _gl.EnableVertexAttribArray(0);
        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, VertexSize, 0);
        _gl.EnableVertexAttribArray(1);
        _gl.VertexAttribPointer(1, 4, VertexAttribPointerType.UnsignedByte, true, VertexSize, 12);
        _gl.EnableVertexAttribArray(2);
        _gl.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, VertexSize, 16);
        if (lights != 0)
        {
            _gl.BindBuffer(BufferTargetARB.ArrayBuffer, lights);
            _gl.EnableVertexAttribArray(3);
            _gl.VertexAttribIPointer(3, 4, VertexAttribIType.UnsignedByte, World.LightData.SizeInBytes, 0);
        }
    }

    private void End()
    {
        _inPass = false;
        _state.Restore();
        LastPass = (_drawCalls, _drawnQuads, _stateChanges);
    }

    private static void Write(in Matrix m, Span<float> target)
    {
        target[0] = m.M11; target[1] = m.M12; target[2] = m.M13; target[3] = m.M14;
        target[4] = m.M21; target[5] = m.M22; target[6] = m.M23; target[7] = m.M24;
        target[8] = m.M31; target[9] = m.M32; target[10] = m.M33; target[11] = m.M34;
        target[12] = m.M41; target[13] = m.M42; target[14] = m.M43; target[15] = m.M44;
    }
}
