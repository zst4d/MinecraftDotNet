namespace MinecraftDotNet.Nbt;

/// <summary>
/// Visits a tag tree. There is one method per tag kind.
/// Port of the Java 26.3 <c>net.minecraft.nbt.TagVisitor</c> interface.
/// </summary>
/// <remarks>
/// The streaming visitor (<c>StreamTagVisitor</c>) comes with the binary I/O slice.
/// </remarks>
public interface TagVisitor
{
    void VisitString(StringTag tag);

    void VisitByte(ByteTag tag);

    void VisitShort(ShortTag tag);

    void VisitInt(IntTag tag);

    void VisitLong(LongTag tag);

    void VisitFloat(FloatTag tag);

    void VisitDouble(DoubleTag tag);

    void VisitByteArray(ByteArrayTag tag);

    void VisitIntArray(IntArrayTag tag);

    void VisitLongArray(LongArrayTag tag);

    void VisitList(ListTag tag);

    void VisitCompound(CompoundTag tag);

    void VisitEnd(EndTag tag);
}
