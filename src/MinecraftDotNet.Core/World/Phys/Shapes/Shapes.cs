using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level.Block.State.Properties;
using MinecraftDotNet.World.Phys;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Factory and combinators for voxel shapes.
/// Port of the Java 26.3 <c>net.minecraft.world.phys.shapes.Shapes</c>.
/// </summary>
public static class Shapes
{
    public const double EPSILON = 1.0E-7;
    public const double BIG_EPSILON = 1.0E-6;

    private static readonly VoxelShape BlockShape = CreateBlockShape();
    private static readonly Vec3 BlockCenter = new(0.5, 0.5, 0.5);
    public static readonly VoxelShape INFINITY = Box(
        double.NegativeInfinity,
        double.NegativeInfinity,
        double.NegativeInfinity,
        double.PositiveInfinity,
        double.PositiveInfinity,
        double.PositiveInfinity);
    private static readonly VoxelShape EmptyShape = new ArrayVoxelShape(
        new BitSetDiscreteVoxelShape(0, 0, 0),
        new DoubleArrayList([0.0]),
        new DoubleArrayList([0.0]),
        new DoubleArrayList([0.0]));

    private static VoxelShape CreateBlockShape()
    {
        DiscreteVoxelShape shape = new BitSetDiscreteVoxelShape(1, 1, 1);
        shape.Fill(0, 0, 0);
        return new CubeVoxelShape(shape);
    }

    public static VoxelShape Empty() => EmptyShape;

    public static VoxelShape Block() => BlockShape;

    public static VoxelShape Box(
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ)
    {
        if (!(minX > maxX) && !(minY > maxY) && !(minZ > maxZ))
        {
            return Create(minX, minY, minZ, maxX, maxY, maxZ);
        }

        throw new ArgumentException("The min values need to be smaller or equals to the max values");
    }

    public static VoxelShape Create(
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ)
    {
        if (!(maxX - minX < 1.0E-7) && !(maxY - minY < 1.0E-7) && !(maxZ - minZ < 1.0E-7))
        {
            int xBits = FindBits(minX, maxX);
            int yBits = FindBits(minY, maxY);
            int zBits = FindBits(minZ, maxZ);
            if (xBits < 0 || yBits < 0 || zBits < 0)
            {
                return new ArrayVoxelShape(
                    BlockShape.shape,
                    DoubleArrayList.Wrap([minX, maxX]),
                    DoubleArrayList.Wrap([minY, maxY]),
                    DoubleArrayList.Wrap([minZ, maxZ]));
            }

            if (xBits == 0 && yBits == 0 && zBits == 0)
            {
                return Block();
            }

            int xSize = 1 << xBits;
            int ySize = 1 << yBits;
            int zSize = 1 << zBits;
            BitSetDiscreteVoxelShape voxelShape = BitSetDiscreteVoxelShape.WithFilledBounds(
                xSize,
                ySize,
                zSize,
                (int)JavaRound(minX * xSize),
                (int)JavaRound(minY * ySize),
                (int)JavaRound(minZ * zSize),
                (int)JavaRound(maxX * xSize),
                (int)JavaRound(maxY * ySize),
                (int)JavaRound(maxZ * zSize));
            return new CubeVoxelShape(voxelShape);
        }

        return Empty();
    }

    public static VoxelShape Create(AABB aabb) =>
        Create(aabb.MinX, aabb.MinY, aabb.MinZ, aabb.MaxX, aabb.MaxY, aabb.MaxZ);

    internal static int FindBits(double min, double max)
    {
        if (!(min < -1.0E-7) && !(max > 1.0000001))
        {
            for (int bits = 0; bits <= 3; bits++)
            {
                int intervals = 1 << bits;
                double shMin = min * intervals;
                double shMax = max * intervals;
                bool foundMin = Math.Abs(shMin - JavaRound(shMin)) < 1.0E-7 * intervals;
                bool foundMax = Math.Abs(shMax - JavaRound(shMax)) < 1.0E-7 * intervals;
                if (foundMin && foundMax)
                {
                    return bits;
                }
            }

            return -1;
        }

        return -1;
    }

    internal static int Gcd(int first, int second) => GcdCore(first, second);

    internal static long Lcm(int first, int second) =>
        (long)first * (second / Gcd(first, second));

    private static int GcdCore(int first, int second)
    {
        if (first == 0 && second == 0)
        {
            return 0;
        }

        int a = first < 0 ? unchecked(-first) : first;
        int b = second < 0 ? unchecked(-second) : second;
        while (b != 0)
        {
            int remainder = a % b;
            a = b;
            b = remainder;
        }

        return a;
    }

    private static long JavaRound(double value)
    {
        if (double.IsNaN(value))
        {
            return 0L;
        }

        if (value <= long.MinValue)
        {
            return long.MinValue;
        }

        if (value >= long.MaxValue)
        {
            return long.MaxValue;
        }

        return (long)Math.Floor(value + 0.5);
    }

    internal static bool FuzzyEquals(double first, double second, double tolerance) =>
        first == second || Math.Abs(first - second) <= tolerance;

    public static VoxelShape Or(VoxelShape first, VoxelShape second) => Join(first, second, BooleanOp.Or);

    public static VoxelShape Or(VoxelShape first, params VoxelShape[] tail)
    {
        ArgumentNullException.ThrowIfNull(tail);
        VoxelShape result = first;
        foreach (VoxelShape shape in tail)
        {
            result = Or(result, shape);
        }

        return result;
    }

    public static VoxelShape Join(VoxelShape first, VoxelShape second, BooleanOp op) =>
        JoinUnoptimized(first, second, op).Optimize();

    public static VoxelShape JoinUnoptimized(VoxelShape first, VoxelShape second, BooleanOp op)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(op);
        if (op.Apply(false, false))
        {
            throw new ArgumentException();
        }

        if (ReferenceEquals(first, second))
        {
            return op.Apply(true, true) ? first : Empty();
        }

        bool firstOnlyMatters = op.Apply(true, false);
        bool secondOnlyMatters = op.Apply(false, true);
        if (first.IsEmpty())
        {
            return secondOnlyMatters ? second : Empty();
        }

        if (second.IsEmpty())
        {
            return firstOnlyMatters ? first : Empty();
        }

        IndexMerger xMerger = CreateIndexMerger(
            1, first.GetCoords(Direction.Axis.X), second.GetCoords(Direction.Axis.X), firstOnlyMatters, secondOnlyMatters);
        IndexMerger yMerger = CreateIndexMerger(
            xMerger.Size - 1, first.GetCoords(Direction.Axis.Y), second.GetCoords(Direction.Axis.Y), firstOnlyMatters, secondOnlyMatters);
        IndexMerger zMerger = CreateIndexMerger(
            (xMerger.Size - 1) * (yMerger.Size - 1),
            first.GetCoords(Direction.Axis.Z),
            second.GetCoords(Direction.Axis.Z),
            firstOnlyMatters,
            secondOnlyMatters);
        BitSetDiscreteVoxelShape voxelShape = BitSetDiscreteVoxelShape.Join(first.shape, second.shape, xMerger, yMerger, zMerger, op);
        return xMerger is DiscreteCubeMerger && yMerger is DiscreteCubeMerger && zMerger is DiscreteCubeMerger
            ? new CubeVoxelShape(voxelShape)
            : new ArrayVoxelShape(voxelShape, xMerger.GetList(), yMerger.GetList(), zMerger.GetList());
    }

    public static bool JoinIsNotEmpty(VoxelShape first, VoxelShape second, BooleanOp op)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(op);
        if (op.Apply(false, false))
        {
            throw new ArgumentException();
        }

        bool firstEmpty = first.IsEmpty();
        bool secondEmpty = second.IsEmpty();
        if (!firstEmpty && !secondEmpty)
        {
            if (ReferenceEquals(first, second))
            {
                return op.Apply(true, true);
            }

            bool firstOnlyMatters = op.Apply(true, false);
            bool secondOnlyMatters = op.Apply(false, true);
            foreach (Direction.Axis axis in Direction.Axis.Values)
            {
                if (first.Max(axis) < second.Min(axis) - 1.0E-7)
                {
                    return firstOnlyMatters || secondOnlyMatters;
                }

                if (second.Max(axis) < first.Min(axis) - 1.0E-7)
                {
                    return firstOnlyMatters || secondOnlyMatters;
                }
            }

            IndexMerger xMerger = CreateIndexMerger(
                1, first.GetCoords(Direction.Axis.X), second.GetCoords(Direction.Axis.X), firstOnlyMatters, secondOnlyMatters);
            IndexMerger yMerger = CreateIndexMerger(
                xMerger.Size - 1, first.GetCoords(Direction.Axis.Y), second.GetCoords(Direction.Axis.Y), firstOnlyMatters, secondOnlyMatters);
            IndexMerger zMerger = CreateIndexMerger(
                (xMerger.Size - 1) * (yMerger.Size - 1),
                first.GetCoords(Direction.Axis.Z),
                second.GetCoords(Direction.Axis.Z),
                firstOnlyMatters,
                secondOnlyMatters);
            return JoinIsNotEmpty(xMerger, yMerger, zMerger, first.shape, second.shape, op);
        }

        return op.Apply(!firstEmpty, !secondEmpty);
    }

    private static bool JoinIsNotEmpty(
        IndexMerger xMerger,
        IndexMerger yMerger,
        IndexMerger zMerger,
        DiscreteVoxelShape first,
        DiscreteVoxelShape second,
        BooleanOp op) =>
        !xMerger.ForMergedIndexes((x1, x2, xr) =>
            yMerger.ForMergedIndexes((y1, y2, yr) =>
                zMerger.ForMergedIndexes((z1, z2, zr) =>
                    !op.Apply(first.IsFullWide(x1, y1, z1), second.IsFullWide(x2, y2, z2)))));

    public static double Collide(
        Direction.Axis axis,
        AABB moving,
        IEnumerable<VoxelShape> shapes,
        double distance)
    {
        ArgumentNullException.ThrowIfNull(axis);
        ArgumentNullException.ThrowIfNull(shapes);
        foreach (VoxelShape shape in shapes)
        {
            if (Math.Abs(distance) < 1.0E-7)
            {
                return 0.0;
            }

            distance = shape.Collide(axis, moving, distance);
        }

        return distance;
    }

    public static bool BlockOccludes(VoxelShape shape, VoxelShape occluder, Direction direction)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(occluder);
        ArgumentNullException.ThrowIfNull(direction);
        if (ReferenceEquals(shape, Block()) && ReferenceEquals(occluder, Block()))
        {
            return true;
        }

        if (occluder.IsEmpty())
        {
            return false;
        }

        Direction.Axis axis = direction.GetAxis();
        Direction.AxisDirection sign = direction.GetAxisDirection();
        VoxelShape first = ReferenceEquals(sign, Direction.AxisDirection.Positive) ? shape : occluder;
        VoxelShape second = ReferenceEquals(sign, Direction.AxisDirection.Positive) ? occluder : shape;
        BooleanOp op = ReferenceEquals(sign, Direction.AxisDirection.Positive) ? BooleanOp.OnlyFirst : BooleanOp.OnlySecond;
        return FuzzyEquals(first.Max(axis), 1.0, 1.0E-7)
            && FuzzyEquals(second.Min(axis), 0.0, 1.0E-7)
            && !JoinIsNotEmpty(
                new SliceShape(first, axis, first.shape.GetSize(axis) - 1),
                new SliceShape(second, axis, 0),
                op);
    }

    public static bool MergedFaceOccludes(VoxelShape shape, VoxelShape occluder, Direction direction)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(occluder);
        ArgumentNullException.ThrowIfNull(direction);
        if (!ReferenceEquals(shape, Block()) && !ReferenceEquals(occluder, Block()))
        {
            Direction.Axis axis = direction.GetAxis();
            Direction.AxisDirection sign = direction.GetAxisDirection();
            VoxelShape first = ReferenceEquals(sign, Direction.AxisDirection.Positive) ? shape : occluder;
            VoxelShape second = ReferenceEquals(sign, Direction.AxisDirection.Positive) ? occluder : shape;
            if (!FuzzyEquals(first.Max(axis), 1.0, 1.0E-7))
            {
                first = Empty();
            }

            if (!FuzzyEquals(second.Min(axis), 0.0, 1.0E-7))
            {
                second = Empty();
            }

            return !JoinIsNotEmpty(
                Block(),
                JoinUnoptimized(
                    new SliceShape(first, axis, first.shape.GetSize(axis) - 1),
                    new SliceShape(second, axis, 0),
                    BooleanOp.Or),
                BooleanOp.OnlyFirst);
        }

        return true;
    }

    public static bool FaceShapeOccludes(VoxelShape shape, VoxelShape occluder)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(occluder);
        if (ReferenceEquals(shape, Block()) || ReferenceEquals(occluder, Block()))
        {
            return true;
        }

        return shape.IsEmpty() && occluder.IsEmpty()
            ? false
            : !JoinIsNotEmpty(Block(), JoinUnoptimized(shape, occluder, BooleanOp.Or), BooleanOp.OnlyFirst);
    }

    internal static IndexMerger CreateIndexMerger(
        int cost,
        DoubleList first,
        DoubleList second,
        bool firstOnlyMatters,
        bool secondOnlyMatters)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        int firstSize = first.Size - 1;
        int secondSize = second.Size - 1;
        if (first is CubePointRange && second is CubePointRange)
        {
            long size = Lcm(firstSize, secondSize);
            if (cost * size <= 256L)
            {
                return new DiscreteCubeMerger(firstSize, secondSize);
            }
        }

        if (first.GetDouble(firstSize) < second.GetDouble(0) - 1.0E-7)
        {
            return new NonOverlappingMerger(first, second, false);
        }

        if (second.GetDouble(secondSize) < first.GetDouble(0) - 1.0E-7)
        {
            return new NonOverlappingMerger(second, first, true);
        }

        return firstSize == secondSize && first.Equals(second)
            ? new IdenticalMerger(first)
            : new IndirectMerger(first, second, firstOnlyMatters, secondOnlyMatters);
    }

    public static VoxelShape Rotate(VoxelShape shape, OctahedralGroup rotation) =>
        Rotate(shape, rotation, BlockCenter);

    public static VoxelShape Rotate(VoxelShape shape, OctahedralGroup rotation, Vec3 rotationPoint)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (rotation.Equals(OctahedralGroup.Identity))
        {
            return shape;
        }

        DiscreteVoxelShape newDiscreteShape = shape.shape.Rotate(rotation);
        if (shape is CubeVoxelShape && BlockCenter.Equals(rotationPoint))
        {
            return new CubeVoxelShape(newDiscreteShape);
        }

        Direction.Axis newX = rotation.Permutation().PermuteAxis(Direction.Axis.X);
        Direction.Axis newY = rotation.Permutation().PermuteAxis(Direction.Axis.Y);
        Direction.Axis newZ = rotation.Permutation().PermuteAxis(Direction.Axis.Z);
        DoubleList newXs = shape.GetCoords(newX);
        DoubleList newYs = shape.GetCoords(newY);
        DoubleList newZs = shape.GetCoords(newZ);
        bool flipX = rotation.Inverts(Direction.Axis.X);
        bool flipY = rotation.Inverts(Direction.Axis.Y);
        bool flipZ = rotation.Inverts(Direction.Axis.Z);
        return new ArrayVoxelShape(
            newDiscreteShape,
            FlipAxisIfNeeded(newXs, flipX, rotationPoint.Get(newX), rotationPoint.X),
            FlipAxisIfNeeded(newYs, flipY, rotationPoint.Get(newY), rotationPoint.Y),
            FlipAxisIfNeeded(newZs, flipZ, rotationPoint.Get(newZ), rotationPoint.Z));
    }

    internal static DoubleList FlipAxisIfNeeded(
        DoubleList newAxis,
        bool flip,
        double newRelative,
        double oldRelative)
    {
        ArgumentNullException.ThrowIfNull(newAxis);
        if (!flip && newRelative == oldRelative)
        {
            return newAxis;
        }

        int size = newAxis.Size;
        var newList = new DoubleArrayList(size);
        if (flip)
        {
            for (int i = size - 1; i >= 0; i--)
            {
                newList.Add(-(newAxis.GetDouble(i) - newRelative) + oldRelative);
            }
        }
        else
        {
            for (int i = 0; i < size; i++)
            {
                newList.Add(newAxis.GetDouble(i) - newRelative + oldRelative);
            }
        }

        return newList;
    }

    public static bool Equal(VoxelShape first, VoxelShape second) =>
        !JoinIsNotEmpty(first, second, BooleanOp.NotSame);

    public static Dictionary<Direction.Axis, VoxelShape> RotateHorizontalAxis(VoxelShape zAxis) =>
        RotateHorizontalAxis(zAxis, BlockCenter);

    public static Dictionary<Direction.Axis, VoxelShape> RotateHorizontalAxis(VoxelShape zAxis, Vec3 rotationCenter)
    {
        ArgumentNullException.ThrowIfNull(zAxis);
        return new Dictionary<Direction.Axis, VoxelShape>
        {
            [Direction.Axis.X] = Rotate(zAxis, OctahedralGroup.BlockRotY90, rotationCenter),
            [Direction.Axis.Z] = zAxis,
        };
    }

    public static Dictionary<Direction.Axis, VoxelShape> RotateAllAxis(VoxelShape north) =>
        RotateAllAxis(north, BlockCenter);

    public static Dictionary<Direction.Axis, VoxelShape> RotateAllAxis(VoxelShape north, Vec3 rotationCenter)
    {
        ArgumentNullException.ThrowIfNull(north);
        return new Dictionary<Direction.Axis, VoxelShape>
        {
            [Direction.Axis.X] = Rotate(north, OctahedralGroup.BlockRotY90, rotationCenter),
            [Direction.Axis.Y] = Rotate(north, OctahedralGroup.BlockRotX90, rotationCenter),
            [Direction.Axis.Z] = north,
        };
    }

    public static Dictionary<Direction, VoxelShape> RotateHorizontal(VoxelShape north) =>
        RotateHorizontal(north, OctahedralGroup.Identity, BlockCenter);

    public static Dictionary<Direction, VoxelShape> RotateHorizontal(VoxelShape north, OctahedralGroup initial) =>
        RotateHorizontal(north, initial, BlockCenter);

    public static Dictionary<Direction, VoxelShape> RotateHorizontal(
        VoxelShape north,
        OctahedralGroup initial,
        Vec3 rotationCenter)
    {
        ArgumentNullException.ThrowIfNull(north);
        return new Dictionary<Direction, VoxelShape>
        {
            [Direction.North] = Rotate(north, initial),
            [Direction.South] = Rotate(north, OctahedralGroup.BlockRotY180.Compose(initial), rotationCenter),
            [Direction.West] = Rotate(north, OctahedralGroup.BlockRotY270.Compose(initial), rotationCenter),
            [Direction.East] = Rotate(north, OctahedralGroup.BlockRotY90.Compose(initial), rotationCenter),
        };
    }

    public static Dictionary<Direction, VoxelShape> RotateAll(VoxelShape north) =>
        RotateAll(north, OctahedralGroup.Identity, BlockCenter);

    public static Dictionary<Direction, VoxelShape> RotateAll(VoxelShape north, Vec3 rotationCenter) =>
        RotateAll(north, OctahedralGroup.Identity, rotationCenter);

    public static Dictionary<Direction, VoxelShape> RotateAll(
        VoxelShape north,
        OctahedralGroup initial,
        Vec3 rotationCenter)
    {
        ArgumentNullException.ThrowIfNull(north);
        return new Dictionary<Direction, VoxelShape>
        {
            [Direction.Down] = Rotate(north, OctahedralGroup.BlockRotX90.Compose(initial), rotationCenter),
            [Direction.Up] = Rotate(north, OctahedralGroup.BlockRotX270.Compose(initial), rotationCenter),
            [Direction.North] = Rotate(north, initial),
            [Direction.South] = Rotate(north, OctahedralGroup.BlockRotY180.Compose(initial), rotationCenter),
            [Direction.West] = Rotate(north, OctahedralGroup.BlockRotY270.Compose(initial), rotationCenter),
            [Direction.East] = Rotate(north, OctahedralGroup.BlockRotY90.Compose(initial), rotationCenter),
        };
    }

    public static Dictionary<AttachFace, Dictionary<Direction, VoxelShape>> RotateAttachFace(VoxelShape north) =>
        RotateAttachFace(north, OctahedralGroup.Identity);

    public static Dictionary<AttachFace, Dictionary<Direction, VoxelShape>> RotateAttachFace(
        VoxelShape north,
        OctahedralGroup initial)
    {
        ArgumentNullException.ThrowIfNull(north);
        return new Dictionary<AttachFace, Dictionary<Direction, VoxelShape>>
        {
            [AttachFace.Wall] = RotateHorizontal(north, initial),
            [AttachFace.Floor] = RotateHorizontal(north, OctahedralGroup.BlockRotX270.Compose(initial)),
            [AttachFace.Ceiling] = RotateHorizontal(
                north,
                OctahedralGroup.BlockRotY180.Compose(OctahedralGroup.BlockRotX90).Compose(initial)),
        };
    }

    public delegate void DoubleLineConsumer(
        double x1,
        double y1,
        double z1,
        double x2,
        double y2,
        double z2);
}
