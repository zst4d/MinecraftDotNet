using System.IO.Compression;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Reads and writes binary NBT: big-endian primitives and Java modified UTF-8.
/// Port of the Java 26.3 <c>net.minecraft.nbt.NbtIo</c> binary methods.
/// </summary>
/// <remarks>
/// <para>
/// Java <c>DataInput</c> and <c>DataOutput</c> map to <see cref="Stream"/>.
/// Streaming reads use <see cref="StreamTagVisitor"/> with <see cref="Parse"/> and
/// <see cref="ParseCompressed"/>.
/// </para>
/// <para>
/// Java wraps stream <see cref="IOException"/> errors in a crash report
/// (<c>ReportedNbtException</c>) inside tag loading. This port has no crash report
/// layer, so stream errors propagate as <see cref="IOException"/>.
/// </para>
/// </remarks>
public static class NbtIo
{
    public static CompoundTag ReadCompressed(string file, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(accounter);
        using FileStream rawInput = new(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        return ReadCompressed(rawInput, accounter);
    }

    public static CompoundTag ReadCompressed(Stream input, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(accounter);
        try
        {
            using GZipStream decompressor = CreateDecompressorStream(input);
            return Read(decompressor, accounter);
        }
        catch (InvalidDataException exception)
        {
            // Java's GZIPInputStream throws ZipException, which is an IOException.
            throw new IOException(exception.Message, exception);
        }
    }

    public static void ParseCompressed(string file, StreamTagVisitor output, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(accounter);
        using FileStream rawInput = new(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        ParseCompressed(rawInput, output, accounter);
    }

    public static void ParseCompressed(Stream input, StreamTagVisitor output, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(accounter);
        try
        {
            using GZipStream decompressor = CreateDecompressorStream(input);
            Parse(decompressor, output, accounter);
        }
        catch (InvalidDataException exception)
        {
            // Java's GZIPInputStream throws ZipException, which is an IOException.
            throw new IOException(exception.Message, exception);
        }
    }

    public static void WriteCompressed(CompoundTag tag, string file)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(file);
        using FileStream output = CreateFileOutput(file);
        WriteCompressed(tag, output);
    }

    public static void WriteCompressed(CompoundTag tag, Stream output)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(output);
        using GZipStream compressor = CreateCompressorStream(output);
        Write(tag, compressor);
    }

    public static void Write(CompoundTag tag, string file)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(file);
        using FileStream output = CreateFileOutput(file);
        Write(tag, output);
    }

    public static CompoundTag? Read(string file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (!File.Exists(file))
        {
            return null;
        }

        using FileStream input = new(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Read(input, NbtAccounter.UnlimitedHeap());
    }

    public static CompoundTag Read(Stream input) =>
        Read(input, NbtAccounter.UnlimitedHeap());

    public static CompoundTag Read(Stream input, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(accounter);
        if (ReadUnnamedTag(input, accounter) is CompoundTag compoundTag)
        {
            return compoundTag;
        }

        throw new IOException("Root tag must be a named compound tag");
    }

    public static void Write(CompoundTag tag, Stream output)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(output);
        WriteUnnamedTagWithFallback(tag, output);
    }

    public static void Parse(Stream input, StreamTagVisitor output, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(accounter);
        TagType type = TagTypes.GetType(NbtBinary.ReadByte(input));
        if (type == EndTag.Type)
        {
            if (output.VisitRootEntry(EndTag.Type) == StreamTagVisitor.ValueResult.Continue)
            {
                output.VisitEnd();
            }
        }
        else
        {
            switch (output.VisitRootEntry(type))
            {
                case StreamTagVisitor.ValueResult.Break:
                    NbtBinary.SkipString(input);
                    type.Skip(input, accounter);
                    break;
                case StreamTagVisitor.ValueResult.Continue:
                    NbtBinary.SkipString(input);
                    type.Parse(input, output, accounter);
                    break;
                case StreamTagVisitor.ValueResult.Halt:
                default:
                    break;
            }
        }
    }

    public static Tag ReadAnyTag(Stream input, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(accounter);
        sbyte type = NbtBinary.ReadByte(input);
        return type == Tag.TagEnd ? EndTag.Instance : ReadTagSafe(input, accounter, type);
    }

    public static void WriteAnyTag(Tag tag, Stream output)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteByte(output, tag.GetId());
        if (tag.GetId() != Tag.TagEnd)
        {
            tag.Write(output);
        }
    }

    public static void WriteUnnamedTag(Tag tag, Stream output)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteByte(output, tag.GetId());
        if (tag.GetId() != Tag.TagEnd)
        {
            NbtBinary.WriteUtf(output, string.Empty);
            tag.Write(output);
        }
    }

    public static void WriteUnnamedTagWithFallback(Tag tag, Stream output)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(output);
        WriteUnnamedTag(tag, new NbtStringFallbackStream(output));
    }

    public static Tag ReadUnnamedTag(Stream input, NbtAccounter accounter)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(accounter);
        sbyte type = NbtBinary.ReadByte(input);
        if (type == Tag.TagEnd)
        {
            return EndTag.Instance;
        }

        NbtBinary.SkipString(input);
        return ReadTagSafe(input, accounter, type);
    }

    private static GZipStream CreateDecompressorStream(Stream input) =>
        new(input, CompressionMode.Decompress);

    private static GZipStream CreateCompressorStream(Stream output) =>
        new(output, CompressionLevel.Optimal);

    private static FileStream CreateFileOutput(string file) =>
        new(file, FileMode.Create, FileAccess.Write, FileShare.None, 8192, FileOptions.WriteThrough);

    private static Tag ReadTagSafe(Stream input, NbtAccounter accounter, sbyte type)
    {
        // Java catches IOException here and throws ReportedNbtException with a
        // crash report. This port keeps the IOException until a crash-report
        // layer exists.
        return TagTypes.GetType(type).Load(input, accounter);
    }
}
