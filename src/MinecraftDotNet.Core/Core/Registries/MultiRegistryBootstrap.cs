using MinecraftDotNet.Core;
using MinecraftDotNet.Data.WorldGen;
using MinecraftDotNet.Resources;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Registration callback for several registries at once. Port of the Java 26.3
/// <c>net.minecraft.core.registries.MultiRegistryBootstrap</c>.
/// </summary>
public interface MultiRegistryBootstrap
{
    RegistrySetBuilder.RegistryKeySet RequestedRegistries();

    void Run(MultiRegistryBootstrap.BootstrapGetter registries);

    /// <summary>Java <c>MultiRegistryBootstrap.BootstrapGetter</c>.</summary>
    public interface BootstrapGetter
    {
        BootstrapContext<T> Get<T>(ResourceKey<Registry<T>> key)
            where T : class;
    }
}
