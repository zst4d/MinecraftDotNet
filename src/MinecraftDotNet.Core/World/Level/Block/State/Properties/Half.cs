using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Top or bottom half of a block. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.Half</c> enum.
/// </summary>
public sealed class Half : StringRepresentable
{
    public static readonly Half Top = new("TOP", "top");
    public static readonly Half Bottom = new("BOTTOM", "bottom");

    private static readonly Half[] AllValues = [Top, Bottom];

    private readonly string _name;
    private readonly string _id;

    private Half(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static Half[] Values => (Half[])AllValues.Clone();

    public static Half? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static Half ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (Half value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant Half." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
