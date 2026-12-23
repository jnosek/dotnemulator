namespace Dotnemulator.Frontend.Gui.Diagrams;

using System.Numerics;
using Hexa.NET.ImGui;
using Hexa.NET.SDL3;
using SkiaSharp;

/// <summary>
/// An SDL streaming texture that SkiaSharp draws into (CPU raster) and ImGui shows with <see cref="Image"/>.
/// </summary>
/// <remarks>
/// <para>
/// The pixel formats must describe the same bytes in memory: SDL's <c>ABGR8888</c> is a packed 32-bit format,
/// which on a little-endian machine stores R, G, B, A in that byte order, the same as Skia's <c>Rgba8888</c>.
/// </para>
/// <para>
/// Use only on the UI thread. Redraw only when what it shows has changed (ARCHITECTURE.md §7.6).
/// </para>
/// </remarks>
public sealed unsafe class SkiaTexture : IDisposable
{
    private SDLTexture* _texture;
    private readonly SKImageInfo _info;

    internal SkiaTexture(SDLRendererPtr renderer, int width, int height)
    {
        if (!BitConverter.IsLittleEndian)
        {
            throw new PlatformNotSupportedException("SkiaTexture assumes a little-endian machine.");
        }

        _texture = SDL.CreateTexture(renderer, SDLPixelFormat.Abgr8888, SDLTextureAccess.Streaming, width, height);
        if (_texture is null)
        {
            throw new InvalidOperationException($"SDL_CreateTexture failed: {SDL.GetErrorS()}");
        }

        _info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
    }

    /// <summary>Width in pixels.</summary>
    public int Width => _info.Width;

    /// <summary>Height in pixels.</summary>
    public int Height => _info.Height;

    /// <summary>
    /// Locks the texture, lets <paramref name="draw"/> paint the whole of it on a Skia canvas, and unlocks it.
    /// </summary>
    /// <remarks>The canvas is not cleared first: <paramref name="draw"/> must paint every pixel.</remarks>
    public void Draw(Action<SKCanvas> draw)
    {
        ObjectDisposedException.ThrowIf(_texture is null, this);

        void* pixels;
        int pitch;
        if (!SDL.LockTexture(_texture, (SDLRect*)null, &pixels, &pitch))
        {
            throw new InvalidOperationException($"SDL_LockTexture failed: {SDL.GetErrorS()}");
        }

        try
        {
            using var surface = SKSurface.Create(_info, (nint)pixels, pitch)
                ?? throw new InvalidOperationException("SKSurface.Create failed.");
            draw(surface.Canvas);
            surface.Flush();
        }
        finally
        {
            SDL.UnlockTexture(_texture);
        }
    }

    /// <summary>Shows the texture in the current ImGui window, at its own size unless <paramref name="size"/> is given.</summary>
    public void Image(Vector2? size = null)
    {
        ObjectDisposedException.ThrowIf(_texture is null, this);
        ImGui.Image(new ImTextureRef(null, new ImTextureID(_texture)), size ?? new Vector2(Width, Height));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_texture is not null)
        {
            SDL.DestroyTexture(_texture);
            _texture = null;
        }
    }
}
