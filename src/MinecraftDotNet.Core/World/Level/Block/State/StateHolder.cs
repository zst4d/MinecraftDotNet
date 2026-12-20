using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Level.Block.State.Properties;

namespace MinecraftDotNet.World.Level.Block.State;

/// <summary>
/// Self-typed state holder boundary used where Java writes
/// <c>StateHolder&lt;?, S&gt;</c>.
/// </summary>
public interface IStateHolder<TSelf> where TSelf : IStateHolder<TSelf>
{
    TSelf SetValue<T>(Property<T> property, T value) where T : notnull;
}

/// <summary>
/// Base for block states: owns a property-to-value mapping and the neighbor
/// table used for state transitions. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.StateHolder</c>.
/// </summary>
/// <remarks>
/// Property lookup uses reference identity, matching Java's <c>==</c> checks.
/// Equality and hash code are left as reference equality/hash, matching Java's
/// final overrides of <c>Object.equals</c> and <c>Object.hashCode</c>.
/// </remarks>
public abstract class StateHolder<O, S> : IStateHolder<S> where S : StateHolder<O, S>
{
    public const string IdTag = "id";
    public const string PropertiesTag = "properties";

    protected readonly O Owner;
    private readonly Property[] _propertyKeys;
    private readonly object[] _propertyValues;
    private S[][]? _neighbors;

    protected StateHolder(O owner, Property[] propertyKeys, object[] propertyValues)
    {
        ArgumentNullException.ThrowIfNull(propertyKeys);
        ArgumentNullException.ThrowIfNull(propertyValues);
        if (propertyKeys.Length != propertyValues.Length)
        {
            throw new ArgumentException("Property keys and values must have the same length");
        }

        Owner = owner;
        _propertyKeys = propertyKeys;
        _propertyValues = propertyValues;
    }

    public S Cycle<T>(Property<T> property) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(property);
        return SetValue(property, FindNextInCollection(property.GetPossibleValues(), GetValue(property)));
    }

    protected static T FindNextInCollection<T>(IReadOnlyList<T> values, T current)
    {
        int nextIndex = IndexOf(values, current) + 1;
        return nextIndex == values.Count ? values[0] : values[nextIndex];
    }

    public override string ToString()
    {
        string owner = Property.FormatValue(Owner);
        if (IsSingletonState())
        {
            return owner;
        }

        return owner + "[" + string.Join(",", GetValues().Select(static value => value.ToString())) + "]";
    }

    public IReadOnlyList<Property> GetProperties()
    {
        var copy = new Property[_propertyKeys.Length];
        Array.Copy(_propertyKeys, copy, copy.Length);
        return Array.AsReadOnly(copy);
    }

    private int ValueIndex(Property? property)
    {
        for (int i = 0; i < _propertyKeys.Length; i++)
        {
            if (ReferenceEquals(_propertyKeys[i], property))
            {
                return i;
            }
        }

        return -1;
    }

    public bool HasProperty(Property? property) => ValueIndex(property) != -1;

    private bool TryGetNullableValue<T>(Property<T> property, out T value) where T : notnull
    {
        int index = ValueIndex(property);
        if (index == -1)
        {
            value = default!;
            return false;
        }

        value = (T)_propertyValues[index];
        return true;
    }

    public T GetValue<T>(Property<T> property) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(property);
        if (!TryGetNullableValue(property, out T value))
        {
            throw new ArgumentException(
                "Cannot get property " + property + " as it does not exist in " + Property.FormatValue(Owner));
        }

        return value;
    }

    public Optional<T> GetOptionalValue<T>(Property<T> property) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(property);
        return TryGetNullableValue(property, out T value)
            ? Optional<T>.Of(value)
            : Optional<T>.Empty;
    }

    public T GetValueOrElse<T>(Property<T> property, T defaultValue) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(property);
        if (TryGetNullableValue(property, out T value))
        {
            return value;
        }

        ArgumentNullException.ThrowIfNull(defaultValue);
        return defaultValue;
    }

    public S SetValue<T>(Property<T> property, T value) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(property);
        int index = ValueIndex(property);
        if (index == -1)
        {
            throw new ArgumentException(
                "Cannot set property " + property + " as it does not exist in " + Property.FormatValue(Owner));
        }

        return SetValueInternal(property, index, value);
    }

    public S TrySetValue<T>(Property<T> property, T value) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(property);
        int index = ValueIndex(property);
        return index == -1 ? (S)this : SetValueInternal(property, index, value);
    }

    private S SetValueInternal<T>(Property<T> property, int propertyIndex, T value) where T : notnull
    {
        int valueIndex = property.GetInternalIndex(value);
        if (valueIndex < 0)
        {
            throw new ArgumentException(
                "Cannot set property " + property + " to " + Property.FormatValue(value)
                + " on " + Property.FormatValue(Owner) + ", it is not an allowed value");
        }

        return _neighbors![propertyIndex][valueIndex];
    }

    internal void InitializeNeighbors(S[][] neighbors)
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        if (_neighbors is not null)
        {
            throw new InvalidOperationException();
        }

        _neighbors = neighbors;
    }

    public bool IsSingletonState() => _propertyKeys.Length == 0;

    public IEnumerable<IPropertyValue> GetValues()
    {
        for (int i = 0; i < _propertyKeys.Length; i++)
        {
            yield return _propertyKeys[i].CreateValueObject(_propertyValues[i]);
        }
    }

    protected static Serialization.Codec<S> Codec(
        Serialization.Codec<O> ownerCodec,
        Func<O, S> defaultState,
        Func<O, StateDefinition<O, S>> stateDefinition)
    {
        ArgumentNullException.ThrowIfNull(ownerCodec);
        ArgumentNullException.ThrowIfNull(defaultState);
        ArgumentNullException.ThrowIfNull(stateDefinition);
        return ownerCodec.Dispatch(
            IdTag,
            state => state.Owner,
            owner =>
            {
                StateDefinition<O, S> definition = stateDefinition(owner);
                S defaultValue = defaultState(owner);
                return definition.IsSingletonState()
                    ? MapCodec.Unit(defaultValue)
                    : definition.PropertiesCodec()
                        .Codec()
                        .LenientOptionalFieldOf(PropertiesTag)
                        .Xmap(
                            optional => optional.OrElse(defaultValue),
                            value => Optional<S>.Of(value));
            });
    }

    private static int IndexOf<T>(IReadOnlyList<T> values, T current)
    {
        for (int i = 0; i < values.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(values[i], current))
            {
                return i;
            }
        }

        return -1;
    }
}
