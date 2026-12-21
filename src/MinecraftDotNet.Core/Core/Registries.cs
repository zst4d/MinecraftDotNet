using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Component;
using MinecraftDotNet.Resources;
using MinecraftDotNet.World.Level.Block;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Registry names and keys.
/// Partial port of the Java 26.3 <c>net.minecraft.core.registries.Registries</c>.
/// Ported: <see cref="RootRegistryName"/>, <see cref="CustomStat"/>, and the
/// registry directory path helpers. Other constants need element types that
/// are not ported yet.
/// </summary>
public static class Registries
{
    public static readonly Identifier RootRegistryName = Identifier.WithDefaultNamespace("root");

    public static readonly ResourceKey<Registry<Identifier>> CustomStat =
        CreateRegistryKey<Identifier>("custom_stat");

    public static readonly ResourceKey<Registry<DataComponentType>> DataComponentType =
        CreateRegistryKey<DataComponentType>("data_component_type");

    public static readonly ResourceKey<Registry<Block>> Block =
        CreateRegistryKey<Block>("block");

    private static ResourceKey<Registry<T>> CreateRegistryKey<T>(string name)
        where T : class =>
        ResourceKey.CreateRegistryKey<T>(Identifier.WithDefaultNamespace(name));

    /// <summary>Java <c>elementsDirPath(ResourceKey)</c>.</summary>
    public static string ElementsDirPath(IResourceKey registryKey)
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        return registryKey.Identifier.Path;
    }

    /// <summary>Java <c>tagsDirPath(ResourceKey)</c>.</summary>
    public static string TagsDirPath(IResourceKey registryKey)
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        return "tags/" + registryKey.Identifier.Path;
    }

    /// <summary>Java <c>componentsDirPath(ResourceKey)</c>.</summary>
    public static string ComponentsDirPath(IResourceKey registryKey)
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        return "components/" + registryKey.Identifier.Path;
    }
}
