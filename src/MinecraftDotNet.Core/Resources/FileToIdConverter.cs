using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Converts between resource file identifiers and value identifiers. Port of the
/// Java 26.3 <c>net.minecraft.resources.FileToIdConverter</c>.
/// </summary>
public sealed record FileToIdConverter(string Prefix, string Extension)
{
    public static FileToIdConverter Json(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        return new FileToIdConverter(prefix, ".json");
    }

    public static FileToIdConverter Registry(IResourceKey registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return Json(Registries.ElementsDirPath(registry));
    }

    public Identifier IdToFile(Identifier id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id.WithPath(Prefix + "/" + id.Path + Extension);
    }

    public Identifier FileToId(Identifier file)
    {
        ArgumentNullException.ThrowIfNull(file);
        string path = file.Path;
        return file.WithPath(path.Substring(Prefix.Length + 1, path.Length - Prefix.Length - 1 - Extension.Length));
    }

    public bool ExtensionMatches(Identifier id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id.Path.EndsWith(Extension, StringComparison.Ordinal);
    }

    public bool PrefixMatches(Identifier id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id.Path.StartsWith(Prefix, StringComparison.Ordinal);
    }

    public bool Matches(Identifier id) => PrefixMatches(id) && ExtensionMatches(id);

    public IReadOnlyDictionary<Identifier, Resource> ListMatchingResources(ResourceManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.ListResources(Prefix, ExtensionMatches);
    }

    public IReadOnlyDictionary<Identifier, IReadOnlyList<Resource>> ListMatchingResourceStacks(
        ResourceManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.ListResourceStacks(Prefix, ExtensionMatches);
    }
}
