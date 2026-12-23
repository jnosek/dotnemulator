namespace Dotnemulator.Platforms.Commodore64.Frontend.Gui;

using Dotnemulator.Frontend.Host;
using Dotnemulator.Platforms.Commodore64.Frontend.Gui.Panels;

/// <summary>
/// The Commodore 64 front end: an SDL3 window with ImGui debugger panels.
/// </summary>
/// <remarks>
/// Scaffold only: it opens the window and shows placeholder panels. It does not run the emulator yet, because the
/// machine contract (<c>Abstraction/Machine/</c>, ARCHITECTURE.md §7.2) it will use does not exist yet.
/// Options: <c>--frames &lt;n&gt;</c> closes after n frames, <c>--screenshot &lt;file.png&gt;</c> saves the last frame.
/// </remarks>
internal static class Program
{
    private static int Main(string[] args)
    {
        FrontendOptions options;
        try
        {
            options = FrontendOptions.FromArgs(args, new FrontendOptions { Title = "Dotnemulator - Commodore 64" });
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine("Usage: [--frames <n>] [--screenshot <file.png>]");
            return 2;
        }

        new FrontendHost(options)
            .AddPanel(new MachinePanel())
            .AddPanel(new ArchitecturePanel())
            .Run();

        return 0;
    }
}
