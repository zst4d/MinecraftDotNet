using System.Text;

namespace MinecraftDotNet.Resources;

/// <summary>
/// A resource supplied by a pack. Minimal port of the Java 26.3
/// <c>net.minecraft.server.packs.resources.Resource</c>. The source pack id
/// and known-pack metadata are stored directly instead of through the
/// not-yet-ported pack resource stack.
/// </summary>
public sealed class Resource
{
    private readonly string _sourcePackId;
    private readonly KnownPack? _knownPackInfo;
    private readonly IoSupplier<Stream> _streamSupplier;

    public Resource(string sourcePackId, IoSupplier<Stream> streamSupplier)
        : this(sourcePackId, null, streamSupplier)
    {
    }

    public Resource(string sourcePackId, KnownPack? knownPackInfo, IoSupplier<Stream> streamSupplier)
    {
        ArgumentNullException.ThrowIfNull(sourcePackId);
        ArgumentNullException.ThrowIfNull(streamSupplier);
        _sourcePackId = sourcePackId;
        _knownPackInfo = knownPackInfo;
        _streamSupplier = streamSupplier;
    }

    public string SourcePackId() => _sourcePackId;

    public KnownPack? KnownPackInfo() => _knownPackInfo;

    public Stream Open()
    {
        Stream? stream = _streamSupplier();
        return stream ?? throw new IOException("Resource supplier returned no stream");
    }

    /// <summary>
    /// Opens the resource as UTF-8 text. As in Java's
    /// <c>new InputStreamReader(open(), StandardCharsets.UTF_8)</c>, a BOM is
    /// decoded as text instead of being detected or stripped.
    /// </summary>
    public StreamReader OpenAsReader() =>
        new(Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: false);

    public string ReadAllAsString()
    {
        using StreamReader reader = OpenAsReader();
        return reader.ReadToEnd();
    }
}
