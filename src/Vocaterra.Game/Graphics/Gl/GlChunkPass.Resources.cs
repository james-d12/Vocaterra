using Silk.NET.OpenGL;
using Vocaterra.Game.Graphics.Blocks;
using Vocaterra.Game.Graphics.Far;
using Vocaterra.Game.Graphics.Water;

namespace Vocaterra.Game.Graphics.Gl;

public sealed unsafe partial class GlChunkPass
{
    private readonly uint[] _waterFrames = new uint[WaterFrames.Count];
    private uint _indexBuffer;
    private uint _atlas;
    private uint _farSampler;
    private uint _noise;
    private bool _disposed;

    /// <summary>Creates the complete terrain pass on the current context. No partial set of textures is published.</summary>
    public static GlChunkPass? TryCreate(byte[] atlasPixels, int maxQuads, Action<string> log, out string error)
    {
        ArgumentNullException.ThrowIfNull(atlasPixels);
        ArgumentNullException.ThrowIfNull(log);
        if (atlasPixels.Length != BlockAtlasLayout.Width * BlockAtlasLayout.Height * 4)
        {
            throw new ArgumentException("Expected the complete RGBA block atlas.", nameof(atlasPixels));
        }

        if (!GlLoader.TryLoad(out var gl, out error) || gl is null)
        {
            return null;
        }

        GlProgram? program = null;
        GlChunkPass? pass = null;
        var ready = false;
        try
        {
            var info = GlInfo.Query(gl);
            foreach (var line in info.LogLines())
            {
                log(line);
            }

            if (!info.CanRunChunkPasses)
            {
                error = $"The context is OpenGL {info.Major}.{info.Minor}.";
                return null;
            }

            program = GlProgram.TryCreate(gl, "chunk", ShaderSources.Load(ShaderSources.ChunkVertex), ShaderSources.Load(ShaderSources.ChunkFragment), out error);
            if (program is null)
            {
                return null;
            }

            pass = new GlChunkPass(gl, program, info);
            pass._state.Capture();
            try
            {
                pass.CreateResources(atlasPixels, maxQuads);
            }
            finally
            {
                pass._state.Restore();
            }

            if (pass.Errors.Count != 0)
            {
                error = $"Creating terrain resources raised GL error {pass.Errors.First}.";
                return null;
            }

            ready = true;
            return pass;
        }
        finally
        {
            if (!ready)
            {
                pass?.DeleteResources();
                program?.Dispose();
                gl.Dispose();
            }
        }
    }

    private void CreateResources(byte[] atlasPixels, int maxQuads)
    {
        var indices = new ushort[maxQuads * 6];
        for (var quad = 0; quad < maxQuads; quad++)
        {
            var v = (ushort)(quad * 4);
            var i = quad * 6;
            indices[i] = v;
            indices[i + 1] = (ushort)(v + 1);
            indices[i + 2] = (ushort)(v + 2);
            indices[i + 3] = v;
            indices[i + 4] = (ushort)(v + 2);
            indices[i + 5] = (ushort)(v + 3);
        }

        _indexBuffer = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _indexBuffer);
        _gl.BufferData<ushort>(BufferTargetARB.ArrayBuffer, indices, BufferUsageARB.StaticDraw);
        _gl.PixelStore(PixelStoreParameter.UnpackAlignment, 4);
        _atlas = _gl.GenTexture();
        BindTexture(_atlas, BlockArt.MipLevelCount - 1, GLEnum.NearestMipmapLinear, GLEnum.Nearest);
        for (var level = 0; level < BlockArt.MipLevelCount; level++)
        {
            var (width, height) = BlockArt.MipSize(level);
            UploadLevel(level, width, height, BlockArt.MipLevel(atlasPixels, level));
        }

        // A separate sampler lets the far pass stop at one texel per cell without
        // duplicating the atlas or changing how nearby chunks sample its mips.
        _farSampler = _gl.GenSampler();
        _gl.SamplerParameter(_farSampler, SamplerParameterI.MinFilter, (int)GLEnum.NearestMipmapLinear);
        _gl.SamplerParameter(_farSampler, SamplerParameterI.MagFilter, (int)GLEnum.Nearest);
        _gl.SamplerParameter(_farSampler, SamplerParameterI.WrapS, (int)GLEnum.ClampToEdge);
        _gl.SamplerParameter(_farSampler, SamplerParameterI.WrapT, (int)GLEnum.ClampToEdge);
        _gl.SamplerParameter(_farSampler, SamplerParameterF.MaxLod, MathF.Log2(BlockAtlasLayout.CellSize));

        _noise = _gl.GenTexture();
        BindTexture(_noise, FarNoise.Levels - 1, GLEnum.LinearMipmapLinear, GLEnum.Nearest, GLEnum.Repeat);
        for (var level = 0; level < FarNoise.Levels; level++)
        {
            var size = FarTileMesher.NoiseSize >> level;
            UploadLevel(level, size, size, FarNoise.Pixels(level));
        }

        for (var frame = 0; frame < _waterFrames.Length; frame++)
        {
            _waterFrames[frame] = _gl.GenTexture();
            BindTexture(_waterFrames[frame], WaterTileLayout.MaxMipLevel, GLEnum.LinearMipmapLinear, GLEnum.Linear);
            var pixels = WaterArt.Frame(frame);
            var width = WaterTileLayout.Width;
            var height = WaterTileLayout.Height;
            UploadLevel(0, width, height, pixels);
            for (var level = 1; level <= WaterTileLayout.MaxMipLevel; level++)
            {
                pixels = WaterArt.HalfSize(pixels, width, height);
                width /= 2;
                height /= 2;
                UploadLevel(level, width, height, pixels);
            }
        }
    }

    private void BindTexture(uint handle, int maxLevel, GLEnum min, GLEnum mag, GLEnum wrap = GLEnum.ClampToEdge)
    {
        _gl.BindTexture(TextureTarget.Texture2D, handle);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMaxLevel, maxLevel);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)min);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)mag);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)wrap);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)wrap);
    }

    private void UploadLevel(int level, int width, int height, byte[] pixels) =>
        _gl.TexImage2D<byte>(TextureTarget.Texture2D, level, InternalFormat.Rgba8, (uint)width, (uint)height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, pixels);

    private void DeleteResources()
    {
        _gl.DeleteSampler(_farSampler);
        _gl.DeleteTexture(_atlas);
        _gl.DeleteTexture(_noise);
        _gl.DeleteTextures(_waterFrames);
        _gl.DeleteBuffer(_indexBuffer);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DeleteResources();
        _program.Dispose();
        _gl.Dispose();
    }
}
