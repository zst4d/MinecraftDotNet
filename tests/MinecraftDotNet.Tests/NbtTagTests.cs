using MinecraftDotNet.Nbt;
using Xunit;

namespace MinecraftDotNet.Tests;

public class NbtTagTests
{
    [Theory]
    [InlineData(Tag.TagEnd, "END", "TAG_End")]
    [InlineData(Tag.TagByte, "BYTE", "TAG_Byte")]
    [InlineData(Tag.TagShort, "SHORT", "TAG_Short")]
    [InlineData(Tag.TagInt, "INT", "TAG_Int")]
    [InlineData(Tag.TagLong, "LONG", "TAG_Long")]
    [InlineData(Tag.TagFloat, "FLOAT", "TAG_Float")]
    [InlineData(Tag.TagDouble, "DOUBLE", "TAG_Double")]
    [InlineData(Tag.TagByteArray, "BYTE[]", "TAG_Byte_Array")]
    [InlineData(Tag.TagString, "STRING", "TAG_String")]
    [InlineData(Tag.TagList, "LIST", "TAG_List")]
    [InlineData(Tag.TagCompound, "COMPOUND", "TAG_Compound")]
    [InlineData(Tag.TagIntArray, "INT[]", "TAG_Int_Array")]
    [InlineData(Tag.TagLongArray, "LONG[]", "TAG_Long_Array")]
    public void TagTypes_lookup_names_and_ids(sbyte id, string name, string prettyName)
    {
        TagType type = TagTypes.GetType(id);
        Assert.Equal(id, type.Id);
        Assert.Equal(name, type.Name);
        Assert.Equal(prettyName, type.PrettyName);
    }

    [Theory]
    [InlineData(13)]
    [InlineData(-1)]
    [InlineData(99)]
    public void TagTypes_unknown_ids_are_invalid(int id)
    {
        TagType type = TagTypes.GetType(id);
        Assert.Equal("INVALID[" + id + "]", type.Name);
        Assert.Equal("UNKNOWN_" + id, type.PrettyName);
    }

    [Fact]
    public void Tag_id_constants_match_java()
    {
        Assert.Equal((sbyte)0, Tag.TagEnd);
        Assert.Equal((sbyte)1, Tag.TagByte);
        Assert.Equal((sbyte)2, Tag.TagShort);
        Assert.Equal((sbyte)3, Tag.TagInt);
        Assert.Equal((sbyte)4, Tag.TagLong);
        Assert.Equal((sbyte)5, Tag.TagFloat);
        Assert.Equal((sbyte)6, Tag.TagDouble);
        Assert.Equal((sbyte)7, Tag.TagByteArray);
        Assert.Equal((sbyte)8, Tag.TagString);
        Assert.Equal((sbyte)9, Tag.TagList);
        Assert.Equal((sbyte)10, Tag.TagCompound);
        Assert.Equal((sbyte)11, Tag.TagIntArray);
        Assert.Equal((sbyte)12, Tag.TagLongArray);
        Assert.Equal(512, Tag.MaxDepth);
        Assert.Equal(8, Tag.ObjectHeader);
        Assert.Equal(12, Tag.ArrayHeader);
        Assert.Equal(4, Tag.ObjectReference);
        Assert.Equal(28, Tag.StringSize);
    }

    [Fact]
    public void Tag_getId_and_getType_of_each_tag()
    {
        Assert.Equal(Tag.TagEnd, EndTag.Instance.GetId());
        Assert.Same(EndTag.Type, EndTag.Instance.GetType());
        Assert.Same(EndTag.Type, TagTypes.GetType(Tag.TagEnd));
        Assert.Equal(Tag.TagByte, ByteTag.ValueOf((sbyte)1).GetId());
        Assert.Same(ByteTag.Type, ByteTag.ValueOf((sbyte)1).GetType());
        Assert.Equal(Tag.TagString, StringTag.ValueOf("x").GetId());
        Assert.Equal(Tag.TagList, new ListTag().GetId());
        Assert.Equal(Tag.TagCompound, new CompoundTag().GetId());
        Assert.Equal(Tag.TagByteArray, new ByteArrayTag([]).GetId());
        Assert.Equal(Tag.TagIntArray, new IntArrayTag([]).GetId());
        Assert.Equal(Tag.TagLongArray, new LongArrayTag([]).GetId());
        Assert.Equal(Tag.TagDouble, DoubleTag.ValueOf(1.0).GetId());
    }

    [Fact]
    public void Numeric_tags_cache_small_values()
    {
        Assert.Same(ByteTag.ValueOf((sbyte)-128), ByteTag.ValueOf((sbyte)-128));
        Assert.Same(ByteTag.ValueOf((sbyte)127), ByteTag.ValueOf((sbyte)127));
        Assert.Same(ByteTag.Zero, ByteTag.ValueOf((sbyte)0));
        Assert.Same(ByteTag.One, ByteTag.ValueOf((sbyte)1));
        Assert.Same(ByteTag.One, ByteTag.ValueOf(true));
        Assert.Same(ByteTag.Zero, ByteTag.ValueOf(false));

        Assert.Same(IntTag.ValueOf(-128), IntTag.ValueOf(-128));
        Assert.Same(IntTag.ValueOf(1024), IntTag.ValueOf(1024));
        Assert.NotSame(IntTag.ValueOf(1025), IntTag.ValueOf(1025));
        Assert.Equal(IntTag.ValueOf(1025), IntTag.ValueOf(1025));

        Assert.Same(ShortTag.ValueOf((short)1024), ShortTag.ValueOf((short)1024));
        Assert.NotSame(ShortTag.ValueOf((short)1025), ShortTag.ValueOf((short)1025));

        Assert.Same(LongTag.ValueOf(-128L), LongTag.ValueOf(-128L));
        Assert.Same(LongTag.ValueOf(1024L), LongTag.ValueOf(1024L));
        Assert.NotSame(LongTag.ValueOf(1025L), LongTag.ValueOf(1025L));

        Assert.Same(FloatTag.Zero, FloatTag.ValueOf(0.0F));
        Assert.Same(FloatTag.Zero, FloatTag.ValueOf(-0.0F));
        Assert.Same(DoubleTag.Zero, DoubleTag.ValueOf(-0.0));
        Assert.Same(StringTag.ValueOf(""), StringTag.ValueOf(""));
    }

    [Theory]
    [InlineData((sbyte)-1, (sbyte)-1, (short)-1, -1, -1L, -1.0F, -1.0)]
    [InlineData((sbyte)3, (sbyte)3, (short)3, 3, 3L, 3.0F, 3.0)]
    public void ByteTag_conversions(sbyte input, sbyte b, short s, int i, long l, float f, double d)
    {
        var tag = ByteTag.ValueOf(input);
        Assert.Equal(b, tag.ByteValue());
        Assert.Equal(s, tag.ShortValue());
        Assert.Equal(i, tag.IntValue());
        Assert.Equal(l, tag.LongValue());
        Assert.Equal(f, tag.FloatValue());
        Assert.Equal(d, tag.DoubleValue());
        Assert.Equal(b, ((Tag)tag).AsByte());
        Assert.Equal(tag.Box(), ((Tag)tag).AsNumber());
    }

    [Fact]
    public void IntTag_narrowing_masks_low_bits()
    {
        var tag = IntTag.ValueOf(0x12345678);
        Assert.Equal((sbyte)0x78, tag.ByteValue());
        Assert.Equal((short)0x5678, tag.ShortValue());
        Assert.Equal(0x12345678, tag.IntValue());
        Assert.Equal(0x12345678L, tag.LongValue());
        Assert.Equal(305419904.0F, tag.FloatValue());

        Assert.Equal((sbyte)-1, IntTag.ValueOf(-1).ByteValue());
        Assert.Equal((short)-1, IntTag.ValueOf(-1).ShortValue());
    }

    [Fact]
    public void LongTag_narrowing_masks_low_bits()
    {
        var tag = LongTag.ValueOf(0x123456789ABCDEF0L);
        Assert.Equal(unchecked((sbyte)0xF0), tag.ByteValue());
        Assert.Equal(unchecked((short)0xDEF0), tag.ShortValue());
        Assert.Equal(unchecked((int)0x9ABCDEF0), tag.IntValue());
        Assert.Equal(0x123456789ABCDEF0L, tag.LongValue());
    }

    [Fact]
    public void FloatTag_and_DoubleTag_floor_conversions()
    {
        // Java: DoubleTag.longValue() floors; FloatTag.longValue() truncates toward zero.
        Assert.Equal(3, FloatTag.ValueOf(3.7F).IntValue());
        Assert.Equal(-4, FloatTag.ValueOf(-3.7F).IntValue());
        Assert.Equal(3L, FloatTag.ValueOf(3.7F).LongValue());
        Assert.Equal(-3L, FloatTag.ValueOf(-3.7F).LongValue());
        Assert.Equal((short)3, FloatTag.ValueOf(3.7F).ShortValue());
        Assert.Equal((sbyte)3, FloatTag.ValueOf(3.7F).ByteValue());
        Assert.Equal((double)3.7F, FloatTag.ValueOf(3.7F).DoubleValue());

        Assert.Equal(3, DoubleTag.ValueOf(3.7).IntValue());
        Assert.Equal(-4, DoubleTag.ValueOf(-3.7).IntValue());
        Assert.Equal(3L, DoubleTag.ValueOf(3.7).LongValue());
        Assert.Equal(-4L, DoubleTag.ValueOf(-3.7).LongValue());
        Assert.Equal(3.7F, DoubleTag.ValueOf(3.7).FloatValue());
        Assert.Equal(3.7, DoubleTag.ValueOf(3.7).DoubleValue());

        // Out of range saturates like the JVM.
        Assert.Equal(int.MaxValue, FloatTag.ValueOf(1e30F).IntValue());
        Assert.Equal(int.MinValue, DoubleTag.ValueOf(-1e30).IntValue());
        Assert.Equal(0, FloatTag.ValueOf(float.NaN).IntValue());

        // longValue also follows Java narrowing: NaN -> 0, infinity/range -> saturation.
        Assert.Equal(0L, FloatTag.ValueOf(float.NaN).LongValue());
        Assert.Equal(0L, DoubleTag.ValueOf(double.NaN).LongValue());
        Assert.Equal(long.MaxValue, FloatTag.ValueOf(float.PositiveInfinity).LongValue());
        Assert.Equal(long.MinValue, FloatTag.ValueOf(float.NegativeInfinity).LongValue());
        Assert.Equal(long.MaxValue, DoubleTag.ValueOf(double.PositiveInfinity).LongValue());
        Assert.Equal(long.MinValue, DoubleTag.ValueOf(double.NegativeInfinity).LongValue());
        Assert.Equal(long.MaxValue, DoubleTag.ValueOf(1e30).LongValue());
        Assert.Equal(-1L, DoubleTag.ValueOf(-0.5).LongValue());
        Assert.Equal(3L, ((Tag)FloatTag.ValueOf(3.7F)).AsLong());
        Assert.Equal(-4L, ((Tag)DoubleTag.ValueOf(-3.7)).AsLong());
        Assert.Equal(0L, ((Tag)FloatTag.ValueOf(float.NaN)).AsLong());
        Assert.Equal(long.MaxValue, ((Tag)DoubleTag.ValueOf(double.PositiveInfinity)).AsLong());
    }

    [Fact]
    public void Tag_asAccessors_return_null_for_wrong_kinds()
    {
        Tag text = StringTag.ValueOf("hello");
        Assert.Equal("hello", text.AsString());
        Assert.Null(text.AsNumber());
        Assert.Null(text.AsByte());
        Assert.Null(text.AsBoolean());
        Assert.Null(text.AsCompound());
        Assert.Null(text.AsList());

        Tag number = IntTag.ValueOf(5);
        Assert.Null(number.AsString());
        Assert.Equal(5, number.AsInt());
        Assert.True(number.AsBoolean());
        Tag zero = IntTag.ValueOf(0);
        Assert.False(zero.AsBoolean());

        Tag compound = new CompoundTag();
        Assert.Same(compound, compound.AsCompound());
        Assert.Null(compound.AsList());

        Tag list = new ListTag();
        Assert.Same(list, list.AsList());
        Assert.Null(list.AsCompound());

        Tag byteArray = new ByteArrayTag([1, 2]);
        Assert.Equal(new byte[] { 1, 2 }, byteArray.AsByteArray());
        Assert.Null(byteArray.AsIntArray());

        Tag end = EndTag.Instance;
        Assert.Null(end.AsNumber());
        Assert.Null(end.AsString());
        Assert.Null(end.AsBoolean());
    }

    [Fact]
    public void Float_and_double_text_matches_java()
    {
        // Java Float.toString / Double.toString use scientific form from 1e7 up.
        Assert.Equal("1.0E7f", FloatTag.ValueOf(1e7F).ToString());
        Assert.Equal("1.0E7d", DoubleTag.ValueOf(1e7).ToString());
        Assert.Equal("1.0E-5d", DoubleTag.ValueOf(1e-5).ToString());
        Assert.Equal("0.1f", FloatTag.ValueOf(0.1F).ToString());
        Assert.Equal("NaNd", DoubleTag.ValueOf(double.NaN).ToString());
        Assert.Equal("Infinityd", DoubleTag.ValueOf(double.PositiveInfinity).ToString());
        Assert.Equal("1.5d", DoubleTag.ValueOf(1.5).ToString());
        // Java plain/scientific threshold is exponent -3 <= x < 7.
        Assert.Equal("123456.0d", DoubleTag.ValueOf(123456.0).ToString());
        Assert.Equal("1.23E-4d", DoubleTag.ValueOf(0.000123).ToString());
        Assert.Equal("12345.5d", DoubleTag.ValueOf(12345.5).ToString());
        Assert.Equal("1.2345E7d", DoubleTag.ValueOf(12345000.0).ToString());
        Assert.Equal("0.001d", DoubleTag.ValueOf(0.001).ToString());
        Assert.Equal("123456.0f", FloatTag.ValueOf(123456.0F).ToString());
        Assert.Equal("1.23E-4f", FloatTag.ValueOf(0.000123F).ToString());
        Assert.Equal("1.2345E7f", FloatTag.ValueOf(12345000.0F).ToString());
        Assert.Equal("4.9E-324d", DoubleTag.ValueOf(double.Epsilon).ToString());
        Assert.Equal("9.9E-324d", DoubleTag.ValueOf(1e-323).ToString());
        Assert.Equal("1.4E-45f", FloatTag.ValueOf(float.Epsilon).ToString());
        Assert.Equal("9.8E-45f", FloatTag.ValueOf(1e-44F).ToString());
        Assert.Equal("1.7976931348623157E308d", DoubleTag.ValueOf(double.MaxValue).ToString());
        Assert.Equal("3.4028235E38f", FloatTag.ValueOf(float.MaxValue).ToString());
    }

    [Fact]
    public void Primitive_copy_returns_same_instance()
    {
        Assert.Same(EndTag.Instance, EndTag.Instance.Copy());
        Tag byteTag = ByteTag.ValueOf((sbyte)7);
        Assert.Same(byteTag, byteTag.Copy());
        Tag text = StringTag.ValueOf("a");
        Assert.Same(text, text.Copy());
        Tag d = DoubleTag.ValueOf(1.5);
        Assert.Same(d, d.Copy());
    }

    [Fact]
    public void Compound_and_List_copy_are_deep()
    {
        var inner = new CompoundTag();
        inner.PutInt("x", 1);
        var list = new ListTag();
        list.Add(inner);

        var copy = (ListTag)list.Copy();
        Assert.NotSame(list, copy);
        Assert.Equal(list, copy);
        copy.GetCompound(0)!.PutInt("x", 99);
        Assert.Equal(1, inner.GetIntOr("x", -1));

        var arr = new IntArrayTag([1, 2, 3]);
        var arrCopy = (IntArrayTag)arr.Copy();
        Assert.NotSame(arr, arrCopy);
        Assert.True(arr.Equals(arrCopy));
        arrCopy.GetAsIntArray()[0] = 99;
        Assert.Equal(1, arr.GetAsIntArray()[0]);
    }

    [Fact]
    public void Tag_equality_and_hash_codes_match_java()
    {
        Assert.Equal(ByteTag.ValueOf((sbyte)5), ByteTag.ValueOf((sbyte)5));
        Assert.False(ByteTag.ValueOf((sbyte)5).Equals(ShortTag.ValueOf((short)5)));
        Assert.False(IntTag.ValueOf(5).Equals(LongTag.ValueOf(5L)));
        Assert.Equal(StringTag.ValueOf("abc"), StringTag.ValueOf("abc"));
        Assert.NotEqual(StringTag.ValueOf("abc"), StringTag.ValueOf("abd"));
        Assert.Equal(new ByteArrayTag([1, 2]), new ByteArrayTag([1, 2]));
        Assert.NotEqual(new ByteArrayTag([1, 2]), new ByteArrayTag([1, 3]));
        Assert.False(new ByteArrayTag([1, 2]).Equals(new IntArrayTag([1, 2])));

        // Java Arrays.hashCode(byte[1,2]) = 31*32 + 2 = 994.
        Assert.Equal(994, new ByteArrayTag([1, 2]).GetHashCode());
        // Java byte values are signed in the hash: 31*1 + (-2) = 29.
        Assert.Equal(29, new ByteArrayTag([unchecked((byte)-2)]).GetHashCode());
        Assert.Equal(1, new ByteArrayTag([]).GetHashCode());
        // Java Arrays.hashCode(int[1,2]) = 994 as well.
        Assert.Equal(994, new IntArrayTag([1, 2]).GetHashCode());

        // Java record hash: Float.hashCode uses floatToLongBits on the value field.
        Assert.Equal(FloatTag.ValueOf(float.NaN), FloatTag.ValueOf(float.NaN));
        Assert.Same(FloatTag.Zero, FloatTag.ValueOf(0.0F));
        Assert.Same(FloatTag.Zero, FloatTag.ValueOf(-0.0F));
        Assert.Equal(DoubleTag.ValueOf(double.NaN), DoubleTag.ValueOf(double.NaN));
        Assert.Same(DoubleTag.Zero, DoubleTag.ValueOf(-0.0));
    }

    [Fact]
    public void Array_tags_expose_live_backing_array()
    {
        byte[] data = [4, 5];
        var tag = new ByteArrayTag(data);
        Assert.Same(data, tag.GetAsByteArray());
        data[0] = 9;
        Assert.Equal((sbyte)9, tag.Get(0).ByteValue());

        int[] ints = [4, 5];
        var intTag = new IntArrayTag(ints);
        Assert.Same(ints, intTag.GetAsIntArray());

        long[] longs = [4, 5];
        var longTag = new LongArrayTag(longs);
        Assert.Same(longs, longTag.GetAsLongArray());
    }

    [Fact]
    public void Array_tags_setTag_and_addTag_accept_only_numeric()
    {
        var bytes = new ByteArrayTag([10, 20]);
        Assert.True(bytes.SetTag(0, IntTag.ValueOf(300)));
        Assert.Equal(unchecked((byte)44), bytes.GetAsByteArray()[0]); // 300 & 0xFF
        Assert.False(bytes.SetTag(1, StringTag.ValueOf("x")));
        Assert.True(bytes.AddTag(1, ByteTag.ValueOf((sbyte)-1)));
        Assert.Equal(3, bytes.Size());
        Assert.Equal((sbyte)-1, bytes.Get(1).ByteValue());
        Assert.False(bytes.AddTag(0, StringTag.ValueOf("x")));
        Assert.Equal((sbyte)20, bytes.Remove(2).ByteValue());
        Assert.Equal(2, bytes.Size());

        var ints = new IntArrayTag([1, 2]);
        Assert.True(ints.SetTag(1, DoubleTag.ValueOf(9.9)));
        Assert.Equal(9, ints.GetAsIntArray()[1]); // floor(9.9) == 9
        Assert.True(ints.AddTag(0, LongTag.ValueOf(7L)));
        Assert.Equal(7, ints.GetAsIntArray()[0]);

        var longs = new LongArrayTag([1, 2]);
        Assert.True(longs.SetTag(0, FloatTag.ValueOf(3.5F)));
        Assert.Equal(3L, longs.GetAsLongArray()[0]); // (long)3.5F == 3
        Assert.Equal(LongTag.ValueOf(2L), longs.Remove(1));
    }

    [Fact]
    public void SizeInBytes_matches_java_constants()
    {
        Assert.Equal(8, EndTag.Instance.SizeInBytes());
        Assert.Equal(9, ByteTag.ValueOf((sbyte)1).SizeInBytes());
        Assert.Equal(10, ShortTag.ValueOf((short)1).SizeInBytes());
        Assert.Equal(12, IntTag.ValueOf(1).SizeInBytes());
        Assert.Equal(16, LongTag.ValueOf(1L).SizeInBytes());
        Assert.Equal(12, FloatTag.ValueOf(1.0F).SizeInBytes());
        Assert.Equal(16, DoubleTag.ValueOf(1.0).SizeInBytes());
        Assert.Equal(36, StringTag.ValueOf("").SizeInBytes());
        Assert.Equal(40, StringTag.ValueOf("ab").SizeInBytes());
        Assert.Equal(24, new ByteArrayTag([]).SizeInBytes());
        Assert.Equal(26, new ByteArrayTag([1, 2]).SizeInBytes());
        Assert.Equal(32, new IntArrayTag([1, 2]).SizeInBytes());
        Assert.Equal(40, new LongArrayTag([1, 2]).SizeInBytes());
        Assert.Equal(36, new ListTag().SizeInBytes());
        Assert.Equal(48, new CompoundTag().SizeInBytes());

        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(IntTag.ValueOf(2));
        Assert.Equal(36 + 8 + 12 + 12, list.SizeInBytes());

        var compound = new CompoundTag();
        compound.PutInt("a", 1);
        // 48 + (28 + 2*1) + 36 + 12 = 126
        Assert.Equal(126, compound.SizeInBytes());
    }

    [Fact]
    public void Tag_visitor_dispatches_per_kind()
    {
        var visitor = new RecordingVisitor();
        EndTag.Instance.Accept(visitor);
        ByteTag.ValueOf((sbyte)1).Accept(visitor);
        StringTag.ValueOf("s").Accept(visitor);
        new ByteArrayTag([]).Accept(visitor);
        new IntArrayTag([]).Accept(visitor);
        new LongArrayTag([]).Accept(visitor);
        new ListTag().Accept(visitor);
        new CompoundTag().Accept(visitor);
        DoubleTag.ValueOf(1.0).Accept(visitor);

        Assert.Equal(
            ["End", "Byte", "String", "ByteArray", "IntArray", "LongArray", "List", "Compound", "Double"],
            visitor.Calls);
    }

    private sealed class RecordingVisitor : TagVisitor
    {
        public List<string> Calls { get; } = [];

        public void VisitString(StringTag tag) => Calls.Add("String");
        public void VisitByte(ByteTag tag) => Calls.Add("Byte");
        public void VisitShort(ShortTag tag) => Calls.Add("Short");
        public void VisitInt(IntTag tag) => Calls.Add("Int");
        public void VisitLong(LongTag tag) => Calls.Add("Long");
        public void VisitFloat(FloatTag tag) => Calls.Add("Float");
        public void VisitDouble(DoubleTag tag) => Calls.Add("Double");
        public void VisitByteArray(ByteArrayTag tag) => Calls.Add("ByteArray");
        public void VisitIntArray(IntArrayTag tag) => Calls.Add("IntArray");
        public void VisitLongArray(LongArrayTag tag) => Calls.Add("LongArray");
        public void VisitList(ListTag tag) => Calls.Add("List");
        public void VisitCompound(CompoundTag tag) => Calls.Add("Compound");
        public void VisitEnd(EndTag tag) => Calls.Add("End");
    }
}
