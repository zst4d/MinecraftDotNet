using System.Collections.Concurrent;
using MinecraftDotNet.Core;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Wraps a registry lookup so tag lookups return construction-time empty named
/// sets and tag listing is unavailable. Port of the Java 26.3
/// <c>net.minecraft.core.registries.EmptyTagLookupWrapper</c>.
/// </summary>
public sealed class EmptyTagLookupWrapper<T> : HolderLookup.RegistryLookupDelegate<T>, IEmptyTagLookupWrapper, IEquatable<EmptyTagLookupWrapper<T>>
    where T : class
{
    private readonly HolderLookup.RegistryLookup<T> _parent;

    public EmptyTagLookupWrapper(HolderLookup.RegistryLookup<T> parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        _parent = parent;
    }

    public HolderLookup.RegistryLookup<T> Parent() => _parent;

    public HolderSet<T>.Named Get(TagKey<T> id) => GetOrThrow(id);

    public HolderSet<T>.Named GetOrThrow(TagKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return HolderSet.EmptyNamed(_parent, id);
    }

    public bool CanSerialize(HolderOwner<T> owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return _parent.CanSerialize(owner);
    }

    public IEnumerable<HolderSet<T>.Named> ListTags() =>
        throw new NotSupportedException("Tags are not available in datagen");

    public bool Equals(EmptyTagLookupWrapper<T>? other) =>
        other is not null && EqualityComparer<HolderLookup.RegistryLookup<T>>.Default.Equals(_parent, other._parent);

    public override bool Equals(object? obj) => Equals(obj as EmptyTagLookupWrapper<T>);

    public override int GetHashCode() => EqualityComparer<HolderLookup.RegistryLookup<T>>.Default.GetHashCode(_parent);

    public override string ToString() => "EmptyTagLookupWrapper[parent=" + _parent + "]";
}

/// <summary>
/// Untyped wrapper used when a lookup is wrapped through a provider listing.
/// It creates the typed wrapper on demand.
/// </summary>
internal sealed class UntypedEmptyTagLookupWrapper : IEmptyTagLookupWrapper
{
    private readonly HolderLookup.IRegistryLookup _parent;
    private readonly ConcurrentDictionary<Type, HolderLookup.IRegistryLookup> _typed = new();

    internal UntypedEmptyTagLookupWrapper(HolderLookup.IRegistryLookup parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        _parent = parent;
    }

    public IResourceKey RegistryKey => _parent.RegistryKey;

    public Lifecycle RegistryLifecycle() => _parent.RegistryLifecycle();

    public HolderLookup.RegistryLookup<T>? Typed<T>()
        where T : class
    {
        if (_parent.Typed<T>() is not { } typed)
        {
            return null;
        }

        return (HolderLookup.RegistryLookup<T>)_typed.GetOrAdd(
            typeof(T),
            _ => new EmptyTagLookupWrapper<T>(typed));
    }

    public override string ToString() => "EmptyTagLookupWrapper[parent=" + _parent + "]";
}

/// <summary>Marker for wrapped registry lookups.</summary>
public interface IEmptyTagLookupWrapper : HolderLookup.IRegistryLookup
{
}

/// <summary>Static factories for <see cref="EmptyTagLookupWrapper{T}"/>.</summary>
public static class EmptyTagLookupWrapper
{
    /// <summary>Java <c>EmptyTagLookupWrapper.wrap(RegistryLookup)</c>.</summary>
    public static HolderLookup.RegistryLookup<T> Wrap<T>(HolderLookup.RegistryLookup<T> registryLookup)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registryLookup);
        return registryLookup is IEmptyTagLookupWrapper
            ? registryLookup
            : new EmptyTagLookupWrapper<T>(registryLookup);
    }

    /// <summary>Untyped wildcard adapter for <see cref="Wrap{T}"/>.</summary>
    public static HolderLookup.IRegistryLookup Wrap(HolderLookup.IRegistryLookup registryLookup)
    {
        ArgumentNullException.ThrowIfNull(registryLookup);
        return registryLookup is IEmptyTagLookupWrapper
            ? registryLookup
            : new UntypedEmptyTagLookupWrapper(registryLookup);
    }

    /// <summary>Java <c>EmptyTagLookupWrapper.wrap(Provider)</c>.</summary>
    public static HolderLookup.Provider Wrap(HolderLookup.Provider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        return HolderLookup.CreateProvider(
            provider.ListRegistries().Select(static lookup => Wrap(lookup)).ToArray());
    }
}
