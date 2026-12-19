using System.Collections.Concurrent;
using MinecraftDotNet.Core;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Resources;

/// <summary>Static factories and nested contracts for <see cref="RegistryOps{T}"/>.</summary>
public static class RegistryOps
{
    public static RegistryOps<T> Create<T>(DynamicOps<T> parent, HolderLookup.Provider lookupProvider)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(lookupProvider);
        return Create(parent, new HolderLookupAdapter(lookupProvider));
    }

    public static RegistryOps<T> Create<T>(DynamicOps<T> parent, RegistryInfoLookup lookupProvider)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(lookupProvider);
        return new RegistryOps<T>(parent, lookupProvider);
    }

    public static Dynamic<T> InjectRegistryContext<T>(
        Dynamic<T> dynamicValue,
        HolderLookup.Provider lookupProvider)
    {
        ArgumentNullException.ThrowIfNull(dynamicValue);
        ArgumentNullException.ThrowIfNull(lookupProvider);
        return new Dynamic<T>(
            lookupProvider.CreateSerializationContext(dynamicValue.Ops),
            dynamicValue.Value);
    }

    /// <summary>Java <c>RegistryOps.RegistryInfoLookup</c>.</summary>
    public interface RegistryInfoLookup
    {
        HolderGetter<T>? Lookup<T>(ResourceKey<Registry<T>> registryKey)
            where T : class;
    }

    private sealed class HolderLookupAdapter(HolderLookup.Provider lookupProvider)
        : RegistryInfoLookup, IEquatable<HolderLookupAdapter>
    {
        private readonly HolderLookup.Provider _lookupProvider = lookupProvider;
        private readonly ConcurrentDictionary<(Identifier Registry, Type ElementType), Lazy<LookupEntry>> _lookups = new();

        public HolderGetter<E>? Lookup<E>(ResourceKey<Registry<E>> registryKey)
            where E : class
        {
            ArgumentNullException.ThrowIfNull(registryKey);
            Lazy<LookupEntry> entry = _lookups.GetOrAdd(
                (registryKey.Identifier, typeof(E)),
                _ => new Lazy<LookupEntry>(() =>
                    new LookupEntry(_lookupProvider.Lookup(registryKey))));
            return (HolderGetter<E>?)entry.Value.Lookup;
        }

        public bool Equals(HolderLookupAdapter? other) =>
            other is not null
            && EqualityComparer<HolderLookup.Provider>.Default.Equals(_lookupProvider, other._lookupProvider);

        public override bool Equals(object? obj) => Equals(obj as HolderLookupAdapter);

        public override int GetHashCode() =>
            EqualityComparer<HolderLookup.Provider>.Default.GetHashCode(_lookupProvider);
    }

    private sealed class LookupEntry(object? lookup)
    {
        public object? Lookup { get; } = lookup;
    }
}

/// <summary>
/// Dynamic operations with access to registry lookups. Partial port of the Java
/// 26.3 <c>net.minecraft.resources.RegistryOps</c>.
/// Ported: creation from a provider or lookup, getter lookup, parent switching,
/// registry context injection, equality/hash code and provider lookup caching.
/// Not ported: <c>retrieveGetter</c> and <c>retrieveElement</c> (need
/// <c>RecordCodecBuilder</c>).
/// </summary>
public class RegistryOps<T> : DelegatingOps<T>
{
    private readonly RegistryOps.RegistryInfoLookup _lookupProvider;

    internal RegistryOps(DynamicOps<T> parent, RegistryOps.RegistryInfoLookup lookupProvider)
        : base(parent)
    {
        _lookupProvider = lookupProvider;
    }

    public RegistryOps<U> WithParent<U>(DynamicOps<U> parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        if (ReferenceEquals(parent, DelegateOps))
        {
            return (RegistryOps<U>)(object)this;
        }

        return new RegistryOps<U>(parent, _lookupProvider);
    }

    public HolderGetter<E>? Getter<E>(ResourceKey<Registry<E>> registryKey)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        return _lookupProvider.Lookup(registryKey);
    }

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj is not RegistryOps<T> ops || GetType() != obj.GetType())
        {
            return false;
        }

        return object.Equals(DelegateOps, ops.DelegateOps)
            && _lookupProvider.Equals(ops._lookupProvider);
    }

    public override int GetHashCode() =>
        unchecked(DelegateOps.GetHashCode() * 31 + _lookupProvider.GetHashCode());
}
