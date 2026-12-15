namespace MinecraftDotNet.Core;

/// <summary>
/// An integer block position. Port of the Java 26.3 <c>net.minecraft.core.BlockPos</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: construction, offsets, relative moves, equality, ordering, string forms,
/// long packing (<see cref="AsLong()"/>, <see cref="Of"/>, <see cref="GetX"/>,
/// <see cref="GetY"/>, <see cref="GetZ"/>, the static <c>Offset</c> overloads),
/// <see cref="Immutable"/> and <see cref="Mutable"/>.
/// </para>
/// <para>
/// Not yet ported: <c>containing</c>, <c>min</c>/<c>max</c>, <c>getFlatIndex</c>,
/// <c>rotate</c>, <c>cross</c>, <c>atY</c>, <c>clampLocationWithin</c>,
/// iteration helpers, codecs, <c>Vec3</c> helpers, and the
/// <c>MutableBlockPos.set(AxisCycle, …)</c> / <c>rotate</c> methods that need
/// types from later slices. See <c>docs/COMPATIBILITY.md</c>.
/// </para>
/// </remarks>
public class BlockPos : Vec3i
{
    public new static readonly BlockPos ZERO = new(0, 0, 0);

    // Java: 1 + Mth.log2(Mth.smallestEncompassingPowerOfTwo(30000000)) = 1 + 24 = 25.
    public const int PackedHorizontalLength = 25;
    public const int PackedYLength = 64 - 2 * PackedHorizontalLength;
    public const int MaxHorizontalCoordinate = (1 << PackedHorizontalLength) / 2 - 1;

    private const long PackedXMask = (1L << PackedHorizontalLength) - 1L;
    private const long PackedYMask = (1L << PackedYLength) - 1L;
    private const long PackedZMask = (1L << PackedHorizontalLength) - 1L;
    private const int YOffset = 0;
    private const int ZOffset = PackedYLength;
    private const int XOffset = PackedYLength + PackedHorizontalLength;

    public BlockPos(int x, int y, int z)
        : base(x, y, z)
    {
    }

    public static long Offset(long blockNode, Direction offset)
    {
        ArgumentNullException.ThrowIfNull(offset);
        return Offset(blockNode, offset.GetStepX(), offset.GetStepY(), offset.GetStepZ());
    }

    public static long Offset(long blockNode, int stepX, int stepY, int stepZ) =>
        AsLong(
            unchecked(GetX(blockNode) + stepX),
            unchecked(GetY(blockNode) + stepY),
            unchecked(GetZ(blockNode) + stepZ));

    public static int GetX(long blockNode) =>
        unchecked((int)(blockNode << (64 - XOffset - PackedHorizontalLength) >> (64 - PackedHorizontalLength)));

    public static int GetY(long blockNode) =>
        unchecked((int)(blockNode << (64 - PackedYLength) >> (64 - PackedYLength)));

    public static int GetZ(long blockNode) =>
        unchecked((int)(blockNode << (64 - ZOffset - PackedHorizontalLength) >> (64 - PackedHorizontalLength)));

    public static BlockPos Of(long blockNode) =>
        new(GetX(blockNode), GetY(blockNode), GetZ(blockNode));

    public long AsLong() => AsLong(X, Y, Z);

    public static long AsLong(int x, int y, int z)
    {
        long node = 0L;
        node |= ((long)x & PackedXMask) << XOffset;
        node |= ((long)y & PackedYMask) << YOffset;
        return node | (((long)z & PackedZMask) << ZOffset);
    }

    public override BlockPos Offset(int x, int y, int z) =>
        x == 0 && y == 0 && z == 0 ? this : new BlockPos(X + x, Y + y, Z + z);

    public override BlockPos Offset(Vec3i vec)
    {
        ArgumentNullException.ThrowIfNull(vec);
        return Offset(vec.X, vec.Y, vec.Z);
    }

    public override BlockPos Subtract(Vec3i vec)
    {
        ArgumentNullException.ThrowIfNull(vec);
        return Offset(-vec.X, -vec.Y, -vec.Z);
    }

    public override BlockPos Multiply(int scale)
    {
        if (scale == 1)
        {
            return this;
        }

        return scale == 0 ? ZERO : new BlockPos(X * scale, Y * scale, Z * scale);
    }

    public override BlockPos Above() => Relative(Direction.Up);

    public override BlockPos Above(int steps) => Relative(Direction.Up, steps);

    public override BlockPos Below() => Relative(Direction.Down);

    public override BlockPos Below(int steps) => Relative(Direction.Down, steps);

    public override BlockPos North() => Relative(Direction.North);

    public override BlockPos North(int steps) => Relative(Direction.North, steps);

    public override BlockPos South() => Relative(Direction.South);

    public override BlockPos South(int steps) => Relative(Direction.South, steps);

    public override BlockPos West() => Relative(Direction.West);

    public override BlockPos West(int steps) => Relative(Direction.West, steps);

    public override BlockPos East() => Relative(Direction.East);

    public override BlockPos East(int steps) => Relative(Direction.East, steps);

    public override BlockPos Relative(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        // Java BlockPos.relative(direction) always builds a new instance.
        return new BlockPos(X + direction.GetStepX(), Y + direction.GetStepY(), Z + direction.GetStepZ());
    }

    public override BlockPos Relative(Direction direction, int steps)
    {
        ArgumentNullException.ThrowIfNull(direction);
        return steps == 0
            ? this
            : new BlockPos(X + direction.GetStepX() * steps, Y + direction.GetStepY() * steps, Z + direction.GetStepZ() * steps);
    }

    public override BlockPos Relative(Direction.Axis axis, int steps)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (steps == 0)
        {
            return this;
        }

        int xStep = ReferenceEquals(axis, Direction.Axis.X) ? steps : 0;
        int yStep = ReferenceEquals(axis, Direction.Axis.Y) ? steps : 0;
        int zStep = ReferenceEquals(axis, Direction.Axis.Z) ? steps : 0;
        return new BlockPos(X + xStep, Y + yStep, Z + zStep);
    }

    public virtual BlockPos Immutable() => this;

    public MutableBlockPos Mutable() => new(X, Y, Z);

    /// <summary>
    /// A mutable <see cref="BlockPos"/>. Mutating calls (<c>Set*</c>, <c>Move</c>,
    /// <c>Clamp</c>) change this instance and return it; <c>Offset</c>, <c>Multiply</c>
    /// and <c>Relative</c> return a new immutable <see cref="BlockPos"/> and leave
    /// this instance unchanged, as in Java 26.3.
    /// </summary>
    public class MutableBlockPos : BlockPos
    {
        public MutableBlockPos()
            : this(0, 0, 0)
        {
        }

        public MutableBlockPos(int x, int y, int z)
            : base(x, y, z)
        {
        }

        public MutableBlockPos(double x, double y, double z)
            : this(FloorToInt(x), FloorToInt(y), FloorToInt(z))
        {
        }

        public override BlockPos Offset(int x, int y, int z) =>
            base.Offset(x, y, z).Immutable();

        public override BlockPos Multiply(int scale) =>
            base.Multiply(scale).Immutable();

        public override BlockPos Relative(Direction direction, int steps) =>
            base.Relative(direction, steps).Immutable();

        public override BlockPos Relative(Direction.Axis axis, int steps) =>
            base.Relative(axis, steps).Immutable();

        public MutableBlockPos Set(int x, int y, int z)
        {
            SetX(x);
            SetY(y);
            SetZ(z);
            return this;
        }

        public MutableBlockPos Set(double x, double y, double z) =>
            Set(FloorToInt(x), FloorToInt(y), FloorToInt(z));

        public MutableBlockPos Set(Vec3i vec)
        {
            ArgumentNullException.ThrowIfNull(vec);
            return Set(vec.X, vec.Y, vec.Z);
        }

        public MutableBlockPos Set(long pos) =>
            Set(GetX(pos), GetY(pos), GetZ(pos));

        public MutableBlockPos SetWithOffset(Vec3i pos, Direction direction)
        {
            ArgumentNullException.ThrowIfNull(pos);
            ArgumentNullException.ThrowIfNull(direction);
            return Set(pos.X + direction.GetStepX(), pos.Y + direction.GetStepY(), pos.Z + direction.GetStepZ());
        }

        public MutableBlockPos SetWithOffset(Vec3i pos, int x, int y, int z)
        {
            ArgumentNullException.ThrowIfNull(pos);
            return Set(pos.X + x, pos.Y + y, pos.Z + z);
        }

        public MutableBlockPos SetWithOffset(Vec3i pos, Vec3i offset)
        {
            ArgumentNullException.ThrowIfNull(pos);
            ArgumentNullException.ThrowIfNull(offset);
            return Set(pos.X + offset.X, pos.Y + offset.Y, pos.Z + offset.Z);
        }

        public MutableBlockPos Move(Direction direction) => Move(direction, 1);

        public MutableBlockPos Move(Direction direction, int steps)
        {
            ArgumentNullException.ThrowIfNull(direction);
            return Set(X + direction.GetStepX() * steps, Y + direction.GetStepY() * steps, Z + direction.GetStepZ() * steps);
        }

        public MutableBlockPos Move(int x, int y, int z) => Set(X + x, Y + y, Z + z);

        public MutableBlockPos Move(Vec3i pos)
        {
            ArgumentNullException.ThrowIfNull(pos);
            return Set(X + pos.X, Y + pos.Y, Z + pos.Z);
        }

        public MutableBlockPos Clamp(Direction.Axis axis, int minimum, int maximum)
        {
            ArgumentNullException.ThrowIfNull(axis);
            if (ReferenceEquals(axis, Direction.Axis.X))
            {
                return Set(ClampInt(X, minimum, maximum), Y, Z);
            }

            if (ReferenceEquals(axis, Direction.Axis.Y))
            {
                return Set(X, ClampInt(Y, minimum, maximum), Z);
            }

            return Set(X, Y, ClampInt(Z, minimum, maximum));
        }

        public new MutableBlockPos SetX(int x)
        {
            base.SetX(x);
            return this;
        }

        public new MutableBlockPos SetY(int y)
        {
            base.SetY(y);
            return this;
        }

        public new MutableBlockPos SetZ(int z)
        {
            base.SetZ(z);
            return this;
        }

        public override BlockPos Immutable() => new(X, Y, Z);

        // Java Mth.clamp(int, int, int): Math.min(Math.max(value, min), max).
        private static int ClampInt(int value, int minimum, int maximum) =>
            Math.Min(Math.Max(value, minimum), maximum);
    }

    // Java Mth.floor(double) cast to int: floor, then narrow like the JVM
    // (saturate to int range, NaN becomes 0).
    private static int FloorToInt(double value)
    {
        double floor = Math.Floor(value);
        if (double.IsNaN(floor))
        {
            return 0;
        }

        if (floor >= int.MaxValue)
        {
            return int.MaxValue;
        }

        if (floor <= int.MinValue)
        {
            return int.MinValue;
        }

        return (int)floor;
    }
}
