using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core;

/// <summary>
/// A holder lookup that can list elements and tags.
/// Partial port of the Java 26.3 <c>net.minecraft.core.HolderLookup</c>.
/// Ported: element/tag listing, registry lookup contract and registry provider
/// lookup. Not ported: feature filtering and <c>RegistryOps</c> creation.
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
    /// <summary>Java <c>HolderLookup.RegistryLookup</c>.</summary>
    public interface RegistryLookup<T> : HolderLookup<T>
        where T : class
    {
        ResourceKey<Registry<T>> Key();

        Lifecycle RegistryLifecycle();
    }

    /// <summary>
    /// Java <c>HolderLookup.Provider</c>, dependency-free subset. Not ported:
    /// listing registry keys and registries with Java wildcard keys, and
    /// <c>createSerializationContext</c> (needs <c>RegistryOps</c>).
    /// </summary>
    public interface Provider
    {
        HolderLookup.RegistryLookup<T>? Lookup<T>(ResourceKey<Registry<T>> key)
            where T : class;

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
}
