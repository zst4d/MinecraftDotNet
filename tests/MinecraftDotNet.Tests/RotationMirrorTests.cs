using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level.Block;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected values come from the Java 26.3 <c>net.minecraft.world.level.block.Rotation</c>
/// tables: composition of quarter turns, direction rotation around Y, and the
/// rotation-index formula over a number of steps.
/// </summary>
public class RotationTests
{
    [Fact]
    public void SerializedNamesAndEnumNames_MatchJava()
    {
        Assert.Equal("none", Rotation.None.GetSerializedName());
        Assert.Equal("clockwise_90", Rotation.Clockwise90.GetSerializedName());
        Assert.Equal("180", Rotation.Clockwise180.GetSerializedName());
        Assert.Equal("counterclockwise_90", Rotation.CounterClockwise90.GetSerializedName());

        Assert.Equal("NONE", Rotation.None.ToString());
        Assert.Equal("CLOCKWISE_90", Rotation.Clockwise90.ToString());
        Assert.Equal("CLOCKWISE_180", Rotation.Clockwise180.ToString());
        Assert.Equal("COUNTERCLOCKWISE_90", Rotation.CounterClockwise90.ToString());
    }

    [Fact]
    public void GetRotated_MatchesJavaTable()
    {
        // Rows: this rotation. Columns: argument rotation.
        // Columns are NONE, CLOCKWISE_90, CLOCKWISE_180, COUNTERCLOCKWISE_90.
        Rotation[] rotations =
            [Rotation.None, Rotation.Clockwise90, Rotation.Clockwise180, Rotation.CounterClockwise90];
        string[,] expected =
        {
            { "NONE", "CLOCKWISE_90", "CLOCKWISE_180", "COUNTERCLOCKWISE_90" },
            { "CLOCKWISE_90", "CLOCKWISE_180", "COUNTERCLOCKWISE_90", "NONE" },
            { "CLOCKWISE_180", "COUNTERCLOCKWISE_90", "NONE", "CLOCKWISE_90" },
            { "COUNTERCLOCKWISE_90", "NONE", "CLOCKWISE_90", "CLOCKWISE_180" },
        };

        for (int i = 0; i < rotations.Length; i++)
        {
            for (int j = 0; j < rotations.Length; j++)
            {
                Assert.Equal(expected[i, j], rotations[i].GetRotated(rotations[j]).ToString());
            }
        }
    }

    [Theory]
    [InlineData("north", "east", "south", "west")]
    [InlineData("east", "south", "west", "north")]
    [InlineData("south", "west", "north", "east")]
    [InlineData("west", "north", "east", "south")]
    [InlineData("up", "up", "up", "up")]
    [InlineData("down", "down", "down", "down")]
    public void Rotate_Direction_MatchesJavaTable(string direction, string cw90, string cw180, string ccw90)
    {
        Direction d = DirectionTestData.Named(direction);
        Assert.Same(d, Rotation.None.Rotate(d));
        Assert.Same(DirectionTestData.Named(cw90), Rotation.Clockwise90.Rotate(d));
        Assert.Same(DirectionTestData.Named(cw180), Rotation.Clockwise180.Rotate(d));
        Assert.Same(DirectionTestData.Named(ccw90), Rotation.CounterClockwise90.Rotate(d));
    }

    [Theory]
    [InlineData(0, 4, 0, 1, 2, 3)]
    [InlineData(1, 4, 1, 2, 3, 0)]
    [InlineData(3, 4, 3, 0, 1, 2)]
    [InlineData(0, 6, 0, 1, 3, 4)]   // steps/4 = 1, steps/2 = 3, steps*3/4 = 4
    [InlineData(7, 4, 7, 0, 1, 2)]   // Java: (7 + 1) % 4, (7 + 2) % 4, (7 + 3) % 4
    [InlineData(-1, 4, -1, 0, 1, 2)]
    public void Rotate_Index_MatchesJavaFormula(
        int rotation, int steps, int none, int cw90, int cw180, int ccw90)
    {
        Assert.Equal(none, Rotation.None.Rotate(rotation, steps));
        Assert.Equal(cw90, Rotation.Clockwise90.Rotate(rotation, steps));
        Assert.Equal(cw180, Rotation.Clockwise180.Rotate(rotation, steps));
        Assert.Equal(ccw90, Rotation.CounterClockwise90.Rotate(rotation, steps));
    }
}

/// <summary>
/// Expected values come from the Java 26.3 <c>net.minecraft.world.level.block.Mirror</c>
/// tables: LEFT_RIGHT flips the Z axis (north/south) and FRONT_BACK flips the X axis
/// (east/west); index mirroring uses the Java half-step formula.
/// </summary>
public class MirrorTests
{
    [Fact]
    public void SerializedNamesAndEnumNames_MatchJava()
    {
        Assert.Equal("none", Mirror.None.GetSerializedName());
        Assert.Equal("left_right", Mirror.LeftRight.GetSerializedName());
        Assert.Equal("front_back", Mirror.FrontBack.GetSerializedName());

        Assert.Equal("NONE", Mirror.None.ToString());
        Assert.Equal("LEFT_RIGHT", Mirror.LeftRight.ToString());
        Assert.Equal("FRONT_BACK", Mirror.FrontBack.ToString());
    }

    [Theory]
    [InlineData(0, 4, 0, 2, 0)]
    [InlineData(1, 4, 1, 1, 3)]
    [InlineData(2, 4, 2, 0, 2)]
    [InlineData(3, 4, 3, 3, 1)]
    [InlineData(0, 8, 0, 4, 0)]
    [InlineData(3, 8, 3, 1, 5)]
    [InlineData(5, 8, 5, 7, 3)]
    [InlineData(7, 8, 7, 5, 1)]
    [InlineData(0, 6, 0, 3, 0)]
    [InlineData(2, 6, 2, 1, 4)]
    [InlineData(5, 6, 5, 4, 1)]
    [InlineData(-1, 4, -1, 3, 1)]
    public void MirrorRotation_MatchesJavaTable(
        int rotation, int steps, int none, int leftRight, int frontBack)
    {
        Assert.Equal(none, Mirror.None.MirrorRotation(rotation, steps));
        Assert.Equal(leftRight, Mirror.LeftRight.MirrorRotation(rotation, steps));
        Assert.Equal(frontBack, Mirror.FrontBack.MirrorRotation(rotation, steps));
    }

    [Theory]
    [InlineData("north", "none", "180", "none")]
    [InlineData("south", "none", "180", "none")]
    [InlineData("east", "none", "none", "180")]
    [InlineData("west", "none", "none", "180")]
    [InlineData("up", "none", "none", "none")]
    [InlineData("down", "none", "none", "none")]
    public void GetRotation_Returns180OnlyForTheMirroredAxis(
        string direction, string none, string leftRight, string frontBack)
    {
        Direction d = DirectionTestData.Named(direction);
        Assert.Equal(none, Mirror.None.GetRotation(d).GetSerializedName());
        Assert.Equal(leftRight, Mirror.LeftRight.GetRotation(d).GetSerializedName());
        Assert.Equal(frontBack, Mirror.FrontBack.GetRotation(d).GetSerializedName());
    }

    [Theory]
    [InlineData("north", "north", "south", "north")]
    [InlineData("south", "south", "north", "south")]
    [InlineData("east", "east", "east", "west")]
    [InlineData("west", "west", "west", "east")]
    [InlineData("up", "up", "up", "up")]
    [InlineData("down", "down", "down", "down")]
    public void MirrorDirection_FlipsOnlyTheMirroredAxis(
        string direction, string none, string leftRight, string frontBack)
    {
        Direction d = DirectionTestData.Named(direction);
        Assert.Same(DirectionTestData.Named(none), Mirror.None.MirrorDirection(d));
        Assert.Same(DirectionTestData.Named(leftRight), Mirror.LeftRight.MirrorDirection(d));
        Assert.Same(DirectionTestData.Named(frontBack), Mirror.FrontBack.MirrorDirection(d));
    }
}
