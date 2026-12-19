using System.Collections;
using System.Runtime.CompilerServices;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// An immutable map of component types to values.
/// Port of the Java 26.3 <c>net.minecraft.core.component.DataComponentMap</c>.
/// Network stream codec members are deferred until a network layer exists.
/// </summary>
public interface DataComponentMap : IEnumerable<ITypedDataComponent>, DataComponentGetter
{
    public static readonly DataComponentMap EMPTY = new EmptyMap();

    public static readonly Codec<DataComponentMap> Codec =
        MakeCodecFromMap(DataComponentType.ValueMapCodec);

    static Codec<DataComponentMap> MakeCodec(Codec<DataComponentType> componentTypeCodec)
    {
        ArgumentNullException.ThrowIfNull(componentTypeCodec);
        return MakeCodecFromMap(Serialization.Codec.DispatchedMap(
            componentTypeCodec,
            static type => type.CodecOrThrowUntyped()));
    }

    static Codec<DataComponentMap> MakeCodecFromMap(Codec<Dictionary<DataComponentType, object?>> mapCodec)
    {
        ArgumentNullException.ThrowIfNull(mapCodec);
        return mapCodec.FlatComapMap(
            static map => Builder.BuildFromMapTrusted(map),
            static components =>
            {
                if (components.Size() == 0)
                {
                    return DataResult<Dictionary<DataComponentType, object?>>.Success(new());
                }

                var map = new Dictionary<DataComponentType, object?>();
                foreach (ITypedDataComponent entry in components)
                {
                    if (!entry.Type.IsTransient())
                    {
                        map[entry.Type] = entry.Value;
                    }
                }

                return DataResult<Dictionary<DataComponentType, object?>>.Success(map);
            });
    }

    static DataComponentMap Composite(DataComponentMap prototype, DataComponentMap overrides)
    {
        ArgumentNullException.ThrowIfNull(prototype);
        ArgumentNullException.ThrowIfNull(overrides);
        return new CompositeMap(prototype, overrides);
    }

    IReadOnlySet<DataComponentType> KeySet();

    bool Has(DataComponentType type) => GetUntyped(type) is not null;

    IEnumerable<ITypedDataComponent> Stream() => this;

    int Size() => KeySet().Count;

    bool IsEmpty() => Size() == 0;

    DataComponentMap Filter(Func<DataComponentType, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return new FilteredMap(this, predicate);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    IEnumerator<ITypedDataComponent> IEnumerable<ITypedDataComponent>.GetEnumerator()
    {
        foreach (DataComponentType type in KeySet())
        {
            yield return type.CreateTypedComponent(GetUntyped(type));
        }
    }

    public sealed class Builder
    {
        private readonly Dictionary<DataComponentType, object?> _map = new();
        private Action<DataComponentMap> _validator = static _ => { };

        public Builder Set<T>(DataComponentType<T> type, T? value)
        {
            SetUnchecked(type, value);
            return this;
        }

        public Builder Remove<T>(DataComponentType<T> type)
        {
            ArgumentNullException.ThrowIfNull(type);
            _map.Remove(type);
            return this;
        }

        public Builder Remove(DataComponentType type)
        {
            ArgumentNullException.ThrowIfNull(type);
            _map.Remove(type);
            return this;
        }

        internal void SetUnchecked(DataComponentType type, object? value)
        {
            ArgumentNullException.ThrowIfNull(type);
            if (value is not null)
            {
                _map[type] = value;
            }
            else
            {
                _map.Remove(type);
            }
        }

        public Builder AddAll(DataComponentMap map)
        {
            ArgumentNullException.ThrowIfNull(map);
            foreach (ITypedDataComponent entry in map)
            {
                _map[entry.Type] = entry.Value;
            }

            return this;
        }

        public Builder AddValidator(Action<DataComponentMap> newValidator)
        {
            ArgumentNullException.ThrowIfNull(newValidator);
            _validator += newValidator;
            return this;
        }

        public DataComponentMap Build()
        {
            DataComponentMap result = BuildFromMapTrusted(_map);
            _validator(result);
            return result;
        }

        internal static DataComponentMap BuildFromMapTrusted(IReadOnlyDictionary<DataComponentType, object?> map)
        {
            ArgumentNullException.ThrowIfNull(map);
            return map.Count == 0 ? EMPTY : new SimpleMap(new Dictionary<DataComponentType, object?>(map));
        }
    }
}

/// <summary>
/// Adapters that make <see cref="DataComponentMap"/> default methods visible on
/// concrete implementers.
/// </summary>
public static class DataComponentMapExtensions
{
    public static Optional<T> Get<T>(this DataComponentMap map, DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(map);
        object? value = map.GetUntyped(type);
        return value is null ? Optional<T>.Empty : Optional<T>.Of((T)value);
    }

    public static object? GetUntyped(this DataComponentMap map, DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(map);
        return ((DataComponentGetter)map).GetUntyped(type);
    }

    public static bool Has(this DataComponentMap map, DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(map);
        return ((DataComponentMap)map).Has(type);
    }

    public static IEnumerable<ITypedDataComponent> Stream(this DataComponentMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return ((DataComponentMap)map).Stream();
    }

    public static int Size(this DataComponentMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return ((DataComponentMap)map).Size();
    }

    public static bool IsEmpty(this DataComponentMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return ((DataComponentMap)map).IsEmpty();
    }

    public static DataComponentMap Filter(this DataComponentMap map, Func<DataComponentType, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(map);
        return ((DataComponentMap)map).Filter(predicate);
    }
}

internal static class ComponentMaps
{
    public static bool DictionaryEquals(
        IReadOnlyDictionary<DataComponentType, object?> first,
        IReadOnlyDictionary<DataComponentType, object?> second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        if (first.Count != second.Count)
        {
            return false;
        }

        foreach (KeyValuePair<DataComponentType, object?> entry in first)
        {
            if (!second.TryGetValue(entry.Key, out object? value) || !Equals(entry.Value, value))
            {
                return false;
            }
        }

        return true;
    }

    public static int DictionaryHashCode(IReadOnlyDictionary<DataComponentType, object?> map)
    {
        // fastutil Reference2ObjectMap hashes keys by identity and sums entry hashes.
        int hash = 0;
        foreach (KeyValuePair<DataComponentType, object?> entry in map)
        {
            hash = unchecked(hash +
                (RuntimeHelpers.GetHashCode(entry.Key) ^ (entry.Value?.GetHashCode() ?? 0)));
        }

        return hash;
    }
}

internal sealed class EmptyMap : DataComponentMap
{
    private static readonly IReadOnlySet<DataComponentType> EmptyKeys = new HashSet<DataComponentType>();

    public object? GetUntyped(DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return null;
    }

    public IReadOnlySet<DataComponentType> KeySet() => EmptyKeys;

    public IEnumerator<ITypedDataComponent> GetEnumerator() =>
        Enumerable.Empty<ITypedDataComponent>().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal sealed class SimpleMap : DataComponentMap, IEquatable<SimpleMap>
{
    private readonly Dictionary<DataComponentType, object?> _map;

    public SimpleMap(Dictionary<DataComponentType, object?> map)
    {
        _map = map;
    }

    public object? GetUntyped(DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _map.TryGetValue(type, out object? value) ? value : null;
    }

    public bool Has(DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _map.ContainsKey(type);
    }

    public IReadOnlySet<DataComponentType> KeySet() =>
        new HashSet<DataComponentType>(_map.Keys);

    public int Size() => _map.Count;

    public IEnumerator<ITypedDataComponent> GetEnumerator()
    {
        foreach (KeyValuePair<DataComponentType, object?> pair in _map)
        {
            yield return pair.Key.CreateTypedComponent(pair.Value);
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(SimpleMap? other) =>
        other is not null && ComponentMaps.DictionaryEquals(_map, other._map);

    public override bool Equals(object? obj) => Equals(obj as SimpleMap);

    public override int GetHashCode() => ComponentMaps.DictionaryHashCode(_map);

    public override string ToString() =>
        "{" + string.Join(", ", _map.Select(static pair => pair.Key + "=" + pair.Value)) + "}";
}

internal sealed class CompositeMap : DataComponentMap
{
    private readonly DataComponentMap _prototype;
    private readonly DataComponentMap _overrides;

    public CompositeMap(DataComponentMap prototype, DataComponentMap overrides)
    {
        _prototype = prototype;
        _overrides = overrides;
    }

    public object? GetUntyped(DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _overrides.GetUntyped(type) ?? _prototype.GetUntyped(type);
    }

    public IReadOnlySet<DataComponentType> KeySet()
    {
        var keys = new HashSet<DataComponentType>(_prototype.KeySet());
        keys.UnionWith(_overrides.KeySet());
        return keys;
    }

    public IEnumerator<ITypedDataComponent> GetEnumerator()
    {
        foreach (DataComponentType type in KeySet())
        {
            yield return type.CreateTypedComponent(GetUntyped(type));
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal sealed class FilteredMap : DataComponentMap
{
    private readonly DataComponentMap _parent;
    private readonly Func<DataComponentType, bool> _predicate;

    public FilteredMap(DataComponentMap parent, Func<DataComponentType, bool> predicate)
    {
        _parent = parent;
        _predicate = predicate;
    }

    public object? GetUntyped(DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _predicate(type) ? _parent.GetUntyped(type) : null;
    }

    public IReadOnlySet<DataComponentType> KeySet()
    {
        var keys = new HashSet<DataComponentType>();
        foreach (DataComponentType type in _parent.KeySet())
        {
            if (_predicate(type))
            {
                keys.Add(type);
            }
        }

        return keys;
    }

    public IEnumerator<ITypedDataComponent> GetEnumerator()
    {
        foreach (DataComponentType type in KeySet())
        {
            yield return type.CreateTypedComponent(GetUntyped(type));
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
