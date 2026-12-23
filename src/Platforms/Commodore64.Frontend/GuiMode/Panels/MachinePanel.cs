namespace Dotnemulator.Platforms.Commodore64.Frontend.GuiMode.Panels;

using System.Numerics;
using Dotnemulator.Frontend.Gui.Host;
using Hexa.NET.ImGui;

/// <summary>
/// Placeholder machine panel: what is running and what is not wired up yet.
/// </summary>
internal sealed class MachinePanel : IFrontendPanel
{
    private static readonly string CoreVersion =
        typeof(EmulatorBuilder).Assembly.GetName().Version?.ToString() ?? "unknown";

    public void Draw()
    {
        ImGui.SetNextWindowPos(new Vector2(16, 16), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(new Vector2(360, 180), ImGuiCond.FirstUseEver);

        if (ImGui.Begin("Commodore 64"))
        {
            ImGui.TextUnformatted($"Core: Dotnemulator.Platforms.Commodore64 {CoreVersion}");
            ImGui.Separator();
            ImGui.TextUnformatted("Emulator thread:  not started (scaffold)");
            ImGui.TextUnformatted("Video:            no VIC-II output yet");
            ImGui.TextUnformatted("Audio / input:    not implemented");
            ImGui.Separator();
            ImGui.TextUnformatted($"UI: {ImGui.GetIO().Framerate:F0} fps");
        }

        ImGui.End();
    }
}
