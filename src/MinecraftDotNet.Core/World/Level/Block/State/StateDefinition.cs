using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Level.Block.State.Properties;

namespace MinecraftDotNet.World.Level.Block.State;

/// <summary>
/// Builds, validates, and stores all states for one owner. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.StateDefinition</c>.
/// </summary>
/// <remarks>
/// Properties are ordered by name (ordinal) and states are generated in
/// Guava's Cartesian-product order, with the last property varying fastest.
/// States share neighbor tables through a pivot cache, matching Java.
/// </remarks>
public class StateDefinition<O, S> where S : StateHolder<O, S>
{
    public delegate S Factory(O owner, Property[] propertyKeys, object[] propertyValues);

    private readonly O _owner;
    private readonly Property[] _properties;
    private readonly SortedDictionary<string, Property> _propertiesByName;
    private readonly IReadOnlyList<S> _states;
    private readonly MapCodec<S> _propertiesCodec;

    protected StateDefinition(
        Func<O, S> defaultState,
        O owner,
        Factory factory,
        IReadOnlyDictionary<string, Property> properties)
    {
        ArgumentNullException.ThrowIfNull(defaultState);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(properties);

        _owner = owner;
        var sorted = new SortedDictionary<string, Property>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, Property> entry in properties)
        {
            sorted.Add(entry.Key, entry.Value);
        }

        _propertiesByName = sorted;
        _properties = [.. sorted.Values];
        _propertiesCodec = CreateCodec(owner, defaultState, sorted);
        _states = _properties.Length switch
        {
            0 => CreateSingletonState(owner, factory),
            1 => CreateSinglePropertyStates(owner, factory, _properties[0]),
            _ => CreateMultiPropertyStates(owner, factory, _properties),
        };
    }

    private static MapCodec<S> CreateCodec(
        O owner,
        Func<O, S> defaultState,
        SortedDictionary<string, Property> propertiesByName)
    {
        Func<S> defaultSupplier = () => defaultState(owner);
        MapCodec<S> codec = MapCodec.Unit(defaultSupplier);
        foreach (KeyValuePair<string, Property> entry in propertiesByName)
        {
            codec = entry.Value.AppendPropertyCodec<O, S>(codec, defaultSupplier, entry.Key);
        }

        return codec;
    }

    private static IReadOnlyList<S> CreateSingletonState(O owner, Factory factory)
    {
        S singletonState = factory(owner, Array.Empty<Property>(), Array.Empty<object>());
        singletonState.InitializeNeighbors(Array.Empty<S[]>());
        return Array.AsReadOnly([singletonState]);
    }

    private static IReadOnlyList<S> CreateSinglePropertyStates(O owner, Factory factory, Property property)
    {
        Property[] propertyKeys = [property];
        IReadOnlyList<object> propertyValues = property.GetPossibleValuesAsObjects();
        int valueCount = propertyValues.Count;
        var states = new S[valueCount];
        var propertyNeighbours = new S[valueCount];
        S[][] neighbours = [propertyNeighbours];

        for (int i = 0; i < valueCount; i++)
        {
            object propertyValue = propertyValues[i];
            S blockState = factory(owner, propertyKeys, [propertyValue]);
            states[i] = blockState;
            propertyNeighbours[i] = blockState;
            blockState.InitializeNeighbors(neighbours);
        }

        return Array.AsReadOnly(states);
    }

    private static IReadOnlyList<S> CreateMultiPropertyStates(O owner, Factory factory, Property[] propertyKeys)
    {
        var allPropertyValues = new List<IReadOnlyList<object>>(propertyKeys.Length);
        foreach (Property property in propertyKeys)
        {
            allPropertyValues.Add(property.GetPossibleValuesAsObjects());
        }

        List<object[]> stateValues = CartesianProduct(allPropertyValues);
        var statesByValues = new Dictionary<List<object>, S>(ObjectListComparer.Instance);
        var states = new S[stateValues.Count];

        for (int i = 0; i < stateValues.Count; i++)
        {
            object[] values = stateValues[i];
            var valuesCopy = new List<object>(values);
            S blockState = factory(owner, propertyKeys, valuesCopy.ToArray());
            statesByValues[valuesCopy] = blockState;
            states[i] = blockState;
        }

        var stateCollection = new StateCollection(
            statesByValues,
            new Dictionary<List<object>, S[]>(ObjectListComparer.Instance));
        foreach (KeyValuePair<List<object>, S> entry in statesByValues)
        {
            entry.Value.InitializeNeighbors(stateCollection.FillNeighborsForState(propertyKeys, entry.Key));
        }

        return Array.AsReadOnly(states);
    }

    private static List<object[]> CartesianProduct(List<IReadOnlyList<object>> axes)
    {
        var result = new List<object[]>();
        if (axes.Count == 0)
        {
            result.Add(Array.Empty<object>());
            return result;
        }

        foreach (IReadOnlyList<object> axis in axes)
        {
            if (axis.Count == 0)
            {
                return result;
            }
        }

        int axisCount = axes.Count;
        var indices = new int[axisCount];
        while (true)
        {
            var combination = new object[axisCount];
            for (int i = 0; i < axisCount; i++)
            {
                combination[i] = axes[i][indices[i]];
            }

            result.Add(combination);

            int position = axisCount - 1;
            while (position >= 0)
            {
                indices[position]++;
                if (indices[position] < axes[position].Count)
                {
                    break;
                }

                indices[position] = 0;
                position--;
            }

            if (position < 0)
            {
                return result;
            }
        }
    }

    public IReadOnlyList<S> GetPossibleStates() => _states;

    public S Any() => _states[0];

    public MapCodec<S> PropertiesCodec() => _propertiesCodec;

    public O GetOwner() => _owner;

    public IReadOnlyList<Property> GetProperties() => Array.AsReadOnly(_properties);

    public override string ToString()
    {
        string propertyNames = string.Join(", ", _propertiesByName.Keys);
        return Property.GetSimpleClassName(GetType())
            + "{block=" + Property.FormatValue(_owner)
            + ", properties=[" + propertyNames + "]}";
    }

    public Property? GetProperty(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _propertiesByName.TryGetValue(name, out Property? property) ? property : null;
    }

    public bool IsSingletonState() => _properties.Length == 0;

    private static bool IsValidName(string name)
    {
        if (name.Length == 0)
        {
            return false;
        }

        foreach (char character in name)
        {
            if (!((character >= 'a' && character <= 'z')
                || (character >= '0' && character <= '9')
                || character == '_'))
            {
                return false;
            }
        }

        return true;
    }

    public sealed class Builder
    {
        private readonly O _owner;
        private readonly Dictionary<string, Property> _properties = new();

        public Builder(O owner)
        {
            _owner = owner;
        }

        public Builder Add(params Property[] properties)
        {
            ArgumentNullException.ThrowIfNull(properties);
            foreach (Property property in properties)
            {
                ValidateProperty(property);
                _properties[property.GetName()] = property;
            }

            return this;
        }

        private void ValidateProperty(Property property)
        {
            ArgumentNullException.ThrowIfNull(property);
            string owner = Property.FormatValue(_owner);
            string name = property.GetName();
            if (!IsValidName(name))
            {
                throw new ArgumentException(owner + " has invalidly named property: " + name);
            }

            IReadOnlyList<object> values = property.GetPossibleValuesAsObjects();
            if (values.Count <= 1)
            {
                throw new ArgumentException(owner + " attempted use property " + name + " with <= 1 possible values");
            }

            foreach (object value in values)
            {
                string valueName = property.GetValueNameAsObject(value);
                if (!IsValidName(valueName))
                {
                    throw new ArgumentException(
                        owner + " has property: " + name + " with invalidly named value: " + valueName);
                }
            }

            if (_properties.ContainsKey(name))
            {
                throw new ArgumentException(owner + " has duplicate property: " + name);
            }
        }

        public StateDefinition<O, S> Create(Func<O, S> defaultState, Factory factory)
        {
            ArgumentNullException.ThrowIfNull(defaultState);
            ArgumentNullException.ThrowIfNull(factory);
            return new StateDefinition<O, S>(defaultState, _owner, factory, _properties);
        }
    }

    private sealed class StateCollection
    {
        private static readonly object Wildcard = new();
        private readonly Dictionary<List<object>, S> _statesByValues;
        private readonly Dictionary<List<object>, S[]> _statesByPivotCache;

        public StateCollection(
            Dictionary<List<object>, S> statesByValues,
            Dictionary<List<object>, S[]> statesByPivotCache)
        {
            _statesByValues = statesByValues;
            _statesByPivotCache = statesByPivotCache;
        }

        public S[][] FillNeighborsForState(Property[] propertyKeys, List<object> propertyValues)
        {
            S[][] neighbors = new S[propertyKeys.Length][];
            var valuesKey = new List<object>(propertyValues);
            for (int i = 0; i < propertyKeys.Length; i++)
            {
                neighbors[i] = FillStatesForPivot(valuesKey, propertyKeys[i], i);
            }

            return neighbors;
        }

        private S[] FillStatesForPivot(List<object> valuesKey, Property pivot, int pivotIndex)
        {
            object ownPivotValue = valuesKey[pivotIndex];
            valuesKey[pivotIndex] = Wildcard;
            try
            {
                if (_statesByPivotCache.TryGetValue(valuesKey, out S[]? cachedResult))
                {
                    return cachedResult;
                }

                S[] neighbourStatesForPivot = ComputeStatesForPivot(valuesKey, pivot, pivotIndex);
                valuesKey[pivotIndex] = Wildcard;
                _statesByPivotCache[new List<object>(valuesKey)] = neighbourStatesForPivot;
                return neighbourStatesForPivot;
            }
            finally
            {
                valuesKey[pivotIndex] = ownPivotValue;
            }
        }

        private S[] ComputeStatesForPivot(List<object> valuesKey, Property pivot, int pivotIndex)
        {
            IReadOnlyList<object> possiblePivotValues = pivot.GetPossibleValuesAsObjects();
            var result = new S[possiblePivotValues.Count];
            for (int i = 0; i < result.Length; i++)
            {
                valuesKey[pivotIndex] = possiblePivotValues[i];
                result[i] = _statesByValues.TryGetValue(valuesKey, out S? neighbourState)
                    ? neighbourState
                    : throw new InvalidOperationException("Missing state for property values");
            }

            return result;
        }
    }

    private sealed class ObjectListComparer : IEqualityComparer<List<object>>
    {
        public static readonly ObjectListComparer Instance = new();

        public bool Equals(List<object>? x, List<object>? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null || x.Count != y.Count)
            {
                return false;
            }

            for (int i = 0; i < x.Count; i++)
            {
                if (!object.Equals(x[i], y[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public int GetHashCode(List<object> obj)
        {
            int hash = 1;
            foreach (object value in obj)
            {
                hash = unchecked(31 * hash + value.GetHashCode());
            }

            return hash;
        }
    }
}
