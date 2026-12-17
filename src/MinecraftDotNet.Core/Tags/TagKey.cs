using System.Collections.Concurrent;
using MinecraftDotNet.Core;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Tags;

/// <summary>
/// A namespaced tag identifier inside a registry.
/// Partial port of the Java 26.3 <c>net.minecraft.tags.TagKey</c>.
/// Ported: interned <see cref="Create{T}(ResourceKey{Registry{T}}, Identifier)"/>,
/// <see cref="IsFor{TRegistry}"/>, <see cref="Cast{E}"/>, both codecs and
/// <see cref="ToString"/>.
/// </summary>
public sealed class TagKey<T>
    where T : class
{
    private static readonly ConcurrentDictionary<(ResourceKey<Registry<T>> Registry, Identifier Location), TagKey<T>> Values = new();

    private readonly ResourceKey<Registry<T>> _registry;
    private readonly Identifier _location;

    private TagKey(ResourceKey<Registry<T>> registry, Identifier location)
    {
        _registry = registry;
        _location = location;
    }

    internal static TagKey<T> GetOrCreate(ResourceKey<Registry<T>> registry, Identifier location) =>
        Values.GetOrAdd((registry, location), static key => new TagKey<T>(key.Registry, key.Location));

    /// <summary>Java <c>registry()</c>.</summary>
    public ResourceKey<Registry<T>> Registry => _registry;

    /// <summary>Java <c>location()</c>.</summary>
    public Identifier Location => _location;

    public static TagKey<T> Create(ResourceKey<Registry<T>> registry, Identifier location)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(location);
        return GetOrCreate(registry, location);
    }

    public bool IsFor<TRegistry>(ResourceKey<TRegistry> registry)
        where TRegistry : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        return ReferenceEquals(_registry, registry);
    }

    public TagKey<E>? Cast<E>(ResourceKey<Registry<E>> registry)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        return IsFor(registry) ? TagKey<E>.GetOrCreate(registry, _location) : null;
    }

    public override string ToString() => "TagKey[" + _registry.Identifier + " / " + _location + "]";
}

/// <summary>Static factories for <see cref="TagKey{T}"/>.</summary>
public static class TagKey
{
    /// <summary>Java <c>TagKey.create(registry, location)</c>.</summary>
    public static TagKey<T> Create<T>(ResourceKey<Registry<T>> registry, Identifier location)
        where T : class => TagKey<T>.Create(registry, location);

    /// <summary>Java <c>TagKey.codec(registryName)</c>.</summary>
    public static Codec<TagKey<T>> Codec<T>(ResourceKey<Registry<T>> registryName)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registryName);
        return Identifier.Codec.Xmap(
            name => TagKey<T>.Create(registryName, name),
            tag => tag.Location);
    }

    /// <summary>Java <c>TagKey.hashedCodec(registryName)</c>.</summary>
    public static Codec<TagKey<T>> HashedCodec<T>(ResourceKey<Registry<T>> registryName)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registryName);
        return CodecString.ComapFlatMap(
            name => name.StartsWith('#')
                ? Identifier.Read(name[1..]).Map(id => TagKey<T>.Create(registryName, id))
                : DataResult<TagKey<T>>.Error(() => "Not a tag id"),
            tag => "#" + tag.Location);
    }

    private static Codec<string> CodecString => MinecraftDotNet.Serialization.Codec.String;
}
