using System.Text;
using System.Text.RegularExpressions;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Pretty prints a tag as indented SNBT text.
/// Port of the Java 26.3 <c>net.minecraft.nbt.SnbtPrinterTagVisitor</c>.
/// </summary>
/// <remarks>
/// The visitor keeps a path of keys and list markers so structure-template
/// compounds can use a fixed key order and skip indentation in known lists.
/// Compound keys sort by Java string order unless the path has a fixed order.
/// </remarks>
public partial class SnbtPrinterTagVisitor : TagVisitor
{
    private static readonly Dictionary<string, List<string>> KeyOrder = new()
    {
        ["{}"] = ["DataVersion", "author", "size", "data", "entities", "palette", "palettes"],
        ["{}.data.[].{}"] = ["pos", "state", "nbt"],
        ["{}.entities.[].{}"] = ["blockPos", "pos"],
    };

    private static readonly HashSet<string> NoIndentation = new()
    {
        "{}.size.[]",
        "{}.data.[].{}",
        "{}.palette.[].{}",
        "{}.entities.[].{}",
    };

    [GeneratedRegex("^[A-Za-z0-9._+-]+$")]
    private static partial Regex SimpleValuePattern();

    private const string NameValueSeparator = ":";
    private const string ElementSeparator = ",";
    private const string ListOpen = "[";
    private const string ListClose = "]";
    private const string ListTypeSeparator = ";";
    private const string ElementSpacing = " ";
    private const string StructOpen = "{";
    private const string StructClose = "}";
    private const string Newline = "\n";

    private readonly string _indentation;
    private readonly int _depth;
    private readonly List<string> _path;
    private string _result = string.Empty;

    public SnbtPrinterTagVisitor()
        : this("    ", 0, new List<string>())
    {
    }

    public SnbtPrinterTagVisitor(string indentation, int depth, List<string> path)
    {
        ArgumentNullException.ThrowIfNull(indentation);
        ArgumentNullException.ThrowIfNull(path);
        _indentation = indentation;
        _depth = depth;
        _path = path;
    }

    public string Visit(Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        tag.Accept(this);
        return _result;
    }

    public void VisitString(StringTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _result = StringTag.QuoteAndEscape(tag.Value);
    }

    public void VisitByte(ByteTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _result = tag.Value + "b";
    }

    public void VisitShort(ShortTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _result = tag.Value + "s";
    }

    public void VisitInt(IntTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _result = tag.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public void VisitLong(LongTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _result = tag.Value + "L";
    }

    public void VisitFloat(FloatTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _result = JavaFloatText.Format(tag.Value) + "f";
    }

    public void VisitDouble(DoubleTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _result = JavaDoubleText.Format(tag.Value) + "d";
    }

    public void VisitByteArray(ByteArrayTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        var builder = new StringBuilder(ListOpen).Append('B').Append(ListTypeSeparator);
        byte[] data = tag.GetAsByteArray();
        for (int i = 0; i < data.Length; i++)
        {
            builder.Append(ElementSpacing).Append(unchecked((sbyte)data[i])).Append('B');
            if (i != data.Length - 1)
            {
                builder.Append(ElementSeparator);
            }
        }

        builder.Append(ListClose);
        _result = builder.ToString();
    }

    public void VisitIntArray(IntArrayTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        var builder = new StringBuilder(ListOpen).Append('I').Append(ListTypeSeparator);
        int[] data = tag.GetAsIntArray();
        for (int i = 0; i < data.Length; i++)
        {
            builder.Append(ElementSpacing).Append(data[i].ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (i != data.Length - 1)
            {
                builder.Append(ElementSeparator);
            }
        }

        builder.Append(ListClose);
        _result = builder.ToString();
    }

    public void VisitLongArray(LongArrayTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        var builder = new StringBuilder(ListOpen).Append('L').Append(ListTypeSeparator);
        long[] data = tag.GetAsLongArray();
        for (int i = 0; i < data.Length; i++)
        {
            builder.Append(ElementSpacing).Append(data[i].ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('L');
            if (i != data.Length - 1)
            {
                builder.Append(ElementSeparator);
            }
        }

        builder.Append(ListClose);
        _result = builder.ToString();
    }

    public void VisitList(ListTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag.IsEmpty())
        {
            _result = "[]";
            return;
        }

        var builder = new StringBuilder(ListOpen);
        PushPath("[]");
        string indentation = NoIndentation.Contains(PathString()) ? string.Empty : _indentation;
        if (indentation.Length > 0)
        {
            builder.Append(Newline);
        }

        for (int i = 0; i < tag.Size(); i++)
        {
            builder.Append(Repeat(indentation, _depth + 1));
            builder.Append(new SnbtPrinterTagVisitor(indentation, _depth + 1, _path).Visit(tag.Get(i)));
            if (i != tag.Size() - 1)
            {
                builder.Append(ElementSeparator).Append(indentation.Length == 0 ? ElementSpacing : Newline);
            }
        }

        if (indentation.Length > 0)
        {
            builder.Append(Newline).Append(Repeat(indentation, _depth));
        }

        builder.Append(ListClose);
        _result = builder.ToString();
        PopPath();
    }

    public void VisitCompound(CompoundTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag.IsEmpty())
        {
            _result = "{}";
            return;
        }

        var builder = new StringBuilder(StructOpen);
        PushPath("{}");
        string indentation = NoIndentation.Contains(PathString()) ? string.Empty : _indentation;
        if (indentation.Length > 0)
        {
            builder.Append(Newline);
        }

        List<string> keys = GetKeys(tag);
        for (int i = 0; i < keys.Count; i++)
        {
            string key = keys[i];
            Tag value = tag.Get(key) ?? throw new InvalidOperationException("Missing compound value for key " + key);
            PushPath(key);
            builder.Append(Repeat(indentation, _depth + 1))
                .Append(HandleEscapePretty(key))
                .Append(NameValueSeparator)
                .Append(ElementSpacing)
                .Append(new SnbtPrinterTagVisitor(indentation, _depth + 1, _path).Visit(value));
            PopPath();
            if (i != keys.Count - 1)
            {
                builder.Append(ElementSeparator).Append(indentation.Length == 0 ? ElementSpacing : Newline);
            }
        }

        if (indentation.Length > 0)
        {
            builder.Append(Newline).Append(Repeat(indentation, _depth));
        }

        builder.Append(StructClose);
        _result = builder.ToString();
        PopPath();
    }

    public void VisitEnd(EndTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
    }

    private void PopPath() => _path.RemoveAt(_path.Count - 1);

    private void PushPath(string element) => _path.Add(element);

    protected internal virtual List<string> GetKeys(CompoundTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        var keys = new HashSet<string>(tag.KeySet(), StringComparer.Ordinal);
        var strings = new List<string>();
        if (KeyOrder.TryGetValue(PathString(), out List<string>? order))
        {
            foreach (string key in order)
            {
                if (keys.Remove(key))
                {
                    strings.Add(key);
                }
            }

            if (keys.Count > 0)
            {
                strings.AddRange(keys.OrderBy(static key => key, StringComparer.Ordinal));
            }
        }
        else
        {
            strings.AddRange(keys);
            strings.Sort(StringComparer.Ordinal);
        }

        return strings;
    }

    public string PathString() => string.Join('.', _path);

    protected internal static string HandleEscapePretty(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return SimpleValuePattern().IsMatch(input) ? input : StringTag.QuoteAndEscape(input);
    }

    private static string Repeat(string value, int count)
    {
        if (count <= 0 || value.Length == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length * count);
        for (int i = 0; i < count; i++)
        {
            builder.Append(value);
        }

        return builder.ToString();
    }
}
