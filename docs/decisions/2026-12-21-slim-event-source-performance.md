# Decision: keep `SlimEventSource`, and keep its no-op for zero subscribers

Status: decided 2026-12-21. Benchmarked, no code change.

## Questions

1. Is `SlimEventSource` / `SlimEventSource<T>` actually faster than the standard .NET event
   pattern, or could `Bus` and the wires use plain C# events?
2. With no subscribers, `Notify` calls a shared no-op delegate. Would storing `null` and
   raising with `_notify?.Invoke()` be faster?

## Method

A throwaway BenchmarkDotNet console project (not kept in the repo) referenced `Abstraction`
and compared, for 0, 1, 2 and 4 subscribers:

- `SlimEventSource` and `SlimEventSource<bool>`, through a small subclass exposing `Notify`;
- a field-like `event Action` / `event Action<bool>`, raised with `Changed?.Invoke(...)`;
- the framework-guidelines pattern `event EventHandler<TEventArgs>` raised with
  `(this, args)`, once allocating a new `EventArgs` per raise and once with cached instances;
- a copy of `SlimEventSource` whose `_notify` is `null` with no subscribers and whose `Notify`
  is `_notify?.Invoke()`.

Each subscriber incremented a counter. Each benchmark raised the event 1,000 times per
invocation (`OperationsPerInvoke = 1000`), so the times below are per raise.

Environment: BenchmarkDotNet 0.15.8, .NET 10 (SDK 10.0.405), Release build, Ubuntu 24.04,
Intel Xeon 2.10 GHz, 4 cores.

To recreate it: a `net10.0` console project with a `BenchmarkDotNet` package reference and a
project reference to `src/Abstraction/Abstraction.csproj`, run with
`dotnet run -c Release -- --filter '*'`.

## Results

### `SlimEventSource` vs. .NET events (ShortRun: 3 iterations, wide error bars)

| Subscribers | Slim | `event Action` | Slim `<bool>` | `event Action<bool>` | `EventHandler<T>`, new args | `EventHandler<T>`, cached args |
|---|---|---|---|---|---|---|
| 0 | 0.48 ns | 0.37 ns | 0.60 ns | 0.39 ns | 0.39 ns | 0.42 ns |
| 1 | 0.75 ns | 0.76 ns | 0.68 ns | 0.78 ns | 6.6 ns, 24 B allocated | 0.93 ns |
| 2 | 3.0 ns | 6.3 ns | 2.2 ns | 7.6 ns | 15.2 ns, 24 B allocated | 9.0 ns |
| 4 | 4.8 ns | 11.7 ns | 4.8 ns | 12.7 ns | 21.3 ns, 24 B allocated | 13.7 ns |

The sub-nanosecond rows are within noise of each other. The 2 and 4 subscriber gaps are well
outside it.

### No-op vs. null check (default job, tight error bars)

| Subscribers | No-op (current) | Null check | Difference |
|---|---|---|---|
| 0 | 0.337 ns | 0.288 ns | null check 15% faster (−0.05 ns) |
| 1 | 0.567 ns | 0.593 ns | null check 5% slower (+0.03 ns) |
| 2 | 1.97 ns | 1.91 ns | within noise |

## Findings

- With 0 or 1 subscribers, `SlimEventSource` and a C# event cost about the same: one direct
  delegate call (or, for the event, a null check).
- With 2 or more subscribers, `SlimEventSource` is about 2–3× faster (2.1–2.4× without an
  argument, 2.6–3.4× with a `bool`). Its loop over a plain `Action[]` beats invoking a
  multicast delegate's invocation list.
- The guidelines `EventHandler<TEventArgs>` pattern is the slowest. A new `EventArgs` per raise
  allocates 24 bytes, which in the emulator's hot loop means garbage collection; even with
  cached args the extra `sender` argument makes it slower than `event Action`.
- A null check saves about 0.05 ns with no subscribers and costs about 0.03 ns with one.

## Decisions

1. **Keep `SlimEventSource`.** `AddressBus` has two subscribers (`MemoryMap`, `VicII`), three
   with a `MemoryWatch`, and is strobed on every bus cycle: the case where the custom class
   is clearly faster. It also keeps `Notify` protected, so only the signal itself can raise it.
2. **Keep the no-op for zero subscribers.** Every signal that notifies often has at least one
   subscriber (`AddressBus`, `PortBus` → `MemoryPla`, `NonMaskableInterrupt` → the CPU), so the
   one-subscriber case runs far more often than the zero case. Signals with no subscribers,
   such as IRQ (which the CPU checks at the start of each `Step()` instead of subscribing),
   notify only on level changes, which are rare. The no-op also keeps `Notify` a single
   unconditional delegate call.

## When to revisit

- A future chip adds a hot signal that usually has no subscribers.
- A new .NET release changes how multicast delegates are invoked.
