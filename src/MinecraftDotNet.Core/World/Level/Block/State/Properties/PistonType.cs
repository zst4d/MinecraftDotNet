using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Piston head type. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.PistonType</c> enum.
/// </summary>
public sealed class PistonType : StringRepresentable
{
    public static readonly PistonType Default = new("DEFAULT", "normal");
    public static readonly PistonType Sticky = new("STICKY", "sticky");

    private static readonly PistonType[] AllValues = [Default, Sticky];

    private readonly string _name;
    private readonly string _id;

    private PistonType(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static PistonType[] Values => (PistonType[])AllValues.Clone();

    public static PistonType? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static PistonType ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (PistonType value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant PistonType." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
