using System.Globalization;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Integer block state property with a contiguous range of values.
/// Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.IntegerProperty</c>.
/// </summary>
public sealed class IntegerProperty : Property<int>
{
    private readonly IReadOnlyList<int> _values;
    private readonly int _min;
    private readonly int _max;

    private IntegerProperty(string name, int min, int max) : base(name)
    {
        if (min < 0)
        {
            throw new ArgumentException("Min value of " + name + " must be 0 or greater");
        }

        if (max <= min)
        {
            throw new ArgumentException("Max value of " + name + " must be greater than min (" + min + ")");
        }

        _min = min;
        _max = max;

        // Java IntStream.range(min, max + 1) wraps max + 1 at int.MaxValue.
        int exclusiveMax = unchecked(max + 1);
        if (exclusiveMax <= min)
        {
            _values = Array.Empty<int>();
        }
        else
        {
            int count = unchecked(exclusiveMax - min);
            var values = new int[count];
            for (int i = 0; i < count; i++)
            {
                values[i] = unchecked(min + i);
            }

            _values = Array.AsReadOnly(values);
        }
    }

    public static IntegerProperty Create(string name, int min, int max) => new(name, min, max);

    public override IReadOnlyList<int> GetPossibleValues() => _values;

    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj)
        || (obj is IntegerProperty that
            && base.Equals(obj)
            && _values.SequenceEqual(that._values));

    public override int GetHashCode() => base.GetHashCode();

    public override int GenerateHashCode() =>
        unchecked(31 * base.GenerateHashCode() + JavaListHash(_values));

    public override Optional<int> GetValue(string name)
    {
        int value = Mth.GetInt(name, -1);
        return value >= _min && value <= _max
            ? Optional<int>.Of(value)
            : Optional<int>.Empty;
    }

    public override string GetName(int value) => value.ToString(CultureInfo.InvariantCulture);

    public override int GetInternalIndex(int value) =>
        value <= _max ? unchecked(value - _min) : -1;
}
