namespace MinecraftDotNet.Nbt;

/// <summary>
/// The end marker tag. There is one instance: <see cref="Instance"/>.
/// Port of the Java 26.3 <c>net.minecraft.nbt.EndTag</c>.
/// </summary>
public sealed class EndTag : Tag
{
    public static readonly EndTag Instance = new();

    public static readonly TagType Type = new(Tag.TagEnd, "END", "TAG_End", Load, Parse, Skip, SkipCount);

    private EndTag()
    {
    }

    public sbyte GetId() => Tag.TagEnd;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 8;

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitEnd(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.VisitEnd();
    }

    public void Write(Stream output) => ArgumentNullException.ThrowIfNull(output);

    public override string ToString() => "END";

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(8L);
        return output.VisitEnd();
    }

    private static void Skip(Stream input, NbtAccounter accounter)
    {
    }

    private static void SkipCount(Stream input, int count, NbtAccounter accounter)
    {
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(8L);
        return Instance;
    }
}
