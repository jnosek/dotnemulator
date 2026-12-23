namespace Dotnemulator.Platforms.Commodore64.Frontend.GuiMode;

using Dotnemulator.Frontend.Gui.Host;
using Dotnemulator.Platforms.Commodore64.Frontend.GuiMode.Panels;

/// <summary>
/// GUI mode: an SDL3 window with ImGui debugger panels, on <c>Dotnemulator.Frontend.Gui</c>.
/// </summary>
/// <remarks>
/// Scaffold only: it opens the window and shows placeholder panels. It does not run the emulator yet, because the
/// machine contract (<c>Abstraction/Machine/</c>, ARCHITECTURE.md §7.2) it will use does not exist yet.
/// </remarks>
internal static class GuiRunner
{
    public static void Run(FrontendOptions options)
    {
        new FrontendHost(options)
            .AddPanel(new MachinePanel())
            .AddPanel(new ArchitecturePanel())
            .Run();
    }
}
