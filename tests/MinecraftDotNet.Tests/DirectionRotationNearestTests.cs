using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected values come from the Java 26.3 <c>net.minecraft.core.Direction</c>
/// switch tables for <c>getClockWise</c> / <c>getCounterClockWise</c> and their
/// per-axis variants.
/// </summary>
public class DirectionRotationTests
{
    [Theory]
    [InlineData("north", "east")]
    [InlineData("east", "south")]
    [InlineData("south", "west")]
    [InlineData("west", "north")]
    public void ClockWise_AroundY(string from, string expected)
    {
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetClockWise());
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetClockWise(Direction.Axis.Y));
    }

    [Theory]
    [InlineData("north", "west")]
    [InlineData("west", "south")]
    [InlineData("south", "east")]
    [InlineData("east", "north")]
    public void CounterClockWise_AroundY(string from, string expected)
    {
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetCounterClockWise());
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetCounterClockWise(Direction.Axis.Y));
    }

    [Theory]
    [InlineData("down")]
    [InlineData("up")]
    public void YTurns_OnVerticalDirections_Throw(string from)
    {
        Assert.Throws<InvalidOperationException>(() => DirectionTestData.Named(from).GetClockWise());
        Assert.Throws<InvalidOperationException>(() => DirectionTestData.Named(from).GetCounterClockWise());
    }

    [Theory]
    [InlineData("down", "south")]
    [InlineData("up", "north")]
    [InlineData("north", "down")]
    [InlineData("south", "up")]
    public void ClockWise_AroundX(string from, string expected)
    {
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetClockWise(Direction.Axis.X));
    }

    [Theory]
    [InlineData("down", "north")]
    [InlineData("up", "south")]
    [InlineData("north", "up")]
    [InlineData("south", "down")]
    public void CounterClockWise_AroundX(string from, string expected)
    {
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetCounterClockWise(Direction.Axis.X));
    }

    [Theory]
    [InlineData("down", "west")]
    [InlineData("up", "east")]
    [InlineData("west", "up")]
    [InlineData("east", "down")]
    public void ClockWise_AroundZ(string from, string expected)
    {
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetClockWise(Direction.Axis.Z));
    }

    [Theory]
    [InlineData("down", "east")]
    [InlineData("up", "west")]
    [InlineData("west", "down")]
    [InlineData("east", "up")]
    public void CounterClockWise_AroundZ(string from, string expected)
    {
        Assert.Same(DirectionTestData.Named(expected), DirectionTestData.Named(from).GetCounterClockWise(Direction.Axis.Z));
    }

    [Theory]
    [InlineData("east", "x")]
    [InlineData("west", "x")]
    [InlineData("up", "y")]
    [InlineData("down", "y")]
    [InlineData("north", "z")]
    [InlineData("south", "z")]
    public void AxisTurns_LeaveDirectionsOnThatAxisUnchanged(string direction, string axis)
    {
        Direction d = DirectionTestData.Named(direction);
        Direction.Axis a = DirectionTestData.Axis(axis);
        Assert.Same(d, d.GetClockWise(a));
        Assert.Same(d, d.GetCounterClockWise(a));
    }
}

/// <summary>
/// Expected values come from Java 26.3 <c>Direction.getNearest</c> and
/// <c>Direction.getApproximateNearest</c>: the strict-largest absolute component
/// picks the nearest direction, ties return <c>orElse</c>, and approximate lookup
/// uses the highest dot product starting from NORTH with threshold
/// <c>Float.MIN_VALUE</c>.
/// </summary>
public class DirectionNearestTests
{
    [Theory]
    [InlineData(1, 0, 0, "east")]
    [InlineData(-5, 0, 0, "west")]
    [InlineData(0, 5, 0, "up")]
    [InlineData(0, -5, 0, "down")]
    [InlineData(0, 0, 5, "south")]
    [InlineData(0, 0, -5, "north")]
    [InlineData(10, 9, -9, "east")]
    [InlineData(9, 10, -9, "up")]
    [InlineData(-9, 9, 10, "south")]
    [InlineData(-10, 9, 9, "west")]
    public void GetNearest_StrictLargestComponent(int x, int y, int z, string expected)
    {
        Direction? nearest = Direction.GetNearest(x, y, z, null);
        Assert.Same(DirectionTestData.Named(expected), nearest);
        Assert.Same(DirectionTestData.Named(expected), Direction.GetNearest(new Vec3i(x, y, z), null));
    }

    [Theory]
    [InlineData(0, 0, 0)]      // no component
    [InlineData(1, 1, 0)]      // X and Y tie
    [InlineData(2, 1, 2)]      // X and Z tie
    [InlineData(0, 3, 3)]      // Y and Z tie
    [InlineData(-4, -4, -4)]   // all tie
    public void GetNearest_TiesReturnOrElse(int x, int y, int z)
    {
        Assert.Null(Direction.GetNearest(x, y, z, null));
        Assert.Same(Direction.North, Direction.GetNearest(x, y, z, Direction.North));
        Assert.Same(Direction.East, Direction.GetNearest(new Vec3i(x, y, z), Direction.East));
    }

    [Theory]
    [InlineData(1f, 0f, 0f, "east")]
    [InlineData(-1f, 0f, 0f, "west")]
    [InlineData(0f, 1f, 0f, "up")]
    [InlineData(0f, -1f, 0f, "down")]
    [InlineData(0f, 0f, 1f, "south")]
    [InlineData(0f, 0f, -1f, "north")]
    [InlineData(1f, 0.9f, 0f, "east")]
    [InlineData(0.2f, 0.3f, 0.1f, "up")]
    public void GetApproximateNearest_PicksHighestDotProduct(float dx, float dy, float dz, string expected)
    {
        Assert.Same(DirectionTestData.Named(expected), Direction.GetApproximateNearest(dx, dy, dz));
        Assert.Same(DirectionTestData.Named(expected), Direction.GetApproximateNearest((double)dx, (double)dy, (double)dz));
    }

    [Fact]
    public void GetApproximateNearest_TieKeepsJavaEnumOrder()
    {
        // (1, 0, 1): SOUTH and EAST both have dot 1; SOUTH comes first in Java order.
        Assert.Same(Direction.South, Direction.GetApproximateNearest(1f, 0f, 1f));
        // (0.5, 0.5, 0.5): UP, SOUTH, EAST tie at 0.5; UP comes first.
        Assert.Same(Direction.Up, Direction.GetApproximateNearest(0.5f, 0.5f, 0.5f));
        // (-1, -1, -1): DOWN, NORTH and WEST tie at 1; DOWN comes first.
        Assert.Same(Direction.Down, Direction.GetApproximateNearest(-1f, -1f, -1f));
    }

    [Fact]
    public void GetApproximateNearest_ZeroVectorReturnsNorth()
    {
        // Java starts with NORTH and only replaces it when dot > Float.MIN_VALUE (positive).
        Assert.Same(Direction.North, Direction.GetApproximateNearest(0f, 0f, 0f));
        Assert.Same(Direction.North, Direction.GetApproximateNearest(0.0, 0.0, 0.0));
    }
}

internal static class DirectionTestData
{
    public static Direction Named(string name) => name switch
    {
        "down" => Direction.Down,
        "up" => Direction.Up,
        "north" => Direction.North,
        "south" => Direction.South,
        "west" => Direction.West,
        "east" => Direction.East,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static Direction.Axis Axis(string name) => name switch
    {
        "x" => Direction.Axis.X,
        "y" => Direction.Axis.Y,
        "z" => Direction.Axis.Z,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };
}
