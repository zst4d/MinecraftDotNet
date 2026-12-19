using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// Indexes holders by the values of one component type, with a lazily built
/// cache per component type.
/// Port of the Java 26.3 <c>net.minecraft.core.component.DataComponentLookup</c>.
/// </summary>
public sealed class DataComponentLookup<T>
    where T : class
{
    private readonly IEnumerable<Holder<T>> _elements;
    private readonly object _lock = new();
    private volatile Dictionary<DataComponentType, ComponentStorage> _cache = new();

    public DataComponentLookup(IEnumerable<Holder<T>> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        _elements = elements;
    }

    private ComponentStorage GetOrCreateStorage<C>(DataComponentType<C> type)
    {
        ArgumentNullException.ThrowIfNull(type);
        Dictionary<DataComponentType, ComponentStorage> snapshot = _cache;
        if (snapshot.TryGetValue(type, out ComponentStorage? existing))
        {
            return existing;
        }

        ComponentStorage newStorage = ScanForComponents(type);
        lock (_lock)
        {
            snapshot = _cache;
            if (snapshot.TryGetValue(type, out existing))
            {
                return existing;
            }

            var copy = new Dictionary<DataComponentType, ComponentStorage>(snapshot)
            {
                [type] = newStorage,
            };
            _cache = copy;
            return newStorage;
        }
    }

    private ComponentStorage ScanForComponents<C>(DataComponentType<C> type)
    {
        var valueToComponent = new Dictionary<object, List<Holder<T>>>();
        foreach (Holder<T> element in _elements)
        {
            Optional<C> componentValue = element.Components().Get(type);
            if (!componentValue.IsPresent)
            {
                continue;
            }

            object key = componentValue.Value!;
            if (!valueToComponent.TryGetValue(key, out List<Holder<T>>? holders))
            {
                holders = new List<Holder<T>>();
                valueToComponent.Add(key, holders);
            }

            holders.Add(element);
        }

        var all = new List<Holder<T>>();
        foreach (List<Holder<T>> holders in valueToComponent.Values)
        {
            all.AddRange(holders);
        }

        return new ComponentStorage(valueToComponent, all);
    }

    public IEnumerable<Holder<T>> FindMatching<C>(DataComponentType<C> type, Func<C, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(predicate);
        return GetOrCreateStorage(type).FindMatching(predicate);
    }

    public IReadOnlyList<Holder<T>> FindAll<C>(DataComponentType<C> type, C value)
    {
        ArgumentNullException.ThrowIfNull(type);
        return GetOrCreateStorage(type).FindAll(value);
    }

    public IReadOnlyList<Holder<T>> FindAll<C>(DataComponentType<C> type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return GetOrCreateStorage(type).All;
    }

    private sealed class ComponentStorage
    {
        private readonly Dictionary<object, List<Holder<T>>> _valueToComponent;
        private readonly List<Holder<T>> _all;

        public ComponentStorage(Dictionary<object, List<Holder<T>>> valueToComponent, List<Holder<T>> all)
        {
            _valueToComponent = valueToComponent;
            _all = all;
        }

        public IReadOnlyList<Holder<T>> All => _all;

        public IReadOnlyList<Holder<T>> FindAll(object? value)
        {
            if (value is null)
            {
                return Array.Empty<Holder<T>>();
            }

            return _valueToComponent.TryGetValue(value, out List<Holder<T>>? holders)
                ? holders
                : Array.Empty<Holder<T>>();
        }

        public IEnumerable<Holder<T>> FindMatching<C>(Func<C, bool> predicate)
        {
            foreach (KeyValuePair<object, List<Holder<T>>> entry in _valueToComponent)
            {
                if (!predicate((C)entry.Key))
                {
                    continue;
                }

                foreach (Holder<T> holder in entry.Value)
                {
                    yield return holder;
                }
            }
        }
    }
}
