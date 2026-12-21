using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core;

/// <summary>
/// The twelve valid front/top direction pairs, used by blocks that face a direction
/// and have a top direction (such as stairs).
/// Port of the Java 26.3 <c>net.minecraft.core.FrontAndTop</c>.
/// </summary>
/// <remarks>
/// <see cref="FromFrontAndTop"/> returns <c>null</c> for a pair that does not
/// describe a valid front/top combination, as the Java lookup table does.
/// </remarks>
public sealed class FrontAndTop : StringRepresentable
{
    public static readonly FrontAndTop DownEast = new("DOWN_EAST", "down_east", Direction.Down, Direction.East);
    public static readonly FrontAndTop DownNorth = new("DOWN_NORTH", "down_north", Direction.Down, Direction.North);
    public static readonly FrontAndTop DownSouth = new("DOWN_SOUTH", "down_south", Direction.Down, Direction.South);
    public static readonly FrontAndTop DownWest = new("DOWN_WEST", "down_west", Direction.Down, Direction.West);
    public static readonly FrontAndTop UpEast = new("UP_EAST", "up_east", Direction.Up, Direction.East);
    public static readonly FrontAndTop UpNorth = new("UP_NORTH", "up_north", Direction.Up, Direction.North);
    public static readonly FrontAndTop UpSouth = new("UP_SOUTH", "up_south", Direction.Up, Direction.South);
    public static readonly FrontAndTop UpWest = new("UP_WEST", "up_west", Direction.Up, Direction.West);
    public static readonly FrontAndTop WestUp = new("WEST_UP", "west_up", Direction.West, Direction.Up);
    public static readonly FrontAndTop EastUp = new("EAST_UP", "east_up", Direction.East, Direction.Up);
    public static readonly FrontAndTop NorthUp = new("NORTH_UP", "north_up", Direction.North, Direction.Up);
    public static readonly FrontAndTop SouthUp = new("SOUTH_UP", "south_up", Direction.South, Direction.Up);

    private static readonly FrontAndTop[] All =
    [
        DownEast, DownNorth, DownSouth, DownWest,
        UpEast, UpNorth, UpSouth, UpWest,
        WestUp, EastUp, NorthUp, SouthUp,
    ];

    /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
    public static FrontAndTop[] Values => (FrontAndTop[])All.Clone();

    private const int NumDirections = 6;

    // Java: BY_TOP_FRONT[lookupKey(front, top)] = value, keyed by
    // front.ordinal() * NUM_DIRECTIONS + top.ordinal().
    private static readonly FrontAndTop?[] ByTopFront = BuildLookup();

    private readonly string _name;
    private readonly string _id;
    private readonly Direction _front;
    private readonly Direction _top;

    private FrontAndTop(string name, string id, Direction front, Direction top)
    {
        _name = name;
        _id = id;
        _front = front;
        _top = top;
    }

    public static FrontAndTop? FromFrontAndTop(Direction front, Direction top)
    {
        ArgumentNullException.ThrowIfNull(front);
        ArgumentNullException.ThrowIfNull(top);
        return ByTopFront[LookupKey(front, top)];
    }

    public Direction Front() => _front;

    public Direction Top() => _top;

    public string GetSerializedName() => _id;

    public override string ToString() => _name;

    private static int LookupKey(Direction front, Direction top) =>
        front.Ordinal * NumDirections + top.Ordinal;

    private static FrontAndTop?[] BuildLookup()
    {
        var map = new FrontAndTop?[NumDirections * NumDirections];
        foreach (FrontAndTop value in All)
        {
            map[LookupKey(value._front, value._top)] = value;
        }

        return map;
    }
}
