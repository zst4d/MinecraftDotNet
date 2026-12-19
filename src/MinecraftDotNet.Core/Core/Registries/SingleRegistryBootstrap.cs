using MinecraftDotNet.Data.WorldGen;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Registration callback for one registry. Port of the Java 26.3
/// <c>net.minecraft.core.registries.SingleRegistryBootstrap</c> (a functional
/// interface, mapped to a C# delegate).
/// </summary>
public delegate void SingleRegistryBootstrap<T>(BootstrapContext<T> registry)
    where T : class;
