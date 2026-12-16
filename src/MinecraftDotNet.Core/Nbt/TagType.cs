namespace MinecraftDotNet.Nbt;

/// <summary>
/// Describes one tag kind: its name and pretty name.
/// Port of the Java 26.3 <c>net.minecraft.nbt.TagType</c> interface.
/// </summary>
/// <remarks>
/// Java is generic here (<c>TagType&lt;T&gt;</c> ties the type object to its tag class).
/// C# has no matching constraint on the <see cref="Tag.GetType"/> member name, so this
/// class is not generic and <see cref="Load"/> returns <see cref="Tag"/>.
/// The streaming parser (<c>Parse</c>) and skip helpers come with the streaming
/// visitor slice.
/// </remarks>
public sealed class TagType
{
    private readonly Func<Stream, NbtAccounter, Tag> _loader;

    internal TagType(int id, string name, string prettyName, Func<Stream, NbtAccounter, Tag> loader)
    {
        Id = id;
        Name = name;
        PrettyName = prettyName;
        _loader = loader;
    }

    /// <summary>The binary type id (0 to 12), or the unknown id for an invalid type.</summary>
    public int Id { get; }

    /// <summary>Uppercase name, for example <c>COMPOUND</c> or <c>BYTE[]</c>.</summary>
    public string Name { get; }

    /// <summary>Legacy pretty name, for example <c>TAG_Compound</c>.</summary>
    public string PrettyName { get; }

    /// <summary>Loads one tag payload from binary input.</summary>
    public Tag Load(Stream input, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(accounter);
        return _loader(input, accounter);
    }

    /// <summary>
    /// Creates the type object for an unknown id. Java returns an anonymous
    /// <c>TagType&lt;EndTag&gt;</c> whose name is <c>INVALID[id]</c> and pretty name is
    /// <c>UNKNOWN_id</c>, and whose load throws <see cref="System.IO.IOException"/>.
    /// </summary>
    public static TagType CreateInvalid(int id) =>
        new(id, "INVALID[" + id + "]", "UNKNOWN_" + id,
            (_, _) => throw new IOException("Invalid tag id: " + id));
}

/// <summary>
/// The fixed table of tag types, indexed by binary type id.
/// Port of the Java 26.3 <c>net.minecraft.nbt.TagTypes</c>.
/// </summary>
public static class TagTypes
{
    private static readonly TagType[] Types =
    [
        EndTag.Type,
        ByteTag.Type,
        ShortTag.Type,
        IntTag.Type,
        LongTag.Type,
        FloatTag.Type,
        DoubleTag.Type,
        ByteArrayTag.Type,
        StringTag.Type,
        ListTag.Type,
        CompoundTag.Type,
        IntArrayTag.Type,
        LongArrayTag.Type,
    ];

    /// <summary>
    /// Returns the type for a binary id. Unknown ids (negative, or 13 and up) return
    /// an invalid type object, as in Java.
    /// </summary>
    public static TagType GetType(int typeId) =>
        typeId >= 0 && typeId < Types.Length ? Types[typeId] : TagType.CreateInvalid(typeId);
}
