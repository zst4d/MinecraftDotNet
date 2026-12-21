using MinecraftDotNet.Core;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Conversion between directions/degrees and the 4-bit rotation segment used by
/// <c>BlockStateProperties.ROTATION_16</c>. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.RotationSegment</c>.
/// </summary>
public static class RotationSegment
{
    private const int North0 = 0;
    private const int East90 = 4;
    private const int South180 = 8;
    private const int West270 = 12;

    private static readonly SegmentedAnglePrecision SegmentedAngle16 = new(4);
    private static readonly int MaxSegmentIndexValue = SegmentedAngle16.GetMask();

    public static int GetMaxSegmentIndex() => MaxSegmentIndexValue;

    public static int ConvertToSegment(Direction direction) => SegmentedAngle16.FromDirection(direction);

    public static int ConvertToSegment(float rotDegrees) => SegmentedAngle16.FromDegrees(rotDegrees);

    public static Optional<Direction> ConvertToDirection(int segment)
    {
        Direction? result = segment switch
        {
            North0 => Direction.North,
            East90 => Direction.East,
            South180 => Direction.South,
            West270 => Direction.West,
            _ => null,
        };
        return result is null ? Optional<Direction>.Empty : Optional<Direction>.Of(result);
    }

    public static float ConvertToDegrees(int segment) => SegmentedAngle16.ToDegrees(segment);
}
