# Contributing

Thanks for your interest in contributing to MinecraftDotNet!

MinecraftDotNet is an ambitious C#/.NET 10 port of Minecraft: Java Edition 26.3. Contributions should help move the project toward faithful vanilla behavior while keeping the implementation maintainable and measurable.

## Before you start

- Read [README.md](README.md) for the project scope and current setup.
- Read [architecture.md](architecture.md) before making architectural changes.
- Read [docs/PORTING.md](docs/PORTING.md) for the Java-to-C# porting approach.
- Check [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) to understand what is implemented and what is still missing.
- For performance work, read [docs/PERFORMANCE.md](docs/PERFORMANCE.md).

If you are planning a substantial change, open an issue or discussion first so we can agree on the scope and avoid duplicated work.

## Development setup

You will need the .NET 10 SDK.

Build the solution:

```sh
dotnet build MinecraftDotNet.slnx
```

Run the test projects:

```sh
dotnet test MinecraftDotNet.slnx
```

Do not claim a build or test passed unless you actually ran it. If your environment prevents you from running a check, mention that in the pull request.

## Contribution workflow

1. Open or find an issue describing the bug, feature, or subsystem you want to work on.
2. Fork the repository and create a focused branch from `main`.
3. Make a small, coherent change. Avoid mixing unrelated refactors with behavior changes.
4. Add or update tests for observable behavior.
5. Build the solution and run the relevant tests.
6. Update documentation and the compatibility matrix when implementation status changes.
7. Open a pull request against `main`, explaining the motivation, implementation, verification, and any known limitations.

## Porting and implementation rules

- Use the unobfuscated Minecraft Java Edition 26.3 source as the behavioral reference.
- Trace relevant callers, initialization order, data formats, threading, and ownership before porting a subsystem.
- Translate behavior into idiomatic C#; do not mechanically translate Java syntax.
- Be deliberate about Java/C# differences such as integer overflow, numeric conversions, equality and hashing, iteration order, floating-point behavior, exceptions, and synchronization.
- Preserve vanilla behavior unless a documented project decision says otherwise.
- Keep Core independent from Client and Server. Client and Server may depend on Core.
- Keep dependencies lightweight and introduce abstractions only when they solve a demonstrated problem.
- Do not commit Minecraft proprietary source, game binaries, assets, sounds, credentials, or local game directories.
- **OpenGL is the initial rendering backend. Do not add Vulkan.**
- The game window uses **SDL3 through `SDL3-CS`** (matching Java 26.3); do not reintroduce `Silk.NET.Windowing`.

## Performance contributions

Performance claims must be backed by reproducible measurements. Include the hardware, operating system, runtime version, test scenario, baseline, and modified result where practical.

Avoid speculative micro-optimizations. Profile first, identify the bottleneck, and report trade-offs such as allocations, garbage collection, memory use, frame-time variance, and CPU time—not just average FPS.

## Pull request expectations

A good pull request should include:

- A clear description of the problem and intended behavior.
- Links to related issues or design discussions.
- A concise explanation of the implementation.
- Tests added or updated, plus the exact checks you ran.
- Benchmark methodology and raw results for performance changes.
- Documentation or compatibility-matrix updates where relevant.
- Known gaps, risks, or follow-up work.

Keep pull requests focused and reasonably sized so they can be reviewed carefully.

## AI-assisted contributions

AI tools may be used, but contributors are responsible for every line they submit. Review generated code against the 26.3 reference, understand its behavior and ownership/threading implications, and run the appropriate checks. Do not submit large speculative code dumps or unverified claims.

## Code of conduct

Be respectful, constructive, and welcoming. Critique code and ideas rather than people. Harassment, discrimination, personal attacks, and deliberately disruptive behavior are not acceptable.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
