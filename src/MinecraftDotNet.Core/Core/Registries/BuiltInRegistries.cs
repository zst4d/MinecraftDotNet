using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Component;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Built-in registries. Partial port of the Java 26.3
/// <c>net.minecraft.core.registries.BuiltInRegistries</c>.
/// </summary>
/// <remarks>
/// Only the data component type registry exists so far. Its bootstrap has no
/// built-in component types until <c>DataComponents</c> is ported, so the
/// frozen registry is empty; custom component types can still be registered
/// in tests with a separate <see cref="MappedRegistry{T}"/> and passed to the
/// parameterized component map codecs.
/// </remarks>
public static class BuiltInRegistries
{
    public static readonly Registry<DataComponentType> DataComponentType =
        CreateFrozenRegistry(Registries.DataComponentType);

    private static Registry<T> CreateFrozenRegistry<T>(ResourceKey<Registry<T>> key)
        where T : class =>
        new MappedRegistry<T>(key, Lifecycle.Stable).Freeze();
}
