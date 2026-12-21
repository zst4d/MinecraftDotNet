using MinecraftDotNet.Core;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// A discrete three-dimensional voxel occupancy grid.
/// Port of the Java 26.3 <c>net.minecraft.world.phys.shapes.DiscreteVoxelShape</c>.
/// </summary>
public abstract class DiscreteVoxelShape
{
    private static readonly Direction.Axis[] AxisValues = Direction.Axis.Values;

    protected internal readonly int xSize;
    protected internal readonly int ySize;
    protected internal readonly int zSize;

    protected DiscreteVoxelShape(int xSize, int ySize, int zSize)
    {
        if (xSize >= 0 && ySize >= 0 && zSize >= 0)
        {
            this.xSize = xSize;
            this.ySize = ySize;
            this.zSize = zSize;
        }
        else
        {
            throw new ArgumentException(
                "Need all positive sizes: x: " + xSize + ", y: " + ySize + ", z: " + zSize);
        }
    }

    public DiscreteVoxelShape Rotate(OctahedralGroup rotation)
    {
        if (rotation.Equals(OctahedralGroup.Identity))
        {
            return this;
        }

        (int vx, int vy, int vz) = RotateVector(rotation, xSize, ySize, zSize);
        int shiftX = FixupCoordinate(ref vx);
        int shiftY = FixupCoordinate(ref vy);
        int shiftZ = FixupCoordinate(ref vz);
        DiscreteVoxelShape newShape = new BitSetDiscreteVoxelShape(vx, vy, vz);

        for (int x = 0; x < xSize; x++)
        {
            for (int y = 0; y < ySize; y++)
            {
                for (int z = 0; z < zSize; z++)
                {
                    if (IsFull(x, y, z))
                    {
                        (int newPosX, int newPosY, int newPosZ) = RotateVector(rotation, x, y, z);
                        newShape.Fill(shiftX + newPosX, shiftY + newPosY, shiftZ + newPosZ);
                    }
                }
            }
        }

        return newShape;
    }

    private static int FixupCoordinate(ref int value)
    {
        if (value < 0)
        {
            int original = value;
            value = unchecked(-original);
            return unchecked(-original - 1);
        }

        return 0;
    }

    private static (int X, int Y, int Z) RotateVector(OctahedralGroup rotation, int x, int y, int z)
    {
        SymmetricGroup3 permutation = rotation.Permutation();
        int rotatedX = Choose(permutation.Permute(0), x, y, z);
        int rotatedY = Choose(permutation.Permute(1), x, y, z);
        int rotatedZ = Choose(permutation.Permute(2), x, y, z);
        if (rotation.Inverts(Direction.Axis.X))
        {
            rotatedX = -rotatedX;
        }

        if (rotation.Inverts(Direction.Axis.Y))
        {
            rotatedY = -rotatedY;
        }

        if (rotation.Inverts(Direction.Axis.Z))
        {
            rotatedZ = -rotatedZ;
        }

        return (rotatedX, rotatedY, rotatedZ);
    }

    private static int Choose(int index, int x, int y, int z) =>
        index == 0 ? x : index == 1 ? y : z;

    public bool IsFullWide(AxisCycle transform, int x, int y, int z)
    {
        ArgumentNullException.ThrowIfNull(transform);
        return IsFullWide(
            transform.Cycle(x, y, z, Direction.Axis.X),
            transform.Cycle(x, y, z, Direction.Axis.Y),
            transform.Cycle(x, y, z, Direction.Axis.Z));
    }

    public bool IsFullWide(int x, int y, int z)
    {
        if (x < 0 || y < 0 || z < 0)
        {
            return false;
        }

        return x < xSize && y < ySize && z < zSize && IsFull(x, y, z);
    }

    public bool IsFull(AxisCycle transform, int x, int y, int z)
    {
        ArgumentNullException.ThrowIfNull(transform);
        return IsFull(
            transform.Cycle(x, y, z, Direction.Axis.X),
            transform.Cycle(x, y, z, Direction.Axis.Y),
            transform.Cycle(x, y, z, Direction.Axis.Z));
    }

    public abstract bool IsFull(int x, int y, int z);

    public abstract void Fill(int x, int y, int z);

    public virtual bool IsEmpty()
    {
        foreach (Direction.Axis axis in AxisValues)
        {
            if (FirstFull(axis) >= LastFull(axis))
            {
                return true;
            }
        }

        return false;
    }

    public abstract int FirstFull(Direction.Axis axis);

    public abstract int LastFull(Direction.Axis axis);

    public int FirstFull(Direction.Axis aAxis, int b, int c)
    {
        ArgumentNullException.ThrowIfNull(aAxis);
        int aSize = GetSize(aAxis);
        if (b >= 0 && c >= 0)
        {
            Direction.Axis bAxis = AxisCycle.Forward.Cycle(aAxis);
            Direction.Axis cAxis = AxisCycle.Backward.Cycle(aAxis);
            if (b < GetSize(bAxis) && c < GetSize(cAxis))
            {
                AxisCycle transform = AxisCycle.Between(Direction.Axis.X, aAxis);
                for (int a = 0; a < aSize; a++)
                {
                    if (IsFull(transform, a, b, c))
                    {
                        return a;
                    }
                }

                return aSize;
            }

            return aSize;
        }

        return aSize;
    }

    public int LastFull(Direction.Axis aAxis, int b, int c)
    {
        ArgumentNullException.ThrowIfNull(aAxis);
        if (b >= 0 && c >= 0)
        {
            Direction.Axis bAxis = AxisCycle.Forward.Cycle(aAxis);
            Direction.Axis cAxis = AxisCycle.Backward.Cycle(aAxis);
            if (b < GetSize(bAxis) && c < GetSize(cAxis))
            {
                int aSize = GetSize(aAxis);
                AxisCycle transform = AxisCycle.Between(Direction.Axis.X, aAxis);
                for (int a = aSize - 1; a >= 0; a--)
                {
                    if (IsFull(transform, a, b, c))
                    {
                        return a + 1;
                    }
                }

                return 0;
            }

            return 0;
        }

        return 0;
    }

    public int GetSize(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return axis.Choose(xSize, ySize, zSize);
    }

    public int GetXSize() => GetSize(Direction.Axis.X);

    public int GetYSize() => GetSize(Direction.Axis.Y);

    public int GetZSize() => GetSize(Direction.Axis.Z);

    public delegate void IntLineConsumer(int x1, int y1, int z1, int x2, int y2, int z2);

    public delegate void IntFaceConsumer(Direction direction, int x, int y, int z);

    public void ForAllEdges(IntLineConsumer consumer, bool mergeNeighbors)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        ForAllAxisEdges(consumer, AxisCycle.None, mergeNeighbors);
        ForAllAxisEdges(consumer, AxisCycle.Forward, mergeNeighbors);
        ForAllAxisEdges(consumer, AxisCycle.Backward, mergeNeighbors);
    }

    private void ForAllAxisEdges(IntLineConsumer consumer, AxisCycle transform, bool mergeNeighbors)
    {
        AxisCycle inverse = transform.Inverse();
        int aSize = GetSize(inverse.Cycle(Direction.Axis.X));
        int bSize = GetSize(inverse.Cycle(Direction.Axis.Y));
        int cSize = GetSize(inverse.Cycle(Direction.Axis.Z));

        for (int a = 0; a <= aSize; a++)
        {
            for (int b = 0; b <= bSize; b++)
            {
                int lastStart = -1;
                for (int c = 0; c <= cSize; c++)
                {
                    int fullSectors = 0;
                    int oddSectors = 0;
                    for (int da = 0; da <= 1; da++)
                    {
                        for (int db = 0; db <= 1; db++)
                        {
                            if (IsFullWide(inverse, a + da - 1, b + db - 1, c))
                            {
                                fullSectors++;
                                oddSectors ^= da ^ db;
                            }
                        }
                    }

                    if (fullSectors == 1
                        || fullSectors == 3
                        || (fullSectors == 2 && (oddSectors & 1) == 0))
                    {
                        if (mergeNeighbors)
                        {
                            if (lastStart == -1)
                            {
                                lastStart = c;
                            }
                        }
                        else
                        {
                            consumer(
                                inverse.Cycle(a, b, c, Direction.Axis.X),
                                inverse.Cycle(a, b, c, Direction.Axis.Y),
                                inverse.Cycle(a, b, c, Direction.Axis.Z),
                                inverse.Cycle(a, b, c + 1, Direction.Axis.X),
                                inverse.Cycle(a, b, c + 1, Direction.Axis.Y),
                                inverse.Cycle(a, b, c + 1, Direction.Axis.Z));
                        }
                    }
                    else if (lastStart != -1)
                    {
                        consumer(
                            inverse.Cycle(a, b, lastStart, Direction.Axis.X),
                            inverse.Cycle(a, b, lastStart, Direction.Axis.Y),
                            inverse.Cycle(a, b, lastStart, Direction.Axis.Z),
                            inverse.Cycle(a, b, c, Direction.Axis.X),
                            inverse.Cycle(a, b, c, Direction.Axis.Y),
                            inverse.Cycle(a, b, c, Direction.Axis.Z));
                        lastStart = -1;
                    }
                }
            }
        }
    }

    public void ForAllBoxes(IntLineConsumer consumer, bool mergeNeighbors)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        BitSetDiscreteVoxelShape.ForAllBoxes(this, consumer, mergeNeighbors);
    }

    public void ForAllFaces(IntFaceConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        ForAllAxisFaces(consumer, AxisCycle.None);
        ForAllAxisFaces(consumer, AxisCycle.Forward);
        ForAllAxisFaces(consumer, AxisCycle.Backward);
    }

    private void ForAllAxisFaces(IntFaceConsumer consumer, AxisCycle transform)
    {
        AxisCycle inverse = transform.Inverse();
        Direction.Axis cAxis = inverse.Cycle(Direction.Axis.Z);
        int aSize = GetSize(inverse.Cycle(Direction.Axis.X));
        int bSize = GetSize(inverse.Cycle(Direction.Axis.Y));
        int cSize = GetSize(cAxis);
        Direction negative = Direction.FromAxisAndDirection(cAxis, Direction.AxisDirection.Negative);
        Direction positive = Direction.FromAxisAndDirection(cAxis, Direction.AxisDirection.Positive);

        for (int a = 0; a < aSize; a++)
        {
            for (int b = 0; b < bSize; b++)
            {
                bool lastFull = false;
                for (int c = 0; c <= cSize; c++)
                {
                    bool full = c != cSize && IsFull(inverse, a, b, c);
                    if (!lastFull && full)
                    {
                        consumer(
                            negative,
                            inverse.Cycle(a, b, c, Direction.Axis.X),
                            inverse.Cycle(a, b, c, Direction.Axis.Y),
                            inverse.Cycle(a, b, c, Direction.Axis.Z));
                    }

                    if (lastFull && !full)
                    {
                        consumer(
                            positive,
                            inverse.Cycle(a, b, c - 1, Direction.Axis.X),
                            inverse.Cycle(a, b, c - 1, Direction.Axis.Y),
                            inverse.Cycle(a, b, c - 1, Direction.Axis.Z));
                    }

                    lastFull = full;
                }
            }
        }
    }
}
