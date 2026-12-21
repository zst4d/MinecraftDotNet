namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Minimal growable list of doubles used by voxel shapes.
/// Partial port of the fastutil <c>DoubleArrayList</c> API used by Java 26.3 shapes.
/// </summary>
public sealed class DoubleArrayList : DoubleList
{
    private double[] _values;
    private int _size;

    public DoubleArrayList(int capacity)
    {
        if (capacity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be non-negative.");
        }

        _values = new double[capacity];
    }

    public DoubleArrayList(double[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        _values = (double[])values.Clone();
        _size = values.Length;
    }

    private DoubleArrayList(double[] values, int length, bool copy)
    {
        ArgumentNullException.ThrowIfNull(values);
        _values = copy ? (double[])values.Clone() : values;
        _size = length;
    }

    public static DoubleArrayList Wrap(double[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new DoubleArrayList(values, values.Length, copy: false);
    }

    public static DoubleArrayList Wrap(double[] values, int length)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (length < 0 || length > values.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(length), length, null);
        }

        return new DoubleArrayList(values, length, copy: false);
    }

    public override int Size => _size;

    public override double GetDouble(int index)
    {
        if ((uint)index >= (uint)_size)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, null);
        }

        return _values[index];
    }

    public void Add(double value)
    {
        if (_size == _values.Length)
        {
            int newCapacity = _values.Length == 0 ? 1 : checked(_values.Length * 2);
            Array.Resize(ref _values, newCapacity);
        }

        _values[_size++] = value;
    }
}
