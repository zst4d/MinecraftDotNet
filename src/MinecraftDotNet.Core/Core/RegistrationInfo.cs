using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core;

/// <summary>
/// Lifecycle and source data for a registry entry.
/// Partial port of the Java 26.3 <c>net.minecraft.core.RegistrationInfo</c>.
/// The Java <c>knownPackInfo</c> component is not ported yet.
/// </summary>
public sealed record RegistrationInfo(Lifecycle Lifecycle)
{
    public static readonly RegistrationInfo BuiltIn = new(Lifecycle.Stable);
}