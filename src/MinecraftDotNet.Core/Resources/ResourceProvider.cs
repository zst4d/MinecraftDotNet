namespace MinecraftDotNet.Resources;

/// <summary>
/// A provider of resources by identifier. Minimal port of the Java 26.3
/// <c>net.minecraft.server.packs.resources.ResourceProvider</c>.
/// </summary>
public interface ResourceProvider
{
    Resource? GetResource(Identifier location);

    Resource GetResourceOrThrow(Identifier location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return GetResource(location) ?? throw new FileNotFoundException(location.ToString());
    }

    Stream Open(Identifier location) => GetResourceOrThrow(location).Open();

    StreamReader OpenAsReader(Identifier location) => GetResourceOrThrow(location).OpenAsReader();

    public static ResourceProvider Empty { get; } =
        FromMap(new Dictionary<Identifier, Resource>());

    public static ResourceProvider FromMap(IReadOnlyDictionary<Identifier, Resource> map) =>
        new MapResourceProvider(map);
}

internal sealed class MapResourceProvider : ResourceProvider
{
    private readonly IReadOnlyDictionary<Identifier, Resource> _map;

    public MapResourceProvider(IReadOnlyDictionary<Identifier, Resource> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        _map = map;
    }

    public Resource? GetResource(Identifier location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return _map.TryGetValue(location, out Resource? resource) ? resource : null;
    }
}
