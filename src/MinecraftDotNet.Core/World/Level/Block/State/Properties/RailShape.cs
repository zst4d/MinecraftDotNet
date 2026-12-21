using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Rail shape. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.RailShape</c> enum.
/// </summary>
public sealed class RailShape : StringRepresentable
{
    public static readonly RailShape NorthSouth = new("NORTH_SOUTH", "north_south");
    public static readonly RailShape EastWest = new("EAST_WEST", "east_west");
    public static readonly RailShape AscendingEast = new("ASCENDING_EAST", "ascending_east");
    public static readonly RailShape AscendingWest = new("ASCENDING_WEST", "ascending_west");
    public static readonly RailShape AscendingNorth = new("ASCENDING_NORTH", "ascending_north");
    public static readonly RailShape AscendingSouth = new("ASCENDING_SOUTH", "ascending_south");
    public static readonly RailShape SouthEast = new("SOUTH_EAST", "south_east");
    public static readonly RailShape SouthWest = new("SOUTH_WEST", "south_west");
    public static readonly RailShape NorthWest = new("NORTH_WEST", "north_west");
    public static readonly RailShape NorthEast = new("NORTH_EAST", "north_east");

    private static readonly RailShape[] AllValues =
    [
        NorthSouth,
        EastWest,
        AscendingEast,
        AscendingWest,
        AscendingNorth,
        AscendingSouth,
        SouthEast,
        SouthWest,
        NorthWest,
        NorthEast,
    ];

    private readonly string _name;
    private readonly string _id;

    private RailShape(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static RailShape[] Values => (RailShape[])AllValues.Clone();

    public static RailShape? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static RailShape ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (RailShape value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant RailShape." + name, nameof(name));
    }

    public string GetName() => _id;

    public bool IsSlope() =>
        ReferenceEquals(this, AscendingNorth)
        || ReferenceEquals(this, AscendingEast)
        || ReferenceEquals(this, AscendingSouth)
        || ReferenceEquals(this, AscendingWest);

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
