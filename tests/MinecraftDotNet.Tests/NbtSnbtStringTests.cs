using MinecraftDotNet.Nbt;
using Xunit;

namespace MinecraftDotNet.Tests;

public class NbtSnbtStringTests
{
    [Fact]
    public void Primitive_tags_print_snbt()
    {
        Assert.Equal("END", EndTag.Instance.ToString());
        Assert.Equal("-5b", ByteTag.ValueOf((sbyte)-5).ToString());
        Assert.Equal("300s", ShortTag.ValueOf((short)300).ToString());
        Assert.Equal("-42", IntTag.ValueOf(-42).ToString());
        Assert.Equal("1234567890123L", LongTag.ValueOf(1234567890123L).ToString());
        Assert.Equal("1.5f", FloatTag.ValueOf(1.5F).ToString());
        Assert.Equal("1.5d", DoubleTag.ValueOf(1.5).ToString());
        Assert.Equal("\"hello\"", StringTag.ValueOf("hello").ToString());
    }

    [Fact]
    public void Array_tags_print_snbt()
    {
        Assert.Equal("[B;1B,-2B]", new ByteArrayTag([1, unchecked((byte)-2)]).ToString());
        Assert.Equal("[B;]", new ByteArrayTag([]).ToString());
        Assert.Equal("[I;1,2,300]", new IntArrayTag([1, 2, 300]).ToString());
        Assert.Equal("[I;1,-300]", new IntArrayTag([1, -300]).ToString());
        Assert.Equal("[I;]", new IntArrayTag([]).ToString());
        Assert.Equal("[L;1L,300L]", new LongArrayTag([1L, 300L]).ToString());
        Assert.Equal("[L;]", new LongArrayTag([]).ToString());
    }

    [Fact]
    public void List_and_compound_print_snbt()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(StringTag.ValueOf("two"));
        Assert.Equal("[1,\"two\"]", list.ToString());
        Assert.Equal("[]", new ListTag().ToString());

        var compound = new CompoundTag();
        compound.PutInt("b", 2);
        compound.PutInt("a", 1);
        // StringTagVisitor sorts compound keys.
        Assert.Equal("{a:1,b:2}", compound.ToString());
        Assert.Equal("{}", new CompoundTag().ToString());

        var nested = new CompoundTag();
        nested.Put("list", list);
        Assert.Equal("{list:[1,\"two\"]}", nested.ToString());
    }

    [Fact]
    public void Compound_keys_escape_when_needed()
    {
        var compound = new CompoundTag();
        compound.PutInt("plain_key-1.x", 1);
        compound.PutInt("with space", 2);
        compound.PutInt("true", 3);
        compound.PutInt("FALSE", 4);
        compound.PutInt("123start", 5);
        compound.PutInt("quote\"key", 6);
        compound.PutInt("", 7);
        compound.PutInt("a/b", 8);

        string text = compound.ToString();
        Assert.Contains("plain_key-1.x:1", text);
        Assert.Contains("\"with space\":2", text);
        Assert.Contains("\"true\":3", text);
        Assert.Contains("\"FALSE\":4", text);
        Assert.Contains("\"123start\":5", text);
        Assert.Contains("'quote\"key':6", text);
        Assert.Contains("\"\":7", text);
        Assert.Contains("\"a/b\":8", text);
    }

    [Fact]
    public void StringTag_quoteAndEscape_matches_java()
    {
        Assert.Equal("\"\"", StringTag.QuoteAndEscape(""));
        Assert.Equal("\"plain\"", StringTag.QuoteAndEscape("plain"));
        Assert.Equal("'a\"b'", StringTag.QuoteAndEscape("a\"b"));
        Assert.Equal("\"a'b\"", StringTag.QuoteAndEscape("a'b"));
        Assert.Equal("\"a'b\\\"c\"", StringTag.QuoteAndEscape("a'b\"c"));
        Assert.Equal("\"back\\\\slash\"", StringTag.QuoteAndEscape("back\\slash"));
        Assert.Equal("\"line\\nbreak\"", StringTag.QuoteAndEscape("line\nbreak"));
        Assert.Equal("\"tab\\there\"", StringTag.QuoteAndEscape("tab\there"));
        Assert.Equal("\"cr\\rhere\"", StringTag.QuoteAndEscape("cr\rhere"));
        Assert.Equal("\"\\b\\f\"", StringTag.QuoteAndEscape("\b\f"));
    }

    [Fact]
    public void StringTag_escapeWithoutQuotes_matches_java()
    {
        Assert.Equal("a\\\"b", StringTag.EscapeWithoutQuotes("a\"b"));
        Assert.Equal("a\\'b", StringTag.EscapeWithoutQuotes("a'b"));
        Assert.Equal("back\\\\slash", StringTag.EscapeWithoutQuotes("back\\slash"));
        Assert.Equal("line\\nbreak", StringTag.EscapeWithoutQuotes("line\nbreak"));
        Assert.Equal("plain", StringTag.EscapeWithoutQuotes("plain"));
    }

    [Fact]
    public void Control_characters_use_java_snbt_escapes()
    {
        const string input = "\u0000\u0006\b\t\n\u000B\f\r\u001F\u007F";
        Assert.Equal("\"\\x00\\x06\\b\\t\\n\\x0B\\f\\r\\x1F\u007F\"", StringTag.QuoteAndEscape(input));
        Assert.Equal("\\x00\\x06\\b\\t\\n\\x0B\\f\\r\\x1F\u007F", StringTag.EscapeWithoutQuotes(input));
    }

    [Fact]
    public void StringTag_empty_is_shared_and_null_throws()
    {
        Assert.Same(StringTag.ValueOf(""), StringTag.ValueOf(""));
        Assert.Throws<ArgumentNullException>(() => StringTag.ValueOf(null!));
        Assert.Throws<ArgumentNullException>(() => StringTag.QuoteAndEscape(null!));
    }
}
