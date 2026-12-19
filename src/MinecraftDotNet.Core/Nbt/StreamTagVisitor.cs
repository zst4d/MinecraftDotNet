namespace MinecraftDotNet.Nbt;

/// <summary>
/// Visits one NBT tag payload without building a tag tree.
/// Port of the Java 26.3 <c>net.minecraft.nbt.StreamTagVisitor</c> interface.
/// </summary>
public interface StreamTagVisitor
{
    ValueResult VisitEnd();

    ValueResult Visit(string value);

    ValueResult Visit(sbyte value);

    ValueResult Visit(short value);

    ValueResult Visit(int value);

    ValueResult Visit(long value);

    ValueResult Visit(float value);

    ValueResult Visit(double value);

    ValueResult Visit(byte[] value);

    ValueResult Visit(int[] value);

    ValueResult Visit(long[] value);

    ValueResult VisitList(TagType elementType, int size);

    EntryResult VisitEntry(TagType type);

    EntryResult VisitEntry(TagType type, string id);

    EntryResult VisitElement(TagType type, int index);

    ValueResult VisitContainerEnd();

    ValueResult VisitRootEntry(TagType type);

    public enum EntryResult
    {
        Enter,
        Skip,
        Break,
        Halt,
    }

    public enum ValueResult
    {
        Continue,
        Break,
        Halt,
    }
}
