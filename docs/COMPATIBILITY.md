# Compatibility status

This file tracks verified compatibility. A planned or compiling subsystem is not automatically compatible.

| Area | Status | Evidence / notes |
|---|---|---|
| Build scaffold | In progress | Initial .NET solution structure |
| Core coordinates | In progress | `Vec3i` and `BlockPos` (`net.minecraft.core.Vec3i`, `BlockPos`) in Core: constructors, constants, offsets/subtract/multiply, relative moves by `Direction` and axis (virtual, so a `BlockPos` returns `BlockPos`), Java-matching equality across the hierarchy, `hashCode`, `compareTo` (Y, Z, X), `toString`/`toShortString`. Long packing: `asLong`/`of`/`getX`/`getY`/`getZ` and the static `offset` overloads (25/14/25-bit layout, sign-extended). `BlockPos.MutableBlockPos`: constructors, `set*`, `move`, `clamp`, `immutable`, and the Java rule that `offset`/`multiply`/`relative` return a new immutable `BlockPos`. `Direction` is ported only as far as this needs: six values, step vectors, axes, opposite pairs, 3D/2D data values. Tests in `Vec3iBlockPosTests` and `BlockPosPackingTests`. Not ported yet: `containing`, `min`/`max`, `getFlatIndex`, `rotate`, `cross`, `atY`, `clampLocationWithin`, distances, iteration helpers, codecs, the `AxisCycle`/`Rotation` overloads of `MutableBlockPos`, most of `Direction`. |
| Core identifiers | In progress | `Identifier` (`net.minecraft.resources.Identifier`, renamed from `ResourceLocation`) and `IdentifierException` in Core: parsing, validation, namespace/path rules, equality, Java-matching `hashCode` and `compareTo` (path first, then namespace), language keys and debug names. Unit tests in `IdentifierTests`. Not ported yet: DFU `CODEC`, Netty `STREAM_CODEC`, Brigadier `read`, `resolveAgainst(Path)`, `withPath(UnaryOperator)`, Commons Lang message escaping. Null arguments throw `ArgumentNullException` instead of Java's `NullPointerException`. |
| NBT | Not started | |
| Registries | Not started | |
| World/chunk storage | Not started | |
| Block states | Not started | |
| Networking | Not started | |
| Server simulation | Not started | |
| Entities | Not started | |
| Client UI/input | In progress | Thin SDL3 window shell only (`feature/client-window-shell`): windowed 854x480, min 320x240, resize/close/focus handling. No input or screens yet. |
| Audio | Not started | |
| OpenGL rendering | Not started | Window can request the OpenGL flag for the later `Silk.NET.OpenGL` context; no GL drawing yet |
| Resource packs | Not started | |
| Existing world loading | Not started | |

Update this table only when there is concrete implementation and test evidence.