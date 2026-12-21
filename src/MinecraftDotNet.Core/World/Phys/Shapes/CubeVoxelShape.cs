using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// A voxel shape whose coordinates are evenly spaced cube points.
/// Port of the Java 26.3 <c>CubeVoxelShape</c>.
/// </summary>
public sealed class CubeVoxelShape : VoxelShape
{
    public CubeVoxelShape(DiscreteVoxelShape shape)
        : base(shape)
    {
    }

    public override DoubleList GetCoords(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return new CubePointRange(shape.GetSize(axis));
    }

    protected override int FindIndex(Direction.Axis axis, double coord)
    {
        int size = shape.GetSize(axis);
        return Mth.Floor(Mth.Clamp(coord * size, -1.0, size));
    }
}
