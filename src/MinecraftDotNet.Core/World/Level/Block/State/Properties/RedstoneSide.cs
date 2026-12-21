using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Connection side of redstone dust. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.RedstoneSide</c> enum.
/// </summary>
public sealed class RedstoneSide : StringRepresentable
{
    public static readonly RedstoneSide Up = new("UP", "up");
    public static readonly RedstoneSide Side = new("SIDE", "side");
    public static readonly RedstoneSide None = new("NONE", "none");

    private static readonly RedstoneSide[] AllValues = [Up, Side, None];

    private readonly string _name;
    private readonly string _id;

    private RedstoneSide(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static RedstoneSide[] Values => (RedstoneSide[])AllValues.Clone();

    public static RedstoneSide? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static RedstoneSide ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (RedstoneSide value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant RedstoneSide." + name, nameof(name));
    }

    public bool IsConnected() => !ReferenceEquals(this, None);

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
