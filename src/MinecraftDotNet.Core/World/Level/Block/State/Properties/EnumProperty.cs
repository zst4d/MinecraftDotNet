using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Enum-like block state property over <see cref="StringRepresentable"/> values.
/// Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.EnumProperty</c>.
/// </summary>
/// <remarks>
/// Java enum constants are supplied explicitly because there are no C# enum
/// ordinals shared with the ported enum-like classes. Values outside the
/// selected list map to <c>-1</c>, matching the Java ordinal table for
/// filtered-out constants.
/// </remarks>
public sealed class EnumProperty<T> : Property<T> where T : class, StringRepresentable
{
    private readonly IReadOnlyList<T> _values;
    private readonly Dictionary<string, T> _names;

    private EnumProperty(string name, IReadOnlyList<T> values) : base(name)
    {
        if (values.Count == 0)
        {
            throw new ArgumentException("Trying to make empty EnumProperty '" + name + "'");
        }

        var copy = new T[values.Count];
        for (int i = 0; i < copy.Length; i++)
        {
            copy[i] = values[i] ?? throw new ArgumentException("EnumProperty '" + name + "' contains a null value");
        }

        _names = new Dictionary<string, T>(copy.Length, StringComparer.Ordinal);
        foreach (T value in copy)
        {
            string key = value.GetSerializedName();
            if (!_names.TryAdd(key, value))
            {
                throw new ArgumentException(
                    "Multiple entries with same key: " + key + "=" + value + " and " + key + "=" + _names[key]);
            }
        }

        _values = Array.AsReadOnly(copy);
    }

    public static EnumProperty<T> Create(string name, params T[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new EnumProperty<T>(name, values);
    }

    public static EnumProperty<T> Create(string name, IReadOnlyList<T> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new EnumProperty<T>(name, values);
    }

    public static EnumProperty<T> Create(string name, T[] allValues, Func<T, bool> filter)
    {
        ArgumentNullException.ThrowIfNull(allValues);
        ArgumentNullException.ThrowIfNull(filter);
        var filtered = new List<T>();
        foreach (T value in allValues)
        {
            if (filter(value))
            {
                filtered.Add(value);
            }
        }

        return new EnumProperty<T>(name, filtered);
    }

    public override IReadOnlyList<T> GetPossibleValues() => _values;

    public override Optional<T> GetValue(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _names.TryGetValue(name, out T? value)
            ? Optional<T>.Of(value)
            : Optional<T>.Empty;
    }

    public override string GetName(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.GetSerializedName();
    }

    public override int GetInternalIndex(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        for (int i = 0; i < _values.Count; i++)
        {
            if (ReferenceEquals(_values[i], value))
            {
                return i;
            }
        }

        return -1;
    }

    public override bool ContainsPossibleValue(T value) =>
        value is not null && GetInternalIndex(value) >= 0;

    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj)
        || (obj is EnumProperty<T> that && base.Equals(obj) && ValuesEqual(_values, that._values));

    public override int GetHashCode() => base.GetHashCode();

    public override int GenerateHashCode() =>
        unchecked(31 * base.GenerateHashCode() + JavaListHash(_values));

    private static bool ValuesEqual(IReadOnlyList<T> left, IReadOnlyList<T> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int i = 0; i < left.Count; i++)
        {
            if (!ReferenceEquals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }
}
