using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Prints tags in compact SNBT text form.
/// Port of the Java 26.3 <c>net.minecraft.nbt.StringTagVisitor</c>.
/// </summary>
/// <remarks>
/// This is the form Java uses for <c>Tag.toString()</c>. Compound keys print in
/// sorted order. The pretty (indented) printer used for structure files comes with a
/// later slice.
/// </remarks>
internal static partial class SnbtPrinter
{
    [GeneratedRegex("^[A-Za-z._]+[A-Za-z0-9._+-]*$")]
    private static partial Regex UnquotedKeyPattern();

    internal static string Print(Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        var builder = new StringBuilder();
        AppendTag(builder, tag);
        return builder.ToString();
    }

    internal static string Print(CompoundTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        var builder = new StringBuilder();
        AppendCompound(builder, tag);
        return builder.ToString();
    }

    private static void AppendTag(StringBuilder builder, Tag tag)
    {
        switch (tag)
        {
            case StringTag stringTag:
                builder.Append(StringTag.QuoteAndEscape(stringTag.Value));
                break;
            case ByteTag byteTag:
                builder.Append(byteTag.Value.ToString(CultureInfo.InvariantCulture));
                builder.Append('b');
                break;
            case ShortTag shortTag:
                builder.Append(shortTag.Value.ToString(CultureInfo.InvariantCulture));
                builder.Append('s');
                break;
            case IntTag intTag:
                builder.Append(intTag.Value.ToString(CultureInfo.InvariantCulture));
                break;
            case LongTag longTag:
                builder.Append(longTag.Value.ToString(CultureInfo.InvariantCulture));
                builder.Append('L');
                break;
            case FloatTag floatTag:
                builder.Append(floatTag.Value.ToString(CultureInfo.InvariantCulture));
                builder.Append('f');
                break;
            case DoubleTag doubleTag:
                builder.Append(doubleTag.Value.ToString(CultureInfo.InvariantCulture));
                builder.Append('d');
                break;
            case ByteArrayTag byteArrayTag:
                AppendByteArray(builder, byteArrayTag.GetAsByteArray());
                break;
            case IntArrayTag intArrayTag:
                AppendIntArray(builder, intArrayTag.GetAsIntArray());
                break;
            case LongArrayTag longArrayTag:
                AppendLongArray(builder, longArrayTag.GetAsLongArray());
                break;
            case ListTag listTag:
                AppendList(builder, listTag);
                break;
            case CompoundTag compoundTag:
                AppendCompound(builder, compoundTag);
                break;
            case EndTag:
                builder.Append("END");
                break;
            default:
                throw new InvalidOperationException($"Unknown tag type: {tag.GetType().Name}");
        }
    }

    private static void AppendByteArray(StringBuilder builder, byte[] data)
    {
        builder.Append("[B;");
        for (int i = 0; i < data.Length; i++)
        {
            if (i != 0)
            {
                builder.Append(',');
            }

            builder.Append(unchecked((sbyte)data[i]).ToString(CultureInfo.InvariantCulture));
            builder.Append('B');
        }

        builder.Append(']');
    }

    private static void AppendIntArray(StringBuilder builder, int[] data)
    {
        builder.Append("[I;");
        for (int i = 0; i < data.Length; i++)
        {
            if (i != 0)
            {
                builder.Append(',');
            }

            builder.Append(data[i].ToString(CultureInfo.InvariantCulture));
        }

        builder.Append(']');
    }

    private static void AppendLongArray(StringBuilder builder, long[] data)
    {
        builder.Append("[L;");
        for (int i = 0; i < data.Length; i++)
        {
            if (i != 0)
            {
                builder.Append(',');
            }

            builder.Append(data[i].ToString(CultureInfo.InvariantCulture));
            builder.Append('L');
        }

        builder.Append(']');
    }

    private static void AppendList(StringBuilder builder, ListTag list)
    {
        builder.Append('[');
        for (int i = 0; i < list.Size(); i++)
        {
            if (i != 0)
            {
                builder.Append(',');
            }

            AppendTag(builder, list.Get(i));
        }

        builder.Append(']');
    }

    private static void AppendCompound(StringBuilder builder, CompoundTag tag)
    {
        builder.Append('{');
        // Java StringTagVisitor sorts the entries by key.
        IEnumerable<KeyValuePair<string, Tag>> entries =
            tag.EntrySet().OrderBy(entry => entry.Key, StringComparer.Ordinal);

        bool first = true;
        foreach (KeyValuePair<string, Tag> entry in entries)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            AppendKey(builder, entry.Key);
            builder.Append(':');
            AppendTag(builder, entry.Value);
        }

        builder.Append('}');
    }

    private static void AppendKey(StringBuilder builder, string key)
    {
        if (!key.Equals("true", StringComparison.OrdinalIgnoreCase)
            && !key.Equals("false", StringComparison.OrdinalIgnoreCase)
            && UnquotedKeyPattern().IsMatch(key))
        {
            builder.Append(key);
        }
        else
        {
            StringTag.QuoteAndEscape(key, builder);
        }
    }
}
