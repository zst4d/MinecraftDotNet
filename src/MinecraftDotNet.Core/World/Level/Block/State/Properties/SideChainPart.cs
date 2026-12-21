using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Part of a side chain. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.SideChainPart</c> enum.
/// </summary>
public sealed class SideChainPart : StringRepresentable
{
    public static readonly SideChainPart Unconnected = new("UNCONNECTED", "unconnected");
    public static readonly SideChainPart Right = new("RIGHT", "right");
    public static readonly SideChainPart Center = new("CENTER", "center");
    public static readonly SideChainPart Left = new("LEFT", "left");

    private static readonly SideChainPart[] AllValues = [Unconnected, Right, Center, Left];

    private readonly string _name;
    private readonly string _id;

    private SideChainPart(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static SideChainPart[] Values => (SideChainPart[])AllValues.Clone();

    public static SideChainPart? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static SideChainPart ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (SideChainPart value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant SideChainPart." + name, nameof(name));
    }

    public bool IsConnected() => !ReferenceEquals(this, Unconnected);

    public bool IsConnectionTowards(SideChainPart endPart)
    {
        ArgumentNullException.ThrowIfNull(endPart);
        return ReferenceEquals(this, Center) || ReferenceEquals(this, endPart);
    }

    public bool IsChainEnd() => !ReferenceEquals(this, Center);

    public SideChainPart WhenConnectedToTheRight() =>
        ReferenceEquals(this, Unconnected) || ReferenceEquals(this, Left) ? Left : Center;

    public SideChainPart WhenConnectedToTheLeft() =>
        ReferenceEquals(this, Unconnected) || ReferenceEquals(this, Right) ? Right : Center;

    public SideChainPart WhenDisconnectedFromTheRight() =>
        ReferenceEquals(this, Unconnected) || ReferenceEquals(this, Left) ? Unconnected : Right;

    public SideChainPart WhenDisconnectedFromTheLeft() =>
        ReferenceEquals(this, Unconnected) || ReferenceEquals(this, Right) ? Unconnected : Left;

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
