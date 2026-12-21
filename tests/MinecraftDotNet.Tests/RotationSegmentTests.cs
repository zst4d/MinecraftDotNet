using MinecraftDotNet.Core;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block.State.Properties;
using Xunit;

namespace MinecraftDotNet.Tests;

public class RotationSegmentTests
{
    [Fact]
    public void SegmentedAnglePrecision_validates_precision_and_exposes_mask()
    {
        Assert.Equal(
            "Precision cannot be less than 2 bits",
            Assert.Throws<ArgumentException>(() => new SegmentedAnglePrecision(1)).Message);
        Assert.Equal(
            "Precision cannot be greater than 30 bits",
            Assert.Throws<ArgumentException>(() => new SegmentedAnglePrecision(31)).Message);

        Assert.Equal(3, new SegmentedAnglePrecision(2).GetMask());
        Assert.Equal(15, new SegmentedAnglePrecision(4).GetMask());
        Assert.Equal(1073741823, new SegmentedAnglePrecision(30).GetMask());
    }

    [Fact]
    public void SegmentedAnglePrecision_direction_degree_and_axis_conversions_match_java()
    {
        var precision = new SegmentedAnglePrecision(4);

        // Java SegmentedAnglePrecision.fromDirection uses Direction.get2DDataValue:
        // South=0, West=1, North=2, East=3, shifted by precision - 2.
        Assert.Equal(0, precision.FromDirection(Direction.South));
        Assert.Equal(4, precision.FromDirection(Direction.West));
        Assert.Equal(8, precision.FromDirection(Direction.North));
        Assert.Equal(12, precision.FromDirection(Direction.East));
        Assert.Equal(0, precision.FromDirection(Direction.Up));
        Assert.Equal(0, precision.FromDirection(Direction.Down));

        Assert.Equal(0, precision.FromDegrees(0.0F));
        Assert.Equal(4, precision.FromDegrees(90.0F));
        Assert.Equal(8, precision.FromDegrees(180.0F));
        Assert.Equal(12, precision.FromDegrees(270.0F));
        Assert.Equal(12, precision.FromDegrees(-90.0F));
        Assert.Equal(0, precision.FromDegrees(360.0F));
        // Math.round(float) ties toward positive infinity.
        Assert.Equal(1, precision.FromDegreesWithTurns(11.25F));
        Assert.Equal(2, precision.FromDegreesWithTurns(33.75F));
        Assert.Equal(0, precision.FromDegreesWithTurns(-11.25F));
        Assert.Equal(1, precision.FromDegrees(11.25F));
        Assert.Equal(0, precision.FromDegrees(-11.25F));

        Assert.Equal(45.0F, precision.ToDegrees(2));
        Assert.Equal(90.0F, precision.ToDegrees(4));
        Assert.Equal(-180.0F, precision.ToDegrees(8));
        Assert.Equal(-90.0F, precision.ToDegrees(12));
        Assert.Equal(-22.5F, precision.ToDegrees(-1));
        Assert.Equal(22.5F, precision.ToDegrees(17));
        Assert.Equal(45.0F, precision.ToDegreesWithTurns(2));

        Assert.Equal(15, precision.Normalize(-1));
        Assert.Equal(0, precision.Normalize(16));
        Assert.True(precision.IsSameAxis(0, 8));
        Assert.True(precision.IsSameAxis(1, 9));
        Assert.False(precision.IsSameAxis(0, 4));
        Assert.False(precision.IsSameAxis(3, 7));
    }

    [Fact]
    public void RotationSegment_matches_java_segment_mapping()
    {
        Assert.Equal(15, RotationSegment.GetMaxSegmentIndex());

        Assert.Equal(0, RotationSegment.ConvertToSegment(Direction.South));
        Assert.Equal(4, RotationSegment.ConvertToSegment(Direction.West));
        Assert.Equal(8, RotationSegment.ConvertToSegment(Direction.North));
        Assert.Equal(12, RotationSegment.ConvertToSegment(Direction.East));
        Assert.Equal(0, RotationSegment.ConvertToSegment(Direction.Up));

        Assert.Equal(4, RotationSegment.ConvertToSegment(90.0F));
        Assert.Equal(8, RotationSegment.ConvertToSegment(180.0F));
        Assert.Equal(12, RotationSegment.ConvertToSegment(270.0F));
        Assert.Equal(12, RotationSegment.ConvertToSegment(-90.0F));

        Assert.Same(Direction.North, RotationSegment.ConvertToDirection(0).Value);
        Assert.Same(Direction.East, RotationSegment.ConvertToDirection(4).Value);
        Assert.Same(Direction.South, RotationSegment.ConvertToDirection(8).Value);
        Assert.Same(Direction.West, RotationSegment.ConvertToDirection(12).Value);
        Assert.False(RotationSegment.ConvertToDirection(1).IsPresent);
        Assert.False(RotationSegment.ConvertToDirection(16).IsPresent);

        Assert.Equal(0.0F, RotationSegment.ConvertToDegrees(0));
        Assert.Equal(90.0F, RotationSegment.ConvertToDegrees(4));
        Assert.Equal(-180.0F, RotationSegment.ConvertToDegrees(8));
        Assert.Equal(-90.0F, RotationSegment.ConvertToDegrees(12));
    }
}
