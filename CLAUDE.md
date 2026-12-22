# CLAUDE.md

Guidance for Claude Code (and humans) working in this repository.

The design (hardware model, bus cycles, CPU, instructions, planned front end) is documented in [`ARCHITECTURE.md`](ARCHITECTURE.md). Read the relevant section before changing a component, and update it when the design changes. This file holds the layout, commands, rules and recipes.

## Purpose

**Dotnemulator** is a .NET emulator platform for small 8-bit computer systems. The goals are:

- **Shareable platform**: hardware building blocks live in a shared `Abstraction` library so several 8-bit systems can be built on the same foundation.
- **Highly object-oriented model of the hardware**: every significant physical part of the machine is its own object, and components talk the way real chips do, over buses and wires.
- **Accuracy you can check**: per-instruction unit tests plus the Klaus Dormann 6502 functional test ROM confirm CPU behavior.

The first (and so far only) platform is the **Commodore 64** (MOS 6510 CPU).

## Repository layout

```
Dotnemulator.sln
ARCHITECTURE.md                     # design reference (see above)
src/
  Abstraction/                      # Dotnemulator.Abstraction: shared, platform-agnostic building blocks
    SlimEventSource*.cs, IEventSource.cs # lightweight signal/event plumbing (namespace Dotnemulator.Abstraction)
    Hardware/                       # Register, Bus, Wire, OpenCollectorWire, ReadWriteWire, BitWidth, MemorySegment
    Operations/                     # IInstruction, InstructionSet, IRead/IWrite/IReadWrite
  Abstraction.Test/                 # MSTest unit tests for Abstraction, mirroring its folders (Hardware/, ...)
  Platforms/
    Commodore64/                    # Dotnemulator.Platforms.Commodore64 (exe)
      Architecture/                 # chips & CPU internals: MOS6510Cpu, StatusRegister, MemoryPla, MemoryMap, ...
        Instruction/                # one class per 6502/6510 instruction (LDA.cs, JSR.cs, ...)
      Roms/                         # BASIC, KERNAL, CHAR ROMs (embedded resources)
      Emulator.cs, EmulatorBuilder.cs   # composition root + fluent builder
      IExecutionStrategy.cs, RuntimeExecutionStrategy.cs, DebugExecutionStrategy.cs
    Commodore64.Test/               # MSTest unit tests for C64-specific hardware only; one file per instruction under Instructions/
    Commodore64.FunctionalTest/     # runs 6502_functional_test.bin end to end
```

New platforms go under `src/Platforms/<SystemName>/` with matching `<SystemName>.Test` projects, and should reference `Abstraction`.

Planned front end (see `ARCHITECTURE.md` §7): SDL3 and Dear ImGui through the Hexa.NET packages, plus SkiaSharp. Platform cores become class libraries; `src/Frontend/` is a reusable `Dotnemulator.Frontend` library, each platform gets a thin `src/Platforms/<SystemName>.Frontend/` exe, and the machine contract between them goes in `src/Abstraction/Machine/`.

Tests live next to what they test: tests of `Abstraction` types (`Bus`, `Wire`, `Register`, `SlimEventSource`, ...) go in `Abstraction.Test`, and a platform's test project only holds tests of that platform's chips, wiring and behaviour (including platform classes built on Abstraction types, such as `StatusRegister`).

## Build & test

Requires the .NET 10 SDK (`net10.0`). Tests use MSTest 4.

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

```bash
dotnet run --project src/Platforms/Commodore64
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
- Other builder helpers: `WithRoms()`, `WithImage(byte[])` (full 64 KB image), `WithMemoryMap(...)`, `WithExecutionStrategy(...)`, `WithUnitTestMode(startAddress?)`.
- The functional test loads the full 6502 test image and runs from `$0400` to the success address.
- Internals are exposed to the test assemblies with `InternalsVisibleTo` in `Program.cs`. Most hardware types are `internal` on purpose.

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
- **The initiator strobes, responders drive.** Only the component starting a bus cycle calls `Strobe`; components answering it call `Drive`.
- **Never depend on subscriber order.** Subscribers run synchronously in subscription order. If a component needs another's output in the same cycle, that output must be stateless decode logic passed in through the constructor.
- **Stateless decoders may be called directly.** Combinational logic with no clock or stored state (such as `MemoryPla` via `IMemoryBankSelector`) can be an interface called by the component handling a bus cycle. Anything with state or timing (CPU, CIA, VIC-II, SID, ...) communicates over buses and wires.
- **Interrupts go through `OpenCollectorWire`.** Each device that can interrupt calls `RegisterSource()` once and asserts/releases its own source.
- **Mask values to their width.** `Register` and `Bus` mask automatically, so wraparound (SP, PC, zero-page indexing `& 0xFF`, 16-bit address `& 0xFFFF`) must match real silicon.
- **Keep the hot path allocation-free.** Avoid LINQ, boxing or allocations inside `Step()`, bus handlers and instruction `Execute` methods. Use `[Conditional("DEBUG")]` / `Debug.Assert` for checks.
- **New chips advance one cycle at a time.** The VIC-II, CIAs and SID tick per clock cycle (clock subscription or `Tick()`), even while the CPU still runs whole instructions and other chips catch up (`ARCHITECTURE.md` §8).
- **Keep the core headless.** `Abstraction` and `Platforms/*` core projects must not reference SDL, ImGui, SkiaSharp or any other UI, graphics or audio library. Front ends use the output contracts in `ARCHITECTURE.md` §7.
- **Document hardware quirks** with XML doc comments (`<summary>`, `<remarks>`), as the existing code does (e.g. the 6510 port at `$00/$01`, B-flag behavior).
- File-scoped namespaces follow the folder structure: `Dotnemulator.Abstraction.*`, `Dotnemulator.Platforms.Commodore64.*`. Nullable and implicit usings are enabled.

## Current status

See `ARCHITECTURE.md` §9 (Roadmap). In short: the 6510 legal opcode set passes the functional test; VIC-II, SID, CIAs, cartridges, `Stop()`/`Reset()`, cycle timing (§8) and the front end (§7) are not implemented yet.
