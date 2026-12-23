namespace Dotnemulator.Platforms.Commodore64.Frontend.GuiMode.Panels;

using System.Numerics;
using Dotnemulator.Frontend.Gui.Diagrams;
using Dotnemulator.Frontend.Gui.Host;
using Hexa.NET.ImGui;
using SkiaSharp;

/// <summary>
/// Placeholder architecture view: a static SkiaSharp drawing of the C64's main chips and buses, shown in ImGui.
/// </summary>
/// <remarks>
/// It proves the Skia → SDL texture → ImGui path (ARCHITECTURE.md §7.6). Live values will come from state
/// snapshots once the machine contract exists.
/// </remarks>
internal sealed class ArchitecturePanel : IFrontendPanel
{
    private const int WIDTH = 520;
    private const int HEIGHT = 260;

    private SkiaTexture? _texture;

    public void Initialize(FrontendContext context)
    {
        _texture = context.CreateSkiaTexture(WIDTH, HEIGHT);
        _texture.Draw(DrawDiagram);
    }

    public void Draw()
    {
        ImGui.SetNextWindowPos(new Vector2(392, 16), ImGuiCond.FirstUseEver);

        if (ImGui.Begin("Architecture", ImGuiWindowFlags.AlwaysAutoResize))
        {
            _texture?.Image();
        }

        ImGui.End();
    }

    private static void DrawDiagram(SKCanvas canvas)
    {
        canvas.Clear(new SKColor(32, 34, 40));

        using var box = new SKPaint { Color = new SKColor(70, 110, 170), IsAntialias = true };
        using var line = new SKPaint { Color = new SKColor(200, 200, 210), StrokeWidth = 2, IsAntialias = true };
        using var font = new SKFont(SKTypeface.Default, 14);
        using var text = new SKPaint { Color = SKColors.White, IsAntialias = true };

        var cpu = new SKRect(20, 40, 140, 100);
        var pla = new SKRect(20, 170, 140, 230);
        var memoryMap = new SKRect(380, 40, 500, 100);
        var vic = new SKRect(380, 170, 500, 230);
        const float trunk = 340;

        // address/data/R/W: driven by the CPU, answered by MemoryMap and the VIC-II
        canvas.DrawLine(cpu.Right, cpu.MidY, memoryMap.Left, memoryMap.MidY, line);
        canvas.DrawLine(trunk, memoryMap.MidY, trunk, vic.MidY, line);
        canvas.DrawLine(trunk, vic.MidY, vic.Left, vic.MidY, line);

        // the 6510's on-chip I/O port selects the PLA's memory configuration
        canvas.DrawLine(cpu.MidX, cpu.Bottom, pla.MidX, pla.Top, line);

        foreach (var (rect, label) in new[] { (cpu, "6510 CPU"), (memoryMap, "MemoryMap"), (vic, "VIC-II (stub)"), (pla, "PLA") })
        {
            canvas.DrawRoundRect(rect, 6, 6, box);
            canvas.DrawText(label, rect.MidX, rect.MidY + 5, SKTextAlign.Center, font, text);
        }

        canvas.DrawText("Address(16) / Data(8) / R/W", 150, cpu.MidY - 8, SKTextAlign.Left, font, text);
        canvas.DrawText("Port(6)", cpu.MidX + 8, (cpu.Bottom + pla.Top) / 2 + 5, SKTextAlign.Left, font, text);
    }
}
