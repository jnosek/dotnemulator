namespace Dotnemulator.Frontend.Gui.Host;

using Hexa.NET.SDL3;
using SkiaSharp;

/// <summary>
/// Saves what the renderer has drawn so far to a PNG file.
/// </summary>
internal static unsafe class Screenshot
{
    /// <summary>Reads back the current render target (call before <c>SDL_RenderPresent</c>) and writes it as PNG.</summary>
    public static void Save(SDLRendererPtr renderer, string path)
    {
        SDLSurface* captured = SDL.RenderReadPixels(renderer, (SDLRect*)null);
        if (captured is null)
        {
            throw new InvalidOperationException($"SDL_RenderReadPixels failed: {SDL.GetErrorS()}");
        }

        // convert to the byte order Skia's Rgba8888 expects (see SkiaTexture)
        SDLSurface* rgba = SDL.ConvertSurface(captured, SDLPixelFormat.Abgr8888);
        SDL.DestroySurface(captured);
        if (rgba is null)
        {
            throw new InvalidOperationException($"SDL_ConvertSurface failed: {SDL.GetErrorS()}");
        }

        try
        {
            var info = new SKImageInfo(rgba->W, rgba->H, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            using var image = SKImage.FromPixelCopy(info, (nint)rgba->Pixels, rgba->Pitch)
                ?? throw new InvalidOperationException("SKImage.FromPixelCopy failed.");
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            using var file = File.Create(path);
            png.SaveTo(file);
        }
        finally
        {
            SDL.DestroySurface(rgba);
        }
    }
}
