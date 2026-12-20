using System.Globalization;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Level.Block.State;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Untyped base for block state properties. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.Property</c>.
/// </summary>
/// <remarks>
/// C# has no Java wildcard <c>Property&lt;?&gt;</c>, so this base carries the
/// untyped state-holder and definition connections and <see cref="Property{T}"/>
/// carries the typed API. Possible values replace Java's <c>Comparable&lt;T&gt;</c>
/// bound because ported enum-like types are classes.
/// </remarks>
public abstract class Property
{
    private readonly Type _valueType;
    private readonly string _name;
    private int? _hashCode;

    protected Property(string name, Type valueType)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(valueType);
        _name = name;
        _valueType = valueType;
    }

    public string GetName() => _name;

    public Type GetValueClass() => _valueType;

    internal abstract IReadOnlyList<object> GetPossibleValuesAsObjects();

    internal abstract string GetValueNameAsObject(object value);

    internal abstract int GetInternalIndexAsObject(object value);

    internal abstract IPropertyValue CreateValueObject(object value);

    internal abstract MapCodec<S> AppendPropertyCodec<O, S>(MapCodec<S> codec, Func<S> defaultState, string name)
        where S : StateHolder<O, S>;

    internal abstract S CopyValueToState<O, S>(StateHolder<O, S> from, StateHolder<O, S> to)
        where S : StateHolder<O, S>;

    public virtual int GenerateHashCode() =>
        unchecked(31 * _valueType.GetHashCode() + JavaStringHash(_name));

    public override int GetHashCode()
    {
        int? hashCode = _hashCode;
        if (hashCode is null)
        {
            hashCode = GenerateHashCode();
            _hashCode = hashCode;
        }

        return hashCode.Value;
    }

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        return obj is Property that
            && _valueType == that._valueType
            && string.Equals(_name, that._name, StringComparison.Ordinal);
    }

    public abstract override string ToString();

    internal static string FormatValue(object? value) => value switch
    {
        null => "null",
        bool boolean => boolean ? "true" : "false",
        string text => text,
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "null",
    };

    internal static int JavaValueHashCode(object? value) => value switch
    {
        null => 0,
        bool boolean => boolean ? 1231 : 1237,
        string text => JavaStringHash(text),
        int integer => integer,
        _ => value.GetHashCode(),
    };

    internal static int JavaListHash<T>(IEnumerable<T> values)
    {
        int hash = 1;
        foreach (T value in values)
        {
            hash = unchecked(31 * hash + JavaValueHashCode(value));
        }

        return hash;
    }

    internal static string GetJavaClassName(Type type)
    {
        if (type == typeof(bool))
        {
            return "java.lang.Boolean";
        }

        if (type == typeof(int))
        {
            return "java.lang.Integer";
        }

        if (type == typeof(string))
        {
            return "java.lang.String";
        }

        string ns = type.Namespace ?? string.Empty;
        string mappedNamespace;
        if (ns == "MinecraftDotNet")
        {
            mappedNamespace = "net.minecraft";
        }
        else if (ns.StartsWith("MinecraftDotNet.", StringComparison.Ordinal))
        {
            mappedNamespace = "net.minecraft." + ns["MinecraftDotNet.".Length..].ToLowerInvariant();
        }
        else
        {
            mappedNamespace = ns;
        }

        var typeNames = new List<string>();
        for (Type? current = type; current is not null; current = current.DeclaringType)
        {
            typeNames.Add(GetSimpleClassName(current));
        }

        typeNames.Reverse();
        string typeName = string.Join("$", typeNames);
        return mappedNamespace.Length == 0 ? typeName : mappedNamespace + "." + typeName;
    }

    internal static string GetSimpleClassName(Type type)
    {
        string name = type.Name;
        int tick = name.IndexOf('`');
        return tick >= 0 ? name[..tick] : name;
    }

    private static int JavaStringHash(string value)
    {
        int hash = 0;
        foreach (char character in value)
        {
            hash = unchecked(31 * hash + character);
        }

        return hash;
    }
}

/// <summary>
/// A typed block state property. Port of the Java 26.3
/// <c>Property&lt;T extends Comparable&lt;T&gt;&gt;</c>.
/// </summary>
public abstract class Property<T> : Property where T : notnull
{
    private readonly Codec<T> _codec;
    private readonly Codec<PropertyValue<T>> _valueCodec;

    protected Property(string name) : base(name, typeof(T))
    {
        _codec = Serialization.Codec.String.ComapFlatMap(
            valueName =>
            {
                Optional<T> value = GetValue(valueName);
                return value.IsPresent
                    ? DataResult<T>.Success(value.Value)
                    : DataResult<T>.Error(() => "Unable to read property: " + this + " with value: " + valueName);
            },
            value => GetName(value));
        _valueCodec = _codec.Xmap(
            value => Value(value),
            propertyValue => propertyValue.Value);
    }

    public PropertyValue<T> Value(T value) => new(this, value);

    public PropertyValue<T> Value<O, S>(StateHolder<O, S> stateHolder) where S : StateHolder<O, S> =>
        new(this, stateHolder.GetValue(this));

    public IEnumerable<PropertyValue<T>> GetAllValues()
    {
        foreach (T value in GetPossibleValues())
        {
            yield return Value(value);
        }
    }

    public Codec<T> Codec() => _codec;

    public Codec<PropertyValue<T>> ValueCodec() => _valueCodec;

    public abstract IReadOnlyList<T> GetPossibleValues();

    public abstract string GetName(T value);

    public abstract Optional<T> GetValue(string name);

    public abstract int GetInternalIndex(T value);

    public virtual bool ContainsPossibleValue(T value) =>
        GetPossibleValues().Contains(value, EqualityComparer<T>.Default);

    public DataResult<S> ParseValue<U, S>(DynamicOps<U> ops, S state, U value)
        where S : IStateHolder<S>
    {
        ArgumentNullException.ThrowIfNull(ops);
        ArgumentNullException.ThrowIfNull(state);
        DataResult<T> parsed = _codec.Parse(ops, value);
        return parsed.Map(parsedValue => state.SetValue(this, parsedValue)).SetPartial(state);
    }

    public override string ToString()
    {
        string values = string.Join(", ", GetPossibleValues().Select(static value => FormatValue(value)));
        return GetSimpleClassName(GetType())
            + "{name=" + GetName()
            + ", clazz=class " + GetJavaClassName(GetValueClass())
            + ", values=[" + values + "]}";
    }

    internal override IReadOnlyList<object> GetPossibleValuesAsObjects()
    {
        IReadOnlyList<T> possibleValues = GetPossibleValues();
        var result = new object[possibleValues.Count];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = possibleValues[i];
        }

        return result;
    }

    internal override string GetValueNameAsObject(object value) => GetName((T)value);

    internal override int GetInternalIndexAsObject(object value) => GetInternalIndex((T)value);

    internal override IPropertyValue CreateValueObject(object value) => Value((T)value);

    internal override MapCodec<S> AppendPropertyCodec<O, S>(MapCodec<S> codec, Func<S> defaultState, string name) =>
        Serialization.Codec.MapPair(
                codec,
                ValueCodec()
                    .FieldOf(name)
                    .OrElseGet(static _ => { }, () => Value(defaultState())))
            .Xmap(
                pair => pair.First.SetValue(this, pair.Second.Value),
                state => Pair<S, PropertyValue<T>>.Of(state, Value(state)));

    internal override S CopyValueToState<O, S>(StateHolder<O, S> from, StateHolder<O, S> to) =>
        to.TrySetValue(this, from.GetValue(this));
}

/// <summary>Untyped view of a block state property value.</summary>
public interface IPropertyValue
{
    Property Property { get; }

    object? Value { get; }

    string ValueName();
}

/// <summary>
/// A property value, matching Java <c>Property.Value&lt;T&gt;</c>. Named
/// <see cref="PropertyValue{T}"/> because a nested C# <c>Value</c> type
/// cannot also declare a <c>Value</c> member.
/// </summary>
public sealed class PropertyValue<T> : IPropertyValue, IEquatable<PropertyValue<T>> where T : notnull
{
    public PropertyValue(Property<T> property, T value)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (!property.ContainsPossibleValue(value))
        {
            throw new ArgumentException(
                "Value " + MinecraftDotNet.World.Level.Block.State.Properties.Property.FormatValue(value)
                + " does not belong to property " + property);
        }

        Property = property;
        Value = value;
    }

    public Property<T> Property { get; }

    public T Value { get; }

    Property IPropertyValue.Property => Property;

    object? IPropertyValue.Value => Value;

    public string ValueName() => Property.GetName(Value);

    public override string ToString() => Property.GetName() + "=" + Property.GetName(Value);

    public bool Equals(PropertyValue<T>? other) =>
        other is not null
        && Property.Equals(other.Property)
        && EqualityComparer<T>.Default.Equals(Value, other.Value);

    public override bool Equals(object? obj) => obj is PropertyValue<T> other && Equals(other);

    public override int GetHashCode() =>
        unchecked(31 * Property.GetHashCode()
            + MinecraftDotNet.World.Level.Block.State.Properties.Property.JavaValueHashCode(Value));
}
