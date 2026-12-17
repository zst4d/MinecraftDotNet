using MinecraftDotNet.Resources;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core;

/// <summary>Java <c>Holder.Kind</c>.</summary>
public enum HolderKind
{
    Reference,
    Direct,
}

/// <summary>
/// A value that is either a direct value or a reference into a registry.
/// Partial port of the Java 26.3 <c>net.minecraft.core.Holder</c>.
/// </summary>
/// <remarks>
/// Ported: <see cref="Holder{T}"/>, <see cref="Holder{T}.Direct"/>,
/// <see cref="Holder{T}.Reference"/>, reference identity, bound state, tag
/// membership, key/predicate checks and registry ownership checks.
/// Not ported: data components and <c>unwrap()</c> (<c>Either</c>);
/// <see cref="UnwrapKey"/> returns the nullable key instead.
/// </remarks>
public interface Holder<T>
    where T : class
{
    T Value();

    bool IsBound();

    bool Is(Identifier key);

    bool Is(ResourceKey<T> key);

    bool Is(Func<ResourceKey<T>, bool> predicate);

    bool Is(TagKey<T> tag);

    bool Is(Holder<T> holder);

    IEnumerable<TagKey<T>> Tags();

    /// <summary>Java <c>unwrapKey()</c>: the key, or <c>null</c> for a direct holder.</summary>
    ResourceKey<T>? UnwrapKey();

    HolderKind Kind();

    bool CanSerializeIn(HolderOwner<T> registry);

    string? GetRegisteredNameIfPresent() => UnwrapKey()?.Identifier.ToString();

    string GetRegisteredName() => GetRegisteredNameIfPresent() ?? "[unregistered]";

    /// <summary>A holder that directly owns a value, with no registry key.</summary>
    public sealed class Direct : Holder<T>, IEquatable<Direct>
    {
        private readonly T _value;

        internal Direct(T value)
        {
            ArgumentNullException.ThrowIfNull(value);
            _value = value;
        }

        public T Value() => _value;

        public bool IsBound() => true;

        public bool Is(Identifier key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return false;
        }

        public bool Is(ResourceKey<T> key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return false;
        }

        public bool Is(Func<ResourceKey<T>, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return false;
        }

        public bool Is(TagKey<T> tag)
        {
            ArgumentNullException.ThrowIfNull(tag);
            return false;
        }

        public bool Is(Holder<T> holder)
        {
            ArgumentNullException.ThrowIfNull(holder);
            return EqualityComparer<T>.Default.Equals(_value, holder.Value());
        }

        public IEnumerable<TagKey<T>> Tags() => Array.Empty<TagKey<T>>();

        public ResourceKey<T>? UnwrapKey() => null;

        public HolderKind Kind() => HolderKind.Direct;

        public bool CanSerializeIn(HolderOwner<T> registry) => true;

        public string? GetRegisteredNameIfPresent() => null;

        public string GetRegisteredName() => "[unregistered]";

        public bool Equals(Direct? other) =>
            other is not null && EqualityComparer<T>.Default.Equals(_value, other._value);

        public override bool Equals(object? obj) => Equals(obj as Direct);

        public override int GetHashCode() => EqualityComparer<T>.Default.GetHashCode(_value);

        public override string ToString() => "Direct{" + _value + "}";
    }

    /// <summary>
    /// A registry-owned holder. The key and value are bound by the registry.
    /// Values are bound when the registry freezes, as in Java 26.3.
    /// </summary>
    public class Reference : Holder<T>
    {
        private readonly HolderOwner<T> _owner;
        private readonly ResourceKey<T>? _key;
        private T? _value;
        private HashSet<TagKey<T>>? _tags;

        internal Reference(HolderOwner<T> owner, ResourceKey<T>? key, T? value)
        {
            ArgumentNullException.ThrowIfNull(owner);
            _owner = owner;
            _key = key;
            _value = value;
        }

        public static Reference CreateStandAlone(HolderOwner<T> owner, ResourceKey<T> key)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentNullException.ThrowIfNull(key);
            return new Reference(owner, key, null);
        }

        public ResourceKey<T> Key() =>
            _key ?? throw new InvalidOperationException(
                "Trying to access unbound value '" + _value + "' from registry " + _owner);

        public T Value() =>
            _value ?? throw new InvalidOperationException(
                "Trying to access unbound value '" + _key + "' from registry " + _owner);

        public bool Is(Identifier key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return Key().Identifier.Equals(key);
        }

        public bool Is(ResourceKey<T> key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return ReferenceEquals(Key(), key);
        }

        public bool Is(Func<ResourceKey<T>, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return predicate(Key());
        }

        public bool Is(TagKey<T> tag)
        {
            ArgumentNullException.ThrowIfNull(tag);
            return BoundTags().Contains(tag);
        }

        public bool Is(Holder<T> holder)
        {
            ArgumentNullException.ThrowIfNull(holder);
            return holder.Is(Key());
        }

        public bool CanSerializeIn(HolderOwner<T> context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.CanSerialize(_owner);
        }

        public ResourceKey<T>? UnwrapKey() => Key();

        public HolderKind Kind() => HolderKind.Reference;

        public bool IsBound() => _key is not null && _value is not null;

        internal void BindValue(T value)
        {
            ArgumentNullException.ThrowIfNull(value);
            _value = value;
        }

        internal void BindTags(IEnumerable<TagKey<T>> tags)
        {
            ArgumentNullException.ThrowIfNull(tags);
            _tags = new HashSet<TagKey<T>>(tags);
        }

        private HashSet<TagKey<T>> BoundTags() =>
            _tags ?? throw new InvalidOperationException("Tags not bound");

        public IEnumerable<TagKey<T>> Tags() => BoundTags();

        public string? GetRegisteredNameIfPresent() => UnwrapKey()?.Identifier.ToString();

        public string GetRegisteredName() => GetRegisteredNameIfPresent() ?? "[unregistered]";

        public override string ToString() =>
            "Reference{" + _key + "=" + (_value?.ToString() ?? "null") + "}";
    }
}

/// <summary>Static factories for <see cref="Holder{T}"/>.</summary>
public static class Holder
{
    /// <summary>Java <c>Holder.direct(value)</c>.</summary>
    public static Holder<T> Direct<T>(T value)
        where T : class => new Holder<T>.Direct(value);
}

/// <summary>
/// Something that owns holders, such as a registry. Port of the Java 26.3
/// <c>net.minecraft.core.HolderOwner</c>.
/// </summary>
public interface HolderOwner<T>
    where T : class
{
    bool CanSerialize(HolderOwner<T> owner) => ReferenceEquals(owner, this);
}

/// <summary>
/// A lookup for holders by key and tags. Port of the Java 26.3
/// <c>net.minecraft.core.HolderGetter</c>.
/// </summary>
public interface HolderGetter<T> : HolderOwner<T>
    where T : class
{
    Holder<T>.Reference? Get(ResourceKey<T> id);

    Holder<T>.Reference GetOrThrow(ResourceKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Get(id) ?? throw new InvalidOperationException("Missing element " + id);
    }

    HolderSet<T>.Named? Get(TagKey<T> id);

    HolderSet<T>.Named GetOrThrow(TagKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Get(id) ?? throw new InvalidOperationException("Missing tag " + id);
    }

    Holder<T>? GetRandomElementOf(TagKey<T> tag, MinecraftDotNet.Util.RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(random);
        return Get(tag)?.GetRandomElement(random);
    }
}

/// <summary>Static nested contracts for <see cref="HolderGetter{T}"/>.</summary>
public static class HolderGetter
{
    /// <summary>Java <c>HolderGetter.Provider</c>.</summary>
    public interface Provider
    {
        HolderGetter<T>? Lookup<T>(ResourceKey<Registry<T>> key)
            where T : class;

        HolderGetter<T> LookupOrThrow<T>(ResourceKey<Registry<T>> key)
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
            where T : class
        {
            ArgumentNullException.ThrowIfNull(id);
            return Lookup(id.RegistryKey())?.Get(id)
                ?? throw new InvalidOperationException("Missing element " + id);
        }

        HolderSet<T>.Named? Get<T>(TagKey<T> id)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(id);
            return Lookup(id.Registry)?.Get(id);
        }

        HolderSet<T>.Named GetOrThrow<T>(TagKey<T> id)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(id);
            return Lookup(id.Registry)?.Get(id)
                ?? throw new InvalidOperationException("Missing tag " + id);
        }
    }
}
