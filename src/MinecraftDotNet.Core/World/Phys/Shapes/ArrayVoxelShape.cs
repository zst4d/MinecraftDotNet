using MinecraftDotNet.Core;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// A voxel shape with arbitrary coordinate arrays along each axis.
/// Port of the Java 26.3 <c>ArrayVoxelShape</c>.
/// </summary>
public class ArrayVoxelShape : VoxelShape
{
    private readonly DoubleList _xs;
    private readonly DoubleList _ys;
    private readonly DoubleList _zs;

    internal ArrayVoxelShape(DiscreteVoxelShape shape, double[] xs, double[] ys, double[] zs)
        : this(
            shape,
            DoubleArrayList.Wrap(CopyOf(xs, shape.GetXSize() + 1)),
            DoubleArrayList.Wrap(CopyOf(ys, shape.GetYSize() + 1)),
            DoubleArrayList.Wrap(CopyOf(zs, shape.GetZSize() + 1)))
    {
    }

    internal ArrayVoxelShape(DiscreteVoxelShape shape, DoubleList xs, DoubleList ys, DoubleList zs)
        : base(shape)
    {
        ArgumentNullException.ThrowIfNull(xs);
        ArgumentNullException.ThrowIfNull(ys);
        ArgumentNullException.ThrowIfNull(zs);
        int xSize = shape.GetXSize() + 1;
        int ySize = shape.GetYSize() + 1;
        int zSize = shape.GetZSize() + 1;
        if (xSize == xs.Size && ySize == ys.Size && zSize == zs.Size)
        {
            _xs = xs;
            _ys = ys;
            _zs = zs;
        }
        else
        {
            throw new ArgumentException("Lengths of point arrays must be consistent with the size of the VoxelShape.");
        }
    }

    private static double[] CopyOf(double[] source, int length)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (length < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length), length, null);
        }

        var result = new double[length];
        Array.Copy(source, result, Math.Min(source.Length, length));
        return result;
    }

    public override DoubleList GetCoords(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        if (ReferenceEquals(axis, Direction.Axis.X))
        {
            return _xs;
        }

        return ReferenceEquals(axis, Direction.Axis.Y) ? _ys : _zs;
    }
}
