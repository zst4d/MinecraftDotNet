using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected values come from Java 26.3 <c>net.minecraft.core.Vec3i</c>:
/// coordinates, ZERO, equality over the Vec3i hierarchy,
/// <c>hashCode = (y + z * 31) * 31 + x</c>, compareTo by Y, then Z, then X,
/// offsets and relative directions.
/// </summary>
public class Vec3iTests
{
    [Fact]
    public void Constructor_StoresCoordinates()
    {
        var v = new Vec3i(1, -2, 3);
        Assert.Equal(1, v.X);
        Assert.Equal(-2, v.Y);
        Assert.Equal(3, v.Z);
    }

    [Fact]
    public void Zero_IsOrigin()
    {
        Assert.Equal(0, Vec3i.ZERO.X);
        Assert.Equal(0, Vec3i.ZERO.Y);
        Assert.Equal(0, Vec3i.ZERO.Z);
    }

    [Fact]
    public void Equality_ComparesAllCoordinates()
    {
        var a = new Vec3i(1, 2, 3);
        Assert.True(a.Equals(new Vec3i(1, 2, 3)));
        Assert.False(a.Equals(new Vec3i(1, 2, 4)));
        Assert.False(a.Equals(new Vec3i(1, 3, 3)));
        Assert.False(a.Equals(new Vec3i(2, 2, 3)));
        Assert.False(a.Equals(null));
        Assert.False(a.Equals("1, 2, 3"));
    }

    [Fact]
    public void Equality_CrossesVec3iAndBlockPosAsInJava()
    {
        // Java equals uses "instanceof Vec3i", so both directions are equal.
        var vec = new Vec3i(1, 2, 3);
        var pos = new BlockPos(1, 2, 3);
        Assert.True(vec.Equals(pos));
        Assert.True(pos.Equals(vec));
        Assert.Equal(vec.GetHashCode(), pos.GetHashCode());
    }

    [Fact]
    public void GetHashCode_MatchesJavaFormula()
    {
        // Java: (y + z * 31) * 31 + x = (2 + 3 * 31) * 31 + 1 = 2946.
        Assert.Equal(2946, new Vec3i(1, 2, 3).GetHashCode());
        Assert.Equal(0, Vec3i.ZERO.GetHashCode());
    }

    [Fact]
    public void CompareTo_UsesYThenZThenX()
    {
        // Y decides first.
        Assert.Equal(-1, new Vec3i(0, 1, 0).CompareTo(new Vec3i(9, 2, -5)));
        // Same Y: Z decides.
        Assert.Equal(-2, new Vec3i(5, 1, 2).CompareTo(new Vec3i(1, 1, 4)));
        // Same Y and Z: X decides.
        Assert.Equal(-4, new Vec3i(3, 1, 2).CompareTo(new Vec3i(7, 1, 2)));
        Assert.Equal(0, new Vec3i(1, 2, 3).CompareTo(new Vec3i(1, 2, 3)));
    }

    [Fact]
    public void CompareTo_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Vec3i(1, 2, 3).CompareTo(null));
    }

    [Fact]
    public void Offset_ZeroReturnsSameInstance()
    {
        var v = new Vec3i(1, 2, 3);
        Assert.Same(v, v.Offset(0, 0, 0));
    }

    [Fact]
    public void Offset_AddsCoordinatesAndKeepsOriginal()
    {
        var v = new Vec3i(1, 2, 3);
        Vec3i moved = v.Offset(10, -20, 30);
        Assert.Equal(11, moved.X);
        Assert.Equal(-18, moved.Y);
        Assert.Equal(33, moved.Z);
        Assert.Equal(1, v.X);
        Assert.Equal(2, v.Y);
        Assert.Equal(3, v.Z);
    }

    [Fact]
    public void OffsetByVector_AndSubtract()
    {
        var v = new Vec3i(10, 20, 30);
        Assert.Equal(11, v.Offset(new Vec3i(1, 0, 0)).X);
        Vec3i back = v.Offset(new Vec3i(1, 2, 3)).Subtract(new Vec3i(1, 2, 3));
        Assert.Equal(v, back);
        // Java subtract offsets by the negated vector.
        Vec3i sub = v.Subtract(new Vec3i(1, 2, 3));
        Assert.Equal(9, sub.X);
        Assert.Equal(18, sub.Y);
        Assert.Equal(27, sub.Z);
    }

    [Fact]
    public void Multiply_ScalesAndZeroReturnsZeroInstance()
    {
        var v = new Vec3i(1, -2, 3);
        Assert.Same(v, v.Multiply(1));
        Assert.Same(Vec3i.ZERO, v.Multiply(0));
        Vec3i scaled = v.Multiply(3);
        Assert.Equal(3, scaled.X);
        Assert.Equal(-6, scaled.Y);
        Assert.Equal(9, scaled.Z);

        Vec3i perAxis = v.Multiply(2, 0, -1);
        Assert.Equal(2, perAxis.X);
        Assert.Equal(0, perAxis.Y);
        Assert.Equal(-3, perAxis.Z);
    }

    [Fact]
    public void Relative_MatchesJavaDirectionSteps()
    {
        // Java steps: UP (0, 1, 0), DOWN (0, -1, 0), NORTH (0, 0, -1),
        // SOUTH (0, 0, 1), WEST (-1, 0, 0), EAST (1, 0, 0).
        var v = new Vec3i(10, 20, 30);
        Assert.Equal(new Vec3i(10, 21, 30), v.Above());
        Assert.Equal(new Vec3i(10, 19, 30), v.Below());
        Assert.Equal(new Vec3i(10, 20, 29), v.North());
        Assert.Equal(new Vec3i(10, 20, 31), v.South());
        Assert.Equal(new Vec3i(9, 20, 30), v.West());
        Assert.Equal(new Vec3i(11, 20, 30), v.East());
    }

    [Fact]
    public void Relative_WithSteps_ScalesTheDirection()
    {
        var v = new Vec3i(10, 20, 30);
        Assert.Equal(new Vec3i(10, 23, 30), v.Above(3));
        Assert.Equal(new Vec3i(10, 18, 30), v.Below(2));
        Assert.Equal(new Vec3i(10, 20, 25), v.North(5));
        Assert.Equal(new Vec3i(10, 20, 32), v.South(2));
        Assert.Equal(new Vec3i(7, 20, 30), v.West(3));
        Assert.Equal(new Vec3i(14, 20, 30), v.East(4));
    }

    [Fact]
    public void Relative_WithDirection_AndZeroSteps()
    {
        var v = new Vec3i(10, 20, 30);
        Assert.Equal(new Vec3i(10, 19, 30), v.Relative(Direction.Down));
        Assert.Equal(new Vec3i(14, 20, 30), v.Relative(Direction.East, 4));
        Assert.Same(v, v.Relative(Direction.East, 0));
        Assert.Same(v, v.Relative(Direction.Axis.X, 0));
    }

    [Fact]
    public void Relative_WithAxis_MovesAlongOneAxis()
    {
        var v = new Vec3i(10, 20, 30);
        Assert.Equal(new Vec3i(12, 20, 30), v.Relative(Direction.Axis.X, 2));
        Assert.Equal(new Vec3i(10, 17, 30), v.Relative(Direction.Axis.Y, -3));
        Assert.Equal(new Vec3i(10, 20, 35), v.Relative(Direction.Axis.Z, 5));
    }

    [Fact]
    public void Relative_ViaBaseReference_StillReturnsVec3iCoordinates()
    {
        // Java dispatch is virtual: a BlockPos seen as Vec3i uses the BlockPos override.
        Vec3i pos = new BlockPos(1, 2, 3);
        Assert.Equal(new Vec3i(1, 3, 3), pos.Above());
        Assert.Equal(new Vec3i(1, 2, 4), pos.Relative(Direction.South));
        Assert.Equal(new Vec3i(3, 2, 3), pos.Relative(Direction.Axis.X, 2));
    }

    [Fact]
    public void Get_ReturnsCoordinateOnAxis()
    {
        var v = new Vec3i(10, 20, 30);
        Assert.Equal(10, v.Get(Direction.Axis.X));
        Assert.Equal(20, v.Get(Direction.Axis.Y));
        Assert.Equal(30, v.Get(Direction.Axis.Z));
    }

    [Fact]
    public void ToString_MatchesMoreObjectsFormat()
    {
        var v = new Vec3i(1, 2, 3);
        Assert.Equal("Vec3i{x=1, y=2, z=3}", v.ToString());
        Assert.Equal("1, 2, 3", v.ToShortString());
    }
}

/// <summary>
/// Expected values come from Java 26.3 <c>net.minecraft.core.BlockPos</c>:
/// the same coordinate rules as <c>Vec3i</c>, but offsets and relative moves
/// return <c>BlockPos</c>.
/// </summary>
public class BlockPosTests
{
    [Fact]
    public void Constructor_StoresCoordinatesAndZeroIsBlockPos()
    {
        var pos = new BlockPos(-1, 64, 100);
        Assert.Equal(-1, pos.X);
        Assert.Equal(64, pos.Y);
        Assert.Equal(100, pos.Z);
        Assert.IsType<BlockPos>(BlockPos.ZERO);
        Assert.Equal(0, BlockPos.ZERO.X);
        Assert.Equal(0, BlockPos.ZERO.Y);
        Assert.Equal(0, BlockPos.ZERO.Z);
    }

    [Fact]
    public void Equality_ComparesCoordinates()
    {
        var a = new BlockPos(1, 2, 3);
        Assert.True(a.Equals(new BlockPos(1, 2, 3)));
        Assert.False(a.Equals(new BlockPos(1, 2, 4)));
        Assert.Equal(a.GetHashCode(), new BlockPos(1, 2, 3).GetHashCode());
        Assert.Equal(2946, a.GetHashCode());
    }

    [Fact]
    public void Offset_ReturnsBlockPosAndKeepsSameInstanceForZero()
    {
        var pos = new BlockPos(1, 2, 3);
        BlockPos same = pos.Offset(0, 0, 0);
        Assert.Same(pos, same);

        BlockPos moved = pos.Offset(10, 20, 30);
        Assert.Equal(new BlockPos(11, 22, 33), moved);
        Assert.Equal(new BlockPos(2, 3, 4), pos.Offset(new Vec3i(1, 1, 1)));
        Assert.Equal(new BlockPos(0, 1, 2), pos.Subtract(new Vec3i(1, 1, 1)));
    }

    [Fact]
    public void Offset_StaticTypeIsBlockPos()
    {
        // Compiles only because BlockPos overrides with a covariant return type.
        BlockPos moved = new BlockPos(1, 2, 3).Offset(1, 1, 1).Offset(1, 1, 1);
        Assert.Equal(new BlockPos(3, 4, 5), moved);
    }

    [Fact]
    public void Multiply_ZeroReturnsBlockPosZero()
    {
        var pos = new BlockPos(1, 2, 3);
        Assert.Same(BlockPos.ZERO, pos.Multiply(0));
        Assert.Same(pos, pos.Multiply(1));
        Assert.Equal(new BlockPos(2, 4, 6), pos.Multiply(2));
    }

    [Fact]
    public void Relative_DirectionsReturnBlockPos()
    {
        var pos = new BlockPos(10, 20, 30);
        Assert.Equal(new BlockPos(10, 21, 30), pos.Above());
        Assert.Equal(new BlockPos(10, 19, 30), pos.Below());
        Assert.Equal(new BlockPos(10, 20, 29), pos.North());
        Assert.Equal(new BlockPos(10, 20, 31), pos.South());
        Assert.Equal(new BlockPos(9, 20, 30), pos.West());
        Assert.Equal(new BlockPos(11, 20, 30), pos.East());
        Assert.Equal(new BlockPos(10, 23, 30), pos.Above(3));
        Assert.Equal(new BlockPos(7, 20, 30), pos.West(3));
    }

    [Fact]
    public void Relative_DirectionAndSteps()
    {
        var pos = new BlockPos(10, 20, 30);
        BlockPos east = pos.Relative(Direction.East, 4);
        Assert.Equal(new BlockPos(14, 20, 30), east);
        Assert.Same(pos, pos.Relative(Direction.East, 0));

        // Java BlockPos.relative(direction) always creates a new instance.
        BlockPos up = pos.Relative(Direction.Up);
        Assert.Equal(new BlockPos(10, 21, 30), up);
        Assert.NotSame(pos, up);
    }

    [Fact]
    public void Relative_AxisMovesAlongOneAxis()
    {
        var pos = new BlockPos(10, 20, 30);
        Assert.Equal(new BlockPos(12, 20, 30), pos.Relative(Direction.Axis.X, 2));
        Assert.Equal(new BlockPos(10, 17, 30), pos.Relative(Direction.Axis.Y, -3));
        Assert.Equal(new BlockPos(10, 20, 35), pos.Relative(Direction.Axis.Z, 5));
        Assert.Same(pos, pos.Relative(Direction.Axis.Z, 0));
    }

    [Fact]
    public void ToString_UsesBlockPosClassName()
    {
        var pos = new BlockPos(1, 2, 3);
        Assert.Equal("BlockPos{x=1, y=2, z=3}", pos.ToString());
        Assert.Equal("1, 2, 3", pos.ToShortString());
    }
}

/// <summary>
/// Expected values come from the Java 26.3 <c>net.minecraft.core.Direction</c>
/// constant arguments and data-value tables.
/// </summary>
public class DirectionTests
{
    private static Direction Named(string name) => name switch
    {
        "down" => Direction.Down,
        "up" => Direction.Up,
        "north" => Direction.North,
        "south" => Direction.South,
        "west" => Direction.West,
        "east" => Direction.East,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Theory]
    [InlineData("down", 0, -1, 0, 0, -1, "y")]
    [InlineData("up", 0, 1, 0, 1, -1, "y")]
    [InlineData("north", 0, 0, -1, 2, 2, "z")]
    [InlineData("south", 0, 0, 1, 3, 0, "z")]
    [InlineData("west", -1, 0, 0, 4, 1, "x")]
    [InlineData("east", 1, 0, 0, 5, 3, "x")]
    public void Values_MatchJavaTable(
        string name, int stepX, int stepY, int stepZ, int data3d, int data2d, string axisName)
    {
        Direction d = Named(name);
        Assert.Equal(stepX, d.GetStepX());
        Assert.Equal(stepY, d.GetStepY());
        Assert.Equal(stepZ, d.GetStepZ());
        Assert.Equal(data3d, d.Get3DDataValue());
        Assert.Equal(data2d, d.Get2DDataValue());
        Assert.Equal(axisName, d.GetAxis().GetName());
        Assert.Equal(name, d.ToString());
        Assert.Equal(new Vec3i(stepX, stepY, stepZ), d.GetStep());
    }

    [Theory]
    [InlineData("down", "up")]
    [InlineData("up", "down")]
    [InlineData("north", "south")]
    [InlineData("south", "north")]
    [InlineData("west", "east")]
    [InlineData("east", "west")]
    public void Opposite_IsMirrored(string name, string expected)
    {
        Assert.Same(Named(expected), Named(name).GetOpposite());
    }

    [Fact]
    public void DataValues_RoundTrip()
    {
        Direction[] values = [Direction.Down, Direction.Up, Direction.North, Direction.South, Direction.West, Direction.East];
        for (int i = 0; i < values.Length; i++)
        {
            Assert.Same(values[i], Direction.From3DDataValue(i));
        }

        // Java BY_2D_DATA is sorted by 2D data value: SOUTH(0), WEST(1), NORTH(2), EAST(3).
        Assert.Same(Direction.South, Direction.From2DDataValue(0));
        Assert.Same(Direction.West, Direction.From2DDataValue(1));
        Assert.Same(Direction.North, Direction.From2DDataValue(2));
        Assert.Same(Direction.East, Direction.From2DDataValue(3));
        // Java wraps with abs(data % length).
        Assert.Same(Direction.Down, Direction.From3DDataValue(6));
    }

    [Fact]
    public void Axes_MatchJava()
    {
        Assert.Equal("x", Direction.Axis.X.GetName());
        Assert.Equal("y", Direction.Axis.Y.GetName());
        Assert.Equal("z", Direction.Axis.Z.GetName());
        Assert.True(Direction.Axis.Y.IsVertical());
        Assert.False(Direction.Axis.X.IsVertical());
        Assert.True(Direction.Axis.X.IsHorizontal());
        Assert.True(Direction.Axis.Z.IsHorizontal());
        Assert.False(Direction.Axis.Y.IsHorizontal());
        Assert.Same(Direction.East, Direction.Axis.X.GetPositive());
        Assert.Same(Direction.West, Direction.Axis.X.GetNegative());
        Assert.Same(Direction.Up, Direction.Axis.Y.GetPositive());
        Assert.Same(Direction.Down, Direction.Axis.Y.GetNegative());
        Assert.Same(Direction.South, Direction.Axis.Z.GetPositive());
        Assert.Same(Direction.North, Direction.Axis.Z.GetNegative());
    }
}
