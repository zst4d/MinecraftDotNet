# Porting workflow

## Source of truth

Use the unobfuscated Minecraft Java Edition 26.3 source as the behavioral and structural reference. Do not substitute guessed behavior or older-version implementations when the 26.3 implementation is available.

Do not commit Mojang/Microsoft source files, decompiled source archives, game binaries, or proprietary assets. Keep local reference material outside this repository and commit only the independently authored C# implementation and project documentation.

## Translation rules

1. Port one coherent subsystem at a time.
2. Trace callers, callees, data ownership, initialization order, and threading before translating a class.
3. Preserve observable vanilla behavior first; optimize only with tests demonstrating equivalence.
4. Translate Java idioms into appropriate C#/.NET constructs instead of mechanically emulating the JVM.
5. Be deliberate about reference versus value types, allocation lifetime, collection layout, and ownership.
6. Preserve serialization details, protocol field ordering, numeric widths, and edge cases exactly.
7. Add focused tests for each ported behavior and differential tests against vanilla where practical.
8. Record incomplete behavior and known deviations; never claim compatibility without evidence.

## Suggested subsystem order

This is an initial planning order, not a claim that any subsystem is already ported:

1. Shared primitives, identifiers, resource locations, and serialization foundations.
2. NBT and data formats.
3. Registries and bootstrap lifecycle.
4. World storage, chunks, palettes, and block states.
5. Networking and protocol serialization.
6. Server tick loop, entities, and gameplay systems.
7. Client input, UI, audio, and resource loading.
8. OpenGL rendering pipeline and chunk meshing.
9. Integrated server, launcher/runtime integration, and end-to-end compatibility.

## Definition of done for a subsystem

- Public behavior and important invariants are documented.
- C# implementation is reviewed against the 26.3 reference.
- Unit and regression tests pass.
- Serialization/protocol compatibility is checked where applicable.
- Performance measurements include workload, hardware, build configuration, and raw results.
- Known gaps are recorded in `COMPATIBILITY.md`.