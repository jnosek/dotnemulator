# CLAUDE.md

Guidance for Claude Code (and humans) working in this repository.

The design (hardware model, bus cycles, CPU, instructions, execution observers, front end, timing) is documented in [`ARCHITECTURE.md`](ARCHITECTURE.md). Read the relevant section before changing a component, and update it when the design changes. This file holds the layout, commands, rules and recipes.

## Purpose

**Dotnemulator** is a .NET emulator platform for small 8-bit computer systems. The goals are:

- **Shareable platform**: hardware building blocks live in a shared `Abstraction` library so several 8-bit systems can be built on the same foundation.
- **Highly object-oriented model of the hardware**: every significant physical part of the machine is its own object, and components talk the way real chips do, over buses and wires.
- **Accuracy you can check**: per-instruction unit tests plus the Klaus Dormann 6502 functional test ROM confirm CPU behavior.

The first (and so far only) platform is the **Commodore 64** (MOS 6510 CPU).

## Repository layout

```
Dotnemulator.sln
global.json                         # selects Microsoft.Testing.Platform as the dotnet test runner
ARCHITECTURE.md                     # design reference (see above)
src/
  Abstraction/                      # Dotnemulator.Abstraction: shared, platform-agnostic building blocks
    SlimEventSource*.cs, IEventSource.cs # lightweight signal/event plumbing (namespace Dotnemulator.Abstraction)
    Hardware/                       # Register, Bus, Wire, OpenCollectorWire, ReadWriteWire, BitWidth, MemorySegment
    Operations/                     # IInstruction, InstructionSet, IRead/IWrite/IReadWrite
  Abstraction.Test/                 # MSTest unit tests for Abstraction, mirroring its folders (Hardware/, ...)
  Frontend.Gui/                     # Dotnemulator.Frontend.Gui: reusable SDL3 + ImGui + SkiaSharp host library (scaffold; not part of Abstraction)
    Host/                           # FrontendHost (window, ImGui, main loop), IFrontendPanel, FrontendContext, FrontendOptions, Screenshot
    Diagrams/                       # SkiaTexture (Skia drawing into an SDL texture shown by ImGui)
  Platforms/
    Commodore64/                    # Dotnemulator.Platforms.Commodore64 (class library): the C64 core
      Architecture/                 # chips & CPU internals: MOS6510Cpu, StatusRegister, MemoryPla, MemoryMap, VicII, ...
        Instruction/                # one class per 6502/6510 instruction (LDA.cs, JSR.cs, ...)
      Diagnostics/                  # execution observers (BootMonitor, breakpoints, stops, trace, jump loop, step limit), MemoryWatch bus probe
      Display/                      # TextScreen (screen RAM -> text)
      Roms/                         # BASIC, KERNAL, CHAR ROMs (embedded resources)
      Emulator.cs, EmulatorBuilder.cs   # composition root + fluent builder
      IExecutionStrategy.cs, RuntimeExecutionStrategy.cs, DebugExecutionStrategy.cs
      IExecutionObserver.cs, ExecutionObservers.cs  # observer interface + ObserverAction, ordered observer list
    Commodore64.Frontend/           # exe: the C64 front end; Program picks the mode (--console, otherwise GUI)
      GuiMode/                      # GuiRunner + Panels/ (MachinePanel, ArchitecturePanel): window on Dotnemulator.Frontend.Gui (scaffold)
      ConsoleMode/                  # ConsoleRunner + ConsoleScreenRenderer: boot log and text screen, no SDL
    Commodore64.Test/               # MSTest unit tests for C64-specific hardware only; one file per instruction under Instructions/
    Commodore64.FunctionalTest/     # runs the 6502 functional test ROMs end to end (Roms/, FunctionalTestSymbols.g.cs)
tools/
  functional-test-roms/             # build.sh / build.ps1: regenerate the functional test ROMs with upstream's as65
  run-full-with-report.sh / .ps1    # runs the FullWithReport functional test and shows the ROM's output
docs/
  plans/                            # dated implementation plans (YYYY-MM-DD-<topic>.md), with their status
  decisions/                        # dated design decisions and the evidence behind them (e.g. benchmarks)
Test.md                             # how to run the unit and functional tests
```

New platforms go under `src/Platforms/<SystemName>/` with matching `<SystemName>.Test` projects, and should reference `Abstraction`. Their front end is one thin exe, `src/Platforms/<SystemName>.Frontend/`, with a GUI mode on `Dotnemulator.Frontend.Gui` and a console mode that uses no UI packages.

Front-end plan (see `ARCHITECTURE.md` §7): SDL3 and Dear ImGui through the Hexa.NET packages, plus SkiaSharp. Until the machine contract between core and front ends exists (`src/Abstraction/Machine/`), front ends use a small interim public API on `EmulatorBuilder` / `Emulator`, listed in §7.2.

Tests live next to what they test: tests of `Abstraction` types (`Bus`, `Wire`, `Register`, `SlimEventSource`, ...) go in `Abstraction.Test`, and a platform's test project only holds tests of that platform's chips, wiring and behaviour (including platform classes built on Abstraction types, such as `StatusRegister`).

## Build & test

Requires the .NET 10 SDK (`net10.0`). Tests use MSTest 4 on Microsoft.Testing.Platform: `global.json` selects it for `dotnet test`, and each test project sets `OutputType` `Exe` and `EnableMSTestRunner`. Use MTP options (`--output detailed`, `--filter`, `--list-tests`), not VSTest ones such as `--logger`. `Test.md` has the full guide to running the tests (filters, the functional test output, reading a failure dump).

```bash
dotnet build Dotnemulator.sln
```

```bash
dotnet test src/Abstraction.Test
```

```bash
dotnet test src/Platforms/Commodore64.Test
```

```bash
dotnet test src/Platforms/Commodore64.FunctionalTest
```

To see the functional test ROM's own output (progress, and the register/stack dump on a failure):

```bash
dotnet test --project src/Platforms/Commodore64.FunctionalTest --output detailed
```

Boot the real ROMs and show the text screen in the console (`ARCHITECTURE.md` §6.4):

```bash
dotnet run --project src/Platforms/Commodore64.Frontend -- --console
```

Open the GUI window, the default mode (scaffold, `ARCHITECTURE.md` §7.8). Without a display, use SDL's offscreen driver and save a screenshot. `--help` lists the options:

```bash
dotnet run --project src/Platforms/Commodore64.Frontend
SDL_VIDEODRIVER=offscreen SDL_RENDER_DRIVER=software dotnet run --project src/Platforms/Commodore64.Frontend -- --screenshot frame.png
```

### Test conventions

Unit tests build a tiny machine, run it until a `NOP` is reached, and assert on CPU state:

```csharp
var emulator = new EmulatorBuilder()
    .WithUnitTestMode()                       // DebugExecutionStrategy, stop on NOP
    .WithTestKernel([ LDA.BASE_OP_CODE | AccumulatorInstruction.Immediate, 0x02, 0xEA ])
    .WithRam([(0x03, 0x00)])                  // optional RAM preload
    .Build();
emulator.Start();
Assert.AreEqual(0x02, emulator.Cpu.A.Value);
```

- `WithTestKernel` writes the program at `$E000` and points the reset vector there (and the IRQ vector at `$0100`).
- Other builder helpers: `WithRoms()`, `WithImage(byte[])` (full 64 KB image), `WithMemoryMap(...)`, `WithExecutionStrategy(...)`, `WithExecutionObserver(...)`, `WithUnitTestMode(startAddress?)`.
- Internals are exposed to the test assemblies with `<InternalsVisibleTo>` items in `Commodore64.csproj`. Most hardware types are `internal` on purpose; front ends never get `InternalsVisibleTo`.

`KernalBoot_Test` boots the real ROMs (`WithRoms()`) to the KERNAL keyboard wait loop (`$E5CD`) and checks the banner and `READY.` through `TextScreen`, plus the order of the boot stages through `BootMonitor.StagesReached`. It sets `MaxSteps` so a hang fails quickly; the boot takes about 600,000 steps.

The functional tests load a full 64 KB 6502 test image and run from `$0400`:

- `Full` runs `6502_functional_test.bin` (`report = 0`, the upstream default) until the success trap. A failure ends in a trap loop, which jump-loop detection turns into a test failure.
- `FullWithReport` runs `6502_functional_test_io.bin` (`report = 1`). The ROM prints through `report.i65`: each character is written to `$F001` (in the KERNAL area, so it lands in RAM) and captured with a `MemoryWatch` (`OnWrite`) by `FunctionalTestConsole`, which writes it to the console. `TestCaseProgress` watches writes to `test_case` (`$0200`) and prints a line for each test case that passes; the test also checks that every test case passed. The test ends at the success wait loop (`rsuc1`) or fails at the error wait loop (`rerr1`) with the ROM's dump in the message.

The ROMs, their listings and `FunctionalTestSymbols.g.cs` (the addresses above) are generated by `tools/functional-test-roms/build.sh` (or `build.ps1`) from a pinned upstream commit and committed; don't edit them by hand. The listings are the place to look up a failing test's code.

## Adding an instruction

Each mnemonic is its own class under `Architecture/Instruction/` (design: `ARCHITECTURE.md` §5).

1. Derive from the matching base: `ImpliedInstruction`, `RelativeInstruction`, `AccumulatorInstruction` (group 1), `XAddressInstruction` / `YAddressInstruction` (groups 2 and 0). Accumulator-mode shifts are separate classes (`ASLA`, ...).
2. For address-mode instructions declare `public const int BASE_OP_CODE`, a `public static readonly int[] AddressModes`, and a **private** `(MOS6510Cpu, int addressMode)` constructor. `AddressInstruction.Build<T>(cpu)` creates one instance per mode; `OpCode = BASE_OP_CODE | addressMode`.
3. Register it in `MOS6510InstructionSet`.
4. Add `Commodore64.Test/Instructions/<MNEMONIC>_Test.cs`.

## Conventions & guidelines

The reasons behind these rules are in `ARCHITECTURE.md` §1–3.

- **Model hardware, not shortcuts.** Prefer adding a component that talks over a `Bus`/`Wire` to reaching into another component's state.
- **Ownership follows the hardware.** Anything inside one chip (registers, latches, decoders) is created by that chip. Anything that is a trace on the board between chips (buses, R/W, IRQ/NMI, port pins, expansion-port lines, later RESET, clock, BA/AEC) is created by `Emulator` and passed to each chip's constructor. Generic primitives belong in `Abstraction`; platform-specific chips belong in `Platforms/<System>/Architecture`.
- **The initiator strobes, responders drive.** Only the component starting a bus cycle calls `Strobe`; components answering it call `Drive`. Exactly one component answers each address.
- **Never depend on subscriber order.** Subscribers run synchronously in subscription order. If a component needs another's output in the same cycle, that output must be stateless decode logic passed in through the constructor.
- **Stateless decoders may be called directly.** Combinational logic with no clock or stored state (such as `MemoryPla` via `IMemoryBankSelector`) can be an interface called by the component handling a bus cycle. Anything with state or timing (CPU, CIA, VIC-II, SID, ...) communicates over buses and wires.
- **Interrupts go through `OpenCollectorWire`.** Each device that can interrupt calls `RegisterSource()` once and asserts/releases its own source.
- **Mask values to their width.** `Register` and `Bus` mask automatically, so wraparound (SP, PC, zero-page indexing `& 0xFF`, 16-bit address `& 0xFFFF`) must match real silicon.
- **Keep the hot path allocation-free.** Avoid LINQ, boxing or allocations inside `Step()`, bus handlers, instruction `Execute` methods and execution observers. Use `[Conditional("DEBUG")]` / `Debug.Assert` for checks.
- **New chips advance one cycle at a time.** The VIC-II, CIAs and SID tick per clock cycle (clock subscription or `Tick()`), even while the CPU still runs whole instructions and other chips catch up (`ARCHITECTURE.md` §8).
- **Keep the core headless.** `Abstraction` and `Platforms/*` core projects must not reference SDL, ImGui, SkiaSharp or any other UI, graphics or audio library. Front ends use only the core's public API and the output contracts in `ARCHITECTURE.md` §7, never `internal` hardware objects. Mark interim public members added for a front end as such in their XML docs and list them in §7.2.
- **Front-end code runs on the main thread.** SDL window, event and ImGui calls happen on the thread that runs `FrontendHost.Run()`. Upgrade the Hexa.NET packages together.
- **Document hardware quirks** with XML doc comments (`<summary>`, `<remarks>`), as the existing code does (e.g. the 6510 port at `$00/$01`, B-flag behavior).
- File-scoped namespaces follow the folder structure: `Dotnemulator.Abstraction.*`, `Dotnemulator.Frontend.Gui.*`, `Dotnemulator.Platforms.Commodore64.*`. Avoid a namespace segment named `Console` (it hides `System.Console` for everything under its parent namespace); that is why the mode folders are `GuiMode/` and `ConsoleMode/`. Nullable and implicit usings are enabled.

## Current status

See `ARCHITECTURE.md` §9 (Roadmap). In short: the 6510 legal opcode set passes the functional test and the real KERNAL boots to `READY.` on the front end's console-mode text screen. The VIC-II is a raster stub; SID, CIAs, cartridges, `Stop()`/`Reset()`, cycle timing (§8) and video are not implemented. The front end's GUI mode is a scaffold with placeholder panels (§7.8).
