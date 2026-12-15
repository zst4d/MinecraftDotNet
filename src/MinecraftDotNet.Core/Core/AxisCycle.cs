namespace MinecraftDotNet.Core;

/// <summary>
/// A cyclic permutation of the three axes: none, X→Y→Z→X (forward), or the reverse.
/// Port of the Java 26.3 <c>net.minecraft.core.AxisCycle</c>.
/// </summary>
/// <remarks>
/// The three instances match the Java enum constants in order: NONE, FORWARD, BACKWARD.
/// </remarks>
public sealed class AxisCycle
{
    public static readonly AxisCycle None = new("NONE");
    public static readonly AxisCycle Forward = new("FORWARD");
    public static readonly AxisCycle Backward = new("BACKWARD");

    public static readonly Direction.Axis[] AxisValues = [Direction.Axis.X, Direction.Axis.Y, Direction.Axis.Z];

    public static readonly AxisCycle[] Values = [None, Forward, Backward];

    private readonly string _name;

    private AxisCycle(string name)
    {
        _name = name;
    }

    public int Cycle(int x, int y, int z, Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (ReferenceEquals(this, None))
        {
            return axis.Choose(x, y, z);
        }

        if (ReferenceEquals(this, Forward))
        {
            return axis.Choose(z, x, y);
        }

        return axis.Choose(y, z, x);
    }

    public double Cycle(double x, double y, double z, Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (ReferenceEquals(this, None))
        {
            return axis.Choose(x, y, z);
        }

        if (ReferenceEquals(this, Forward))
        {
            return axis.Choose(z, x, y);
        }

        return axis.Choose(y, z, x);
    }

    public Direction.Axis Cycle(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (ReferenceEquals(this, None))
        {
            return axis;
        }

        if (ReferenceEquals(this, Forward))
        {
            return AxisValues[FloorMod(axis.Ordinal + 1, 3)];
        }

        return AxisValues[FloorMod(axis.Ordinal - 1, 3)];
    }

    public AxisCycle Inverse() =>
        ReferenceEquals(this, Forward) ? Backward
        : ReferenceEquals(this, Backward) ? Forward
        : this;

    public static AxisCycle Between(Direction.Axis from, Direction.Axis to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        return Values[FloorMod(to.Ordinal - from.Ordinal, 3)];
    }

    public override string ToString() => _name;

    private static int FloorMod(int value, int modulus)
    {
        int result = value % modulus;
        return result < 0 ? result + modulus : result;
    }
}
