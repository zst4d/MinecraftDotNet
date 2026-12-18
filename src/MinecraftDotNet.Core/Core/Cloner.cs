using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core;

/// <summary>Static factories and contracts for <see cref="Cloner{T}"/>.</summary>
public static class Cloner
{
    /// <summary>Java <c>Cloner.Factory</c>.</summary>
    public sealed class Factory
    {
        private readonly Dictionary<Identifier, IClonerEntry> _codecs = new();

        public Factory AddCodec<T>(ResourceKey<Registry<T>> key, Codec<T> codec)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(codec);
            _codecs[key.Identifier] = new Entry<T>(key, new Cloner<T>(codec));
            return this;
        }

        public Cloner<T>? GetCloner<T>(ResourceKey<Registry<T>> key)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(key);
            return _codecs.TryGetValue(key.Identifier, out IClonerEntry? entry)
                && entry is Entry<T> typed
                ? typed.Codec
                : null;
        }

        internal bool TryGetEntry(IResourceKey key, out IClonerEntry? entry)
        {
            ArgumentNullException.ThrowIfNull(key);
            return _codecs.TryGetValue(key.Identifier, out entry);
        }

        internal interface IClonerEntry
        {
            IResourceKey Key { get; }

            HolderLookup.IRegistryLookup CreateEmptyLookup();

            HolderLookup.IRegistryLookup CreatePatchedLookup(
                HolderLookup.Provider baseProvider,
                HolderLookup.Provider patchProvider,
                Cloner.Factory clonerFactory,
                Func<HolderLookup.Provider> clonedRegistriesProvider);
        }

        private sealed class Entry<T>(ResourceKey<Registry<T>> key, Cloner<T> codec) : IClonerEntry
            where T : class
        {
            public IResourceKey Key => key;

            public Cloner<T> Codec => codec;

            public HolderLookup.IRegistryLookup CreateEmptyLookup()
            {
                var lookup = new BootstrapRegistry<T>(key, Lifecycle.Stable);
                lookup.Freeze();
                return lookup;
            }

            public HolderLookup.IRegistryLookup CreatePatchedLookup(
                HolderLookup.Provider baseProvider,
                HolderLookup.Provider patchProvider,
                Cloner.Factory clonerFactory,
                Func<HolderLookup.Provider> clonedRegistriesProvider) =>
                PatchedRegistry<T>.CreateLazyFullPatchedRegistries(
                    key,
                    clonerFactory,
                    baseProvider,
                    patchProvider,
                    clonedRegistriesProvider);
        }
    }
}

/// <summary>
/// Clones registry values by encoding and decoding them through codecs with
/// source and target registry contexts. Port of the Java 26.3
/// <c>net.minecraft.core.Cloner</c>.
/// </summary>
public class Cloner<T>
    where T : class
{
    private readonly Codec<T> _directCodec;

    internal Cloner(Codec<T> directCodec)
    {
        ArgumentNullException.ThrowIfNull(directCodec);
        _directCodec = directCodec;
    }

    public T Clone(T value, HolderLookup.Provider from, HolderLookup.Provider to)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        DynamicOps<object> sourceOps = from.CreateSerializationContext(JavaOps.Instance);
        DynamicOps<object> targetOps = to.CreateSerializationContext(JavaOps.Instance);
        DataResult<object> encoded = _directCodec.EncodeStart(sourceOps, value);
        if (!encoded.IsSuccess)
        {
            throw new InvalidOperationException("Failed to encode: " + encoded.ErrorMessage);
        }

        DataResult<T> decoded = _directCodec.Parse(targetOps, encoded.Result()!);
        if (!decoded.IsSuccess)
        {
            throw new InvalidOperationException("Failed to decode: " + decoded.ErrorMessage);
        }

        return decoded.Result()!;
    }
}
