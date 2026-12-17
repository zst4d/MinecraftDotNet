using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core;

/// <summary>
/// A holder lookup that can list elements and tags.
/// Partial port of the Java 26.3 <c>net.minecraft.core.HolderLookup</c>.
/// Ported: element/tag listing, registry lookup contract and registry provider
/// lookup with registry listings, creation and lifecycle folding. Not ported:
/// feature filtering and <c>RegistryOps</c> creation.
/// </summary>
public interface HolderLookup<T> : HolderGetter<T>
    where T : class
{
    IEnumerable<Holder<T>.Reference> ListElements();

    IEnumerable<ResourceKey<T>> ListElementIds() =>
        ListElements().Select(static holder => holder.Key());

    IEnumerable<HolderSet<T>.Named> ListTags();

    IEnumerable<TagKey<T>> ListTagIds() =>
        ListTags().Select(static tag => tag.Key());
}

/// <summary>Static nested contracts for <see cref="HolderLookup{T}"/>.</summary>
public static class HolderLookup
{
    /// <summary>
    /// Java <c>HolderLookup.RegistryLookup</c>.
    /// </summary>
    public interface RegistryLookup<T> : HolderLookup<T>, IRegistryLookup
        where T : class
    {
        ResourceKey<Registry<T>> Key();

        new Lifecycle RegistryLifecycle();

        IResourceKey IRegistryLookup.RegistryKey => Key();
    }

    /// <summary>
    /// Untyped view of a registry lookup. C# adapter for Java's wildcard
    /// <c>HolderLookup.RegistryLookup&lt;?&gt;</c>.
    /// </summary>
    public interface IRegistryLookup
    {
        IResourceKey RegistryKey { get; }

        Lifecycle RegistryLifecycle();
    }

    /// <summary>
    /// Java <c>HolderLookup.Provider</c>. Ported: registry key and lookup
    /// listings, lookup by registry key, lifecycle folding and provider
    /// creation. Not ported: <c>createSerializationContext</c> (needs
    /// <c>RegistryOps</c>).
    /// </summary>
    public interface Provider
    {
        IEnumerable<IResourceKey> ListRegistryKeys();

        IRegistryLookup? LookupRegistry(IResourceKey key);

        IEnumerable<IRegistryLookup> ListRegistries() =>
            ListRegistryKeys().Select(key =>
                LookupRegistry(key)
                ?? throw new InvalidOperationException("Registry " + key.Identifier + " not found"));

        HolderLookup.RegistryLookup<T>? Lookup<T>(ResourceKey<Registry<T>> key)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(key);
            return LookupRegistry(key) as RegistryLookup<T>;
        }

        HolderLookup.RegistryLookup<T> LookupOrThrow<T>(ResourceKey<Registry<T>> key)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(key);
            return Lookup(key)
                ?? throw new InvalidOperationException("Registry " + key.Identifier + " not found");
        }

        Holder<T>.Reference? Get<T>(ResourceKey<T> id)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(id);
            return Lookup(id.RegistryKey())?.Get(id);
        }

        Holder<T>.Reference GetOrThrow<T>(ResourceKey<T> id)
            where T : class =>
            Get(id) ?? throw new InvalidOperationException("Missing element " + id);

        HolderSet<T>.Named? Get<T>(TagKey<T> id)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(id);
            return Lookup(id.Registry)?.Get(id);
        }

        HolderSet<T>.Named GetOrThrow<T>(TagKey<T> id)
            where T : class =>
            Get(id) ?? throw new InvalidOperationException("Missing tag " + id);

        Lifecycle AllRegistriesLifecycle()
        {
            Lifecycle lifecycle = Lifecycle.Stable;
            foreach (IRegistryLookup lookup in ListRegistries())
            {
                lifecycle = lifecycle.Add(lookup.RegistryLifecycle());
            }

            return lifecycle;
        }
    }

    /// <summary>
    /// Java <c>HolderLookup.Provider.create(Stream)</c>. C# switches the
    /// wildcard lookup streams to an untyped registry lookup adapter.
    /// </summary>
    public static Provider CreateProvider(IEnumerable<IRegistryLookup> lookups)
    {
        ArgumentNullException.ThrowIfNull(lookups);
        var map = new Dictionary<Identifier, IRegistryLookup>();
        foreach (IRegistryLookup lookup in lookups)
        {
            ArgumentNullException.ThrowIfNull(lookup);
            IResourceKey key = lookup.RegistryKey;
            ArgumentNullException.ThrowIfNull(key);
            if (!map.TryAdd(key.Identifier, lookup))
            {
                throw new InvalidOperationException(
                    "Duplicate key " + key + " (attempted merging values " +
                    map[key.Identifier].RegistryKey + " and " + key + ")");
            }
        }

        return new SimpleProvider(map);
    }

    private sealed class SimpleProvider(Dictionary<Identifier, IRegistryLookup> lookups) : Provider
    {
        public IEnumerable<IResourceKey> ListRegistryKeys() =>
            lookups.Values.Select(static lookup => lookup.RegistryKey);

        public IRegistryLookup? LookupRegistry(IResourceKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return lookups.TryGetValue(key.Identifier, out IRegistryLookup? lookup) ? lookup : null;
        }
    }
}

/// <summary>Adapters for Java's <see cref="HolderLookup{T}"/> default methods.</summary>
public static class HolderLookupExtensions
{
    public static IEnumerable<ResourceKey<T>> ListElementIds<T>(this HolderLookup<T> lookup)
        where T : class =>
        ((HolderLookup<T>)lookup).ListElementIds();

    public static IEnumerable<TagKey<T>> ListTagIds<T>(this HolderLookup<T> lookup)
        where T : class =>
        ((HolderLookup<T>)lookup).ListTagIds();

    public static IEnumerable<IResourceKey> ListRegistryKeys(this HolderLookup.Provider provider) =>
        ((HolderLookup.Provider)provider).ListRegistryKeys();

    public static IEnumerable<HolderLookup.IRegistryLookup> ListRegistries(
        this HolderLookup.Provider provider) =>
        ((HolderLookup.Provider)provider).ListRegistries();

    public static HolderLookup.IRegistryLookup? LookupRegistry(
        this HolderLookup.Provider provider,
        IResourceKey key) =>
        ((HolderLookup.Provider)provider).LookupRegistry(key);

    public static HolderLookup.RegistryLookup<T>? Lookup<T>(
        this HolderLookup.Provider provider,
        ResourceKey<Registry<T>> key)
        where T : class =>
        ((HolderLookup.Provider)provider).Lookup(key);

    public static HolderLookup.RegistryLookup<T> LookupOrThrow<T>(
        this HolderLookup.Provider provider,
        ResourceKey<Registry<T>> key)
        where T : class =>
        ((HolderLookup.Provider)provider).LookupOrThrow(key);

    public static Holder<T>.Reference? Get<T>(this HolderLookup.Provider provider, ResourceKey<T> id)
        where T : class =>
        ((HolderLookup.Provider)provider).Get(id);

    public static Holder<T>.Reference GetOrThrow<T>(this HolderLookup.Provider provider, ResourceKey<T> id)
        where T : class =>
        ((HolderLookup.Provider)provider).GetOrThrow(id);

    public static HolderSet<T>.Named? Get<T>(this HolderLookup.Provider provider, TagKey<T> id)
        where T : class =>
        ((HolderLookup.Provider)provider).Get(id);

    public static HolderSet<T>.Named GetOrThrow<T>(this HolderLookup.Provider provider, TagKey<T> id)
        where T : class =>
        ((HolderLookup.Provider)provider).GetOrThrow(id);

    public static Lifecycle AllRegistriesLifecycle(this HolderLookup.Provider provider) =>
        ((HolderLookup.Provider)provider).AllRegistriesLifecycle();
}
