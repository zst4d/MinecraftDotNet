using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Component;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Built-in registries. Partial port of the Java 26.3
/// <c>net.minecraft.core.registries.BuiltInRegistries</c>.
/// </summary>
/// <remarks>
/// Only the data component type and block registries exist so far. Their
/// bootstraps have no built-in entries until <c>DataComponents</c> and
/// <c>Blocks</c> are ported, so both frozen registries are empty; custom
/// entries can still be registered in tests with a separate
/// <see cref="MappedRegistry{T}"/> and passed to the parameterized component
/// and block-state codecs.
/// </remarks>
public static class BuiltInRegistries
{
    public static readonly Registry<DataComponentType> DataComponentType =
        CreateFrozenRegistry(Registries.DataComponentType);

    public static readonly Registry<Block> Block =
        CreateFrozenRegistry(Registries.Block);

    private static Registry<T> CreateFrozenRegistry<T>(ResourceKey<Registry<T>> key)
        where T : class =>
        new MappedRegistry<T>(key, Lifecycle.Stable).Freeze();
}
