namespace MinecraftDotNet.Nbt;

/// <summary>
/// The end marker tag. There is one instance: <see cref="Instance"/>.
/// Port of the Java 26.3 <c>net.minecraft.nbt.EndTag</c>.
/// </summary>
public sealed class EndTag : Tag
{
    public static readonly EndTag Instance = new();

    public static readonly TagType Type = new(Tag.TagEnd, "END", "TAG_End");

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

    public override string ToString() => "END";
}
