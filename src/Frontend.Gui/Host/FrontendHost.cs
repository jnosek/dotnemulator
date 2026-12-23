namespace Dotnemulator.Frontend.Gui.Host;

using Hexa.NET.ImGui;
using Hexa.NET.SDL3;
using ImGuiSdl = Hexa.NET.ImGui.Backends.SDL3;

/// <summary>
/// Owns the SDL3 window and renderer, the ImGui context and the main loop, and draws the registered panels.
/// </summary>
/// <remarks>
/// <para>
/// Create and run it on the process's main thread: SDL's window and event functions must be called there
/// (required on macOS, and the safe choice everywhere). The emulator will run on its own thread
/// (ARCHITECTURE.md §7.4); this scaffold does not start one yet.
/// </para>
/// <para>
/// ImGui uses its official SDL3 platform backend and SDL_Renderer backend from Hexa.NET.ImGui.Backends.SDL3.
/// Those take their own SDL pointer types, so Hexa.NET.SDL3's pointers are cast across; both point at the same
/// native SDL3 library.
/// </para>
/// </remarks>
public sealed unsafe class FrontendHost
{
    private readonly FrontendOptions _options;
    private readonly List<IFrontendPanel> _panels = [];

    /// <summary>Creates a host. Nothing is opened until <see cref="Run"/>.</summary>
    public FrontendHost(FrontendOptions options)
    {
        _options = options;
    }

    /// <summary>Adds a panel. Panels are drawn in the order they were added.</summary>
    public FrontendHost AddPanel(IFrontendPanel panel)
    {
        _panels.Add(panel);
        return this;
    }

    /// <summary>
    /// Opens the window and runs the main loop until the window is closed (or
    /// <see cref="FrontendOptions.ExitAfterFrames"/> frames have been drawn), then releases everything.
    /// </summary>
    public void Run()
    {
        if (!SDL.Init(SDL.SDL_INIT_VIDEO | SDL.SDL_INIT_EVENTS))
        {
            throw new InvalidOperationException($"SDL_Init failed: {SDL.GetErrorS()}");
        }

        SDLWindow* window = null;
        SDLRenderer* renderer = null;
        ImGuiContextPtr imgui = default;
        FrontendContext? context = null;

        try
        {
            window = SDL.CreateWindow(
                _options.Title,
                _options.Width,
                _options.Height,
                (ulong)(SDLWindowFlags.Resizable | SDLWindowFlags.HighPixelDensity));
            if (window is null)
            {
                throw new InvalidOperationException($"SDL_CreateWindow failed: {SDL.GetErrorS()}");
            }

            renderer = SDL.CreateRenderer(window, (byte*)null);
            if (renderer is null)
            {
                throw new InvalidOperationException($"SDL_CreateRenderer failed: {SDL.GetErrorS()}");
            }

            SDL.SetRenderVSync(renderer, 1);

            imgui = ImGui.CreateContext();
            ImGuiSdl.ImGuiImplSDL3.SetCurrentContext(imgui);
            var io = ImGui.GetIO();
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
            io.IniFilename = null; // don't write imgui.ini into the working directory (yet)
            ImGui.StyleColorsDark();

            var backendWindow = (ImGuiSdl.SDLWindow*)window;
            var backendRenderer = (ImGuiSdl.SDLRenderer*)renderer;
            ImGuiSdl.ImGuiImplSDL3.InitForSDLRenderer(backendWindow, backendRenderer);
            ImGuiSdl.ImGuiImplSDL3.SDLRenderer3Init(backendRenderer);

            context = new FrontendContext(renderer);
            foreach (var panel in _panels)
            {
                panel.Initialize(context);
            }

            RunLoop(renderer, backendRenderer);

            foreach (var panel in _panels)
            {
                panel.Shutdown();
            }
        }
        finally
        {
            context?.DisposeTextures();

            if (!imgui.IsNull)
            {
                if (renderer is not null && window is not null)
                {
                    ImGuiSdl.ImGuiImplSDL3.SDLRenderer3Shutdown();
                    ImGuiSdl.ImGuiImplSDL3.Shutdown();
                }

                ImGui.DestroyContext(imgui);
            }

            if (renderer is not null)
            {
                SDL.DestroyRenderer(renderer);
            }

            if (window is not null)
            {
                SDL.DestroyWindow(window);
            }

            SDL.Quit();
        }
    }

    private void RunLoop(SDLRenderer* renderer, ImGuiSdl.SDLRenderer* backendRenderer)
    {
        var frames = 0;
        var running = true;
        SDLEvent e;

        while (running)
        {
            while (SDL.PollEvent(&e))
            {
                ImGuiSdl.ImGuiImplSDL3.ProcessEvent((ImGuiSdl.SDLEvent*)&e);

                var type = (SDLEventType)e.Type;
                if (type is SDLEventType.Quit or SDLEventType.WindowCloseRequested)
                {
                    running = false;
                }
            }

            ImGuiSdl.ImGuiImplSDL3.SDLRenderer3NewFrame();
            ImGuiSdl.ImGuiImplSDL3.NewFrame();
            ImGui.NewFrame();

            foreach (var panel in _panels)
            {
                panel.Draw();
            }

            ImGui.Render();

            var io = ImGui.GetIO();
            SDL.SetRenderScale(renderer, io.DisplayFramebufferScale.X, io.DisplayFramebufferScale.Y);
            SDL.SetRenderDrawColor(renderer, 24, 24, 28, 255);
            SDL.RenderClear(renderer);
            ImGuiSdl.ImGuiImplSDL3.SDLRenderer3RenderDrawData(ImGui.GetDrawData(), backendRenderer);

            frames++;
            var lastFrame = _options.ExitAfterFrames is int limit && frames >= limit;
            if (lastFrame && _options.ScreenshotPath is string path)
            {
                Screenshot.Save(renderer, path);
            }

            SDL.RenderPresent(renderer);

            if (lastFrame)
            {
                running = false;
            }
        }
    }
}
