using System.Collections.Concurrent;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Static factories for <see cref="ResourceKey{T}"/>.
/// Partial port of the Java 26.3 <c>net.minecraft.resources.ResourceKey</c> factories.
/// Not ported: the DataFixerUpper codec and Netty stream codec.
/// </summary>
public static class ResourceKey
{
    public static ResourceKey<T> Create<T>(ResourceKey<Registry<T>> registryName, Identifier location)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registryName);
        ArgumentNullException.ThrowIfNull(location);
        return ResourceKey<T>.GetOrCreate(registryName.Identifier, location);
    }

    public static ResourceKey<Registry<T>> CreateRegistryKey<T>(Identifier identifier)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(identifier);
        return ResourceKey<Registry<T>>.GetOrCreate(Registries.RootRegistryName, identifier);
    }
}

/// <summary>
/// A namespaced key for a value in a registry.
/// Partial port of the Java 26.3 <c>net.minecraft.resources.ResourceKey</c>.
/// </summary>
/// <remarks>
/// Keys with the same registry name and identifier are interned and return the
/// same instance, as in Java. Equality is reference identity, as in Java.
/// Java's weak-value cache is replaced by a strong cache. Null arguments throw
/// <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class ResourceKey<T>
    where T : class
{
    private static readonly ConcurrentDictionary<(Identifier Registry, Identifier Identifier), ResourceKey<T>> Values = new();

    private readonly Identifier _registry;
    private readonly Identifier _identifier;

    private ResourceKey(Identifier registry, Identifier identifier)
    {
        _registry = registry;
        _identifier = identifier;
    }

    internal static ResourceKey<T> GetOrCreate(Identifier registry, Identifier identifier) =>
        Values.GetOrAdd((registry, identifier), static key => new ResourceKey<T>(key.Registry, key.Identifier));

    /// <summary>Java <c>identifier()</c>: the value name inside the registry.</summary>
    public Identifier Identifier => _identifier;

    /// <summary>Java <c>registry()</c>: the name of the owning registry.</summary>
    public Identifier Registry => _registry;

    /// <summary>Java <c>registryKey()</c>: the key that names this key's registry.</summary>
    public ResourceKey<Registry<T>> RegistryKey() => ResourceKey.CreateRegistryKey<T>(_registry);

    public override string ToString() => "ResourceKey[" + _registry + " / " + _identifier + "]";
}