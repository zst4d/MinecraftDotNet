namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Evenly spaced coordinates <c>0/parts .. parts/parts</c>.
/// Port of the Java 26.3 fastutil-backed <c>CubePointRange</c> used by shapes.
/// </summary>
public sealed class CubePointRange : DoubleList
{
    private readonly int _parts;

    public CubePointRange(int parts)
    {
        if (parts <= 0)
        {
            throw new ArgumentException("Need at least 1 part", nameof(parts));
        }

        _parts = parts;
    }

    public override int Size => _parts + 1;

    public override double GetDouble(int index)
    {
        if ((uint)index > (uint)_parts)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, null);
        }

        return (double)index / _parts;
    }
}
