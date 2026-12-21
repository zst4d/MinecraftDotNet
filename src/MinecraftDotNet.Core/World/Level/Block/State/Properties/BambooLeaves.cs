using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Bamboo leaf size. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.BambooLeaves</c> enum.
/// </summary>
public sealed class BambooLeaves : StringRepresentable
{
    public static readonly BambooLeaves None = new("NONE", "none");
    public static readonly BambooLeaves Small = new("SMALL", "small");
    public static readonly BambooLeaves Large = new("LARGE", "large");

    private static readonly BambooLeaves[] AllValues = [None, Small, Large];

    private readonly string _name;
    private readonly string _id;

    private BambooLeaves(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static BambooLeaves[] Values => (BambooLeaves[])AllValues.Clone();

    public static BambooLeaves? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static BambooLeaves ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (BambooLeaves value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant BambooLeaves." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
