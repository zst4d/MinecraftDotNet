# Contributor guidance

- Target Minecraft Java Edition 26.3, .NET 10, and C# 14.
- Use the unobfuscated 26.3 Java source as the implementation reference.
- Keep the initial graphics backend on OpenGL. Do not introduce Vulkan unless the project direction is explicitly changed.
- Preserve vanilla behavior and formats; add tests before claiming compatibility.
- Prefer low-allocation, cache-friendly designs when measurements justify them.
- Do not commit proprietary Minecraft source, binaries, assets, credentials, or local game directories.
- Do not fabricate benchmark results.
- AI-generated code must be reviewed, built, and tested before it is considered complete.