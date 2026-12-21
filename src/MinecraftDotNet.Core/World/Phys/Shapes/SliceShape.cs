using MinecraftDotNet.Core;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// A single-layer slice of a voxel shape.
/// Port of the Java 26.3 <c>SliceShape</c>.
/// </summary>
public class SliceShape : VoxelShape
{
    private static readonly DoubleList SliceCoords = new CubePointRange(1);

    private readonly VoxelShape _delegate;
    private readonly Direction.Axis _axis;

    public SliceShape(VoxelShape @delegate, Direction.Axis axis, int point)
        : base(MakeSlice(@delegate.shape, axis, point))
    {
        ArgumentNullException.ThrowIfNull(@delegate);
        ArgumentNullException.ThrowIfNull(axis);
        _delegate = @delegate;
        _axis = axis;
    }

    private static DiscreteVoxelShape MakeSlice(DiscreteVoxelShape @delegate, Direction.Axis axis, int point)
    {
        ArgumentNullException.ThrowIfNull(@delegate);
        ArgumentNullException.ThrowIfNull(axis);
        return new SubShape(
            @delegate,
            axis.Choose(point, 0, 0),
            axis.Choose(0, point, 0),
            axis.Choose(0, 0, point),
            axis.Choose(point + 1, @delegate.xSize, @delegate.xSize),
            axis.Choose(@delegate.ySize, point + 1, @delegate.ySize),
            axis.Choose(@delegate.zSize, @delegate.zSize, point + 1));
    }

    public override DoubleList GetCoords(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return ReferenceEquals(axis, _axis) ? SliceCoords : _delegate.GetCoords(axis);
    }
}
