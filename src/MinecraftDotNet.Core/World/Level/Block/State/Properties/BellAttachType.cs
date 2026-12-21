using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// How a bell is attached. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.BellAttachType</c> enum.
/// </summary>
public sealed class BellAttachType : StringRepresentable
{
    public static readonly BellAttachType Floor = new("FLOOR", "floor");
    public static readonly BellAttachType Ceiling = new("CEILING", "ceiling");
    public static readonly BellAttachType SingleWall = new("SINGLE_WALL", "single_wall");
    public static readonly BellAttachType DoubleWall = new("DOUBLE_WALL", "double_wall");

    private static readonly BellAttachType[] AllValues = [Floor, Ceiling, SingleWall, DoubleWall];

    private readonly string _name;
    private readonly string _id;

    private BellAttachType(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static BellAttachType[] Values => (BellAttachType[])AllValues.Clone();

    public static BellAttachType? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static BellAttachType ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (BellAttachType value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant BellAttachType." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _name;
}
