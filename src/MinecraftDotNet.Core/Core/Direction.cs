using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core;

/// <summary>
/// One of the six axis-aligned directions.
/// Partial port of the Java 26.3 <c>net.minecraft.core.Direction</c>.
/// </summary>
/// <remarks>
/// Ported: the six values, step vectors, axes, opposite pairs, 3D/2D data values,
/// clockwise and counter-clockwise turns (around Y, or around a given axis), and
/// nearest-direction lookups (<see cref="GetNearest(int, int, int, Direction?)"/>,
/// <see cref="GetNearest(Vec3i, Direction?)"/>,
/// <see cref="GetApproximateNearest(float, float, float)"/>).
/// Java <c>IllegalStateException</c> becomes <see cref="InvalidOperationException"/>.
/// Not yet ported: codecs, <c>byName</c>, Y-rotation angle helpers, <c>Plane</c>,
/// <c>getRotation</c>/<c>rotate(Matrix4fc)</c>, entity helpers, random pickers and
/// JOML/<c>Vec3</c> overloads. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class Direction : Directional, StringRepresentable
{
    /// <summary>Port of <c>Direction.Axis</c>.</summary>
    public sealed class Axis : StringRepresentable
    {
        public static readonly Axis X = new("x", 0);
        public static readonly Axis Y = new("y", 1);
        public static readonly Axis Z = new("z", 2);

        private readonly string _name;
        private readonly int _ordinal;

        private Axis(string name, int ordinal)
        {
            _name = name;
            _ordinal = ordinal;
        }

        public string GetName() => _name;

        public string GetSerializedName() => _name;

        /// <summary>Java enum ordinal: X = 0, Y = 1, Z = 2.</summary>
        public int Ordinal => _ordinal;

        public bool IsVertical() => ReferenceEquals(this, Y);

        public bool IsHorizontal() => ReferenceEquals(this, X) || ReferenceEquals(this, Z);

        public Direction GetPositive() =>
            ReferenceEquals(this, X) ? Direction.East
            : ReferenceEquals(this, Y) ? Direction.Up
            : Direction.South;

        public Direction GetNegative() =>
            ReferenceEquals(this, X) ? Direction.West
            : ReferenceEquals(this, Y) ? Direction.Down
            : Direction.North;

        public int Choose(int x, int y, int z) =>
            ReferenceEquals(this, X) ? x
            : ReferenceEquals(this, Y) ? y
            : z;

        public double Choose(double x, double y, double z) =>
            ReferenceEquals(this, X) ? x
            : ReferenceEquals(this, Y) ? y
            : z;

        public override string ToString() => _name;
    }

    /// <summary>Port of <c>Direction.AxisDirection</c>.</summary>
    public sealed class AxisDirection
    {
        public static readonly AxisDirection Positive = new(1, "Towards positive");
        public static readonly AxisDirection Negative = new(-1, "Towards negative");

        private readonly int _step;
        private readonly string _name;

        private AxisDirection(int step, string name)
        {
            _step = step;
            _name = name;
        }

        public int GetStep() => _step;

        public string GetName() => _name;

        public AxisDirection Opposite() => ReferenceEquals(this, Positive) ? Negative : Positive;

        public override string ToString() => _name;
    }

    public static readonly Direction Down = new(0, 0, 1, -1, "down", AxisDirection.Negative, Axis.Y, new Vec3i(0, -1, 0));
    public static readonly Direction Up = new(1, 1, 0, -1, "up", AxisDirection.Positive, Axis.Y, new Vec3i(0, 1, 0));
    public static readonly Direction North = new(2, 2, 3, 2, "north", AxisDirection.Negative, Axis.Z, new Vec3i(0, 0, -1));
    public static readonly Direction South = new(3, 3, 2, 0, "south", AxisDirection.Positive, Axis.Z, new Vec3i(0, 0, 1));
    public static readonly Direction West = new(4, 4, 5, 1, "west", AxisDirection.Negative, Axis.X, new Vec3i(-1, 0, 0));
    public static readonly Direction East = new(5, 5, 4, 3, "east", AxisDirection.Positive, Axis.X, new Vec3i(1, 0, 0));

    // Sorted by 3D data value: same order as the Java enum.
    private static readonly Direction[] By3DData = [Down, Up, North, South, West, East];

    // Horizontal directions sorted by 2D data value: SOUTH(0), WEST(1), NORTH(2), EAST(3).
    private static readonly Direction[] By2DData = [South, West, North, East];

    private readonly int _ordinal;
    private readonly int _data3d;
    private readonly int _oppositeIndex;
    private readonly int _data2d;
    private readonly string _name;
    private readonly Axis _axis;
    private readonly AxisDirection _axisDirection;
    private readonly Vec3i _normal;

    private Direction(
        int ordinal,
        int data3d,
        int oppositeIndex,
        int data2d,
        string name,
        AxisDirection axisDirection,
        Axis axis,
        Vec3i normal)
    {
        _ordinal = ordinal;
        _data3d = data3d;
        _oppositeIndex = oppositeIndex;
        _data2d = data2d;
        _name = name;
        _axis = axis;
        _axisDirection = axisDirection;
        _normal = normal;
    }

    /// <summary>Java enum ordinal: DOWN = 0, UP = 1, NORTH = 2, SOUTH = 3, WEST = 4, EAST = 5.</summary>
    public int Ordinal => _ordinal;

    public int Get3DDataValue() => _data3d;

    public int Get2DDataValue() => _data2d;

    public AxisDirection GetAxisDirection() => _axisDirection;

    public Direction GetOpposite() => From3DDataValue(_oppositeIndex);

    public Direction GetClockWise(Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (ReferenceEquals(axis, Axis.X))
        {
            return !ReferenceEquals(this, West) && !ReferenceEquals(this, East) ? GetClockWiseX() : this;
        }

        if (ReferenceEquals(axis, Axis.Y))
        {
            return !ReferenceEquals(this, Up) && !ReferenceEquals(this, Down) ? GetClockWise() : this;
        }

        return !ReferenceEquals(this, North) && !ReferenceEquals(this, South) ? GetClockWiseZ() : this;
    }

    public Direction GetCounterClockWise(Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (ReferenceEquals(axis, Axis.X))
        {
            return !ReferenceEquals(this, West) && !ReferenceEquals(this, East) ? GetCounterClockWiseX() : this;
        }

        if (ReferenceEquals(axis, Axis.Y))
        {
            return !ReferenceEquals(this, Up) && !ReferenceEquals(this, Down) ? GetCounterClockWise() : this;
        }

        return !ReferenceEquals(this, North) && !ReferenceEquals(this, South) ? GetCounterClockWiseZ() : this;
    }

    public Direction GetClockWise() =>
        ReferenceEquals(this, North) ? East
        : ReferenceEquals(this, South) ? West
        : ReferenceEquals(this, West) ? North
        : ReferenceEquals(this, East) ? South
        : throw new InvalidOperationException("Unable to get Y-rotated facing of " + this);

    public Direction GetCounterClockWise() =>
        ReferenceEquals(this, North) ? West
        : ReferenceEquals(this, South) ? East
        : ReferenceEquals(this, West) ? South
        : ReferenceEquals(this, East) ? North
        : throw new InvalidOperationException("Unable to get CCW facing of " + this);

    private Direction GetClockWiseX() =>
        ReferenceEquals(this, Down) ? South
        : ReferenceEquals(this, Up) ? North
        : ReferenceEquals(this, North) ? Down
        : ReferenceEquals(this, South) ? Up
        : throw new InvalidOperationException("Unable to get X-rotated facing of " + this);

    private Direction GetCounterClockWiseX() =>
        ReferenceEquals(this, Down) ? North
        : ReferenceEquals(this, Up) ? South
        : ReferenceEquals(this, North) ? Up
        : ReferenceEquals(this, South) ? Down
        : throw new InvalidOperationException("Unable to get X-rotated facing of " + this);

    private Direction GetClockWiseZ() =>
        ReferenceEquals(this, Down) ? West
        : ReferenceEquals(this, Up) ? East
        : ReferenceEquals(this, West) ? Up
        : ReferenceEquals(this, East) ? Down
        : throw new InvalidOperationException("Unable to get Z-rotated facing of " + this);

    private Direction GetCounterClockWiseZ() =>
        ReferenceEquals(this, Down) ? East
        : ReferenceEquals(this, Up) ? West
        : ReferenceEquals(this, West) ? Down
        : ReferenceEquals(this, East) ? Up
        : throw new InvalidOperationException("Unable to get Z-rotated facing of " + this);

    public Axis GetAxis() => _axis;

    public string GetName() => _name;

    public string GetSerializedName() => _name;

    public int GetStepX() => _normal.X;

    public int GetStepY() => _normal.Y;

    public int GetStepZ() => _normal.Z;

    public Vec3i GetStep() => _normal;

    public Vec3i GetUnitVec3i() => _normal;

    public override string ToString() => _name;

    public static Direction From3DDataValue(int data) =>
        By3DData[JavaAbs(data % By3DData.Length)];

    public static Direction FromAxisAndDirection(Axis axis, AxisDirection axisDirection)
    {
        ArgumentNullException.ThrowIfNull(axis);
        ArgumentNullException.ThrowIfNull(axisDirection);
        bool positive = ReferenceEquals(axisDirection, AxisDirection.Positive);
        if (ReferenceEquals(axis, Axis.X))
        {
            return positive ? East : West;
        }

        if (ReferenceEquals(axis, Axis.Y))
        {
            return positive ? Up : Down;
        }

        return positive ? South : North;
    }

    public static Direction From2DDataValue(int data) =>
        By2DData[JavaAbs(data % By2DData.Length)];

    /// <summary>
    /// Returns the direction along the axis with the strictly largest absolute
    /// component, or <paramref name="orElse"/> when there is no strict winner.
    /// </summary>
    public static Direction? GetNearest(int x, int y, int z, Direction? orElse)
    {
        int absX = JavaAbs(x);
        int absY = JavaAbs(y);
        int absZ = JavaAbs(z);
        if (absX > absZ && absX > absY)
        {
            return x < 0 ? West : East;
        }

        if (absZ > absX && absZ > absY)
        {
            return z < 0 ? North : South;
        }

        if (absY > absX && absY > absZ)
        {
            return y < 0 ? Down : Up;
        }

        return orElse;
    }

    public static Direction? GetNearest(Vec3i vec, Direction? orElse)
    {
        ArgumentNullException.ThrowIfNull(vec);
        return GetNearest(vec.X, vec.Y, vec.Z, orElse);
    }

    public static Direction GetApproximateNearest(double dx, double dy, double dz) =>
        GetApproximateNearest((float)dx, (float)dy, (float)dz);

    /// <summary>
    /// Picks the direction with the highest dot product against the vector.
    /// Ties keep the first direction in Java enum order (DOWN, UP, NORTH, SOUTH,
    /// WEST, EAST). If no dot product exceeds <c>float.Epsilon</c>
    /// (Java <c>Float.MIN_VALUE</c>), the result is NORTH.
    /// </summary>
    public static Direction GetApproximateNearest(float dx, float dy, float dz)
    {
        Direction result = North;
        float highestDot = float.Epsilon;
        foreach (Direction direction in By3DData)
        {
            float dot = dx * direction.GetStepX() + dy * direction.GetStepY() + dz * direction.GetStepZ();
            if (dot > highestDot)
            {
                highestDot = dot;
                result = direction;
            }
        }

        return result;
    }

    // Java Math.abs(int): negation wraps instead of throwing on int.MinValue.
    private static int JavaAbs(int value) => value < 0 ? unchecked(-value) : value;
}
