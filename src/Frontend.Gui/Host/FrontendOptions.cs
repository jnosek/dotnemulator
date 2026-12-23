namespace Dotnemulator.Frontend.Gui.Host;

/// <summary>
/// Window and run settings for <see cref="FrontendHost"/>.
/// </summary>
public sealed class FrontendOptions
{
    /// <summary>Window title.</summary>
    public string Title { get; init; } = "Dotnemulator";

    /// <summary>Initial window width in logical (not physical) pixels.</summary>
    public int Width { get; init; } = 1280;

    /// <summary>Initial window height in logical (not physical) pixels.</summary>
    public int Height { get; init; } = 800;

    /// <summary>
    /// When set, the host closes after this many frames. Used for smoke tests and screenshots.
    /// </summary>
    public int? ExitAfterFrames { get; init; }

    /// <summary>
    /// When set, the last frame is saved to this PNG file before the host closes.
    /// Implies <see cref="ExitAfterFrames"/> (default 3 frames, so ImGui has laid out its windows).
    /// </summary>
    public string? ScreenshotPath { get; init; }

    /// <summary>
    /// Applies the shared front-end command-line options to <paramref name="defaults"/>:
    /// <c>--frames &lt;n&gt;</c> and <c>--screenshot &lt;file.png&gt;</c>.
    /// </summary>
    /// <exception cref="ArgumentException">An option is unknown or has a missing or invalid value.</exception>
    public static FrontendOptions FromArgs(string[] args, FrontendOptions defaults)
    {
        int? frames = defaults.ExitAfterFrames;
        string? screenshot = defaults.ScreenshotPath;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--frames":
                    frames = int.TryParse(NextValue(args, ref i), out var n) && n > 0
                        ? n
                        : throw new ArgumentException("--frames needs a positive number.");
                    break;
                case "--screenshot":
                    screenshot = NextValue(args, ref i);
                    break;
                default:
                    throw new ArgumentException($"Unknown option '{args[i]}'.");
            }
        }

        if (screenshot is not null)
        {
            frames ??= 3;
        }

        return new FrontendOptions
        {
            Title = defaults.Title,
            Width = defaults.Width,
            Height = defaults.Height,
            ExitAfterFrames = frames,
            ScreenshotPath = screenshot
        };
    }

    private static string NextValue(string[] args, ref int i)
    {
        if (i + 1 >= args.Length)
        {
            throw new ArgumentException($"{args[i]} needs a value.");
        }

        return args[++i];
    }
}
