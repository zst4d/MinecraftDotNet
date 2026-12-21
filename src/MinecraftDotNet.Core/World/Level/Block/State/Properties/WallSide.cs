using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Wall connection side. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.WallSide</c> enum.
/// </summary>
public sealed class WallSide : StringRepresentable
{
    public static readonly WallSide None = new("NONE", "none");
    public static readonly WallSide Low = new("LOW", "low");
    public static readonly WallSide Tall = new("TALL", "tall");

    private static readonly WallSide[] AllValues = [None, Low, Tall];

    private readonly string _name;
    private readonly string _id;

    private WallSide(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static WallSide[] Values => (WallSide[])AllValues.Clone();

    public static WallSide? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static WallSide ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (WallSide value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant WallSide." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
