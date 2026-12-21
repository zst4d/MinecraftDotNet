using MinecraftDotNet.Util;
using Xunit;

namespace MinecraftDotNet.Tests;

public class StringUtilTests
{
    [Fact]
    public void StripColor_matches_java_ascii_case_insensitive_pattern()
    {
        Assert.Equal("Hello World!", StringUtil.StripColor("\u00A7aHello \u00A7LWorld\u00A7r!"));
        Assert.Equal("", StringUtil.StripColor("\u00A70\u00A7f\u00A7k\u00A7o\u00A7R"));
        Assert.Equal("x\u00A7zy", StringUtil.StripColor("x\u00A7zy"));
        Assert.Equal("x\u00A7", StringUtil.StripColor("x\u00A7"));
        // Java (?i) without UNICODE_CASE does not match non-ASCII lookalikes.
        Assert.Equal("\u00A7\u212A", StringUtil.StripColor("\u00A7\u212A"));
        Assert.Equal("abc", StringUtil.StripColor("abc"));
    }

    [Fact]
    public void LineCount_and_EndsWithNewLine_match_java_regex_vertical_whitespace()
    {
        Assert.Equal(0, StringUtil.LineCount(""));
        Assert.Equal(1, StringUtil.LineCount("abc"));
        Assert.Equal(2, StringUtil.LineCount("a\nb"));
        Assert.Equal(2, StringUtil.LineCount("a\r\nb"));
        Assert.Equal(2, StringUtil.LineCount("a\rb"));
        Assert.Equal(2, StringUtil.LineCount("a\u000Bb"));
        Assert.Equal(2, StringUtil.LineCount("a\fb"));
        Assert.Equal(2, StringUtil.LineCount("a\u0085b"));
        Assert.Equal(2, StringUtil.LineCount("a\u2028b"));
        Assert.Equal(2, StringUtil.LineCount("a\u2029b"));
        Assert.Equal(3, StringUtil.LineCount("a\r\r\nb"));
        Assert.Equal(3, StringUtil.LineCount("a\n\n"));

        Assert.True(StringUtil.EndsWithNewLine("\n"));
        Assert.True(StringUtil.EndsWithNewLine("\r\n"));
        Assert.True(StringUtil.EndsWithNewLine("\r"));
        Assert.True(StringUtil.EndsWithNewLine("\u000B"));
        Assert.True(StringUtil.EndsWithNewLine("\f"));
        Assert.True(StringUtil.EndsWithNewLine("\u0085"));
        Assert.True(StringUtil.EndsWithNewLine("\u2028"));
        Assert.True(StringUtil.EndsWithNewLine("\u2029"));
        Assert.True(StringUtil.EndsWithNewLine("a\n\r"));
        Assert.False(StringUtil.EndsWithNewLine(""));
        Assert.False(StringUtil.EndsWithNewLine("abc"));
        Assert.False(StringUtil.EndsWithNewLine("\r\nx"));
    }

    [Fact]
    public void Whitespace_and_blank_match_java_character_predicates()
    {
        foreach (int value in new[]
        {
            (int)' ', '\t', '\n', '\u000B', '\f', '\r', '\u001C', '\u001D', '\u001E', '\u001F',
            '\u00A0', '\u1680', '\u2000', '\u2007', '\u202F', '\u2028', '\u2029', '\u3000',
        })
        {
            Assert.True(StringUtil.IsWhitespace(value), $"Expected U+{value:X4} to be whitespace");
        }

        foreach (int value in new[]
        {
            (int)'a', '\u200B', '\uFEFF', '\u001B', '\u0085', 0xD800, -1, 0x110000,
        })
        {
            Assert.False(StringUtil.IsWhitespace(value), $"Expected U+{value:X4} not to be whitespace");
        }

        Assert.True(StringUtil.IsBlank(null));
        Assert.True(StringUtil.IsBlank(""));
        Assert.True(StringUtil.IsBlank(" \t\u00A0\u3000"));
        Assert.False(StringUtil.IsBlank("\u200Ba"));
        Assert.False(StringUtil.IsBlank("\u0085"));
    }

    [Fact]
    public void Truncation_chat_rules_and_names_match_java()
    {
        Assert.Equal("abcdef", StringUtil.TruncateStringIfNecessary("abcdef", 6, true));
        Assert.Equal("ab...", StringUtil.TruncateStringIfNecessary("abcdef", 5, true));
        Assert.Equal("a...", StringUtil.TruncateStringIfNecessary("abcdef", 4, true));
        Assert.Equal("abc", StringUtil.TruncateStringIfNecessary("abcdef", 3, true));
        Assert.Equal("abc", StringUtil.TruncateStringIfNecessary("abcdef", 3, false));
        Assert.Equal("", StringUtil.TruncateStringIfNecessary("abcdef", 0, false));

        Assert.True(StringUtil.IsNullOrEmpty(null));
        Assert.True(StringUtil.IsNullOrEmpty(""));
        Assert.False(StringUtil.IsNullOrEmpty(" "));

        Assert.True(StringUtil.IsAllowedChatCharacter(32));
        Assert.True(StringUtil.IsAllowedChatCharacter(166));
        Assert.False(StringUtil.IsAllowedChatCharacter(167));
        Assert.False(StringUtil.IsAllowedChatCharacter(31));
        Assert.False(StringUtil.IsAllowedChatCharacter(127));
        Assert.True(StringUtil.IsAllowedChatCharacter(128));

        Assert.Equal("ab", StringUtil.FilterText("a\u00A7\u0001b"));
        Assert.Equal("a\nb", StringUtil.FilterText("a\nb", true));
        Assert.Equal("ab", StringUtil.FilterText("a\nb", false));
        Assert.Equal("a\nb", StringUtil.FilterText("a\t\nb", true));

        Assert.True(StringUtil.IsValidPlayerName(""));
        Assert.True(StringUtil.IsValidPlayerName("Player_123456789"));
        Assert.True(StringUtil.IsValidPlayerName("1234567890123456"));
        Assert.False(StringUtil.IsValidPlayerName("12345678901234567"));
        Assert.False(StringUtil.IsValidPlayerName("has space"));
        Assert.False(StringUtil.IsValidPlayerName("a\u007F"));
        Assert.False(StringUtil.IsValidPlayerName("a\u0080"));

        Assert.Equal(new string('x', 256), StringUtil.TrimChatMessage(new string('x', 300)));
    }

    [Fact]
    public void FormatTickDuration_matches_java_floor_and_formatting()
    {
        Assert.Equal("00:00", StringUtil.FormatTickDuration(0, 20.0F));
        Assert.Equal("00:00", StringUtil.FormatTickDuration(19, 20.0F));
        Assert.Equal("00:01", StringUtil.FormatTickDuration(20, 20.0F));
        Assert.Equal("01:00", StringUtil.FormatTickDuration(1200, 20.0F));
        Assert.Equal("01:01:02", StringUtil.FormatTickDuration(73250, 20.0F));
        Assert.Equal("00:01", StringUtil.FormatTickDuration(30, 20.0F));
        Assert.Equal("00:02", StringUtil.FormatTickDuration(40, 20.0F));
        Assert.Equal("01:00:00", StringUtil.FormatTickDuration(3600 * 20, 20.0F));
    }
}
