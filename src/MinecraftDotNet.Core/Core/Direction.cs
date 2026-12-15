using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core;

/// <summary>
/// One of the six axis-aligned directions.
/// Partial port of the Java 26.3 <c>net.minecraft.core.Direction</c>.
/// </summary>
/// <remarks>
/// Only the direction values, step vectors, axes, opposite pairs and data values
/// used by <see cref="Vec3i"/> and <see cref="BlockPos"/> are ported.
/// Not yet ported: codecs, rotation helpers, nearest-direction lookups, planes,
/// entity helpers and JOML/vector interop. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class Direction : Directional, StringRepresentable
{
    /// <summary>Port of <c>Direction.Axis</c>.</summary>
    public sealed class Axis : StringRepresentable
    {
        public static readonly Axis X = new("x");
        public static readonly Axis Y = new("y");
        public static readonly Axis Z = new("z");

        private readonly string _name;

        private Axis(string name)
        {
            _name = name;
        }

        public string GetName() => _name;

        public string GetSerializedName() => _name;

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
        By3DData[MthAbs(data % By3DData.Length)];

    public static Direction From2DDataValue(int data) =>
        By2DData[MthAbs(data % By2DData.Length)];

    // Mth.abs in Java: negation wraps instead of throwing on int.MinValue.
    private static int MthAbs(int value) => value < 0 ? unchecked(-value) : value;
}
