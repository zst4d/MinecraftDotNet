using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

public class FrontAndTopTests
{
    private sealed record Entry(FrontAndTop Value, Direction Front, Direction Top, string Id, string Name);

    private static readonly Entry[] Entries =
    [
        new(FrontAndTop.DownEast, Direction.Down, Direction.East, "down_east", "DOWN_EAST"),
        new(FrontAndTop.DownNorth, Direction.Down, Direction.North, "down_north", "DOWN_NORTH"),
        new(FrontAndTop.DownSouth, Direction.Down, Direction.South, "down_south", "DOWN_SOUTH"),
        new(FrontAndTop.DownWest, Direction.Down, Direction.West, "down_west", "DOWN_WEST"),
        new(FrontAndTop.UpEast, Direction.Up, Direction.East, "up_east", "UP_EAST"),
        new(FrontAndTop.UpNorth, Direction.Up, Direction.North, "up_north", "UP_NORTH"),
        new(FrontAndTop.UpSouth, Direction.Up, Direction.South, "up_south", "UP_SOUTH"),
        new(FrontAndTop.UpWest, Direction.Up, Direction.West, "up_west", "UP_WEST"),
        new(FrontAndTop.WestUp, Direction.West, Direction.Up, "west_up", "WEST_UP"),
        new(FrontAndTop.EastUp, Direction.East, Direction.Up, "east_up", "EAST_UP"),
        new(FrontAndTop.NorthUp, Direction.North, Direction.Up, "north_up", "NORTH_UP"),
        new(FrontAndTop.SouthUp, Direction.South, Direction.Up, "south_up", "SOUTH_UP"),
    ];

    public static TheoryData<FrontAndTop, Direction, Direction, string, string> AllValues
    {
        get
        {
            var data = new TheoryData<FrontAndTop, Direction, Direction, string, string>();
            foreach (Entry entry in Entries)
            {
                data.Add(entry.Value, entry.Front, entry.Top, entry.Id, entry.Name);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(AllValues))]
    public void Value_has_expected_front_top_id_name_and_lookup(
        FrontAndTop value, Direction front, Direction top, string id, string name)
    {
        Assert.Same(front, value.Front());
        Assert.Same(top, value.Top());
        Assert.Equal(id, value.GetSerializedName());
        Assert.Equal(name, value.ToString());
        Assert.Same(value, FrontAndTop.FromFrontAndTop(front, top));
    }

    [Fact]
    public void FromFrontAndTop_returns_null_for_unused_pairs()
    {
        // The Java table has 12 valid entries out of 6 * 6 ordered pairs.
        Direction[] directions =
        [
            Direction.Down, Direction.Up, Direction.North, Direction.South, Direction.West, Direction.East,
        ];
        var validPairs = Entries.Select(entry => (entry.Front, entry.Top)).ToHashSet();
        foreach (Direction front in directions)
        {
            foreach (Direction top in directions)
            {
                FrontAndTop? result = FrontAndTop.FromFrontAndTop(front, top);
                if (validPairs.Contains((front, top)))
                {
                    Assert.NotNull(result);
                    Assert.Same(front, result!.Front());
                    Assert.Same(top, result.Top());
                }
                else
                {
                    Assert.Null(result);
                }
            }
        }
    }

    [Fact]
    public void FromFrontAndTop_rejects_null_arguments()
    {
        Assert.Throws<ArgumentNullException>(() => FrontAndTop.FromFrontAndTop(null!, Direction.Up));
        Assert.Throws<ArgumentNullException>(() => FrontAndTop.FromFrontAndTop(Direction.Up, null!));
    }
}

public class DirectionalAndPositionTests
{
    [Fact]
    public void Direction_is_directional_with_expected_steps()
    {
        (Direction direction, int x, int y, int z)[] expected =
        [
            (Direction.Down, 0, -1, 0),
            (Direction.Up, 0, 1, 0),
            (Direction.North, 0, 0, -1),
            (Direction.South, 0, 0, 1),
            (Direction.West, -1, 0, 0),
            (Direction.East, 1, 0, 0),
        ];

        foreach ((Direction direction, int x, int y, int z) in expected)
        {
            Directional directional = direction;
            Assert.Equal(x, directional.GetStepX());
            Assert.Equal(y, directional.GetStepY());
            Assert.Equal(z, directional.GetStepZ());
            Assert.Equal(new Vec3i(x, y, z), directional.GetStep());
        }
    }

    [Fact]
    public void Direction_ordinals_follow_java_enum_order()
    {
        Assert.Equal(0, Direction.Down.Ordinal);
        Assert.Equal(1, Direction.Up.Ordinal);
        Assert.Equal(2, Direction.North.Ordinal);
        Assert.Equal(3, Direction.South.Ordinal);
        Assert.Equal(4, Direction.West.Ordinal);
        Assert.Equal(5, Direction.East.Ordinal);
    }

    [Fact]
    public void Position_exposes_double_coordinates()
    {
        Position position = new FixedPosition(1.5, -2.25, 3.75);
        Assert.Equal(1.5, position.X);
        Assert.Equal(-2.25, position.Y);
        Assert.Equal(3.75, position.Z);
    }

    private sealed record FixedPosition(double X, double Y, double Z) : Position;
}
