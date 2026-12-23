namespace Dotnemulator.Platforms.Commodore64.Frontend.ConsoleMode;

/// <summary>
/// Console mode: boots the real ROMs, logs the boot stages, then shows the 40x25 text screen in the console,
/// redrawn in place (ARCHITECTURE.md §6.4).
/// </summary>
/// <remarks>Uses no UI packages, so it works without a display.</remarks>
internal static class ConsoleRunner
{
    public static void Run()
    {
        ConsoleScreenRenderer? renderer = null;

        // log each boot stage to the console; once the boot ends (or stalls), show the screen below the log
        var emulator = new EmulatorBuilder()
            .WithRoms()
            .WithBootLog(Console.WriteLine, () =>
            {
                Console.WriteLine();
                renderer?.Start();
            })
            .Build();

        // no video yet: show the text screen in the console, redrawn in place
        renderer = new ConsoleScreenRenderer(
            emulator.TextScreen,
            () => $"PC ${emulator.ProgramCounter:X4}  (Ctrl+C to quit)")
        {
            ClearOnStart = false
        };

        Console.CancelKeyPress += (_, _) => renderer.Dispose();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => renderer.Dispose();

        try
        {
            emulator.Start();
        }
        finally
        {
            renderer.Dispose();
        }
    }
}
