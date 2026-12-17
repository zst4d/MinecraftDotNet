# MinecraftDotNet

A C#/.NET 10 port of Minecraft: Java Edition 26.3.

The project uses the **unobfuscated Minecraft 26.3 Java source as its implementation reference**. The goal is to translate the real game systems into C# while preserving vanilla behavior and compatibility—not to build a Java wrapper or a loosely similar clone.

## Project goals

- Port Minecraft 26.3 subsystem by subsystem from its unobfuscated Java implementation.
- Target .NET 10 and C# 14.
- Use **Silk.NET** for the OpenGL client backend and **SDL3 through `SDL3-CS`** for the game window and events, matching Java 26.3's windowing layer. Vulkan is explicitly out of scope for the initial implementation.
- Preserve vanilla world data, resource formats, gameplay behavior, and network compatibility wherever applicable.
- Measure performance against vanilla instead of assuming the C# port is faster.
- Keep the codebase modular so client, integrated server, shared game logic, and tests can evolve together.

## Repository layout

```text
src/
  MinecraftDotNet.Core/    Shared game types and runtime-independent systems
  MinecraftDotNet.Client/  Client application, SDL3 platform integration, and OpenGL renderer
  MinecraftDotNet.Server/  Dedicated/integrated server entry point
  MinecraftDotNet.Rendering.OpenGL/  OpenGL rendering backend (planned; implemented with Silk.NET)
tests/
  MinecraftDotNet.Tests/        Core behavioral and compatibility tests
  MinecraftDotNet.Client.Tests/ Client platform tests
docs/
  PORTING.md               Java-to-C# porting rules and workflow
  COMPATIBILITY.md         Vanilla compatibility targets
  PERFORMANCE.md           Benchmark methodology
```

## Requirements

- .NET 10 SDK
- Git
- A legally obtained Minecraft Java Edition 26.3 installation/source distribution for local reference and testing

Mojang/Microsoft game source, assets, sounds, and other proprietary content are **not included** in this repository. Keep locally obtained reference material outside the repository. This project is independent and is not affiliated with Mojang or Microsoft.

## Build

```bash
dotnet build MinecraftDotNet.slnx
dotnet test MinecraftDotNet.slnx
```

The solution currently contains shared Core primitives, NBT tags/codecs with binary read/write, registry and holder foundations, and a thin SDL3 window shell. Game systems will be ported incrementally; this is not yet a playable client.

## AI-assisted development

AI tools may be used to assist development, but generated changes must be reviewed, tested, and understood before merging. Do not accept unverified generated code or fabricated benchmark results.

## License

MinecraftDotNet is licensed under the [MIT License](LICENSE).

Minecraft is a trademark of Mojang Synergies AB. This project is independent and is not affiliated with or endorsed by Mojang or Microsoft.