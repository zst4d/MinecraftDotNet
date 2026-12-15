namespace MinecraftDotNet.Core;

/// <summary>
/// An immutable integer triple <c>(x, y, z)</c>.
/// Port of the Java 26.3 <c>net.minecraft.core.Vec3i</c>.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates are protected-mutable for subclasses, as in Java: normal instances
/// are immutable, and <c>BlockPos.MutableBlockPos</c> changes them through the
/// protected setters.
/// </para>
/// <para>
/// Equality compares coordinates across the whole <c>Vec3i</c> hierarchy, as Java
/// <c>instanceof Vec3i</c> does: a <see cref="BlockPos"/> equals a <see cref="Vec3i"/>
/// with the same coordinates, and both share the same hash code.
/// </para>
/// <para>
/// <c>GetHashCode</c> and <c>CompareTo</c> use the same arithmetic as Java.
/// Null arguments throw <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>.
/// </para>
/// <para>
/// Not yet ported: codecs, distance helpers, <c>cross</c>, <c>closerThan</c>
/// and JOML interop. See <c>docs/COMPATIBILITY.md</c>.
/// </para>
/// </remarks>
public class Vec3i : IEquatable<Vec3i>, IComparable<Vec3i>
{
    public static readonly Vec3i ZERO = new(0, 0, 0);

    private int _x;
    private int _y;
    private int _z;

    public Vec3i(int x, int y, int z)
    {
        _x = x;
        _y = y;
        _z = z;
    }

    public int X => _x;

    public int Y => _y;

    public int Z => _z;

    protected virtual Vec3i SetX(int x)
    {
        _x = x;
        return this;
    }

    protected virtual Vec3i SetY(int y)
    {
        _y = y;
        return this;
    }

    protected virtual Vec3i SetZ(int z)
    {
        _z = z;
        return this;
    }

    public virtual Vec3i Offset(int x, int y, int z) =>
        x == 0 && y == 0 && z == 0 ? this : new Vec3i(X + x, Y + y, Z + z);

    public virtual Vec3i Offset(Vec3i vec)
    {
        ArgumentNullException.ThrowIfNull(vec);
        return Offset(vec.X, vec.Y, vec.Z);
    }

    public virtual Vec3i Subtract(Vec3i vec)
    {
        ArgumentNullException.ThrowIfNull(vec);
        return Offset(-vec.X, -vec.Y, -vec.Z);
    }

    public virtual Vec3i Multiply(int scale)
    {
        if (scale == 1)
        {
            return this;
        }

        return scale == 0 ? ZERO : new Vec3i(X * scale, Y * scale, Z * scale);
    }

    public Vec3i Multiply(int xScale, int yScale, int zScale) =>
        new(X * xScale, Y * yScale, Z * zScale);

    public virtual Vec3i Above() => Above(1);

    public virtual Vec3i Above(int steps) => Relative(Direction.Up, steps);

    public virtual Vec3i Below() => Below(1);

    public virtual Vec3i Below(int steps) => Relative(Direction.Down, steps);

    public virtual Vec3i North() => North(1);

    public virtual Vec3i North(int steps) => Relative(Direction.North, steps);

    public virtual Vec3i South() => South(1);

    public virtual Vec3i South(int steps) => Relative(Direction.South, steps);

    public virtual Vec3i West() => West(1);

    public virtual Vec3i West(int steps) => Relative(Direction.West, steps);

    public virtual Vec3i East() => East(1);

    public virtual Vec3i East(int steps) => Relative(Direction.East, steps);

    public virtual Vec3i Relative(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        return Relative(direction, 1);
    }

    public virtual Vec3i Relative(Direction direction, int steps)
    {
        ArgumentNullException.ThrowIfNull(direction);
        return steps == 0
            ? this
            : new Vec3i(X + direction.GetStepX() * steps, Y + direction.GetStepY() * steps, Z + direction.GetStepZ() * steps);
    }

    public virtual Vec3i Relative(Direction.Axis axis, int steps)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (steps == 0)
        {
            return this;
        }

        int xStep = ReferenceEquals(axis, Direction.Axis.X) ? steps : 0;
        int yStep = ReferenceEquals(axis, Direction.Axis.Y) ? steps : 0;
        int zStep = ReferenceEquals(axis, Direction.Axis.Z) ? steps : 0;
        return new Vec3i(X + xStep, Y + yStep, Z + zStep);
    }

    public int Get(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return axis.Choose(X, Y, Z);
    }

    public virtual bool Equals(Vec3i? other) =>
        other is not null && X == other.X && Y == other.Y && Z == other.Z;

    public override bool Equals(object? obj) => Equals(obj as Vec3i);

    public override int GetHashCode() => unchecked((Y + Z * 31) * 31 + X);

    /// <summary>
    /// Compares by Y, then Z, then X, with the same difference values as Java 26.3.
    /// </summary>
    public int CompareTo(Vec3i? other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Y == other.Y)
        {
            return Z == other.Z ? unchecked(X - other.X) : unchecked(Z - other.Z);
        }

        return unchecked(Y - other.Y);
    }

    public override string ToString() => $"{GetType().Name}{{x={X}, y={Y}, z={Z}}}";

    public string ToShortString() => $"{X}, {Y}, {Z}";
}
