using MinecraftDotNet.Core;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Phys;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// A continuous three-dimensional shape built from a discrete voxel occupancy
/// and axis coordinates. Port of the Java 26.3 <c>VoxelShape</c>.
/// </summary>
public abstract class VoxelShape
{
    protected internal readonly DiscreteVoxelShape shape;
    private VoxelShape?[]? _faces;

    protected VoxelShape(DiscreteVoxelShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        this.shape = shape;
    }

    public double Min(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        int i = shape.FirstFull(axis);
        return i >= shape.GetSize(axis) ? double.PositiveInfinity : Get(axis, i);
    }

    public double Max(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        int i = shape.LastFull(axis);
        return i <= 0 ? double.NegativeInfinity : Get(axis, i);
    }

    public AABB Bounds()
    {
        if (IsEmpty())
        {
            throw new NotSupportedException("No bounds for empty shape.");
        }

        return new AABB(
            Min(Direction.Axis.X),
            Min(Direction.Axis.Y),
            Min(Direction.Axis.Z),
            Max(Direction.Axis.X),
            Max(Direction.Axis.Y),
            Max(Direction.Axis.Z));
    }

    public VoxelShape SingleEncompassing() =>
        IsEmpty()
            ? Shapes.Empty()
            : Shapes.Box(
                Min(Direction.Axis.X),
                Min(Direction.Axis.Y),
                Min(Direction.Axis.Z),
                Max(Direction.Axis.X),
                Max(Direction.Axis.Y),
                Max(Direction.Axis.Z));

    protected double Get(Direction.Axis axis, int i) => GetCoords(axis).GetDouble(i);

    public abstract DoubleList GetCoords(Direction.Axis axis);

    public bool IsEmpty() => shape.IsEmpty();

    public VoxelShape Move(Vec3 delta) => Move(delta.X, delta.Y, delta.Z);

    public VoxelShape Move(Vec3i delta)
    {
        ArgumentNullException.ThrowIfNull(delta);
        return Move(delta.X, delta.Y, delta.Z);
    }

    public VoxelShape Move(double dx, double dy, double dz) =>
        IsEmpty()
            ? Shapes.Empty()
            : new ArrayVoxelShape(
                shape,
                new OffsetDoubleList(GetCoords(Direction.Axis.X), dx),
                new OffsetDoubleList(GetCoords(Direction.Axis.Y), dy),
                new OffsetDoubleList(GetCoords(Direction.Axis.Z), dz));

    public VoxelShape Optimize()
    {
        VoxelShape[] result = [Shapes.Empty()];
        ForAllBoxes((x1, y1, z1, x2, y2, z2) =>
            result[0] = Shapes.JoinUnoptimized(result[0], Shapes.Box(x1, y1, z1, x2, y2, z2), BooleanOp.Or));
        return result[0];
    }

    public void ForAllEdges(Shapes.DoubleLineConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        shape.ForAllEdges(
            (xi1, yi1, zi1, xi2, yi2, zi2) => consumer(
                Get(Direction.Axis.X, xi1),
                Get(Direction.Axis.Y, yi1),
                Get(Direction.Axis.Z, zi1),
                Get(Direction.Axis.X, xi2),
                Get(Direction.Axis.Y, yi2),
                Get(Direction.Axis.Z, zi2)),
            true);
    }

    public void ForAllBoxes(Shapes.DoubleLineConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        DoubleList xCoords = GetCoords(Direction.Axis.X);
        DoubleList yCoords = GetCoords(Direction.Axis.Y);
        DoubleList zCoords = GetCoords(Direction.Axis.Z);
        shape.ForAllBoxes(
            (xi1, yi1, zi1, xi2, yi2, zi2) => consumer(
                xCoords.GetDouble(xi1),
                yCoords.GetDouble(yi1),
                zCoords.GetDouble(zi1),
                xCoords.GetDouble(xi2),
                yCoords.GetDouble(yi2),
                zCoords.GetDouble(zi2)),
            true);
    }

    public List<AABB> ToAabbs()
    {
        var list = new List<AABB>();
        ForAllBoxes((x1, y1, z1, x2, y2, z2) => list.Add(new AABB(x1, y1, z1, x2, y2, z2)));
        return list;
    }

    public double Min(Direction.Axis aAxis, double b, double c)
    {
        ArgumentNullException.ThrowIfNull(aAxis);
        Direction.Axis bAxis = AxisCycle.Forward.Cycle(aAxis);
        Direction.Axis cAxis = AxisCycle.Backward.Cycle(aAxis);
        int bi = FindIndex(bAxis, b);
        int ci = FindIndex(cAxis, c);
        int i = shape.FirstFull(aAxis, bi, ci);
        return i >= shape.GetSize(aAxis) ? double.PositiveInfinity : Get(aAxis, i);
    }

    public double Max(Direction.Axis aAxis, double b, double c)
    {
        ArgumentNullException.ThrowIfNull(aAxis);
        Direction.Axis bAxis = AxisCycle.Forward.Cycle(aAxis);
        Direction.Axis cAxis = AxisCycle.Backward.Cycle(aAxis);
        int bi = FindIndex(bAxis, b);
        int ci = FindIndex(cAxis, c);
        int i = shape.LastFull(aAxis, bi, ci);
        return i <= 0 ? double.NegativeInfinity : Get(aAxis, i);
    }

    protected virtual int FindIndex(Direction.Axis axis, double coord) =>
        Mth.BinarySearch(0, shape.GetSize(axis) + 1, index => coord < Get(axis, index)) - 1;

    public BlockHitResult? Clip(Vec3 from, Vec3 to, BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        if (IsEmpty())
        {
            return null;
        }

        Vec3 diff = to.Subtract(from);
        if (diff.LengthSqr() < 1.0E-7)
        {
            return null;
        }

        Vec3 testPoint = from.Add(diff.Scale(0.001));
        return shape.IsFullWide(
                FindIndex(Direction.Axis.X, testPoint.X - pos.X),
                FindIndex(Direction.Axis.Y, testPoint.Y - pos.Y),
                FindIndex(Direction.Axis.Z, testPoint.Z - pos.Z))
            ? new BlockHitResult(
                testPoint,
                Direction.GetApproximateNearest(diff.X, diff.Y, diff.Z).GetOpposite(),
                pos,
                true)
            : AABB.Clip(ToAabbs(), from, to, pos);
    }

    public Optional<Vec3> ClosestPointTo(Vec3 point)
    {
        if (IsEmpty())
        {
            return Optional<Vec3>.Empty;
        }

        Vec3? closest = null;
        ForAllBoxes((x1, y1, z1, x2, y2, z2) =>
        {
            double x = Mth.Clamp(point.X, x1, x2);
            double y = Mth.Clamp(point.Y, y1, y2);
            double z = Mth.Clamp(point.Z, z1, z2);
            if (closest is null || point.DistanceToSqr(x, y, z) < point.DistanceToSqr(closest.Value))
            {
                closest = new Vec3(x, y, z);
            }
        });
        return Optional<Vec3>.Of(closest!.Value);
    }

    public VoxelShape GetFaceShape(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        if (!IsEmpty() && !ReferenceEquals(this, Shapes.Block()))
        {
            if (_faces is not null)
            {
                VoxelShape? face = _faces[direction.Ordinal];
                if (face is not null)
                {
                    return face;
                }
            }
            else
            {
                _faces = new VoxelShape?[6];
            }

            VoxelShape calculatedFace = CalculateFace(direction);
            _faces[direction.Ordinal] = calculatedFace;
            return calculatedFace;
        }

        return this;
    }

    private VoxelShape CalculateFace(Direction direction)
    {
        Direction.Axis axis = direction.GetAxis();
        if (IsCubeLikeAlong(axis))
        {
            return this;
        }

        Direction.AxisDirection sign = direction.GetAxisDirection();
        int index = FindIndex(axis, ReferenceEquals(sign, Direction.AxisDirection.Positive) ? 0.9999999 : 1.0E-7);
        var slice = new SliceShape(this, axis, index);
        if (slice.IsEmpty())
        {
            return Shapes.Empty();
        }

        return slice.IsCubeLike() ? Shapes.Block() : slice;
    }

    protected bool IsCubeLike()
    {
        foreach (Direction.Axis axis in Direction.Axis.Values)
        {
            if (!IsCubeLikeAlong(axis))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsCubeLikeAlong(Direction.Axis axis)
    {
        DoubleList coords = GetCoords(axis);
        return coords.Size == 2
            && Shapes.FuzzyEquals(coords.GetDouble(0), 0.0, 1.0E-7)
            && Shapes.FuzzyEquals(coords.GetDouble(1), 1.0, 1.0E-7);
    }

    public double Collide(Direction.Axis axis, AABB moving, double distance)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return CollideX(AxisCycle.Between(axis, Direction.Axis.X), moving, distance);
    }

    protected double CollideX(AxisCycle transform, AABB moving, double distance)
    {
        if (IsEmpty())
        {
            return distance;
        }

        if (Math.Abs(distance) < 1.0E-7)
        {
            return 0.0;
        }

        AxisCycle inverse = transform.Inverse();
        Direction.Axis aAxis = inverse.Cycle(Direction.Axis.X);
        Direction.Axis bAxis = inverse.Cycle(Direction.Axis.Y);
        Direction.Axis cAxis = inverse.Cycle(Direction.Axis.Z);
        double maxA = moving.Max(aAxis);
        double minA = moving.Min(aAxis);
        int aMin = FindIndex(aAxis, minA + 1.0E-7);
        int aMax = FindIndex(aAxis, maxA - 1.0E-7);
        int bMin = Math.Max(0, FindIndex(bAxis, moving.Min(bAxis) + 1.0E-7));
        int bMax = Math.Min(shape.GetSize(bAxis), FindIndex(bAxis, moving.Max(bAxis) - 1.0E-7) + 1);
        int cMin = Math.Max(0, FindIndex(cAxis, moving.Min(cAxis) + 1.0E-7));
        int cMax = Math.Min(shape.GetSize(cAxis), FindIndex(cAxis, moving.Max(cAxis) - 1.0E-7) + 1);
        int aSize = shape.GetSize(aAxis);
        if (distance > 0.0)
        {
            for (int a = aMax + 1; a < aSize; a++)
            {
                for (int b = bMin; b < bMax; b++)
                {
                    for (int c = cMin; c < cMax; c++)
                    {
                        if (shape.IsFullWide(inverse, a, b, c))
                        {
                            double newDistance = Get(aAxis, a) - maxA;
                            if (newDistance >= -1.0E-7)
                            {
                                distance = Math.Min(distance, newDistance);
                            }

                            return distance;
                        }
                    }
                }
            }
        }
        else if (distance < 0.0)
        {
            for (int a = aMin - 1; a >= 0; a--)
            {
                for (int b = bMin; b < bMax; b++)
                {
                    for (int c = cMin; c < cMax; c++)
                    {
                        if (shape.IsFullWide(inverse, a, b, c))
                        {
                            double newDistance = Get(aAxis, a + 1) - minA;
                            if (newDistance <= 1.0E-7)
                            {
                                distance = Math.Max(distance, newDistance);
                            }

                            return distance;
                        }
                    }
                }
            }
        }

        return distance;
    }

    public override string ToString() => IsEmpty() ? "EMPTY" : "VoxelShape[" + Bounds() + "]";
}
