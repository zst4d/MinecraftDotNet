using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Which half of a bed a block is. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.BedPart</c> enum.
/// </summary>
public sealed class BedPart : StringRepresentable
{
    public static readonly BedPart Head = new("HEAD", "head");
    public static readonly BedPart Foot = new("FOOT", "foot");

    private static readonly BedPart[] AllValues = [Head, Foot];

    /// <summary>Java <c>BedPart.CODEC</c>.</summary>
    public static readonly StringRepresentable.EnumCodec<BedPart> Codec =
        StringRepresentable.FromEnum(() => AllValues);

    private readonly string _name;
    private readonly string _id;

    private BedPart(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static BedPart[] Values => (BedPart[])AllValues.Clone();

    public static BedPart? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static BedPart ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (BedPart value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant BedPart." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
