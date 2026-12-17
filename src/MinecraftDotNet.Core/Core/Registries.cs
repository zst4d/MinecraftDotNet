using MinecraftDotNet.Resources;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Registry names and keys.
/// Partial port of the Java 26.3 <c>net.minecraft.core.registries.Registries</c>:
/// only <see cref="RootRegistryName"/> so far. The built-in registry key
/// constants are not ported yet.
/// </summary>
public static class Registries
{
    public static readonly Identifier RootRegistryName = Identifier.WithDefaultNamespace("root");
}