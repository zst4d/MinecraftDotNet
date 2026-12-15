using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected values come from Java 26.3 <c>net.minecraft.core.QuartPos</c>:
/// 4 blocks per quart (2 bits), arithmetic right shifts for negative values,
/// and two's-complement masking for local coordinates.
/// </summary>
public class QuartPosTests
{
    [Fact]
    public void Constants_MatchJava()
    {
        Assert.Equal(2, QuartPos.Bits);
        Assert.Equal(4, QuartPos.Size);
        Assert.Equal(3, QuartPos.Mask);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    [InlineData(7, 1)]
    [InlineData(8, 2)]
    [InlineData(-1, -1)]
    [InlineData(-4, -1)]
    [InlineData(-5, -2)]
    [InlineData(int.MinValue, -536870912)]
    [InlineData(int.MaxValue, 536870911)]
    public void FromBlock_ShiftsRightArithmetically(int blockCoord, int expected)
    {
        Assert.Equal(expected, QuartPos.FromBlock(blockCoord));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    [InlineData(4, 0)]
    [InlineData(7, 3)]
    [InlineData(-1, 3)]
    [InlineData(-4, 0)]
    [InlineData(-5, 3)]
    public void QuartLocal_MasksLowTwoBits(int blockCoord, int expected)
    {
        Assert.Equal(expected, QuartPos.QuartLocal(blockCoord));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 4)]
    [InlineData(-1, -4)]
    [InlineData(-2, -8)]
    [InlineData(536870912, int.MinValue)] // Java int shift wraps
    public void ToBlock_ShiftsLeftTwo(int quart, int expected)
    {
        Assert.Equal(expected, QuartPos.ToBlock(quart));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 4)]
    [InlineData(-1, -4)]
    public void SectionConversions(int section, int quart)
    {
        Assert.Equal(quart, QuartPos.FromSection(section));
        Assert.Equal(section, QuartPos.ToSection(quart));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(-5)]
    [InlineData(123)]
    public void FromSectionAndToSection_RoundTrip(int section)
    {
        Assert.Equal(section, QuartPos.ToSection(QuartPos.FromSection(section)));
    }
}

/// <summary>
/// Expected values come from Java 26.3 <c>net.minecraft.core.AxisCycle</c>:
/// NONE picks (x, y, z); FORWARD picks (z, x, y); BACKWARD picks (y, z, x)
/// through the selected axis, and axis cycling follows enum order X, Y, Z.
/// </summary>
public class AxisCycleTests
{
    [Theory]
    [InlineData("x", 1)]
    [InlineData("y", 2)]
    [InlineData("z", 3)]
    public void None_ChoosesCoordinateOnAxis(string axisName, int expected)
    {
        Direction.Axis axis = DirectionTestData.Axis(axisName);
        Assert.Equal(expected, AxisCycle.None.Cycle(1, 2, 3, axis));
        Assert.Equal(expected, AxisCycle.None.Cycle(1.0, 2.0, 3.0, axis));
        Assert.Same(axis, AxisCycle.None.Cycle(axis));
    }

    [Theory]
    [InlineData("x", 3)]
    [InlineData("y", 1)]
    [InlineData("z", 2)]
    public void Forward_ChoosesZXY(string axisName, int expected)
    {
        // Java: axis.choose(z, x, y)
        Direction.Axis axis = DirectionTestData.Axis(axisName);
        Assert.Equal(expected, AxisCycle.Forward.Cycle(1, 2, 3, axis));
        Assert.Equal(expected, AxisCycle.Forward.Cycle(1.0, 2.0, 3.0, axis));
    }

    [Theory]
    [InlineData("x", 2)]
    [InlineData("y", 3)]
    [InlineData("z", 1)]
    public void Backward_ChoosesYZX(string axisName, int expected)
    {
        // Java: axis.choose(y, z, x)
        Direction.Axis axis = DirectionTestData.Axis(axisName);
        Assert.Equal(expected, AxisCycle.Backward.Cycle(1, 2, 3, axis));
        Assert.Equal(expected, AxisCycle.Backward.Cycle(1.0, 2.0, 3.0, axis));
    }

    [Theory]
    [InlineData("x", "y")]
    [InlineData("y", "z")]
    [InlineData("z", "x")]
    public void Forward_CyclesAxisForward(string from, string expected)
    {
        Assert.Same(DirectionTestData.Axis(expected), AxisCycle.Forward.Cycle(DirectionTestData.Axis(from)));
    }

    [Theory]
    [InlineData("x", "z")]
    [InlineData("y", "x")]
    [InlineData("z", "y")]
    public void Backward_CyclesAxisBackward(string from, string expected)
    {
        Assert.Same(DirectionTestData.Axis(expected), AxisCycle.Backward.Cycle(DirectionTestData.Axis(from)));
    }

    [Fact]
    public void Inverse_AndAxisCycleRoundTrip()
    {
        Assert.Same(AxisCycle.None, AxisCycle.None.Inverse());
        Assert.Same(AxisCycle.Backward, AxisCycle.Forward.Inverse());
        Assert.Same(AxisCycle.Forward, AxisCycle.Backward.Inverse());

        foreach (AxisCycle cycle in AxisCycle.Values)
        {
            Assert.Same(cycle, cycle.Inverse().Inverse());
            foreach (Direction.Axis axis in Direction.Axis.Values)
            {
                Assert.Same(axis, cycle.Inverse().Cycle(cycle.Cycle(axis)));
            }
        }
    }

    [Theory]
    [InlineData("x", "x", 0)]
    [InlineData("y", "y", 0)]
    [InlineData("z", "z", 0)]
    [InlineData("x", "y", 1)]
    [InlineData("y", "z", 1)]
    [InlineData("z", "x", 1)]
    [InlineData("x", "z", 2)]
    [InlineData("z", "y", 2)]
    [InlineData("y", "x", 2)]
    public void Between_MatchesJavaFloorMod(string from, string to, int expectedIndex)
    {
        AxisCycle result = AxisCycle.Between(DirectionTestData.Axis(from), DirectionTestData.Axis(to));
        Assert.Same(AxisCycle.Values[expectedIndex], result);
        // The result maps the "from" axis onto the "to" axis.
        Assert.Same(DirectionTestData.Axis(to), result.Cycle(DirectionTestData.Axis(from)));
    }

    [Fact]
    public void Values_MatchJavaEnumOrder()
    {
        Assert.Same(AxisCycle.None, AxisCycle.Values[0]);
        Assert.Same(AxisCycle.Forward, AxisCycle.Values[1]);
        Assert.Same(AxisCycle.Backward, AxisCycle.Values[2]);
        Assert.Same(Direction.Axis.X, Direction.Axis.Values[0]);
        Assert.Same(Direction.Axis.Y, Direction.Axis.Values[1]);
        Assert.Same(Direction.Axis.Z, Direction.Axis.Values[2]);
        Assert.Equal("NONE", AxisCycle.None.ToString());
        Assert.Equal("FORWARD", AxisCycle.Forward.ToString());
        Assert.Equal("BACKWARD", AxisCycle.Backward.ToString());
    }
}
