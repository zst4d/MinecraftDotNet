using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Level.LevelGen.Structure;
using MinecraftDotNet.World.Phys;

namespace MinecraftDotNet.Core;

/// <summary>
/// An integer block position. Port of the Java 26.3 <c>net.minecraft.core.BlockPos</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: construction, offsets, relative moves, equality, ordering, string forms,
/// long packing (<see cref="AsLong()"/>, <see cref="Of"/>, <see cref="GetX"/>,
/// <see cref="GetY"/>, <see cref="GetZ"/>, the static <c>Offset</c> overloads),
/// coordinate helpers (<see cref="Containing(double, double, double)"/>,
/// <see cref="Min"/>, <see cref="Max"/>, <see cref="GetFlatIndex"/>,
/// <see cref="Rotate"/>, <see cref="Cross"/>, <see cref="AtY"/>),
/// deterministic iteration (<see cref="BetweenClosed(BlockPos, BlockPos)"/>,
/// <see cref="BetweenClosedStream(int, int, int, int, int, int)"/>,
/// <see cref="WithinManhattan"/>, <see cref="WithinClippedManhattan"/>,
/// <see cref="WithinBoxByManhattanDistance"/>, <see cref="NeighborColumn"/>,
/// <see cref="SpiralAround"/>, <see cref="BreadthFirstTraversal"/> and
/// <see cref="TraversalNodeStatus"/>), the <see cref="MutableBlockPos"/>
/// <c>Set(AxisCycle, …)</c> and <c>Rotate</c> methods, <see cref="Immutable"/> and
/// <see cref="Mutable"/>.
/// </para>
/// <para>
/// Java <c>Iterable</c>/<c>Stream</c> map to <see cref="IEnumerable{T}"/>;
/// <c>BiConsumer</c>/<c>Consumer</c> map to <see cref="Action{T1, T2}"/> and
/// <see cref="Action{T}"/>; <c>Function</c> maps to <see cref="Func{T, TResult}"/>.
/// Iteration reuses one <see cref="MutableBlockPos"/> where Java does.
/// </para>
/// <para>
/// Not yet ported: codecs. See <c>docs/COMPATIBILITY.md</c>.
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

    private static readonly Vec3i[] NeighborColumnSteps =
    [
        new Vec3i(0, 0, 0),
        Direction.North.GetUnitVec3i(),
        Direction.East.GetUnitVec3i(),
        Direction.South.GetUnitVec3i(),
        Direction.West.GetUnitVec3i(),
    ];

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

    public static BlockPos Containing(double x, double y, double z) =>
        new(Mth.Floor(x), Mth.Floor(y), Mth.Floor(z));

    public static BlockPos Containing(Position pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return Containing(pos.X, pos.Y, pos.Z);
    }

    public static BlockPos Min(BlockPos a, BlockPos b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return new BlockPos(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z));
    }

    public static BlockPos Max(BlockPos a, BlockPos b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return new BlockPos(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z));
    }

    public long AsLong() => AsLong(X, Y, Z);

    public static long AsLong(int x, int y, int z)
    {
        long node = 0L;
        node |= ((long)x & PackedXMask) << XOffset;
        node |= ((long)y & PackedYMask) << YOffset;
        return node | (((long)z & PackedZMask) << ZOffset);
    }

    public static long GetFlatIndex(long neighborBlockNode) => neighborBlockNode & -16L;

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

    public virtual BlockPos Rotate(Rotation rotation)
    {
        ArgumentNullException.ThrowIfNull(rotation);
        if (ReferenceEquals(rotation, Rotation.Clockwise90))
        {
            return new BlockPos(unchecked(-Z), Y, X);
        }

        if (ReferenceEquals(rotation, Rotation.Clockwise180))
        {
            return new BlockPos(unchecked(-X), Y, unchecked(-Z));
        }

        if (ReferenceEquals(rotation, Rotation.CounterClockwise90))
        {
            return new BlockPos(Z, Y, unchecked(-X));
        }

        return this;
    }

    public override BlockPos Cross(Vec3i upVector)
    {
        ArgumentNullException.ThrowIfNull(upVector);
        return new BlockPos(
            unchecked(Y * upVector.Z - Z * upVector.Y),
            unchecked(Z * upVector.X - X * upVector.Z),
            unchecked(X * upVector.Y - Y * upVector.X));
    }

    public BlockPos AtY(int y) => new(X, y, Z);

    public Vec3 ClampLocationWithin(Vec3 location) =>
        new(
            Mth.Clamp(location.X, X + 1.0E-5F, X + 1.0 - 1.0E-5F),
            Mth.Clamp(location.Y, Y + 1.0E-5F, Y + 1.0 - 1.0E-5F),
            Mth.Clamp(location.Z, Z + 1.0E-5F, Z + 1.0 - 1.0E-5F));

    public static IEnumerable<BlockPos> RandomInCube(RandomSource random, int limit, BlockPos center, int sizeToScanInAllDirections)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(center);
        return RandomBetweenClosed(
            random, limit,
            unchecked(center.X - sizeToScanInAllDirections),
            unchecked(center.Y - sizeToScanInAllDirections),
            unchecked(center.Z - sizeToScanInAllDirections),
            unchecked(center.X + sizeToScanInAllDirections),
            unchecked(center.Y + sizeToScanInAllDirections),
            unchecked(center.Z + sizeToScanInAllDirections));
    }

    public static IEnumerable<BlockPos> RandomBetweenClosed(
        RandomSource random, int limit, int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
    {
        ArgumentNullException.ThrowIfNull(random);
        int width = unchecked(maxX - minX + 1);
        int height = unchecked(maxY - minY + 1);
        int depth = unchecked(maxZ - minZ + 1);
        return IterateRandomBetweenClosed(random, limit, minX, minY, minZ, width, height, depth);

        static IEnumerable<BlockPos> IterateRandomBetweenClosed(
            RandomSource random, int limit, int minX, int minY, int minZ, int width, int height, int depth)
        {
            var nextPos = new MutableBlockPos();
            int counter = limit;
            while (counter > 0)
            {
                nextPos.Set(
                    unchecked(minX + random.NextInt(width)),
                    unchecked(minY + random.NextInt(height)),
                    unchecked(minZ + random.NextInt(depth)));
                counter = unchecked(counter - 1);
                yield return nextPos;
            }
        }
    }

    public static IEnumerable<BlockPos> BetweenClosed(AABB box) =>
        BetweenClosed(
            Containing(box.MinX, box.MinY, box.MinZ),
            Containing(box.MaxX, box.MaxY, box.MaxZ));

    public static IEnumerable<BlockPos> BetweenClosedStream(BoundingBox boundingBox) =>
        BetweenClosedStream(
            Math.Min(boundingBox.MinX, boundingBox.MaxX),
            Math.Min(boundingBox.MinY, boundingBox.MaxY),
            Math.Min(boundingBox.MinZ, boundingBox.MaxZ),
            Math.Max(boundingBox.MinX, boundingBox.MaxX),
            Math.Max(boundingBox.MinY, boundingBox.MaxY),
            Math.Max(boundingBox.MinZ, boundingBox.MaxZ));

    public static IEnumerable<BlockPos> BetweenClosedStream(AABB box) =>
        BetweenClosedStream(
            Mth.Floor(box.MinX), Mth.Floor(box.MinY), Mth.Floor(box.MinZ),
            Mth.Floor(box.MaxX), Mth.Floor(box.MaxY), Mth.Floor(box.MaxZ));

    public static IEnumerable<BlockPos> BetweenCornersInDirection(AABB aabb, Vec3 direction)
    {
        Vec3 minCorner = aabb.GetMinPosition();
        Vec3 maxCorner = aabb.GetMaxPosition();
        return BetweenCornersInDirection(
            Mth.Floor(minCorner.X), Mth.Floor(minCorner.Y), Mth.Floor(minCorner.Z),
            Mth.Floor(maxCorner.X), Mth.Floor(maxCorner.Y), Mth.Floor(maxCorner.Z),
            direction);
    }

    public static IEnumerable<BlockPos> BetweenCornersInDirection(BlockPos firstCorner, BlockPos secondCorner, Vec3 direction)
    {
        ArgumentNullException.ThrowIfNull(firstCorner);
        ArgumentNullException.ThrowIfNull(secondCorner);
        return BetweenCornersInDirection(
            firstCorner.X, firstCorner.Y, firstCorner.Z,
            secondCorner.X, secondCorner.Y, secondCorner.Z,
            direction);
    }

    public static IEnumerable<BlockPos> BetweenCornersInDirection(
        int firstCornerX, int firstCornerY, int firstCornerZ,
        int secondCornerX, int secondCornerY, int secondCornerZ,
        Vec3 direction)
    {
        int minCornerX = Math.Min(firstCornerX, secondCornerX);
        int minCornerY = Math.Min(firstCornerY, secondCornerY);
        int minCornerZ = Math.Min(firstCornerZ, secondCornerZ);
        int maxCornerX = Math.Max(firstCornerX, secondCornerX);
        int maxCornerY = Math.Max(firstCornerY, secondCornerY);
        int maxCornerZ = Math.Max(firstCornerZ, secondCornerZ);
        int diffX = unchecked(maxCornerX - minCornerX);
        int diffY = unchecked(maxCornerY - minCornerY);
        int diffZ = unchecked(maxCornerZ - minCornerZ);
        int startCornerX = direction.X >= 0.0 ? minCornerX : maxCornerX;
        int startCornerY = direction.Y >= 0.0 ? minCornerY : maxCornerY;
        int startCornerZ = direction.Z >= 0.0 ? minCornerZ : maxCornerZ;
        // Java Direction.axisStepOrder: |x| < |z| ? YZX : YXZ.
        IReadOnlyList<Direction.Axis> axes = Direction.AxisStepOrder(direction);
        Direction.Axis firstVisitAxis = axes[0];
        Direction.Axis secondVisitAxis = axes[1];
        Direction.Axis thirdVisitAxis = axes[2];
        Direction firstVisitDir = direction.Get(firstVisitAxis) >= 0.0 ? firstVisitAxis.GetPositive() : firstVisitAxis.GetNegative();
        Direction secondVisitDir = direction.Get(secondVisitAxis) >= 0.0 ? secondVisitAxis.GetPositive() : secondVisitAxis.GetNegative();
        Direction thirdVisitDir = direction.Get(thirdVisitAxis) >= 0.0 ? thirdVisitAxis.GetPositive() : thirdVisitAxis.GetNegative();
        int firstMax = firstVisitAxis.Choose(diffX, diffY, diffZ);
        int secondMax = secondVisitAxis.Choose(diffX, diffY, diffZ);
        int thirdMax = thirdVisitAxis.Choose(diffX, diffY, diffZ);
        int firstDirX = firstVisitDir.GetStepX();
        int firstDirY = firstVisitDir.GetStepY();
        int firstDirZ = firstVisitDir.GetStepZ();
        int secondDirX = secondVisitDir.GetStepX();
        int secondDirY = secondVisitDir.GetStepY();
        int secondDirZ = secondVisitDir.GetStepZ();
        int thirdDirX = thirdVisitDir.GetStepX();
        int thirdDirY = thirdVisitDir.GetStepY();
        int thirdDirZ = thirdVisitDir.GetStepZ();
        return IterateBetweenCornersInDirection(
            startCornerX, startCornerY, startCornerZ,
            firstDirX, firstDirY, firstDirZ, secondDirX, secondDirY, secondDirZ, thirdDirX, thirdDirY, thirdDirZ,
            firstMax, secondMax, thirdMax);

        static IEnumerable<BlockPos> IterateBetweenCornersInDirection(
            int startCornerX, int startCornerY, int startCornerZ,
            int firstDirX, int firstDirY, int firstDirZ,
            int secondDirX, int secondDirY, int secondDirZ,
            int thirdDirX, int thirdDirY, int thirdDirZ,
            int firstMax, int secondMax, int thirdMax)
        {
            var cursor = new MutableBlockPos();
            int firstIndex = 0;
            int secondIndex = 0;
            int thirdIndex = 0;
            bool end = false;
            while (true)
            {
                if (end)
                {
                    yield break;
                }

                cursor.Set(
                    unchecked(startCornerX + firstDirX * firstIndex + secondDirX * secondIndex + thirdDirX * thirdIndex),
                    unchecked(startCornerY + firstDirY * firstIndex + secondDirY * secondIndex + thirdDirY * thirdIndex),
                    unchecked(startCornerZ + firstDirZ * firstIndex + secondDirZ * secondIndex + thirdDirZ * thirdIndex));
                if (thirdIndex < thirdMax)
                {
                    thirdIndex = unchecked(thirdIndex + 1);
                }
                else if (secondIndex < secondMax)
                {
                    secondIndex = unchecked(secondIndex + 1);
                    thirdIndex = 0;
                }
                else if (firstIndex < firstMax)
                {
                    firstIndex = unchecked(firstIndex + 1);
                    thirdIndex = 0;
                    secondIndex = 0;
                }
                else
                {
                    end = true;
                }

                yield return cursor;
            }
        }
    }

    public virtual BlockPos Immutable() => this;

    public MutableBlockPos Mutable() => new(X, Y, Z);

    public static IEnumerable<BlockPos> BetweenClosed(BlockPos a, BlockPos b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return BetweenClosed(
            Math.Min(a.X, b.X),
            Math.Min(a.Y, b.Y),
            Math.Min(a.Z, b.Z),
            Math.Max(a.X, b.X),
            Math.Max(a.Y, b.Y),
            Math.Max(a.Z, b.Z));
    }

    public static IEnumerable<BlockPos> BetweenClosedStream(BlockPos a, BlockPos b) =>
        BetweenClosed(a, b);

    public static IEnumerable<BlockPos> BetweenClosedStream(
        int minX, int minY, int minZ, int maxX, int maxY, int maxZ) =>
        BetweenClosed(minX, minY, minZ, maxX, maxY, maxZ);

    public static IEnumerable<BlockPos> BetweenClosed(
        int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
    {
        int width = unchecked(maxX - minX + 1);
        int height = unchecked(maxY - minY + 1);
        int depth = unchecked(maxZ - minZ + 1);
        int end = unchecked(width * height * depth);
        return IterateBetweenClosed(minX, minY, minZ, width, height, end);

        static IEnumerable<BlockPos> IterateBetweenClosed(
            int minX, int minY, int minZ, int width, int height, int end)
        {
            var cursor = new MutableBlockPos();
            for (int index = 0; index != end; index = unchecked(index + 1))
            {
                int x = index % width;
                int slice = index / width;
                int y = slice % height;
                int z = slice / height;
                cursor.Set(
                    unchecked(minX + x),
                    unchecked(minY + y),
                    unchecked(minZ + z));
                yield return cursor;
            }
        }
    }

    public static IEnumerable<BlockPos> WithinManhattan(BlockPos origin, int reach) =>
        ManhattanOrdered(origin, reach, reach, reach, reach);

    public static IEnumerable<BlockPos> WithinClippedManhattan(
        BlockPos origin, int reachX, int reachY, int reachZ) =>
        ManhattanOrdered(origin, reachX, reachY, reachZ, Math.Max(Math.Max(reachX, reachY), reachZ));

    public static IEnumerable<BlockPos> WithinBoxByManhattanDistance(
        BlockPos origin, int reachX, int reachY, int reachZ) =>
        ManhattanOrdered(origin, reachX, reachY, reachZ, unchecked(reachX + reachY + reachZ));

    public static IEnumerable<BlockPos> NeighborColumn(int startX, int startY, int startZ, int endY)
    {
        int yDirection = endY > startY ? 1 : -1;
        int height = unchecked(Mth.Abs(unchecked(endY - startY)) + 1);
        int stepCount = unchecked(NeighborColumnSteps.Length * height);
        return IterateNeighborColumn(startX, startY, startZ, yDirection, height, stepCount);

        static IEnumerable<BlockPos> IterateNeighborColumn(
            int startX, int startY, int startZ, int yDirection, int height, int stepCount)
        {
            var cursor = new MutableBlockPos();
            for (int index = 0; index != stepCount; index = unchecked(index + 1))
            {
                int y = index % height;
                int stepIndex = index / height;
                Vec3i step = NeighborColumnSteps[stepIndex];
                cursor.Set(
                    unchecked(startX + step.X),
                    unchecked(startY + unchecked(y * yDirection)),
                    unchecked(startZ + step.Z));
                yield return cursor;
            }
        }
    }

    public static IEnumerable<MutableBlockPos> SpiralAround(
        BlockPos center, int radius, Direction firstDirection, Direction secondDirection)
    {
        ArgumentNullException.ThrowIfNull(center);
        ArgumentNullException.ThrowIfNull(firstDirection);
        ArgumentNullException.ThrowIfNull(secondDirection);
        if (ReferenceEquals(firstDirection.GetAxis(), secondDirection.GetAxis()))
        {
            throw new InvalidOperationException("The two directions cannot be on the same axis");
        }

        Direction[] directions =
        [
            firstDirection,
            secondDirection,
            firstDirection.GetOpposite(),
            secondDirection.GetOpposite(),
        ];
        int legs = unchecked(4 * radius);
        return IterateSpiralAround(center, directions, legs, secondDirection);

        static IEnumerable<MutableBlockPos> IterateSpiralAround(
            BlockPos center, Direction[] directions, int legs, Direction secondDirection)
        {
            var cursor = center.Mutable().Move(secondDirection);
            int leg = -1;
            int legSize = 0;
            int legIndex = 0;
            int lastX = cursor.X;
            int lastY = cursor.Y;
            int lastZ = cursor.Z;
            while (true)
            {
                cursor
                    .Set(lastX, lastY, lastZ)
                    .Move(directions[unchecked((leg + 4) % 4)]);
                lastX = cursor.X;
                lastY = cursor.Y;
                lastZ = cursor.Z;
                if (legIndex >= legSize)
                {
                    if (leg >= legs)
                    {
                        yield break;
                    }

                    leg = unchecked(leg + 1);
                    legIndex = 0;
                    legSize = unchecked(leg / 2 + 1);
                }

                legIndex = unchecked(legIndex + 1);
                yield return cursor;
            }
        }
    }

    public static int BreadthFirstTraversal(
        BlockPos startPos,
        int maxDepth,
        int maxCount,
        Action<BlockPos, Action<BlockPos>> neighbourProvider,
        Func<BlockPos, TraversalNodeStatus> nodeProcessor)
    {
        ArgumentNullException.ThrowIfNull(startPos);
        ArgumentNullException.ThrowIfNull(neighbourProvider);
        ArgumentNullException.ThrowIfNull(nodeProcessor);
        var nodes = new Queue<Node>();
        var visited = new HashSet<long>();
        nodes.Enqueue(new Node(startPos, 0));
        int count = 0;
        while (nodes.Count > 0)
        {
            Node node = nodes.Dequeue();
            BlockPos currentPos = node.Pos;
            int depth = node.Depth;
            long currentPosLong = currentPos.AsLong();
            if (!visited.Add(currentPosLong))
            {
                continue;
            }

            TraversalNodeStatus next = nodeProcessor(currentPos);
            if (ReferenceEquals(next, TraversalNodeStatus.Skip))
            {
                continue;
            }

            if (ReferenceEquals(next, TraversalNodeStatus.Stop))
            {
                break;
            }

            count = unchecked(count + 1);
            if (count >= maxCount)
            {
                return count;
            }

            if (depth < maxDepth)
            {
                neighbourProvider(currentPos, pos => nodes.Enqueue(new Node(pos, unchecked(depth + 1))));
            }
        }

        return count;
    }

    private static IEnumerable<BlockPos> ManhattanOrdered(
        BlockPos origin, int reachX, int reachY, int reachZ, int maxDepth)
    {
        ArgumentNullException.ThrowIfNull(origin);
        int originX = origin.X;
        int originY = origin.Y;
        int originZ = origin.Z;
        return IterateManhattanOrdered(originX, originY, originZ, reachX, reachY, reachZ, maxDepth);

        static IEnumerable<BlockPos> IterateManhattanOrdered(
            int originX, int originY, int originZ,
            int reachX, int reachY, int reachZ, int maxDepth)
        {
            var cursor = new MutableBlockPos();
            int currentDepth = 0;
            int maxX = 0;
            int maxY = 0;
            int x = 0;
            int y = 0;
            bool zMirror = false;
            while (true)
            {
                if (zMirror)
                {
                    zMirror = false;
                    cursor.SetZ(unchecked(originZ - (cursor.Z - originZ)));
                    yield return cursor;
                    continue;
                }

                while (true)
                {
                    if (y > maxY)
                    {
                        x = unchecked(x + 1);
                        if (x > maxX)
                        {
                            currentDepth = unchecked(currentDepth + 1);
                            if (currentDepth > maxDepth)
                            {
                                yield break;
                            }

                            maxX = Math.Min(reachX, currentDepth);
                            x = unchecked(-maxX);
                        }

                        maxY = Math.Min(reachY, unchecked(currentDepth - Mth.Abs(x)));
                        y = unchecked(-maxY);
                    }

                    int xx = x;
                    int yy = y;
                    int zz = unchecked(currentDepth - Mth.Abs(xx) - Mth.Abs(yy));
                    if (zz <= reachZ)
                    {
                        zMirror = zz != 0;
                        BlockPos found = cursor.Set(
                            unchecked(originX + xx),
                            unchecked(originY + yy),
                            unchecked(originZ + zz));
                        y = unchecked(y + 1);
                        yield return found;
                        break;
                    }

                    y = unchecked(y + 1);
                }
            }
        }
    }

    /// <summary>
    /// A mutable <see cref="BlockPos"/>. Mutating calls (<c>Set*</c>, <c>Move</c>,
    /// <c>Clamp</c>) change this instance and return it; <c>Offset</c>, <c>Multiply</c>,
    /// <c>Relative</c> and <c>Rotate</c> return a new immutable <see cref="BlockPos"/> and leave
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
            : this(Mth.Floor(x), Mth.Floor(y), Mth.Floor(z))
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

        public override BlockPos Rotate(Rotation rotation) =>
            base.Rotate(rotation).Immutable();

        public MutableBlockPos Set(int x, int y, int z)
        {
            SetX(x);
            SetY(y);
            SetZ(z);
            return this;
        }

        public MutableBlockPos Set(double x, double y, double z) =>
            Set(Mth.Floor(x), Mth.Floor(y), Mth.Floor(z));

        public MutableBlockPos Set(Vec3i vec)
        {
            ArgumentNullException.ThrowIfNull(vec);
            return Set(vec.X, vec.Y, vec.Z);
        }

        public MutableBlockPos Set(long pos) =>
            Set(GetX(pos), GetY(pos), GetZ(pos));

        public MutableBlockPos Set(AxisCycle transform, int x, int y, int z)
        {
            ArgumentNullException.ThrowIfNull(transform);
            return Set(
                transform.Cycle(x, y, z, Direction.Axis.X),
                transform.Cycle(x, y, z, Direction.Axis.Y),
                transform.Cycle(x, y, z, Direction.Axis.Z));
        }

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

    private readonly record struct Node(BlockPos Pos, int Depth);

    /// <summary>Port of <c>BlockPos.TraversalNodeStatus</c>.</summary>
    public sealed class TraversalNodeStatus
    {
        public static readonly TraversalNodeStatus Accept = new("ACCEPT");
        public static readonly TraversalNodeStatus Skip = new("SKIP");
        public static readonly TraversalNodeStatus Stop = new("STOP");

        private readonly string _name;

        private TraversalNodeStatus(string name)
        {
            _name = name;
        }

        public override string ToString() => _name;
    }
}
