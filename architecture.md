# Architecture

## Purpose

MinecraftDotNet is a C#/.NET 10 implementation of Minecraft: Java Edition 26.3. The unobfuscated 26.3 Java source is the primary behavioral and structural reference. The objective is to port the actual game systems while retaining vanilla behavior and compatibility—not to embed a JVM, wrap the Java client, or create a loosely similar voxel game.

This document describes the intended architecture. A planned component is not evidence that it has been implemented.

## Core principles

1. **Reference the exact target version.** Use Minecraft 26.3 source and data as the authority. Do not silently borrow behavior from older releases.
2. **Behavior before optimization.** Establish parity with tests and differential checks, then optimize measured bottlenecks.
3. **Translate idiomatically.** Preserve important boundaries and invariants, but use appropriate .NET types and patterns rather than mechanically reproducing Java runtime machinery.
4. **Keep shared logic independent.** Game rules, serialization, registries, and world data should not depend on the client renderer.
5. **Keep platform APIs at the edges.** OpenGL, windowing, audio devices, filesystem access, and native interop belong behind explicit boundaries.
6. **Measure on real hardware.** CPU, memory, allocation, GC, and frame-time claims require reproducible measurements.
7. **Compatibility is explicit.** World formats, protocol behavior, resource loading, and gameplay semantics must be tested independently.

## High-level solution

```text
MinecraftDotNet.slnx
└── src/
    ├── MinecraftDotNet.Core/
    │   ├── Common primitives and identifiers
    │   ├── Serialization and NBT
    │   ├── Registries and bootstrap
    │   ├── World, chunks, palettes, and block states
    │   ├── Entities, items, and gameplay rules
    │   └── Shared scheduling and tick logic
    │
    ├── MinecraftDotNet.Client/
    │   ├── Client lifecycle
    │   ├── Input and window integration
    │   ├── UI and screens
    │   ├── Resource and asset management
    │   ├── Audio integration
    │   └── Client-side world and entity presentation
    │
    └── MinecraftDotNet.Server/
        ├── Server lifecycle
        ├── Dedicated-server host
        └── Integrated-server host
```

The repository implements only the Core primitives, NBT tags/codecs with binary read/write, registry and holder foundations, and SDL3 window shell shown by the compatibility matrix so far. The tree above is a logical target; split projects further when real dependency boundaries justify it. Avoid creating empty projects or abstractions solely to match this diagram.

## Dependency direction

- Core must not reference Client or Server.
- Client may reference Core and rendering/platform abstractions.
- Server may reference Core and server-specific infrastructure.
- Shared game behavior must not require a graphics context.
- Rendering code must consume world/game data through defined interfaces rather than owning authoritative game state.
- Avoid circular project references. If two systems need each other, identify the shared contract and place it at the narrowest appropriate boundary.

## Runtime lifecycle

The intended lifecycle is:

1. Load configuration and resolve the local Minecraft installation/reference inputs.
2. Initialize logging, diagnostics, and platform services.
3. Bootstrap shared registries and data-driven definitions in vanilla-compatible order.
4. Initialize the selected host: client, dedicated server, or integrated server.
5. Load resources and world state.
6. Run simulation and client presentation using explicit lifecycle ownership.
7. Flush persistent state and dispose resources cleanly on shutdown.

Exact ordering must be checked against the 26.3 source. Do not assume this outline replaces vanilla bootstrap semantics.

## Shared game and world model

Core owns authoritative, renderer-independent game concepts:

- Resource identifiers and registries
- Block and fluid states
- Chunk sections, palettes, heightmaps, and world storage
- Entities, items, inventories, and gameplay rules
- Serialization, NBT, and data conversion
- Tick and scheduling semantics shared by client and server

Preserve vanilla-relevant numeric widths, signedness, ordering, default values, and serialization details. Do not change data representations until compatibility tests exist.

## Client platform and rendering

**Silk.NET is the client-side native API layer for OpenGL**, filling a role similar to LWJGL in the Java edition. Use its .NET bindings for the native APIs the client needs rather than writing custom P/Invoke bindings for those APIs. The window/event layer is the documented SDL3 exception below.

**Decision (2026-12-15): the game window uses SDL3 through `SDL3-CS` (version 3.4.20), not `Silk.NET.Windowing`.** Java 26.3 creates its window with SDL3 (see `com/mojang/blaze3d/platform/Window`), so SDL3 here matches the reference window lifecycle, events, and OpenGL surface creation. The window code lives in `MinecraftDotNet.Client/Platform` (`ClientWindow`, `WindowEventHandler`, `WindowSizeRules`) and must stay free of game rules. Silk.NET Windowing/Input packages were removed from the client project. OpenGL stays on `Silk.NET.OpenGL` for now; attach its context to the SDL window in the rendering slice. Input later goes through SDL events (as Java does) unless a concrete need appears.

The initial graphics backend is **OpenGL through `Silk.NET.OpenGL`**. Vulkan is out of scope for the initial implementation; do not add Vulkan packages or code paths just because Silk.NET provides them.

Port the 26.3 rendering behavior and pipeline in stages, using Silk.NET's OpenGL bindings as the API surface. Keep graphics API calls on the appropriate render thread and isolate GPU resources from shared game state. Chunk meshing and upload should have explicit ownership and synchronization; avoid hidden cross-thread mutation.

Do not introduce a replacement renderer or new rendering architecture merely because it seems more modern. First understand and port the target version's actual pipeline. A future backend abstraction is acceptable only when it solves a concrete need and does not distort the initial OpenGL port.

## Server and networking

The server implementation should share authoritative gameplay logic with the integrated server. Protocol serialization must match vanilla exactly where compatibility is intended, including packet identifiers, field ordering, encoding, bounds, and version-specific behavior.

Keep transport concerns separate from packet/gameplay semantics. Test packet encoders and decoders using known fixtures and, where possible, compare behavior against vanilla.

## Java-to-C# translation guidance

- Map Java classes, records, interfaces, enums, and inheritance to idiomatic C# while preserving observable behavior.
- Use reference types for identity-bearing mutable objects when that matches the source semantics.
- Use structs/value types for small value-like data only when copying, layout, and lifetime semantics are safe and measured.
- Use `Span<T>`, `Memory<T>`, pooling, and `ArrayPool<T>` where they simplify ownership and reduce demonstrated allocation pressure.
- Avoid broad use of `unsafe`; isolate it, document invariants, and benchmark it.
- Be careful translating Java integer overflow, narrowing conversions, floating-point behavior, equality, hashing, and collection iteration order.
- Do not assume Java garbage-collection behavior maps directly to .NET GC behavior.
- Preserve thread-safety and happens-before assumptions; do not casually replace synchronization primitives.
- Keep source references in comments or porting notes where useful, without copying proprietary Java source into this repository.

## Performance strategy

Performance work follows evidence, not language assumptions.

Measure at least:
- CPU time/utilization by thread and subsystem
- Managed allocation rate and GC pause duration
- Working set and managed heap size
- Frame-time distribution and 1% lows
- Chunk generation, meshing, and upload throughput
- Server tick duration and missed ticks

Use equivalent Minecraft 26.3 workloads and settings for vanilla comparisons. Record hardware, OS, runtime, build configuration, test duration, and raw results. Prioritize low-end CPUs and integrated GPUs, but do not sacrifice compatibility based on unverified assumptions.

## Testing and compatibility

Use several layers of tests:

- Unit tests for primitives, codecs, registries, and algorithms
- Golden fixtures for NBT, world data, and network packets
- Differential tests against vanilla 26.3 for deterministic behavior
- Integration tests for startup, world loading, and client/server flows
- Performance benchmarks with reproducible workloads

Track verified status in [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md). Record deviations and unsupported behavior rather than implying full compatibility.

## Source and asset handling

Minecraft source, game binaries, assets, sounds, and other proprietary materials must not be committed unless their redistribution is explicitly authorized. Keep locally obtained reference material outside the repository and ignored by Git. Commit independently authored C# implementation, tests, and documentation. This project is not affiliated with or endorsed by Mojang or Microsoft.
