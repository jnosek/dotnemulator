namespace Dotnemulator.Platforms.Commodore64.Frontend;

using Dotnemulator.Frontend.Gui.Host;
using Dotnemulator.Platforms.Commodore64.Frontend.ConsoleMode;
using Dotnemulator.Platforms.Commodore64.Frontend.GuiMode;

/// <summary>
/// The Commodore 64 front end. Starts in GUI mode (an SDL3/ImGui window) unless <c>--console</c> is given.
/// </summary>
/// <remarks>
/// Console mode never touches SDL, so it runs where there is no display.
/// </remarks>
internal static class Program
{
    private const string USAGE = """
        Usage:
          Dotnemulator.Platforms.Commodore64.Frontend [--frames <n>] [--screenshot <file.png>]
          Dotnemulator.Platforms.Commodore64.Frontend --console

        GUI mode (default):
          --frames <n>             close the window after n frames
          --screenshot <file.png>  save the last frame as PNG (closes after 3 frames unless --frames is given)

        Console mode:
          --console                boot the ROMs and show the text screen in this console
        """;

    private static int Main(string[] args)
    {
        if (args.Contains("--help") || args.Contains("-h"))
        {
            Console.WriteLine(USAGE);
            return 0;
        }

        if (args.Contains("--console"))
        {
            if (args.Length > 1)
            {
                return Fail("--console takes no other options.");
            }

            ConsoleRunner.Run();
            return 0;
        }

        FrontendOptions options;
        try
        {
            options = FrontendOptions.FromArgs(args, new FrontendOptions { Title = "Dotnemulator - Commodore 64" });
        }
        catch (ArgumentException ex)
        {
            return Fail(ex.Message);
        }

        GuiRunner.Run(options);
        return 0;
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine();
        Console.Error.WriteLine(USAGE);
        return 2;
    }
}
