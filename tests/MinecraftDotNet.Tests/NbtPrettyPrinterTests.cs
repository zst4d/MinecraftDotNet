using MinecraftDotNet.Nbt;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected output comes from the Java 26.3 <c>SnbtPrinterTagVisitor</c>.
/// </summary>
public class NbtPrettyPrinterTests
{
    private static string Pretty(Tag tag) => new SnbtPrinterTagVisitor().Visit(tag);

    [Fact]
    public void Primitives_match_java_text()
    {
        Assert.Equal("\"hello\"", Pretty(StringTag.ValueOf("hello")));
        Assert.Equal("1b", Pretty(ByteTag.ValueOf(1)));
        Assert.Equal("-2s", Pretty(ShortTag.ValueOf(-2)));
        Assert.Equal("3", Pretty(IntTag.ValueOf(3)));
        Assert.Equal("4L", Pretty(LongTag.ValueOf(4L)));
        Assert.Equal("1.0f", Pretty(FloatTag.ValueOf(1.0F)));
        Assert.Equal("1.5f", Pretty(FloatTag.ValueOf(1.5F)));
        Assert.Equal("1.0d", Pretty(DoubleTag.ValueOf(1.0)));
        Assert.Equal("1.0E7f", Pretty(FloatTag.ValueOf(1.0E7F)));
        Assert.Equal("NaNd", Pretty(DoubleTag.ValueOf(double.NaN)));
        Assert.Equal(string.Empty, Pretty(EndTag.Instance));
    }

    [Fact]
    public void Compact_printer_uses_java_float_and_double_text()
    {
        // Java Float.toString(1.0F) is "1.0", so the suffix gives "1.0f".
        Assert.Equal("1.0f", FloatTag.ValueOf(1.0F).ToString());
        Assert.Equal("1.0d", DoubleTag.ValueOf(1.0).ToString());
        Assert.Equal("1.0E7f", FloatTag.ValueOf(1.0E7F).ToString());
        Assert.Equal("1.0E7d", DoubleTag.ValueOf(1.0E7).ToString());
    }

    [Fact]
    public void Arrays_space_elements_and_keep_prefixes()
    {
        Assert.Equal("[B; 1B, -2B]", Pretty(new ByteArrayTag([1, 0xFE])));
        Assert.Equal("[B;]", Pretty(new ByteArrayTag([])));
        Assert.Equal("[I; 1, -2]", Pretty(new IntArrayTag([1, -2])));
        Assert.Equal("[I;]", Pretty(new IntArrayTag([])));
        Assert.Equal("[L; 1L, -2L]", Pretty(new LongArrayTag([1L, -2L])));
        Assert.Equal("[L;]", Pretty(new LongArrayTag([])));
    }

    [Fact]
    public void Empty_list_and_compound_match_java()
    {
        Assert.Equal("[]", Pretty(new ListTag()));
        Assert.Equal("{}", Pretty(new CompoundTag()));
    }

    [Fact]
    public void Compound_keys_sort_and_indent_by_four_spaces()
    {
        var compound = new CompoundTag();
        compound.PutInt("b", 2);
        var nested = new CompoundTag();
        nested.PutInt("c", 1);
        compound.Put("a", nested);

        Assert.Equal(
            "{\n" +
            "    a: {\n" +
            "        c: 1\n" +
            "    },\n" +
            "    b: 2\n" +
            "}",
            Pretty(compound));
    }

    [Fact]
    public void List_elements_indent_by_depth()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(IntTag.ValueOf(2));
        var compound = new CompoundTag();
        compound.Put("values", list);

        Assert.Equal(
            "{\n" +
            "    values: [\n" +
            "        1,\n" +
            "        2\n" +
            "    ]\n" +
            "}",
            Pretty(compound));
    }

    [Fact]
    public void Nested_lists_increase_indentation()
    {
        var inner = new ListTag();
        inner.Add(IntTag.ValueOf(1));
        inner.Add(IntTag.ValueOf(2));
        var outer = new ListTag();
        outer.Add(inner);

        Assert.Equal(
            "[\n" +
            "    [\n" +
            "        1,\n" +
            "        2\n" +
            "    ]\n" +
            "]",
            Pretty(outer));
    }

    [Fact]
    public void Structure_paths_use_fixed_key_order_and_skip_indentation()
    {
        var root = new CompoundTag();
        root.PutString("zzz", "last");
        root.PutString("author", "me");
        root.PutInt("DataVersion", 5023);
        root.PutString("aaa", "after");
        var size = new ListTag();
        size.Add(IntTag.ValueOf(3));
        size.Add(IntTag.ValueOf(4));
        root.Put("size", size);

        Assert.Equal(
            "{\n" +
            "    DataVersion: 5023,\n" +
            "    author: \"me\",\n" +
            "    size: [3, 4],\n" +
            "    aaa: \"after\",\n" +
            "    zzz: \"last\"\n" +
            "}",
            Pretty(root));
    }

    [Fact]
    public void Data_path_orders_compounds_and_keeps_them_inline()
    {
        var root = new CompoundTag();
        var data = new ListTag();
        var element = new CompoundTag();
        element.PutString("extra", "value");
        element.PutInt("state", 2);
        element.PutString("pos", "pos text");
        element.Put("nbt", new CompoundTag());
        data.Add(element);
        root.Put("data", data);

        Assert.Equal(
            "{\n" +
            "    data: [\n" +
            "        {pos: \"pos text\", state: 2, nbt: {}, extra: \"value\"}\n" +
            "    ]\n" +
            "}",
            Pretty(root));
    }

    [Fact]
    public void Keys_are_quoted_when_not_simple()
    {
        var compound = new CompoundTag();
        compound.PutInt("simple.key+1", 1);
        compound.PutInt("needs space", 2);
        compound.PutInt("true", 3);

        Assert.Equal(
            "{\n" +
            "    \"needs space\": 2,\n" +
            "    simple.key+1: 1,\n" +
            "    true: 3\n" +
            "}",
            Pretty(compound));
    }

    [Fact]
    public void Custom_indentation_and_path_accessors_match_java()
    {
        var compound = new CompoundTag();
        compound.PutInt("a", 1);
        var visitor = new SnbtPrinterTagVisitor("  ", 0, new List<string>());
        Assert.Equal("{\n  a: 1\n}", visitor.Visit(compound));
        Assert.Equal("{}", new SnbtPrinterTagVisitor().Visit(new CompoundTag()));
        Assert.Equal("a.b", new SnbtPrinterTagVisitor("  ", 0, new List<string> { "a", "b" }).PathString());
    }

    [Fact]
    public void Visitor_accepts_via_tag_accept()
    {
        var tag = new CompoundTag();
        tag.PutString("k", "v");
        var visitor = new SnbtPrinterTagVisitor();
        tag.Accept(visitor);
        Assert.Equal("{\n    k: \"v\"\n}", new SnbtPrinterTagVisitor().Visit(tag));
    }
}
