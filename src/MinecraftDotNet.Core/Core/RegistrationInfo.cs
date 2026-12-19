using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core;

/// <summary>
/// Lifecycle and source data for a registry entry. Port of the Java 26.3
/// <c>net.minecraft.core.RegistrationInfo</c>. Java's empty <c>Optional</c>
/// known-pack value is represented by <c>null</c>.
/// </summary>
public sealed record RegistrationInfo(KnownPack? KnownPackInfo, Lifecycle Lifecycle)
{
    public static readonly RegistrationInfo BuiltIn = new(null, Lifecycle.Stable);

    public RegistrationInfo(Lifecycle lifecycle) : this(null, lifecycle)
    {
    }
}
