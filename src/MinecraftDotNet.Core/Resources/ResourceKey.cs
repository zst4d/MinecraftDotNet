using System.Collections.Concurrent;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Static factories for <see cref="ResourceKey{T}"/>.
/// Partial port of the Java 26.3 <c>net.minecraft.resources.ResourceKey</c> factories.
/// Ported: key factories and <see cref="Codec{T}(ResourceKey{Registry{T}})"/>.
/// Not ported: the Netty stream codec.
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

    /// <summary>Java <c>ResourceKey.codec(registryName)</c>.</summary>
    public static Serialization.Codec<ResourceKey<T>> Codec<T>(ResourceKey<Registry<T>> registryName)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registryName);
        return Identifier.Codec.Xmap(
            name => Create(registryName, name),
            key => key.Identifier);
    }
}

/// <summary>
/// Untyped view of a resource key. C# adapter for Java's wildcard
/// <c>ResourceKey&lt;? extends Registry&lt;?&gt;&gt;</c> in registry listings.
/// </summary>
public interface IResourceKey
{
    Identifier Identifier { get; }

    Identifier Registry { get; }
}

/// <summary>
/// A namespaced key for a value in a registry.
/// Partial port of the Java 26.3 <c>net.minecraft.resources.ResourceKey</c>.
/// Ported: interned keys, registry/identifier accessors, <see cref="IsFor{TRegistry}"/>,
/// <see cref="Cast{E}"/> and <see cref="Dependent{E}(ResourceKey{Registry{E}}, string)"/>.
/// </summary>
/// <remarks>
/// Keys with the same registry name and identifier are interned and return the
/// same instance, as in Java. Equality is reference identity, as in Java.
/// Java's weak-value cache is replaced by a strong cache. Null arguments throw
/// <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class ResourceKey<T> : IResourceKey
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

    /// <summary>Java <c>isFor(ResourceKey&lt;? extends Registry&lt;?&gt;&gt;)</c>.</summary>
    public bool IsFor<TRegistry>(ResourceKey<TRegistry> registry)
        where TRegistry : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        return _registry.Equals(registry.Identifier);
    }

    /// <summary>
    /// Java <c>cast(ResourceKey&lt;? extends Registry&lt;E&gt;&gt;)</c>. Returns <c>null</c>
    /// where Java returns an empty <c>Optional</c>. As in Java, the cast result is
    /// the interned key for <typeparamref name="E"/>.
    /// </summary>
    public ResourceKey<E>? Cast<E>(ResourceKey<Registry<E>> registry)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        return IsFor(registry) ? ResourceKey<E>.GetOrCreate(_registry, _identifier) : null;
    }

    /// <summary>Java <c>dependent(registryKey, String suffix)</c>.</summary>
    public ResourceKey<E> Dependent<E>(ResourceKey<Registry<E>> registryKey, string suffix)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        ArgumentNullException.ThrowIfNull(suffix);
        return ResourceKey.Create(registryKey, _identifier.WithSuffix(suffix));
    }

    /// <summary>Java <c>dependent(registryKey, UnaryOperator&lt;String&gt;)</c>.</summary>
    public ResourceKey<E> Dependent<E>(ResourceKey<Registry<E>> registryKey, Func<string, string> decoration)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        ArgumentNullException.ThrowIfNull(decoration);
        return ResourceKey.Create(registryKey, _identifier.WithPath(decoration));
    }

    public override string ToString() => "ResourceKey[" + _registry + " / " + _identifier + "]";
}