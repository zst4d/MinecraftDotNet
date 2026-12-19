using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// A set of component additions and removals applied to another component map.
/// Port of the Java 26.3 <c>net.minecraft.core.component.DataComponentPatch</c>.
/// Network stream codec members are deferred until a network layer exists.
/// </summary>
public sealed class DataComponentPatch : IEquatable<DataComponentPatch>
{
    public static readonly DataComponentPatch EMPTY = new(new Dictionary<DataComponentType, object?>());

    private static readonly Codec<PatchKey> PatchKeyCodec = Serialization.Codec.String.FlatXmap(
        static key =>
        {
            bool removed = key.StartsWith('!');
            if (removed)
            {
                key = key[1..];
            }

            Identifier? id = Identifier.TryParse(key);
            DataComponentType? type = id is null ? null : BuiltInRegistries.DataComponentType.GetValue(id);
            if (type is null)
            {
                return DataResult<PatchKey>.Error(() =>
                    "No component with type: '" + (id?.ToString() ?? "null") + "'");
            }

            return type.IsTransient()
                ? DataResult<PatchKey>.Error(() => "'" + id + "' is not a persistent component")
                : DataResult<PatchKey>.Success(new PatchKey(type, removed));
        },
        static patchKey =>
        {
            Identifier? id = BuiltInRegistries.DataComponentType.GetKey(patchKey.Type);
            return id is null
                ? DataResult<string>.Error(() => "Unregistered component: " + patchKey.Type)
                : DataResult<string>.Success(patchKey.Removed ? "!" + id : id.ToString());
        });

    public static readonly Codec<DataComponentPatch> Codec =
        Serialization.Codec.DispatchedMap(
                PatchKeyCodec,
                static key => key.Removed ? Removed.UntypedCodec : key.Type.CodecOrThrowUntyped())
            .Xmap(
                static data =>
                {
                    if (data.Count == 0)
                    {
                        return EMPTY;
                    }

                    var map = new Dictionary<DataComponentType, object?>();
                    foreach (KeyValuePair<PatchKey, object?> entry in data)
                    {
                        map[entry.Key.Type] = entry.Value;
                    }

                    return new DataComponentPatch(map);
                },
                static patch =>
                {
                    var map = new Dictionary<PatchKey, object?>();
                    foreach (KeyValuePair<DataComponentType, object?> entry in patch._map)
                    {
                        if (!entry.Key.IsTransient())
                        {
                            map[new PatchKey(entry.Key, Removed.IsRemoved(entry.Value))] = entry.Value;
                        }
                    }

                    return map;
                });

    private readonly Dictionary<DataComponentType, object?> _map;

    internal DataComponentPatch(Dictionary<DataComponentType, object?> map)
    {
        _map = map;
    }

    internal Dictionary<DataComponentType, object?> RawMap => _map;

    public static Builder CreateBuilder() => new();

    public Optional<T> Get<T>(DataComponentGetter prototype, DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(prototype);
        ArgumentNullException.ThrowIfNull(type);
        object? value = GetUntypedFromPatchAndPrototype(_map, prototype, type);
        return value is null ? Optional<T>.Empty : Optional<T>.Of((T)value);
    }

    internal static object? GetUntypedFromPatchAndPrototype(
        Dictionary<DataComponentType, object?> patch,
        DataComponentGetter prototype,
        DataComponentType type)
    {
        if (patch.TryGetValue(type, out object? value) && value is not null)
        {
            return Removed.RemovedToNull(value);
        }

        return prototype.GetUntyped(type);
    }

    public int Size() => _map.Count;

    public DataComponentPatch Forget(Func<DataComponentType, bool> test)
    {
        ArgumentNullException.ThrowIfNull(test);
        if (_map.Count == 0)
        {
            return EMPTY;
        }

        var newMap = new Dictionary<DataComponentType, object?>(_map);
        foreach (DataComponentType type in newMap.Keys.Where(test).ToList())
        {
            newMap.Remove(type);
        }

        return newMap.Count == 0 ? EMPTY : new DataComponentPatch(newMap);
    }

    public bool IsEmpty() => _map.Count == 0;

    public SplitResult Split()
    {
        if (_map.Count == 0)
        {
            return SplitResult.EMPTY;
        }

        var added = new DataComponentMap.Builder();
        var removed = new HashSet<DataComponentType>();
        foreach (KeyValuePair<DataComponentType, object?> entry in _map)
        {
            if (Removed.IsNotRemoved(entry.Value))
            {
                added.SetUnchecked(entry.Key, entry.Value);
            }
            else
            {
                removed.Add(entry.Key);
            }
        }

        return new SplitResult(added.Build(), removed);
    }

    public bool Equals(DataComponentPatch? other) =>
        other is not null && ComponentMaps.DictionaryEquals(_map, other._map);

    public override bool Equals(object? obj) => Equals(obj as DataComponentPatch);

    public override int GetHashCode() => ComponentMaps.DictionaryHashCode(_map);

    public override string ToString()
    {
        var parts = new List<string>();
        foreach (KeyValuePair<DataComponentType, object?> entry in _map)
        {
            if (Removed.IsNotRemoved(entry.Value))
            {
                parts.Add(entry.Key + "=>" + entry.Value);
            }
            else
            {
                parts.Add("!" + entry.Key);
            }
        }

        return "{" + string.Join(", ", parts) + "}";
    }

    public sealed class Builder
    {
        private readonly Dictionary<DataComponentType, object?> _map = new();

        public Builder Set<T>(DataComponentType<T> type, T value)
        {
            ArgumentNullException.ThrowIfNull(type);
            _map[type] = value;
            return this;
        }

        public Builder Remove<T>(DataComponentType<T> type)
        {
            ArgumentNullException.ThrowIfNull(type);
            _map[type] = Removed.Instance;
            return this;
        }

        public Builder Set<T>(TypedDataComponent<T> component)
        {
            ArgumentNullException.ThrowIfNull(component);
            return Set(component.Type, component.Value);
        }

        public Builder Set(IEnumerable<ITypedDataComponent> components)
        {
            ArgumentNullException.ThrowIfNull(components);
            foreach (ITypedDataComponent component in components)
            {
                ArgumentNullException.ThrowIfNull(component);
                _map[component.Type] = component.Value;
            }

            return this;
        }

        public DataComponentPatch Build() =>
            _map.Count == 0 ? EMPTY : new DataComponentPatch(new Dictionary<DataComponentType, object?>(_map));
    }

    public sealed record SplitResult(DataComponentMap Added, IReadOnlySet<DataComponentType> Removed)
    {
        public static readonly SplitResult EMPTY =
            new(DataComponentMap.EMPTY, new HashSet<DataComponentType>());
    }

    private sealed record PatchKey(DataComponentType Type, bool Removed);
}
