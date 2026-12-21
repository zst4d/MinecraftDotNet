using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Comparator mode. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.ComparatorMode</c> enum.
/// </summary>
public sealed class ComparatorMode : StringRepresentable
{
    public static readonly ComparatorMode Compare = new("COMPARE", "compare");
    public static readonly ComparatorMode Subtract = new("SUBTRACT", "subtract");

    private static readonly ComparatorMode[] AllValues = [Compare, Subtract];

    private readonly string _name;
    private readonly string _id;

    private ComparatorMode(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static ComparatorMode[] Values => (ComparatorMode[])AllValues.Clone();

    public static ComparatorMode? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static ComparatorMode ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (ComparatorMode value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant ComparatorMode." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
