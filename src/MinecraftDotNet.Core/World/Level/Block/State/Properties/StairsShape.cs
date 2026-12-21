using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Stair corner shape. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.StairsShape</c> enum.
/// </summary>
public sealed class StairsShape : StringRepresentable
{
    public static readonly StairsShape Straight = new("STRAIGHT", "straight");
    public static readonly StairsShape InnerLeft = new("INNER_LEFT", "inner_left");
    public static readonly StairsShape InnerRight = new("INNER_RIGHT", "inner_right");
    public static readonly StairsShape OuterLeft = new("OUTER_LEFT", "outer_left");
    public static readonly StairsShape OuterRight = new("OUTER_RIGHT", "outer_right");

    private static readonly StairsShape[] AllValues = [Straight, InnerLeft, InnerRight, OuterLeft, OuterRight];

    private readonly string _name;
    private readonly string _id;

    private StairsShape(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static StairsShape[] Values => (StairsShape[])AllValues.Clone();

    public static StairsShape? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static StairsShape ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (StairsShape value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant StairsShape." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
