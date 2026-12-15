# Performance methodology

The goal is to determine whether the C# port can reduce CPU time, memory use, allocation pressure, and frame-time variance on constrained hardware. No performance advantage is assumed in advance.

## Comparison rules

- Compare against the same Minecraft 26.3 build and equivalent settings.
- Use the same world, seed, player position, view distance, simulation distance, and workload.
- Keep resolution, graphics settings, resource packs, and background processes consistent.
- Separate client rendering, chunk building, world generation, server ticking, and garbage collection measurements.
- Record CPU model, RAM, GPU, OS, runtime versions, build mode, and test duration.
- Run multiple trials and report distributions (at least median and spread), not a single best run.
- Preserve raw measurements; do not invent or extrapolate benchmark results.

## Metrics

- Process and per-thread CPU utilization/time
- Resident memory and managed heap size
- Allocation rate and GC pause time
- Frame time, including 1% lows
- Chunk generation and mesh-build throughput
- Server tick duration and missed-tick rate
- Disk and network throughput where relevant

## Hardware priority

Low-end CPUs and integrated graphics are important test targets. Optimize for measured bottlenecks rather than assuming that a language or runtime is inherently faster.