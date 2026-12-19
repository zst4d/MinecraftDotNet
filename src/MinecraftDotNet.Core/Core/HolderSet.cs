using System.Collections;
using MinecraftDotNet.Tags;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core;

/// <summary>
/// A set of holders, either a direct list or a named tag.
/// Partial port of the Java 26.3 <c>net.minecraft.core.HolderSet</c>.
/// Ported: <see cref="HolderSet{T}.Direct"/>, <see cref="HolderSet{T}.Named"/>,
/// contents, random selection, containment, binding, ownership checks and
/// equality for direct sets. Not ported: <c>unwrap()</c> (<c>Either</c>).
/// </summary>
public interface HolderSet<T> : IEnumerable<Holder<T>>
    where T : class
{
    IEnumerable<Holder<T>> Stream();

    int Size();

    bool IsBound();

    TagKey<T>? UnwrapKey();

    Holder<T>? GetRandomElement(RandomSource random);

    Holder<T> Get(int index);

    bool Contains(Holder<T> value);

    bool CanSerializeIn(HolderOwner<T> owner);

    /// <summary>Base class for holder sets backed by a list of holders.</summary>
    public abstract class ListBacked : HolderSet<T>
    {
        protected abstract List<Holder<T>> Contents();

        public int Size() => Contents().Count;

        public IEnumerator<Holder<T>> GetEnumerator() => Contents().GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public IEnumerable<Holder<T>> Stream() => Contents();

        public Holder<T>? GetRandomElement(RandomSource random) =>
            MinecraftDotNet.Util.Util.GetRandomSafe(Contents(), random);

        public Holder<T> Get(int index) => Contents()[index];

        public virtual bool CanSerializeIn(HolderOwner<T> owner)
        {
            ArgumentNullException.ThrowIfNull(owner);
            return true;
        }

        public abstract bool IsBound();

        public abstract TagKey<T>? UnwrapKey();

        public abstract bool Contains(Holder<T> value);
    }

    /// <summary>Java <c>HolderSet.Direct</c>.</summary>
    public sealed class Direct : ListBacked, IEquatable<Direct>
    {
        private readonly List<Holder<T>> _contents;
        private HashSet<Holder<T>>? _contentsSet;

        internal Direct(List<Holder<T>> contents)
        {
            _contents = contents;
        }

        protected override List<Holder<T>> Contents() => _contents;

        public override bool IsBound() => true;

        public override TagKey<T>? UnwrapKey() => null;

        public override bool Contains(Holder<T> value)
        {
            ArgumentNullException.ThrowIfNull(value);
            _contentsSet ??= new HashSet<Holder<T>>(_contents);
            return _contentsSet.Contains(value);
        }

        public bool Equals(Direct? other) =>
            other is not null && _contents.SequenceEqual(other._contents);

        public override bool Equals(object? obj) => Equals(obj as Direct);

        public override int GetHashCode()
        {
            int hash = 1;
            foreach (Holder<T> holder in _contents)
            {
                hash = unchecked(31 * hash + holder.GetHashCode());
            }

            return hash;
        }

        public override string ToString() => "DirectSet[" + Format(_contents) + "]";

        private static string Format(List<Holder<T>> contents) =>
            "[" + string.Join(", ", contents.Select(static holder => holder.ToString())) + "]";
    }

    /// <summary>Java <c>HolderSet.Named</c>: a tag-backed holder set.</summary>
    public class Named : ListBacked
    {
        private readonly HolderOwner<T> _owner;
        private readonly TagKey<T> _key;
        private readonly bool _emptyNamed;
        private List<Holder<T>>? _contents;

        internal Named(HolderOwner<T> owner, TagKey<T> key, bool emptyNamed = false)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentNullException.ThrowIfNull(key);
            _owner = owner;
            _key = key;
            _emptyNamed = emptyNamed;
        }

        internal void Bind(IEnumerable<Holder<T>> contents)
        {
            ArgumentNullException.ThrowIfNull(contents);
            var copy = new List<Holder<T>>();
            foreach (Holder<T> holder in contents)
            {
                ArgumentNullException.ThrowIfNull(holder);
                copy.Add(holder);
            }

            _contents = copy;
        }

        public TagKey<T> Key() => _key;

        protected override List<Holder<T>> Contents()
        {
            if (_emptyNamed)
            {
                throw new NotSupportedException(
                    "Tag " + _key + " can't be dereferenced during construction");
            }

            return _contents ?? throw new InvalidOperationException(
                "Trying to access unbound tag '" + _key + "' from registry " + _owner);
        }

        public override bool IsBound() => _contents is not null;

        public override TagKey<T>? UnwrapKey() => _key;

        public override bool Contains(Holder<T> value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Is(_key);
        }

        public override bool CanSerializeIn(HolderOwner<T> context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.CanSerialize(_owner);
        }

        public override string ToString()
        {
            string contents = _contents is null
                ? "null"
                : "[" + string.Join(", ", _contents.Select(static holder => holder.ToString())) + "]";
            return "NamedSet(" + _key + ")[" + contents + "]";
        }
    }
}

/// <summary>Static factories for <see cref="HolderSet{T}"/>.</summary>
public static class HolderSet
{
    private static class EmptyHolderSet<T>
        where T : class
    {
        public static readonly HolderSet<T> Instance = new HolderSet<T>.Direct(new List<Holder<T>>());
    }

    /// <summary>Java <c>HolderSet.empty()</c>: returns the shared empty direct set.</summary>
    public static HolderSet<T> Empty<T>()
        where T : class => EmptyHolderSet<T>.Instance;

    /// <summary>
    /// Java <c>HolderSet.emptyNamed(owner, key)</c>: a named set whose
    /// contents cannot be dereferenced during construction.
    /// </summary>
    public static HolderSet<T>.Named EmptyNamed<T>(HolderOwner<T> owner, TagKey<T> key)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(key);
        return new HolderSet<T>.Named(owner, key, emptyNamed: true);
    }

    /// <summary>Java <c>HolderSet.direct(Holder...)</c>.</summary>
    public static HolderSet<T>.Direct Direct<T>(params Holder<T>[] values)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(values);
        return Direct<T>((IEnumerable<Holder<T>>)values);
    }

    /// <summary>Java <c>HolderSet.direct(List)</c>.</summary>
    public static HolderSet<T>.Direct Direct<T>(IEnumerable<Holder<T>> values)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(values);
        var copy = new List<Holder<T>>();
        foreach (Holder<T> value in values)
        {
            ArgumentNullException.ThrowIfNull(value);
            copy.Add(value);
        }

        return new HolderSet<T>.Direct(copy);
    }

    /// <summary>Java <c>HolderSet.direct(Function, E...)</c>.</summary>
    public static HolderSet<T>.Direct Direct<T, E>(Func<E, Holder<T>> holderGetter, params E[] elements)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(holderGetter);
        ArgumentNullException.ThrowIfNull(elements);
        return Direct(elements.Select(holderGetter));
    }
}
