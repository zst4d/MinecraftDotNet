using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core;

/// <summary>
/// A named collection of values with numeric ids and resource keys.
/// Partial port of the Java 26.3 <c>net.minecraft.core.Registry</c>.
/// </summary>
/// <remarks>
/// Ported: id map, registry lookups, resource keys, holders, key and entry
/// views, lifecycle, freezing, registration info, random lookup, keys for
/// <c>Keyable</c>, <c>byNameCodec</c> and <c>holderByNameCodec</c>.
/// Not ported: intrusive holders, tag reload, data components, sample component
/// lookup, feature filtering, built-in registries and synchronization.
/// Java <c>Optional</c> results map to nullable results.
/// </remarks>
public interface Registry<T> : IdMap<T>, Keyable, HolderLookup.RegistryLookup<T>
    where T : class
{
    /// <summary>Java <c>key()</c>: the key that names this registry.</summary>
    new ResourceKey<Registry<T>> Key();

    Identifier? GetKey(T thing);

    ResourceKey<T>? GetResourceKey(T thing);

    T? GetValue(ResourceKey<T>? key);

    T? GetValue(Identifier? key);

    T? GetOptional(Identifier? key) => GetValue(key);

    T? GetOptional(ResourceKey<T>? key) => GetValue(key);

    T GetValueOrThrow(ResourceKey<T> key);

    RegistrationInfo? GetRegistrationInfo(ResourceKey<T> element);

    Holder<T>.Reference? GetAny();

    Holder<T>.Reference? Get(int id);

    Holder<T>.Reference? Get(Identifier id);

    new Holder<T>.Reference? Get(ResourceKey<T> id);

    Holder<T> WrapAsHolder(T value);

    Holder<T>.Reference? GetRandom(RandomSource random);

    IEnumerable<T> Stream() => this;

    bool ContainsKey(Identifier key);

    bool ContainsKey(ResourceKey<T> key);

    IReadOnlySet<Identifier> KeySet();

    IReadOnlySet<ResourceKey<T>> RegistryKeySet();

    IEnumerable<KeyValuePair<ResourceKey<T>, T>> EntrySet();

    Registry<T> Freeze();

    /// <summary>Java <c>byNameCodec</c>.</summary>
    Codec<T> ByNameCodec()
    {
        Codec<Holder<T>.Reference> referenceCodec = ReferenceHolderWithLifecycle();
        return referenceCodec.FlatComapMap(
            static holder => holder.Value(),
            value => SafeCastToReference(WrapAsHolder(value)));
    }

    /// <summary>Java <c>holderByNameCodec</c>.</summary>
    Codec<Holder<T>> HolderByNameCodec() =>
        ReferenceHolderWithLifecycle().FlatComapMap(
            static holder => (Holder<T>)holder,
            holder => SafeCastToReference(holder));

    private Codec<Holder<T>.Reference> ReferenceHolderWithLifecycle()
    {
        Codec<Holder<T>.Reference> referenceCodec = Identifier.Codec.ComapFlatMap(
            name => Get(name) is { } holder
                ? DataResult<Holder<T>.Reference>.Success(holder)
                : DataResult<Holder<T>.Reference>.Error(() => "Unknown registry key in " + Key() + ": " + name),
            holder => holder.Key().Identifier);
        return ExtraCodecs.OverrideLifecycle(
            referenceCodec,
            holder => GetRegistrationInfo(holder.Key())?.Lifecycle ?? Lifecycle.Experimental);
    }

    private DataResult<Holder<T>.Reference> SafeCastToReference(Holder<T> holder) =>
        holder is Holder<T>.Reference reference
            ? DataResult<Holder<T>.Reference>.Success(reference)
            : DataResult<Holder<T>.Reference>.Error(() => "Unregistered holder in " + Key() + ": " + holder);

    /// <summary>Java <c>keys(DynamicOps)</c> and <c>Keyable.keys</c>.</summary>
    new IEnumerable<TOps> Keys<TOps>(DynamicOps<TOps> ops)
    {
        ArgumentNullException.ThrowIfNull(ops);
        foreach (Identifier key in KeySet())
        {
            yield return ops.CreateString(key.ToString());
        }
    }
}
