using MinecraftDotNet.Nbt;
using Xunit;

namespace MinecraftDotNet.Tests;

public class NbtSnbtParserTests
{
    [Fact]
    public void Parses_integer_literals_and_suffixes()
    {
        Assert.Equal(IntTag.ValueOf(0), TagParser.ParseFully("0"));
        Assert.Equal(IntTag.ValueOf(42), TagParser.ParseFully("+42"));
        Assert.Equal(IntTag.ValueOf(-42), TagParser.ParseFully("-42"));
        Assert.Equal(IntTag.ValueOf(1000), TagParser.ParseFully("1_000"));
        Assert.Equal(IntTag.ValueOf(12), TagParser.ParseFully("1__2"));

        Assert.Equal(IntTag.ValueOf(16), TagParser.ParseFully("0x10"));
        Assert.Equal(IntTag.ValueOf(16), TagParser.ParseFully("0X10"));
        Assert.Equal(IntTag.ValueOf(-559038737), TagParser.ParseFully("0xdead_beef"));
        Assert.Equal(IntTag.ValueOf(5), TagParser.ParseFully("0b101"));
        Assert.Equal(IntTag.ValueOf(5), TagParser.ParseFully("0B101"));

        Assert.Equal(ByteTag.ValueOf((sbyte)1), TagParser.ParseFully("1b"));
        Assert.Equal(ByteTag.ValueOf((sbyte)1), TagParser.ParseFully("1B"));
        Assert.Equal(ByteTag.ValueOf((sbyte)0), TagParser.ParseFully("0b"));
        Assert.Equal(ByteTag.ValueOf((sbyte)0), TagParser.ParseFully("0B"));
        Assert.Equal(ByteTag.ValueOf((sbyte)0), TagParser.ParseFully("0 b"));
        Assert.Equal(ShortTag.ValueOf((short)1), TagParser.ParseFully("1s"));
        Assert.Equal(IntTag.ValueOf(1), TagParser.ParseFully("1i"));
        Assert.Equal(LongTag.ValueOf(1L), TagParser.ParseFully("1l"));
        Assert.Equal(LongTag.ValueOf(1L), TagParser.ParseFully("1L"));

        Assert.Equal(ByteTag.ValueOf((sbyte)1), TagParser.ParseFully("1ub"));
        Assert.Equal(ShortTag.ValueOf((short)1), TagParser.ParseFully("1us"));
        Assert.Equal(IntTag.ValueOf(1), TagParser.ParseFully("1ui"));
        Assert.Equal(LongTag.ValueOf(1L), TagParser.ParseFully("1ul"));
        Assert.Equal(ByteTag.ValueOf((sbyte)1), TagParser.ParseFully("1sb"));
        Assert.Equal(ShortTag.ValueOf((short)1), TagParser.ParseFully("1ss"));
        Assert.Equal(IntTag.ValueOf(1), TagParser.ParseFully("1si"));
        Assert.Equal(LongTag.ValueOf(1L), TagParser.ParseFully("1sl"));

        Assert.Equal(ByteTag.ValueOf((sbyte)-128), TagParser.ParseFully("-128b"));
        Assert.Equal(ByteTag.ValueOf((sbyte)127), TagParser.ParseFully("127b"));
        Assert.Equal(ByteTag.ValueOf((sbyte)-1), TagParser.ParseFully("255ub"));
        Assert.Equal(ShortTag.ValueOf((short)-1), TagParser.ParseFully("0xFFFFs"));
        Assert.Equal(IntTag.ValueOf(-1), TagParser.ParseFully("0xFFFFFFFFi"));
        Assert.Equal(LongTag.ValueOf(4294967295L), TagParser.ParseFully("0xFFFFFFFFl"));
        Assert.Equal(LongTag.ValueOf(-1L), TagParser.ParseFully("18446744073709551615ul"));
        Assert.Equal(IntTag.ValueOf(4091), TagParser.ParseFully("0xFFb"));
        Assert.Equal(IntTag.ValueOf(-1), TagParser.ParseFully("-0x1si"));
        Assert.Equal(ByteTag.ValueOf((sbyte)-1), TagParser.ParseFully("-0x1sb"));
        Assert.Equal(LongTag.ValueOf(-1L), TagParser.ParseFully("-0b1sl"));

        Assert.Equal(IntTag.ValueOf(16), TagParser.ParseFully("0 x 10"));
        Assert.Equal(IntTag.ValueOf(5), TagParser.ParseFully("0 b 101"));
        Assert.Equal(IntTag.ValueOf(-1), TagParser.ParseFully("- 1"));
        Assert.Equal(ByteTag.ValueOf((sbyte)1), TagParser.ParseFully("1 b"));
        Assert.Equal(ByteTag.ValueOf((sbyte)1), TagParser.ParseFully("1 u b"));
    }

    [Fact]
    public void Parses_float_and_double_literals()
    {
        Assert.Equal(DoubleTag.ValueOf(1.5), TagParser.ParseFully("1.5"));
        Assert.Equal(DoubleTag.ValueOf(1.5), TagParser.ParseFully("1.5d"));
        Assert.Equal(DoubleTag.ValueOf(1.5), TagParser.ParseFully("1.5D"));
        Assert.Equal(FloatTag.ValueOf(1.5F), TagParser.ParseFully("1.5f"));
        Assert.Equal(FloatTag.ValueOf(1.5F), TagParser.ParseFully("1.5F"));
        Assert.Equal(FloatTag.ValueOf(1.0F), TagParser.ParseFully("1F"));
        Assert.Equal(DoubleTag.ValueOf(0.5), TagParser.ParseFully(".5"));
        Assert.Equal(DoubleTag.ValueOf(1.0), TagParser.ParseFully("1."));
        Assert.Equal(DoubleTag.ValueOf(1000.0), TagParser.ParseFully("1e3"));
        Assert.Equal(FloatTag.ValueOf(1000.0F), TagParser.ParseFully("1e3f"));
        Assert.Equal(DoubleTag.ValueOf(0.0), TagParser.ParseFully("0e0"));
        Assert.Equal(FloatTag.ValueOf(0.0F), TagParser.ParseFully("0f"));

        Assert.Equal(DoubleTag.ValueOf(1.5), TagParser.ParseFully("1 . 5"));
        Assert.Equal(FloatTag.ValueOf(1.5F), TagParser.ParseFully("1 . 5 f"));
        Assert.Equal(DoubleTag.ValueOf(1000.0), TagParser.ParseFully("1 e 3"));
        Assert.Equal(FloatTag.ValueOf(1.0F), TagParser.ParseFully("1 f"));
    }

    [Fact]
    public void Rejects_invalid_and_non_finite_numbers()
    {
        AssertParseError("00", "Expected literal .", 2);
        AssertParseError("0 1", "Decimal numbers can't start with 0", 3);
        AssertParseError("0x", "Expected a hexadecimal number", 2);
        AssertParseError("1_", "Expected literal (", 2);
        AssertParseError("1__", "Expected literal (", 3);
        AssertParseError("0x_dead", "Expected literal (", 7);
        AssertParseError("0xdead_", "Expected literal (", 7);
        AssertParseError("128b", "Failed to parse number: Value out of range. Value:\"128\" Radix:10", 4);
        AssertParseError("-129b", "Failed to parse number: Value out of range. Value:\"-129\" Radix:10", 5);
        AssertParseError("256ub", "Failed to parse number: out of range: 256", 5);
        AssertParseError("18446744073709551616ul", "Failed to parse number: String value 18446744073709551616 exceeds range of unsigned long.", 22);
        AssertParseError("0b11111111sb", "Failed to parse number: Value out of range. Value:\"11111111\" Radix:2", 12);
        AssertParseError("0x100ub", "Failed to parse number: out of range: 256", 7);
        AssertParseError("0x10000us", "Failed to parse number: out of range: 65536", 9);
        AssertParseError("0xFFFFFFFFFui", "Failed to parse number: String value FFFFFFFFF exceeds range of unsigned int.", 13);
        AssertParseError("32768s", "Expected literal b|B", 6);
        AssertParseError("2147483648", "Expected literal .", 10);
        AssertParseError("-1ub", "Expected a non-negative number", 4);
        AssertParseError("-0x1ub", "Expected a non-negative number", 6);
        AssertParseError("-0x1", "Expected literal u|U", 4);
        AssertParseError("-0x1i", "Expected a non-negative number", 5);
        AssertParseError("-0x1s", "Expected literal b|B", 5);
        AssertParseError(".1e999f", "Non-finite numbers are not allowed", 7);
        AssertParseError("1e999", "Unexpected trailing data", 1);
        AssertParseError("1.0e999", "Unexpected trailing data", 1);
        AssertParseError("0b2", "Unexpected trailing data", 2);
        AssertParseError("0b_1", "Unexpected trailing data", 2);
        AssertParseError("1u", "Unexpected trailing data", 1);
    }

    [Fact]
    public void Parses_strings_and_escapes()
    {
        Assert.Equal(StringTag.ValueOf(""), TagParser.ParseFully("\"\""));
        Assert.Equal(StringTag.ValueOf(""), TagParser.ParseFully("''"));
        Assert.Equal(StringTag.ValueOf("hello"), TagParser.ParseFully("\"hello\""));
        Assert.Equal(StringTag.ValueOf("a'b"), TagParser.ParseFully("\"a'b\""));
        Assert.Equal(StringTag.ValueOf("a\"b"), TagParser.ParseFully("'a\"b'"));
        Assert.Equal(StringTag.ValueOf("a \"quoted\" value"), TagParser.ParseFully("\"a \\\"quoted\\\" value\""));
        Assert.Equal(StringTag.ValueOf("plain"), TagParser.ParseFully("\"plain\""));
        Assert.Equal(StringTag.ValueOf("line\nbreak"), TagParser.ParseFully("\"line\\nbreak\""));
        Assert.Equal(StringTag.ValueOf("line\nbreak"), TagParser.ParseFully("\"line\nbreak\""));
        Assert.Equal(StringTag.ValueOf("tab\there"), TagParser.ParseFully("\"tab\\there\""));
        Assert.Equal(StringTag.ValueOf("cr\rhere"), TagParser.ParseFully("\"cr\\rhere\""));
        Assert.Equal(StringTag.ValueOf("\b\f"), TagParser.ParseFully("\"\\b\\f\""));
        Assert.Equal(StringTag.ValueOf("a b"), TagParser.ParseFully("\"a\\sb\""));
        Assert.Equal(StringTag.ValueOf("\n"), TagParser.ParseFully("\"\\ n\""));
        Assert.Equal(StringTag.ValueOf("\n"), TagParser.ParseFully("\"\\  n\""));
        Assert.Equal(StringTag.ValueOf("A"), TagParser.ParseFully("\"\\ x41\""));
        Assert.Equal(StringTag.ValueOf("A"), TagParser.ParseFully("\"\\\tu0041\""));
        Assert.Equal(StringTag.ValueOf(" "), TagParser.ParseFully("\"\\ N{SPACE}\""));
        Assert.Equal(StringTag.ValueOf(" "), TagParser.ParseFully("\"\\N{SPACE\t}\""));
        Assert.Equal(StringTag.ValueOf("back\\slash"), TagParser.ParseFully("\"back\\\\slash\""));
        Assert.Equal(StringTag.ValueOf("a\tb"), TagParser.ParseFully("\"a\\x09b\""));
        Assert.Equal(StringTag.ValueOf("A"), TagParser.ParseFully("\"\\x41\""));
        Assert.Equal(StringTag.ValueOf("A"), TagParser.ParseFully("\"\\u0041\""));
        Assert.Equal(StringTag.ValueOf("\0"), TagParser.ParseFully("\"\\x00\""));
        Assert.Equal(StringTag.ValueOf("\0"), TagParser.ParseFully("\"\\u0000\""));
        Assert.Equal(StringTag.ValueOf("😀"), TagParser.ParseFully("\"\\U0001F600\""));
        Assert.Equal(StringTag.ValueOf("😀"), TagParser.ParseFully("\"\\U0001f600\""));
        Assert.Equal(StringTag.ValueOf("\uD800"), TagParser.ParseFully("\"\\uD800\""));
        Assert.Equal(StringTag.ValueOf("A"), TagParser.ParseFully("\"\\N{LATIN CAPITAL LETTER A}\""));
        Assert.Equal(StringTag.ValueOf("A"), TagParser.ParseFully("\"\\N{latin capital letter a}\""));
        Assert.Equal(StringTag.ValueOf("A"), TagParser.ParseFully("\"\\N{ LATIN CAPITAL LETTER A }\""));
        Assert.Equal(StringTag.ValueOf(" "), TagParser.ParseFully("\"\\N{SPACE}\""));
        Assert.Equal(StringTag.ValueOf("☃"), TagParser.ParseFully("\"\\N{SNOWMAN}\""));
        Assert.Equal(StringTag.ValueOf("\0"), TagParser.ParseFully("\"\\N{NULL}\""));
        Assert.Equal(StringTag.ValueOf("\b"), TagParser.ParseFully("\"\\N{BACKSPACE}\""));
        Assert.Equal(StringTag.ValueOf("一"), TagParser.ParseFully("\"\\N{CJK UNIFIED IDEOGRAPHS 4E00}\""));
        Assert.Equal(StringTag.ValueOf("가"), TagParser.ParseFully("\"\\N{HANGUL SYLLABLES AC00}\""));
    }

    [Fact]
    public void Rejects_invalid_strings()
    {
        AssertParseError("\"a\\q\"", "Expected literal b", 3);
        AssertParseError("'a\\q'", "Expected literal b", 3);
        AssertParseError("\"\\N{\tSPACE}\"", "Invalid Unicode character name", 4);
        AssertParseError("\"\\N{\nSPACE}\"", "Invalid Unicode character name", 4);
        AssertParseError("\"a\\x\"", "Expected a character literal of length 2", 4);
        AssertParseError("\"a\\x4\"", "Expected a character literal of length 2", 4);
        AssertParseError("\"a\\xZZ\"", "Expected a character literal of length 2", 4);
        AssertParseError("\"a\\u12\"", "Expected a character literal of length 4", 4);
        AssertParseError("\"a\\u123g\"", "Expected a character literal of length 4", 4);
        AssertParseError("\"a\\U00110000\"", "Invalid Unicode character value: U+00110000", 12);
        AssertParseError("\"\\N{NOPE}\"", "Invalid Unicode character name", 9);
        AssertParseError("\"\\N{}\"", "Invalid Unicode character name", 4);
        AssertParseError("\"\\N{ }\"", "Invalid Unicode character name", 6);
        AssertParseError("\"unterminated", "Invalid string contents", 13);
        AssertParseError("'unterminated", "Invalid string contents", 13);
    }

    [Fact]
    public void Parses_arrays()
    {
        var bytes = (ByteArrayTag)TagParser.ParseFully("[B;1B,-2B]");
        Assert.Equal([1, unchecked((byte)-2)], bytes.GetAsByteArray());
        Assert.Empty(((ByteArrayTag)TagParser.ParseFully("[B;]")).GetAsByteArray());
        Assert.Equal([1, unchecked((byte)-1)], ((ByteArrayTag)TagParser.ParseFully("[B;1,0xFF]")).GetAsByteArray());
        Assert.Equal([0, 11, 27], ((ByteArrayTag)TagParser.ParseFully("[B;0,0xB,0x1b]")).GetAsByteArray().Select(static b => checked((int)b)).ToArray());

        Assert.Equal([1, 2, 3], ((IntArrayTag)TagParser.ParseFully("[I;1B,2S,3]")).GetAsIntArray());
        Assert.Empty(((IntArrayTag)TagParser.ParseFully("[I;]")).GetAsIntArray());
        Assert.Equal([4091], ((IntArrayTag)TagParser.ParseFully("[I;0xFFb]")).GetAsIntArray());
        Assert.Equal([-1], ((IntArrayTag)TagParser.ParseFully("[I;0xFFFFFFFF]")).GetAsIntArray());
        Assert.Equal([-1], ((IntArrayTag)TagParser.ParseFully("[I;255ub]")).GetAsIntArray());
        Assert.Equal([1, 2, 3], ((IntArrayTag)TagParser.ParseFully("[I;1B,2S,3]")).GetAsIntArray());

        Assert.Equal([1L, -1L], ((LongArrayTag)TagParser.ParseFully("[L;1B,255ub]")).GetAsLongArray());
        Assert.Empty(((LongArrayTag)TagParser.ParseFully("[L;]")).GetAsLongArray());
        Assert.Equal([4091L], ((LongArrayTag)TagParser.ParseFully("[L;0xFFb]")).GetAsLongArray());
        Assert.Equal([1L], ((LongArrayTag)TagParser.ParseFully("[L;1I]")).GetAsLongArray());

        var spaced = (ByteArrayTag)TagParser.ParseFully("[ B ; 1 b , - 2 ]");
        Assert.Equal([1, unchecked((byte)-2)], spaced.GetAsByteArray());
    }

    [Fact]
    public void Rejects_invalid_array_elements()
    {
        AssertParseError("[B;1s]", "Invalid array element type", 6);
        AssertParseError("[I;1L]", "Invalid array element type", 6);
        AssertParseError("[B;0xFFb]", "Failed to parse number: out of range: 4091", 9);
        AssertParseError("[B;-1ub]", "Expected a non-negative number", 8);
        AssertParseError("[I;4294967295]", "Failed to parse number: For input string: \"4294967295\"", 14);
        AssertParseError("[I;2147483648]", "Failed to parse number: For input string: \"2147483648\"", 14);
        AssertParseError("[B;1.0]", "Expected literal u|U", 4);
        AssertParseError("[B", "Expected literal ;", 2);
        AssertParseError("[B 1]", "Expected literal ;", 3);
        AssertParseError("[B;", "Expected literal +", 3);
        AssertParseError("[B;1", "Expected literal u|U", 4);
        AssertParseError("[B;1,", "Expected literal +", 5);
        AssertParseError("[i;]", "Expected literal (", 2);
    }

    [Fact]
    public void Parses_lists_and_compounds()
    {
        Assert.Equal(new ListTag(), TagParser.ParseFully("[]"));
        var mixed = (ListTag)TagParser.ParseFully("[1,\"two\",{a:3},true]");
        Assert.Equal(4, mixed.Size());
        Assert.Equal(IntTag.ValueOf(1), mixed.Get(0));
        Assert.Equal(StringTag.ValueOf("two"), mixed.Get(1));
        Assert.Equal(ByteTag.ValueOf(true), mixed.Get(3));

        var listTrailing = (ListTag)TagParser.ParseFully("[1,2,]");
        Assert.Equal(2, listTrailing.Size());

        Assert.Equal(new CompoundTag(), TagParser.ParseFully("{}"));
        var compound = (CompoundTag)TagParser.ParseFully("{ a : 1 , b : [2, 3] , \"a b\" : \"c\" }");
        Assert.Equal(3, compound.Size());
        Assert.Equal(1, compound.GetInt("a"));
        Assert.Equal(3, compound.GetList("b")!.GetInt(1));
        Assert.Equal("c", compound.GetString("a b"));

        var duplicate = (CompoundTag)TagParser.ParseFully("{a:1,a:2}");
        Assert.Equal(1, duplicate.Size());
        Assert.Equal(2, duplicate.GetInt("a"));

        var trailing = (CompoundTag)TagParser.ParseFully("{a:1,}");
        Assert.Equal(1, trailing.Size());

        var nested = (CompoundTag)TagParser.ParseFully("{a:1,b:{c:[1,2,3]}}");
        Assert.Equal(3, nested.GetCompound("b")!.GetList("c")!.Size());

        var keyed = (CompoundTag)TagParser.ParseFully("{true:1,FALSE:2,123start:3,'quote\"key':4}");
        Assert.Equal(4, keyed.Size());
        Assert.Equal(4, keyed.GetInt("quote\"key"));

        Assert.Equal(StringTag.ValueOf("B"), ((ListTag)TagParser.ParseFully("[ B ]")).Get(0));
    }

    [Fact]
    public void Rejects_malformed_lists_and_compounds()
    {
        // Java reports the first error at the furthest position, which is the failed float dot check on the value.
        AssertParseError("{\"\":1}", "Expected literal .", 5);
        AssertParseError("{:1}", "Expected literal \"", 1);
        AssertParseError("{a:}", "Expected a valid unquoted string", 3);
        AssertParseError("{a}", "Expected literal :", 2);
        AssertParseError("{a:1 b:2}", "Expected literal ,", 6);
        AssertParseError("[1,,]", "Expected a valid unquoted string", 3);
        AssertParseError("[1 2]", "Expected literal .", 3);
        AssertParseError("{", "Expected literal \"", 1);
        AssertParseError("{ ", "Expected literal \"", 2);
        AssertParseError("[", "Expected literal B", 1);
        AssertParseError("[ ", "Expected literal B", 2);
        AssertParseError("[_xx,0_}", "Expected literal x|X", 6);
    }

    [Fact]
    public void Parses_unquoted_strings_booleans_and_builtins()
    {
        Assert.Equal(StringTag.ValueOf("hello"), TagParser.ParseFully("hello"));
        Assert.Equal(StringTag.ValueOf("null"), TagParser.ParseFully("null"));
        Assert.Equal(StringTag.ValueOf("NaN"), TagParser.ParseFully("NaN"));
        Assert.Equal(StringTag.ValueOf("Infinity"), TagParser.ParseFully("Infinity"));
        Assert.Equal(ByteTag.ValueOf(true), TagParser.ParseFully("true"));
        Assert.Equal(ByteTag.ValueOf(true), TagParser.ParseFully("TRUE"));
        Assert.Equal(ByteTag.ValueOf(false), TagParser.ParseFully("False"));
        Assert.Equal(ByteTag.ValueOf(false), TagParser.ParseFully("false"));

        Assert.Equal(ByteTag.ValueOf(true), TagParser.ParseFully("bool(true)"));
        Assert.Equal(ByteTag.ValueOf(false), TagParser.ParseFully("bool(false)"));
        Assert.Equal(ByteTag.ValueOf(true), TagParser.ParseFully("bool(1.5)"));
        Assert.Equal(ByteTag.ValueOf(true), TagParser.ParseFully("bool(1L)"));
        Assert.Equal(ByteTag.ValueOf(false), TagParser.ParseFully("bool(-0.0)"));
        Assert.Equal(ByteTag.ValueOf(false), TagParser.ParseFully("bool(0.0f)"));
        Assert.Equal(ByteTag.ValueOf(true), TagParser.ParseFully("bool(1,)"));

        Assert.Equal(
            [0, 0, 0, 0],
            ((IntArrayTag)TagParser.ParseFully("uuid(\"00000000-0000-0000-0000-000000000000\")")).GetAsIntArray());
        Assert.Equal(
            [1, 131075, 262144, 5],
            ((IntArrayTag)TagParser.ParseFully("uuid(\"1-2-3-4-5\")")).GetAsIntArray());

        AssertParseError("bool(\"true\")", "Expected a number or a boolean", 12);
        AssertParseError("uuid(1)", "Expected a string representing a valid UUID", 7);
        AssertParseError("uuid(\"bad\")", "Expected a string representing a valid UUID", 11);
        AssertParseError("bool()", "No such operation: bool/0", 6);
        AssertParseError("bool(1,2)", "No such operation: bool/2", 9);
        AssertParseError("BOOL(1)", "No such operation: BOOL/1", 7);
        AssertParseError("foo()", "No such operation: foo/0", 5);
        AssertParseError("foo(1)", "No such operation: foo/1", 6);
        AssertParseError("true()", "No such operation: true/0", 6);
        AssertParseError("foo(", "Expected a valid unquoted string", 4);
        AssertParseError("bool(", "Expected a valid unquoted string", 5);
        AssertParseError("true(", "Expected a valid unquoted string", 5);
        AssertParseError("foo(1", "Expected literal .", 5);
        AssertParseError("foo(1,", "Expected a valid unquoted string", 6);
        AssertParseError("bool(1", "Unexpected trailing data", 4);
        AssertParseError("bool(1 2)", "Unexpected trailing data", 4);
    }

    [Fact]
    public void ParseFully_handles_whitespace_and_trailing_data()
    {
        Assert.Equal(ByteTag.ValueOf(true), TagParser.ParseFully(" \t\r\n true \n "));
        Assert.Equal(IntTag.ValueOf(1), TagParser.ParseFully("  1  "));
        AssertParseError("", "Expected a valid unquoted string", 0);
        AssertParseError(" ", "Expected a valid unquoted string", 1);
        AssertParseError("bad!", "Unexpected trailing data", 3);
        AssertParseError("hello world", "Unexpected trailing data", 6);
        AssertParseError("1 2", "Unexpected trailing data", 2);
    }

    [Fact]
    public void ParseCompoundFully_requires_a_compound()
    {
        var compound = TagParser.ParseCompoundFully(" {a:1} ");
        Assert.Equal(1, compound.GetInt("a"));
        AssertParseCompoundError("1", "Expected compound tag", 1);
        AssertParseCompoundError("1.5", "Expected compound tag", 3);
        AssertParseCompoundError("\"x\"", "Expected compound tag", 3);
        AssertParseCompoundError(" ", "Expected a valid unquoted string", 1);
        AssertParseCompoundError("{} trailing", "Unexpected trailing data", 3);
    }

    [Fact]
    public void Parser_rejects_null_and_preserves_snbt_round_trips()
    {
        Assert.Throws<ArgumentNullException>(() => TagParser.ParseFully(null!));
        Assert.Throws<ArgumentNullException>(() => TagParser.ParseCompoundFully(null!));

        var compound = new CompoundTag();
        compound.PutInt("i", -42);
        compound.PutByte("b", 7);
        compound.PutLong("l", 1234567890123L);
        compound.PutFloat("f", 1.5F);
        compound.PutDouble("d", -2.25);
        compound.PutString("s", "line\nquote\"slash\\snowman☃");
        compound.PutByteArray("ba", [1, unchecked((byte)-2)]);
        compound.PutIntArray("ia", [1, 2, 3]);
        compound.PutLongArray("la", [4L, 5L]);
        compound.PutBoolean("flag", true);
        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(StringTag.ValueOf("two"));
        compound.Put("list", list);

        string text = compound.ToString();
        CompoundTag reparsed = TagParser.ParseCompoundFully(text);
        Assert.Equal(compound, reparsed);
    }

    private static void AssertParseError(string input, string reason, int position)
    {
        SnbtParseException error = Assert.Throws<SnbtParseException>(() => TagParser.ParseFully(input));
        Assert.Equal(reason, error.Reason);
        Assert.Equal(position, error.Position);
        Assert.Equal(FormattableString.Invariant($"{reason} at position {position}"), error.Message);
    }

    private static void AssertParseCompoundError(string input, string reason, int position)
    {
        SnbtParseException error = Assert.Throws<SnbtParseException>(() => TagParser.ParseCompoundFully(input));
        Assert.Equal(reason, error.Reason);
        Assert.Equal(position, error.Position);
    }
}
