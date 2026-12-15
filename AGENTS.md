# Agent instructions

## Project identity and target

- This repository is a **C# port of Minecraft: Java Edition 26.3**.
- Target **.NET 10** and **C# 14**.
- The unobfuscated Minecraft 26.3 Java source is the primary reference for behavior, lifecycle, data formats, and subsystem design.
- This is a real port of the target game's systems—not a Java wrapper, JVM embedding project, or clean-room game inspired by Minecraft.
- Read [README.md](README.md), [architecture.md](architecture.md), and [docs/PORTING.md](docs/PORTING.md) before making substantial changes.

## Non-negotiable technical constraints

- **Use Silk.NET for client-side native API bindings. OpenGL through `Silk.NET.OpenGL` is the initial graphics backend; use `Silk.NET.Windowing` and `Silk.NET.Input` for window and input integration. Do not introduce Vulkan** in the initial implementation.
- Preserve vanilla 26.3 behavior and compatibility wherever intended.
- Keep shared game logic independent of client rendering and platform APIs.
- Do not add large dependencies or new architectural layers without a concrete need.
- Do not commit Minecraft proprietary source, binaries, assets, sounds, credentials, or local game directories.
- Never fabricate test results, compatibility claims, or performance numbers.

## Porting workflow

Before implementing a subsystem:

1. Locate the corresponding implementation in the unobfuscated 26.3 reference source.
2. Trace its important callers, callees, initialization order, data ownership, threading, and serialization behavior.
3. Identify Java-specific semantics that need deliberate translation: integer overflow, numeric conversions, equality/hash behavior, iteration order, floating-point behavior, exceptions, and synchronization.
4. Define the smallest useful C# boundary and add tests for observable behavior.
5. Port the implementation in coherent, reviewable increments.
6. Compare results against vanilla or known fixtures wherever practical.
7. Update [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) with evidence and remaining gaps.

Do not guess at target-version behavior when the 26.3 reference is available. Do not copy proprietary Java implementation text into committed C# files; independently author the translation.

## C# and performance guidelines

- Prefer clear, idiomatic C# over line-for-line Java syntax translation.
- Use nullable reference types correctly; do not silence warnings without explaining why.
- Avoid avoidable allocations in hot paths, but optimize only after profiling or a clear algorithmic justification.
- Consider compact data layouts and value types when semantics and measurements support them.
- Use `Span<T>`, pooling, and `ArrayPool<T>` where ownership and lifetime are explicit.
- Keep `unsafe` code rare, isolated, and documented.
- Do not assume C#/.NET is automatically faster or more memory-efficient than Java/HotSpot.
- Preserve thread ownership and synchronization invariants.
- Keep diagnostics useful; avoid per-frame or per-tick logging in hot paths.

## Project structure and dependencies

- `MinecraftDotNet.Core` must not depend on Client or Server.
- Client and Server may depend on Core, not the reverse.
- Avoid circular references and unnecessary abstractions.
- Put platform-specific code behind narrow boundaries.
- Do not create placeholder projects or broad frameworks without an implementation need.
- Keep names and namespaces consistent with the existing project.

## Build and verification

- Build the solution with `dotnet build MinecraftDotNet.slnx`.
- Run relevant tests with `dotnet test` when test projects exist.
- Add regression tests for bug fixes and behavior ports.
- If a command cannot be run in the available environment, say so explicitly; do not claim it passed.
- Review the final diff for accidental source/assets, generated files, secrets, and unrelated changes.

## Documentation

- Keep architecture decisions in [architecture.md](architecture.md).
- Keep translation methodology in [docs/PORTING.md](docs/PORTING.md).
- Keep verified compatibility status in [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md).
- Keep benchmark methodology and measured results in [docs/PERFORMANCE.md](docs/PERFORMANCE.md).
- Update docs when implementation reality changes; label planned work as planned.

## AI-assisted changes

AI assistance is allowed, but generated code is not trusted by default. Inspect it against the 26.3 reference, build it, test it, and understand its ownership/threading implications. Do not generate huge speculative ports in one step. Work in small subsystem slices with explicit evidence.
