using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Slab placement type. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.SlabType</c> enum.
/// </summary>
public sealed class SlabType : StringRepresentable
{
    public static readonly SlabType Top = new("TOP", "top");
    public static readonly SlabType Bottom = new("BOTTOM", "bottom");
    public static readonly SlabType Double = new("DOUBLE", "double");

    private static readonly SlabType[] AllValues = [Top, Bottom, Double];

    private readonly string _name;
    private readonly string _id;

    private SlabType(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static SlabType[] Values => (SlabType[])AllValues.Clone();

    public static SlabType? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static SlabType ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (SlabType value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant SlabType." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
