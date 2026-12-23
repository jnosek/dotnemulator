namespace Dotnemulator.Platforms.Commodore64;

using System.Diagnostics;
using Dotnemulator.Abstraction.Hardware;
using Dotnemulator.Platforms.Commodore64.Architecture;
using Dotnemulator.Platforms.Commodore64.Display;

public class Emulator
{
    internal Bus AddressBus { get; } = new Bus(16);
    internal Bus DataBus { get; } = new Bus(8);

    /// <summary>
    /// The 6510's six I/O port pins, P0-P5.
    /// </summary>
    /// <remarks>
    /// P0-P2 (LORAM, HIRAM, CHAREN) go to the <see cref="MemoryPla"/>; P3-P5 go to the cassette port
    /// (write, sense, motor), which is not modelled yet.
    /// </remarks>
    internal Bus PortBus { get; } = new Bus(MOS6510Cpu.PORT_PIN_COUNT);

    /// <summary>
    /// The 6510 R/W line, signalling whether the current bus cycle is a read or a write.
    /// </summary>
    /// <remarks>
    /// Starts as <see cref="ReadWriteMode.Read"/>, matching the CPU after reset.
    /// </remarks>
    internal ReadWriteWire ReadWrite { get; } = new ReadWriteWire(ReadWriteMode.Read);

    /// <summary>
    /// The shared IRQ line. Devices that can raise an IRQ (VIC-II, CIA 1, cartridges) each register a source on it.
    /// </summary>
    internal OpenCollectorWire InterruptRequest { get; } = new OpenCollectorWire();

    /// <summary>
    /// The shared NMI line. Devices that can raise an NMI (CIA 2, the RESTORE key, cartridges) each register a source on it.
    /// </summary>
    internal OpenCollectorWire NonMaskableInterrupt { get; } = new OpenCollectorWire();

    /// <summary>
    /// Expansion-port GAME line, driven by a cartridge and read by the <see cref="MemoryPla"/>.
    /// </summary>
    /// <remarks><c>false</c> (not asserted) is the no-cartridge state.</remarks>
    internal Wire Game { get; } = new Wire(false);

    /// <summary>
    /// Expansion-port EXROM line, driven by a cartridge and read by the <see cref="MemoryPla"/>.
    /// </summary>
    /// <remarks><c>false</c> (not asserted) is the no-cartridge state.</remarks>
    internal Wire ExRom { get; } = new Wire(false);

    internal MOS6510Cpu Cpu { get; }
    internal MemoryPla Pla { get; }
    internal MemoryMap MemoryMap { get; }
    internal VicII Vic { get; }

    internal IExecutionStrategy ExecutionStrategy { get; set; }

    /// <summary>
    /// Text view of screen RAM at <c>$0400</c>, for front ends without video output.
    /// </summary>
    /// <remarks>Interim public API for front ends until the machine contract exists (ARCHITECTURE.md §7.2).</remarks>
    public TextScreen TextScreen { get; }

    /// <summary>
    /// The CPU's program counter, for status displays.
    /// </summary>
    /// <remarks>
    /// Interim public API for front ends until the machine contract exists (ARCHITECTURE.md §7.2). Read from another
    /// thread while the emulator runs, it can be a value from a moment ago.
    /// </remarks>
    public int ProgramCounter => Cpu.PC.Value;

    /// <summary>
    /// Initializes a new instance of the Emulator class.
    /// <param name="memoryMapFactory">Optional factory function to create a custom MemoryMap. If not provided, a default MemoryMap will be used.</param>
    /// </summary>
    internal Emulator(Func<Emulator, MemoryMap>? memoryMapFactory = null)
    {
        Cpu = new MOS6510Cpu(AddressBus, DataBus, PortBus, ReadWrite, InterruptRequest, NonMaskableInterrupt);
        Pla = new MemoryPla(PortBus, Game, ExRom);
        MemoryMap = memoryMapFactory?.Invoke(this) ?? 
            new MemoryMap(AddressBus, DataBus, ReadWrite, Pla);
        Vic = new VicII(AddressBus, DataBus, ReadWrite, Pla);
        TextScreen = new TextScreen(MemoryMap);

        ExecutionStrategy = new RuntimeExecutionStrategy();
    }

    public void Start()
    {
        //PrintRomHashes();

        ExecutionStrategy.Execute(Cpu);
    }

    public void Stop()
    {
        
    }

    public void Reset()
    {

    }

    [Conditional("DEBUG")]
    private void PrintRomHashes()
    {
        var romHashes = MemoryMap.GetRomHashes();
        Debug.WriteLine($"BASIC ROM SHA256:  {romHashes[0]}");
        Debug.WriteLine($"CHAR ROM SHA256:   {romHashes[1]}");
        Debug.WriteLine($"KERNEL ROM SHA256: {romHashes[2]}");
    }
}