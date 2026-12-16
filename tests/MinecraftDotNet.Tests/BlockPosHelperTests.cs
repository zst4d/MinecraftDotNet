using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level.Block;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected behavior comes from Java 26.3 <c>net.minecraft.core.BlockPos</c>
/// coordinate helpers and <c>MutableBlockPos</c> AxisCycle/Rotation methods.
/// </summary>
public class BlockPosHelperTests
{
    [Fact]
    public void Containing_Double_FloorsAndUsesJavaNarrowing()
    {
        Assert.Equal(new BlockPos(1, -1, 2), BlockPos.Containing(1.9, -0.1, 2.0));
        Assert.Equal(
            new BlockPos(0, int.MaxValue, int.MinValue),
            BlockPos.Containing(double.NaN, double.PositiveInfinity, double.NegativeInfinity));
    }

    [Fact]
    public void Containing_Position_FloorsCoordinates()
    {
        Position pos = new FixedPosition(1.9, -0.1, 2.0);
        Assert.Equal(new BlockPos(1, -1, 2), BlockPos.Containing(pos));
    }

    [Fact]
    public void MinAndMax_ChooseCoordinatesIndependently()
    {
        var a = new BlockPos(1, 10, -5);
        var b = new BlockPos(3, -2, 7);

        Assert.Equal(new BlockPos(1, -2, -5), BlockPos.Min(a, b));
        Assert.Equal(new BlockPos(3, 10, 7), BlockPos.Max(a, b));
    }

    [Fact]
    public void GetFlatIndex_ClearsLowFourBits()
    {
        Assert.Equal(12336L, BlockPos.GetFlatIndex(12345L));
        Assert.Equal(-16L, BlockPos.GetFlatIndex(-1L));
        Assert.Equal(0L, BlockPos.GetFlatIndex(0L));
    }

    [Fact]
    public void Rotate_AllRotationsMatchJava()
    {
        var pos = new BlockPos(1, 2, 3);

        Assert.Same(pos, pos.Rotate(Rotation.None));
        Assert.Equal(new BlockPos(-3, 2, 1), pos.Rotate(Rotation.Clockwise90));
        Assert.Equal(new BlockPos(-1, 2, -3), pos.Rotate(Rotation.Clockwise180));
        Assert.Equal(new BlockPos(3, 2, -1), pos.Rotate(Rotation.CounterClockwise90));
        Assert.Equal(new BlockPos(1, 2, 3), pos);
    }

    [Fact]
    public void Rotate_NegatingIntMinValueWraps()
    {
        var pos = new BlockPos(int.MinValue, 5, 7);

        Assert.Equal(new BlockPos(-7, 5, int.MinValue), pos.Rotate(Rotation.Clockwise90));
        Assert.Equal(new BlockPos(int.MinValue, 5, -7), pos.Rotate(Rotation.Clockwise180));
        Assert.Equal(new BlockPos(7, 5, int.MinValue), pos.Rotate(Rotation.CounterClockwise90));
    }

    [Fact]
    public void Cross_UsesRightHandedFormula()
    {
        var pos = new BlockPos(1, 2, 3);
        Assert.Equal(new BlockPos(-3, 6, -3), pos.Cross(new Vec3i(4, 5, 6)));
        Assert.Equal(new BlockPos(0, 3, -2), pos.Cross(Direction.East.GetStep()));
    }

    [Fact]
    public void AtY_ReplacesYAndLeavesOriginalUnchanged()
    {
        var pos = new BlockPos(1, 2, 3);
        BlockPos atY = pos.AtY(9);

        Assert.NotSame(pos, atY);
        Assert.Equal(new BlockPos(1, 9, 3), atY);
        Assert.Equal(new BlockPos(1, 2, 3), pos);
    }

    [Fact]
    public void MutableRotate_ReturnsImmutableBlockPosAndDoesNotMutate()
    {
        var pos = new BlockPos.MutableBlockPos(1, 2, 3);

        BlockPos rotated = pos.Rotate(Rotation.Clockwise90);
        Assert.IsType<BlockPos>(rotated);
        Assert.Equal(new BlockPos(-3, 2, 1), rotated);
        Assert.Equal(new BlockPos(1, 2, 3), pos);

        BlockPos none = pos.Rotate(Rotation.None);
        Assert.IsType<BlockPos>(none);
        Assert.NotSame(pos, none);
        Assert.Equal(new BlockPos(1, 2, 3), none);
    }

    [Fact]
    public void MutableSet_AxisCycle_TransformsCoordinates()
    {
        var pos = new BlockPos.MutableBlockPos(9, 9, 9);

        Assert.Same(pos, pos.Set(AxisCycle.None, 1, 2, 3));
        Assert.Equal(new BlockPos(1, 2, 3), pos);

        Assert.Same(pos, pos.Set(AxisCycle.Forward, 1, 2, 3));
        Assert.Equal(new BlockPos(3, 1, 2), pos);

        Assert.Same(pos, pos.Set(AxisCycle.Backward, 1, 2, 3));
        Assert.Equal(new BlockPos(2, 3, 1), pos);
    }

    [Fact]
    public void TraversalNodeStatus_NamesMatchJava()
    {
        Assert.Equal("ACCEPT", BlockPos.TraversalNodeStatus.Accept.ToString());
        Assert.Equal("SKIP", BlockPos.TraversalNodeStatus.Skip.ToString());
        Assert.Equal("STOP", BlockPos.TraversalNodeStatus.Stop.ToString());
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => BlockPos.Containing((Position)null!));
        Assert.Throws<ArgumentNullException>(() => BlockPos.Min(null!, new BlockPos(0, 0, 0)));
        Assert.Throws<ArgumentNullException>(() => BlockPos.Min(new BlockPos(0, 0, 0), null!));
        Assert.Throws<ArgumentNullException>(() => BlockPos.Max(null!, new BlockPos(0, 0, 0)));
        Assert.Throws<ArgumentNullException>(() => BlockPos.Max(new BlockPos(0, 0, 0), null!));
        Assert.Throws<ArgumentNullException>(() => new BlockPos(1, 2, 3).Rotate(null!));
        Assert.Throws<ArgumentNullException>(() => new BlockPos(1, 2, 3).Cross(null!));
        Assert.Throws<ArgumentNullException>(() => new BlockPos.MutableBlockPos().Set((AxisCycle)null!, 1, 2, 3));
    }

    private sealed record FixedPosition(double X, double Y, double Z) : Position;
}
