namespace Dotnemulator.Frontend.Gui.Host;

/// <summary>
/// Something the host draws every frame, usually one ImGui window.
/// </summary>
/// <remarks>
/// All members are called on the UI (main) thread. Panels read emulator state from snapshots,
/// never from live hardware objects (ARCHITECTURE.md §7.5).
/// </remarks>
public interface IFrontendPanel
{
    /// <summary>Called once, after SDL and ImGui are ready and before the first frame.</summary>
    void Initialize(FrontendContext context) { }

    /// <summary>Called once per frame, between <c>ImGui.NewFrame()</c> and <c>ImGui.Render()</c>.</summary>
    void Draw();

    /// <summary>Called once when the host closes, while SDL and ImGui still exist.</summary>
    void Shutdown() { }
}
