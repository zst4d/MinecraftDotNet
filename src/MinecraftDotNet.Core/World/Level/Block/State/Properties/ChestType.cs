using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Chest half/type. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.ChestType</c> enum.
/// </summary>
public sealed class ChestType : StringRepresentable
{
    public static readonly ChestType Single = new("SINGLE", "single");
    public static readonly ChestType Left = new("LEFT", "left");
    public static readonly ChestType Right = new("RIGHT", "right");

    private static readonly ChestType[] AllValues = [Single, Left, Right];

    /// <summary>Java <c>ChestType.CODEC</c>.</summary>
    public static readonly StringRepresentable.EnumCodec<ChestType> Codec =
        StringRepresentable.FromEnum(() => AllValues);

    private readonly string _name;
    private readonly string _id;

    private ChestType(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static ChestType[] Values => (ChestType[])AllValues.Clone();

    public static ChestType? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static ChestType ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (ChestType value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant ChestType." + name, nameof(name));
    }

    public ChestType GetOpposite() => ReferenceEquals(this, Single)
        ? Single
        : ReferenceEquals(this, Left) ? Right : Left;

    public string GetSerializedName() => _id;

    public override string ToString() => _name;
}
