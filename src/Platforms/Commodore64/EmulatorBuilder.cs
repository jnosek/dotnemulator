namespace Dotnemulator.Platforms.Commodore64;

using Dotnemulator.Platforms.Commodore64.Architecture;
using Dotnemulator.Platforms.Commodore64.Diagnostics;

public sealed class EmulatorBuilder
{
    private List<Action<MemoryMap>> _memoryMapConfigurations = new();

    private Func<Emulator, MemoryMap>? _memoryMapFactory = null;

    private IExecutionStrategy? _executionStrategy = null;

    private readonly List<Func<Emulator, IExecutionObserver>> _observerFactories = new();

    public EmulatorBuilder WithRoms()
    {
        _memoryMapConfigurations.Add((map) => {
            var assembly = typeof(Emulator).Assembly;
            using var basicRomStream = assembly.GetManifestResourceStream("Dotnemulator.Platforms.Commodore64.Roms.basic.901226-01.bin") ??
                throw new InvalidOperationException("Failed to load BASIC ROM");
            using var charRomStream = assembly.GetManifestResourceStream("Dotnemulator.Platforms.Commodore64.Roms.char.901225-01.bin") ??
                throw new InvalidOperationException("Failed to load CHAR ROM");
            using var kernelRomStream = assembly.GetManifestResourceStream("Dotnemulator.Platforms.Commodore64.Roms.kernel.901227-03.bin") ??
                    throw new InvalidOperationException("Failed to load KERNEL ROM");

            map.LoadRoms(basicRomStream, charRomStream, kernelRomStream);
        });

        return this;
    }

    internal EmulatorBuilder WithTestKernel(byte[] data)
    {
        _memoryMapConfigurations.Add((map) => map.LoadTestKernel(data));

        return this;
    }

    internal EmulatorBuilder WithRam((int address, int value)[] values)
    {
        _memoryMapConfigurations.Add((map) => map.SetRam(values));
        return this;
    }

    public EmulatorBuilder WithImage(byte[] image)
    {
        _memoryMapConfigurations.Add((map) => map.LoadImage(image));
        return this;
    }

    internal EmulatorBuilder WithMemoryMap(Func<Emulator, MemoryMap> factory)
    {
        _memoryMapFactory = factory;
        return this;
    }

    internal EmulatorBuilder WithExecutionStrategy(IExecutionStrategy executionStrategy)
    {
        _executionStrategy = executionStrategy;
        return this;
    }

    /// <summary>
    /// Attaches an observer, created from the built emulator, to the execution strategy. Observers are called in
    /// the order they are added.
    /// </summary>
    internal EmulatorBuilder WithExecutionObserver(Func<Emulator, IExecutionObserver> factory)
    {
        _observerFactories.Add(factory);
        return this;
    }

    /// <summary>
    /// Logs the KERNAL's boot stages, one line each, while the emulator runs (a <see cref="BootMonitor"/>).
    /// </summary>
    /// <param name="log">Receives one line per boot stage.</param>
    /// <param name="finished">Called once when the boot completes, hands over to a cartridge, or stalls.</param>
    /// <remarks>Interim public API for front ends until the machine contract exists (ARCHITECTURE.md §7.2).</remarks>
    public EmulatorBuilder WithBootLog(Action<string> log, Action? finished = null)
    {
        return WithExecutionObserver(emulator => new BootMonitor(emulator.MemoryMap, log)
        {
            Finished = _ => finished?.Invoke()
        });
    }

    internal EmulatorBuilder WithUnitTestMode(int? startAddress = null)
    {
        _executionStrategy = new DebugExecutionStrategy
        {
            IsStopOnNopEnabled = true,
            StartAddress = startAddress
        };

        return this;
    }

    public Emulator Build()
    {
        var emulator = new Emulator(_memoryMapFactory);

        if(_executionStrategy != null)
            emulator.ExecutionStrategy = _executionStrategy;

        foreach (var configure in _memoryMapConfigurations)
        {
            configure(emulator.MemoryMap);
        }

        foreach(var createObserver in _observerFactories)
            emulator.ExecutionStrategy.Observers.Add(createObserver(emulator));

        return emulator;
    }
}
