using MinecraftDotNet.Util;
using MinecraftDotNet.World.Phys;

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
/// Ported additionally: <see cref="ByName(string?)"/>, <see cref="GetYRot(Direction)"/>,
/// <see cref="ToYRot()"/>, <see cref="FromYRot(double)"/>, <see cref="IsFacingAngle(float)"/>,
/// <see cref="AxisStepOrder(Vec3)"/>, the <see cref="Plane"/> nested type with its
/// random helpers, and <see cref="GetRandom(RandomSource)"/> /
/// <see cref="AllShuffled(RandomSource)"/> (Java <c>Util.getRandom</c> /
/// <c>Util.shuffledCopy</c> Fisher-Yates order).
/// Enum arrays: the public <c>Values</c> properties return a clone on each call,
/// as Java <c>values()</c> returns a fresh array per call. Use <see cref="ValueOf"/>
/// for the Java enum constant name (for example <c>"UP"</c>); <see cref="ByName(string?)"/>
/// looks up the serialized name (<c>"up"</c>) instead. As in Java, <see cref="ToString"/>
/// and <see cref="GetSerializedName"/> return the serialized name, not the enum name.
/// Not yet ported: codecs, <c>getRotation</c>/<c>rotate(Matrix4fc)</c> (JOML),
/// entity helpers. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class Direction : Directional, StringRepresentable
{
    /// <summary>Port of <c>Direction.Axis</c>.</summary>
    public sealed class Axis : StringRepresentable
    {
        public static readonly Axis X = new("X", "x", 0);
        public static readonly Axis Y = new("Y", "y", 1);
        public static readonly Axis Z = new("Z", "z", 2);

        private static readonly Axis[] AllValues = [X, Y, Z];

        /// <summary>Java <c>Direction.Axis.CODEC</c>.</summary>
        public static readonly StringRepresentable.EnumCodec<Axis> Codec =
            StringRepresentable.FromEnum(() => AllValues);

        private readonly string _enumName;
        private readonly string _name;
        private readonly int _ordinal;

        private Axis(string enumName, string name, int ordinal)
        {
            _enumName = enumName;
            _name = name;
            _ordinal = ordinal;
        }

        public string GetName() => _name;

        public string GetSerializedName() => _name;

        /// <summary>Java enum ordinal: X = 0, Y = 1, Z = 2.</summary>
        public int Ordinal => _ordinal;

        public bool IsVertical() => ReferenceEquals(this, Y);

        public bool IsHorizontal() => ReferenceEquals(this, X) || ReferenceEquals(this, Z);

        /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
        public static Axis[] Values => (Axis[])AllValues.Clone();

        public static Axis? ByName(string? name) =>
            StringRepresentable.ByName(AllValues, name);

        public static Axis ValueOf(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            foreach (Axis axis in AllValues)
            {
                if (axis._enumName == name) return axis;
            }
            throw new ArgumentException("No enum constant Direction.Axis." + name, nameof(name));
        }

        public static Axis GetRandom(RandomSource random) => MinecraftDotNet.Util.Util.GetRandom(AllValues, random);

        public Direction.Plane GetPlane() =>
            ReferenceEquals(this, Y) ? Direction.Plane.Vertical : Direction.Plane.Horizontal;

        public Direction[] GetDirections() => [GetPositive(), GetNegative()];

        public bool Test(Direction? input) => input is not null && ReferenceEquals(input.GetAxis(), this);

        public bool Choose(bool x, bool y, bool z) =>
            ReferenceEquals(this, X) ? x : ReferenceEquals(this, Y) ? y : z;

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

    public static readonly Direction Down = new(0, 0, 1, -1, "DOWN", "down", AxisDirection.Negative, Axis.Y, new Vec3i(0, -1, 0));
    public static readonly Direction Up = new(1, 1, 0, -1, "UP", "up", AxisDirection.Positive, Axis.Y, new Vec3i(0, 1, 0));
    public static readonly Direction North = new(2, 2, 3, 2, "NORTH", "north", AxisDirection.Negative, Axis.Z, new Vec3i(0, 0, -1));
    public static readonly Direction South = new(3, 3, 2, 0, "SOUTH", "south", AxisDirection.Positive, Axis.Z, new Vec3i(0, 0, 1));
    public static readonly Direction West = new(4, 4, 5, 1, "WEST", "west", AxisDirection.Negative, Axis.X, new Vec3i(-1, 0, 0));
    public static readonly Direction East = new(5, 5, 4, 3, "EAST", "east", AxisDirection.Positive, Axis.X, new Vec3i(1, 0, 0));

    private static readonly Direction[] AllValues = [Down, Up, North, South, West, East];
    private static readonly Direction[] By3DData = AllValues;
    private static readonly Direction[] By2DData = [South, West, North, East];
    private static readonly Axis[] YxzAxisOrder = [Axis.Y, Axis.X, Axis.Z];
    private static readonly Axis[] YzxAxisOrder = [Axis.Y, Axis.Z, Axis.X];

    /// <summary>Java <c>Direction.CODEC</c>.</summary>
    public static readonly StringRepresentable.EnumCodec<Direction> Codec =
        StringRepresentable.FromEnum(() => AllValues);

    /// <summary>Java <c>Direction.VERTICAL_CODEC</c>.</summary>
    public static readonly MinecraftDotNet.Serialization.Codec<Direction> VerticalCodec =
        Codec.Validate(static direction => direction.GetAxis().IsVertical()
            ? MinecraftDotNet.Serialization.DataResult<Direction>.Success(direction)
            : MinecraftDotNet.Serialization.DataResult<Direction>.Error(() => "Expected a vertical direction"));

    /// <summary>Java <c>Direction.LEGACY_ID_CODEC</c>.</summary>
    public static readonly MinecraftDotNet.Serialization.Codec<Direction> LegacyIdCodec =
        MinecraftDotNet.Serialization.Codec.Byte.Xmap(
            static data => From3DDataValue(data),
            static direction => unchecked((sbyte)direction.Get3DDataValue()));

    /// <summary>Java <c>Direction.LEGACY_ID_CODEC_2D</c>.</summary>
    public static readonly MinecraftDotNet.Serialization.Codec<Direction> LegacyIdCodec2D =
        MinecraftDotNet.Serialization.Codec.Byte.Xmap(
            static data => From2DDataValue(data),
            static direction => unchecked((sbyte)direction.Get2DDataValue()));

    /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
    public static Direction[] Values => (Direction[])AllValues.Clone();

    private readonly int _ordinal;
    private readonly int _data3d;
    private readonly int _oppositeIndex;
    private readonly int _data2d;
    private readonly string _enumName;
    private readonly string _name;
    private readonly Axis _axis;
    private readonly AxisDirection _axisDirection;
    private readonly Vec3i _normal;
    private readonly Vec3 _normalVec3;

    private Direction(int ordinal, int data3d, int oppositeIndex, int data2d, string enumName, string name, AxisDirection axisDirection, Axis axis, Vec3i normal)
    {
        _ordinal = ordinal;
        _data3d = data3d;
        _oppositeIndex = oppositeIndex;
        _data2d = data2d;
        _enumName = enumName;
        _name = name;
        _axisDirection = axisDirection;
        _axis = axis;
        _normal = normal;
        _normalVec3 = Vec3.AtLowerCornerOf(normal);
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

    /// <summary>Port of <c>Direction.Plane</c>: the horizontal or vertical set of directions.</summary>
    public sealed class Plane : IEnumerable<Direction>
    {
        public static readonly Plane Horizontal = new("HORIZONTAL", [North, East, South, West], [Axis.X, Axis.Z]);
        public static readonly Plane Vertical = new("VERTICAL", [Up, Down], [Axis.Y]);

        private static readonly Plane[] AllValues = [Horizontal, Vertical];

        private readonly string _enumName;
        private readonly Direction[] _faces;
        private readonly Axis[] _axes;

        private Plane(string enumName, Direction[] faces, Axis[] axes)
        {
            _enumName = enumName;
            _faces = faces;
            _axes = axes;
        }

        /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
        public static Plane[] Values => (Plane[])AllValues.Clone();

        public Direction GetRandomDirection(RandomSource random) => MinecraftDotNet.Util.Util.GetRandom(_faces, random);

        public Axis GetRandomAxis(RandomSource random) => MinecraftDotNet.Util.Util.GetRandom(_axes, random);

        public bool Test(Direction? input) =>
            input is not null && ReferenceEquals(input.GetAxis().GetPlane(), this);

        public IEnumerator<Direction> GetEnumerator() =>
            ((IEnumerable<Direction>)_faces).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        public IEnumerable<Direction> Stream() => _faces;

        public List<Direction> ShuffledCopy(RandomSource random) => MinecraftDotNet.Util.Util.ShuffledCopy(_faces, random);

        public int Length() => _faces.Length;

        public static Plane ValueOf(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            foreach (Plane plane in AllValues)
            {
                if (plane._enumName == name) return plane;
            }
            throw new ArgumentException("No enum constant Direction.Plane." + name, nameof(name));
        }

        public override string ToString() => _enumName;
    }

    public static Direction? ByName(string? name) =>
        StringRepresentable.ByName(By3DData, name);

    public static Direction ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (Direction d in AllValues)
        {
            if (d._enumName == name) return d;
        }
        throw new ArgumentException("No enum constant Direction." + name, nameof(name));
    }

    public static IEnumerable<Direction> Stream() => AllValues;

    public static Direction FromYRot(double yRot) =>
        From2DDataValue(Mth.Floor(yRot / 90.0 + 0.5) & 3);

    public float ToYRot() => (_data2d & 3) * 90;

    public static float GetYRot(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        if (ReferenceEquals(direction, North)) return 180.0F;
        if (ReferenceEquals(direction, South)) return 0.0F;
        if (ReferenceEquals(direction, West)) return 90.0F;
        if (ReferenceEquals(direction, East)) return -90.0F;
        throw new InvalidOperationException("No y-Rot for vertical axis: " + direction);
    }

    public Vec3 GetUnitVec3() => _normalVec3;

    public bool IsFacingAngle(float yAngle)
    {
        float radians = yAngle * (float)(Math.PI / 180.0);
        float dx = -Mth.Sin(radians);
        float dz = Mth.Cos(radians);
        return _normal.X * dx + _normal.Z * dz > 0.0F;
    }

    public static IReadOnlyList<Axis> AxisStepOrder(Vec3 movement) =>
        Math.Abs(movement.X) < Math.Abs(movement.Z) ? YzxAxisOrder : YxzAxisOrder;

    public static Direction GetRandom(RandomSource random) => MinecraftDotNet.Util.Util.GetRandom(AllValues, random);

    public static List<Direction> AllShuffled(RandomSource random) => MinecraftDotNet.Util.Util.ShuffledCopy(AllValues, random);

    public static Direction GetApproximateNearest(Vec3 vec) =>
        GetApproximateNearest(vec.X, vec.Y, vec.Z);

    public static Direction Get(Direction.AxisDirection axisDirection, Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axisDirection);
        ArgumentNullException.ThrowIfNull(axis);
        foreach (Direction d in By3DData)
        {
            if (ReferenceEquals(d._axisDirection, axisDirection) && ReferenceEquals(d._axis, axis)) return d;
        }
        throw new ArgumentException("No such direction: " + axisDirection + " " + axis);
    }

    // Java Math.abs(int): negation wraps instead of throwing on int.MinValue.
    private static int JavaAbs(int value) => value < 0 ? unchecked(-value) : value;
}
