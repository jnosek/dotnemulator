namespace Dotnemulator.Frontend.Gui.Host;

using Dotnemulator.Frontend.Gui.Diagrams;
using Hexa.NET.SDL3;

/// <summary>
/// What a panel may use from the host, without touching SDL directly.
/// </summary>
public sealed class FrontendContext
{
    private readonly SDLRendererPtr _renderer;
    private readonly List<SkiaTexture> _textures = [];

    internal FrontendContext(SDLRendererPtr renderer)
    {
        _renderer = renderer;
    }

    /// <summary>
    /// Creates a texture that SkiaSharp draws into and ImGui can show. The host destroys it when it closes.
    /// </summary>
    public SkiaTexture CreateSkiaTexture(int width, int height)
    {
        var texture = new SkiaTexture(_renderer, width, height);
        _textures.Add(texture);
        return texture;
    }

    internal void DisposeTextures()
    {
        foreach (var texture in _textures)
        {
            texture.Dispose();
        }

        _textures.Clear();
    }
}
