using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Which side a door hinge is on. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.DoorHingeSide</c> enum.
/// </summary>
public sealed class DoorHingeSide : StringRepresentable
{
    public static readonly DoorHingeSide Left = new("LEFT", "left");
    public static readonly DoorHingeSide Right = new("RIGHT", "right");

    private static readonly DoorHingeSide[] AllValues = [Left, Right];

    private readonly string _name;
    private readonly string _id;

    private DoorHingeSide(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static DoorHingeSide[] Values => (DoorHingeSide[])AllValues.Clone();

    public static DoorHingeSide? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static DoorHingeSide ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (DoorHingeSide value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant DoorHingeSide." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
