namespace Dotnemulator.Platforms.Commodore64.Frontend.Console;

/// <summary>
/// The Commodore 64 console front end: boots the real ROMs, logs the boot stages, then shows the 40x25 text
/// screen in the console, redrawn in place.
/// </summary>
/// <remarks>
/// Inside this namespace a bare <c>Console</c> means the namespace, so the console class is written
/// <c>System.Console</c>.
/// </remarks>
internal static class Program
{
    private static void Main()
    {
        ConsoleScreenRenderer? renderer = null;

        // log each boot stage to the console; once the boot ends (or stalls), show the screen below the log
        var emulator = new EmulatorBuilder()
            .WithRoms()
            .WithBootLog(System.Console.WriteLine, () =>
            {
                System.Console.WriteLine();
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

        System.Console.CancelKeyPress += (_, _) => renderer.Dispose();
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
