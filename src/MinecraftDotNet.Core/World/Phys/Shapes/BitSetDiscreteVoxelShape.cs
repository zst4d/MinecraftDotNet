using MinecraftDotNet.Core;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Voxel occupancy backed by a compact boolean bitset.
/// Port of the Java 26.3 <c>BitSetDiscreteVoxelShape</c>.
/// </summary>
public sealed class BitSetDiscreteVoxelShape : DiscreteVoxelShape
{
    private bool[] _storage;
    private int _xMin;
    private int _yMin;
    private int _zMin;
    private int _xMax;
    private int _yMax;
    private int _zMax;

    public BitSetDiscreteVoxelShape(int xSize, int ySize, int zSize)
        : base(xSize, ySize, zSize)
    {
        _storage = new bool[unchecked(xSize * ySize * zSize)];
        _xMin = xSize;
        _yMin = ySize;
        _zMin = zSize;
    }

    public static BitSetDiscreteVoxelShape WithFilledBounds(
        int xSize,
        int ySize,
        int zSize,
        int xMin,
        int yMin,
        int zMin,
        int xMax,
        int yMax,
        int zMax)
    {
        var shape = new BitSetDiscreteVoxelShape(xSize, ySize, zSize)
        {
            _xMin = xMin,
            _yMin = yMin,
            _zMin = zMin,
            _xMax = xMax,
            _yMax = yMax,
            _zMax = zMax,
        };

        for (int x = xMin; x < xMax; x++)
        {
            for (int y = yMin; y < yMax; y++)
            {
                for (int z = zMin; z < zMax; z++)
                {
                    shape.FillUpdateBounds(x, y, z, updateBounds: false);
                }
            }
        }

        return shape;
    }

    public BitSetDiscreteVoxelShape(DiscreteVoxelShape voxelShape)
        : base(voxelShape.xSize, voxelShape.ySize, voxelShape.zSize)
    {
        ArgumentNullException.ThrowIfNull(voxelShape);
        if (voxelShape is BitSetDiscreteVoxelShape bitSet)
        {
            _storage = (bool[])bitSet._storage.Clone();
        }
        else
        {
            _storage = new bool[unchecked(xSize * ySize * zSize)];
            for (int x = 0; x < xSize; x++)
            {
                for (int y = 0; y < ySize; y++)
                {
                    for (int z = 0; z < zSize; z++)
                    {
                        if (voxelShape.IsFull(x, y, z))
                        {
                            SetBit(GetIndex(x, y, z));
                        }
                    }
                }
            }
        }

        _xMin = voxelShape.FirstFull(Direction.Axis.X);
        _yMin = voxelShape.FirstFull(Direction.Axis.Y);
        _zMin = voxelShape.FirstFull(Direction.Axis.Z);
        _xMax = voxelShape.LastFull(Direction.Axis.X);
        _yMax = voxelShape.LastFull(Direction.Axis.Y);
        _zMax = voxelShape.LastFull(Direction.Axis.Z);
    }

    private int GetIndex(int x, int y, int z) => unchecked((x * ySize + y) * zSize + z);

    private bool GetBit(int index)
    {
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, null);
        }

        return index < _storage.Length && _storage[index];
    }

    private void SetBit(int index)
    {
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, null);
        }

        if (index >= _storage.Length)
        {
            Array.Resize(ref _storage, Math.Max(index + 1, _storage.Length == 0 ? 1 : _storage.Length * 2));
        }

        _storage[index] = true;
    }

    private void ClearBitRange(int start, int end)
    {
        if (start < 0 || end < 0)
        {
            throw new ArgumentOutOfRangeException(start < 0 ? nameof(start) : nameof(end));
        }

        if (start >= end)
        {
            return;
        }

        int limit = Math.Min(end, _storage.Length);
        for (int i = Math.Min(start, limit); i < limit; i++)
        {
            _storage[i] = false;
        }
    }

    private int NextClearBit(int fromIndex)
    {
        if (fromIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fromIndex), fromIndex, null);
        }

        int limit = Math.Min(fromIndex, _storage.Length);
        for (int i = limit; i < _storage.Length; i++)
        {
            if (!_storage[i])
            {
                return i;
            }
        }

        return Math.Max(fromIndex, _storage.Length);
    }

    public override bool IsFull(int x, int y, int z) => GetBit(GetIndex(x, y, z));

    private void FillUpdateBounds(int x, int y, int z, bool updateBounds)
    {
        SetBit(GetIndex(x, y, z));
        if (updateBounds)
        {
            _xMin = Math.Min(_xMin, x);
            _yMin = Math.Min(_yMin, y);
            _zMin = Math.Min(_zMin, z);
            _xMax = Math.Max(_xMax, x + 1);
            _yMax = Math.Max(_yMax, y + 1);
            _zMax = Math.Max(_zMax, z + 1);
        }
    }

    public override void Fill(int x, int y, int z) => FillUpdateBounds(x, y, z, updateBounds: true);

    public override bool IsEmpty()
    {
        foreach (bool bit in _storage)
        {
            if (bit)
            {
                return false;
            }
        }

        return true;
    }

    public override int FirstFull(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return axis.Choose(_xMin, _yMin, _zMin);
    }

    public override int LastFull(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return axis.Choose(_xMax, _yMax, _zMax);
    }

    public static BitSetDiscreteVoxelShape Join(
        DiscreteVoxelShape first,
        DiscreteVoxelShape second,
        IndexMerger xMerger,
        IndexMerger yMerger,
        IndexMerger zMerger,
        BooleanOp op)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(xMerger);
        ArgumentNullException.ThrowIfNull(yMerger);
        ArgumentNullException.ThrowIfNull(zMerger);
        ArgumentNullException.ThrowIfNull(op);

        var shape = new BitSetDiscreteVoxelShape(xMerger.Size - 1, yMerger.Size - 1, zMerger.Size - 1);
        int[] bounds =
        [
            int.MaxValue,
            int.MaxValue,
            int.MaxValue,
            int.MinValue,
            int.MinValue,
            int.MinValue,
        ];

        xMerger.ForMergedIndexes((x1, x2, xr) =>
        {
            bool updatedSlice = false;
            yMerger.ForMergedIndexes((y1, y2, yr) =>
            {
                bool updatedColumn = false;
                zMerger.ForMergedIndexes((z1, z2, zr) =>
                {
                    if (op.Apply(first.IsFullWide(x1, y1, z1), second.IsFullWide(x2, y2, z2)))
                    {
                        shape.SetBit(shape.GetIndex(xr, yr, zr));
                        bounds[2] = Math.Min(bounds[2], zr);
                        bounds[5] = Math.Max(bounds[5], zr);
                        updatedColumn = true;
                    }

                    return true;
                });
                if (updatedColumn)
                {
                    bounds[1] = Math.Min(bounds[1], yr);
                    bounds[4] = Math.Max(bounds[4], yr);
                    updatedSlice = true;
                }

                return true;
            });
            if (updatedSlice)
            {
                bounds[0] = Math.Min(bounds[0], xr);
                bounds[3] = Math.Max(bounds[3], xr);
            }

            return true;
        });

        shape._xMin = bounds[0];
        shape._yMin = bounds[1];
        shape._zMin = bounds[2];
        shape._xMax = unchecked(bounds[3] + 1);
        shape._yMax = unchecked(bounds[4] + 1);
        shape._zMax = unchecked(bounds[5] + 1);
        return shape;
    }

    internal static void ForAllBoxes(DiscreteVoxelShape voxelShape, IntLineConsumer consumer, bool mergeNeighbors)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        var shape = new BitSetDiscreteVoxelShape(voxelShape);

        for (int y = 0; y < shape.ySize; y++)
        {
            for (int x = 0; x < shape.xSize; x++)
            {
                int lastStartZ = -1;
                for (int z = 0; z <= shape.zSize; z++)
                {
                    if (shape.IsFullWide(x, y, z))
                    {
                        if (mergeNeighbors)
                        {
                            if (lastStartZ == -1)
                            {
                                lastStartZ = z;
                            }
                        }
                        else
                        {
                            consumer(x, y, z, x + 1, y + 1, z + 1);
                        }
                    }
                    else if (lastStartZ != -1)
                    {
                        int endX = x;
                        int endY = y;
                        shape.ClearZStrip(lastStartZ, z, x, y);

                        while (shape.IsZStripFull(lastStartZ, z, endX + 1, y))
                        {
                            shape.ClearZStrip(lastStartZ, z, endX + 1, y);
                            endX++;
                        }

                        while (shape.IsXZRectangleFull(x, endX + 1, lastStartZ, z, endY + 1))
                        {
                            for (int cx = x; cx <= endX; cx++)
                            {
                                shape.ClearZStrip(lastStartZ, z, cx, endY + 1);
                            }

                            endY++;
                        }

                        consumer(x, y, lastStartZ, endX + 1, endY + 1, z);
                        lastStartZ = -1;
                    }
                }
            }
        }
    }

    private bool IsZStripFull(int startZ, int endZ, int x, int y) =>
        x < xSize && y < ySize
        && NextClearBit(GetIndex(x, y, startZ)) >= GetIndex(x, y, endZ);

    private bool IsXZRectangleFull(int startX, int endX, int startZ, int endZ, int y)
    {
        for (int x = startX; x < endX; x++)
        {
            if (!IsZStripFull(startZ, endZ, x, y))
            {
                return false;
            }
        }

        return true;
    }

    private void ClearZStrip(int startZ, int endZ, int x, int y) =>
        ClearBitRange(GetIndex(x, y, startZ), GetIndex(x, y, endZ));

    public bool IsInterior(int x, int y, int z)
    {
        bool isInterior = x > 0 && x < xSize - 1
            && y > 0 && y < ySize - 1
            && z > 0 && z < zSize - 1;
        return isInterior
            && IsFull(x, y, z)
            && IsFull(x - 1, y, z)
            && IsFull(x + 1, y, z)
            && IsFull(x, y - 1, z)
            && IsFull(x, y + 1, z)
            && IsFull(x, y, z - 1)
            && IsFull(x, y, z + 1);
    }
}
