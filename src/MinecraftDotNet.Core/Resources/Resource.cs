using System.Text;

namespace MinecraftDotNet.Resources;

/// <summary>
/// A resource supplied by a pack. Minimal port of the Java 26.3
/// <c>net.minecraft.server.packs.resources.Resource</c>. The source pack id is
/// stored directly instead of through the not-yet-ported pack resource stack.
/// </summary>
public sealed class Resource
{
    private readonly string _sourcePackId;
    private readonly IoSupplier<Stream> _streamSupplier;

    public Resource(string sourcePackId, IoSupplier<Stream> streamSupplier)
    {
        ArgumentNullException.ThrowIfNull(sourcePackId);
        ArgumentNullException.ThrowIfNull(streamSupplier);
        _sourcePackId = sourcePackId;
        _streamSupplier = streamSupplier;
    }

    public string SourcePackId() => _sourcePackId;

    public Stream Open()
    {
        Stream? stream = _streamSupplier();
        return stream ?? throw new IOException("Resource supplier returned no stream");
    }

    public StreamReader OpenAsReader() =>
        new(Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: true);

    public string ReadAllAsString()
    {
        using StreamReader reader = OpenAsReader();
        return reader.ReadToEnd();
    }
}
