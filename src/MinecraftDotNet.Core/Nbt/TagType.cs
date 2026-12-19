namespace MinecraftDotNet.Nbt;

/// <summary>
/// Describes one tag kind: its name, pretty name, loader, streaming parser, and skip helpers.
/// Port of the Java 26.3 <c>net.minecraft.nbt.TagType</c> interface.
/// </summary>
/// <remarks>
/// Java is generic here (<c>TagType&lt;T&gt;</c> ties the type object to its tag class).
/// C# has no matching constraint on the <see cref="Tag.GetType"/> member name, so this
/// class is not generic and <see cref="Load"/> returns <see cref="Tag"/>.
/// Java's <c>StaticSize</c> and <c>VariableSize</c> skip defaults are selected through
/// the constructor overloads.
/// </remarks>
public sealed class TagType
{
    private readonly Func<Stream, NbtAccounter, Tag> _loader;
    private readonly Func<Stream, StreamTagVisitor, NbtAccounter, StreamTagVisitor.ValueResult> _parser;
    private readonly Action<Stream, NbtAccounter> _skipper;
    private readonly Action<Stream, int, NbtAccounter> _countSkipper;

    internal TagType(
        int id,
        string name,
        string prettyName,
        Func<Stream, NbtAccounter, Tag> loader,
        Func<Stream, StreamTagVisitor, NbtAccounter, StreamTagVisitor.ValueResult> parser,
        Action<Stream, NbtAccounter> skipper,
        Action<Stream, int, NbtAccounter>? countSkipper = null)
    {
        Id = id;
        Name = name;
        PrettyName = prettyName;
        _loader = loader;
        _parser = parser;
        _skipper = skipper;
        _countSkipper = countSkipper ?? ((input, count, accounter) =>
        {
            for (int i = 0; i < count; i++)
            {
                _skipper(input, accounter);
            }
        });
    }

    // Java TagType.StaticSize: skip reads exactly size bytes per entry.
    internal TagType(
        int id,
        string name,
        string prettyName,
        Func<Stream, NbtAccounter, Tag> loader,
        Func<Stream, StreamTagVisitor, NbtAccounter, StreamTagVisitor.ValueResult> parser,
        int staticSize)
        : this(
            id,
            name,
            prettyName,
            loader,
            parser,
            (input, accounter) => NbtBinary.SkipBytes(input, staticSize),
            (input, count, accounter) => NbtBinary.SkipBytes(input, unchecked(staticSize * count)))
    {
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

    /// <summary>Parses one tag payload from binary input and sends it to a streaming visitor.</summary>
    public StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(accounter);
        return _parser(input, output, accounter);
    }

    /// <summary>
    /// Parses one root tag payload: asks the visitor for the root entry result,
    /// continues or breaks as directed, or halts without reading.
    /// </summary>
    public void ParseRoot(Stream input, StreamTagVisitor output, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(accounter);
        switch (output.VisitRootEntry(this))
        {
            case StreamTagVisitor.ValueResult.Continue:
                Parse(input, output, accounter);
                break;
            case StreamTagVisitor.ValueResult.Break:
                Skip(input, accounter);
                break;
            case StreamTagVisitor.ValueResult.Halt:
            default:
                break;
        }
    }

    /// <summary>Skips one tag payload from binary input.</summary>
    public void Skip(Stream input, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(accounter);
        _skipper(input, accounter);
    }

    /// <summary>Skips a run of tag payloads of this type from binary input.</summary>
    public void Skip(Stream input, int count, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(accounter);
        _countSkipper(input, count, accounter);
    }

    /// <summary>
    /// Creates the type object for an unknown id. Java returns an anonymous
    /// <c>TagType&lt;EndTag&gt;</c> whose name is <c>INVALID[id]</c> and pretty name is
    /// <c>UNKNOWN_id</c>, and whose load, parse, and skip throw
    /// <see cref="System.IO.IOException"/>.
    /// </summary>
    public static TagType CreateInvalid(int id) =>
        new(
            id,
            "INVALID[" + id + "]",
            "UNKNOWN_" + id,
            (_, _) => throw new IOException("Invalid tag id: " + id),
            (_, _, _) => throw new IOException("Invalid tag id: " + id),
            (_, _) => throw new IOException("Invalid tag id: " + id),
            (_, _, _) => throw new IOException("Invalid tag id: " + id));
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
