# Compatibility status

This file tracks verified compatibility. A planned or compiling subsystem is not automatically compatible.

| Area | Status | Evidence / notes |
|---|---|---|
| Build scaffold | In progress | Initial .NET solution structure |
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