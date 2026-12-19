namespace MinecraftDotNet.Resources;

/// <summary>
/// A resource provider with namespace listings and resource stacks. Minimal
/// port of the Java 26.3 <c>net.minecraft.server.packs.resources.ResourceManager</c>.
/// Pack listings are not ported because the pack resource stack is not ported.
/// </summary>
public interface ResourceManager : ResourceProvider
{
    IReadOnlySet<string> GetNamespaces();

    IReadOnlyList<Resource> GetResourceStack(Identifier location);

    IReadOnlyDictionary<Identifier, Resource> ListResources(string directory, Selector selector);

    IReadOnlyDictionary<Identifier, IReadOnlyList<Resource>> ListResourceStacks(
        string directory,
        Selector selector);

    public delegate bool Selector(Identifier resourceId);

    public new static ResourceManager Empty { get; } = new EmptyResourceManager();
}

internal sealed class EmptyResourceManager : ResourceManager
{
    public IReadOnlySet<string> GetNamespaces() => new HashSet<string>();

    public Resource? GetResource(Identifier location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return null;
    }

    public IReadOnlyList<Resource> GetResourceStack(Identifier location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return Array.Empty<Resource>();
    }

    public IReadOnlyDictionary<Identifier, Resource> ListResources(
        string directory,
        ResourceManager.Selector selector)
    {
        ArgumentNullException.ThrowIfNull(directory);
        ArgumentNullException.ThrowIfNull(selector);
        return new Dictionary<Identifier, Resource>();
    }

    public IReadOnlyDictionary<Identifier, IReadOnlyList<Resource>> ListResourceStacks(
        string directory,
        ResourceManager.Selector selector)
    {
        ArgumentNullException.ThrowIfNull(directory);
        ArgumentNullException.ThrowIfNull(selector);
        return new Dictionary<Identifier, IReadOnlyList<Resource>>();
    }
}
