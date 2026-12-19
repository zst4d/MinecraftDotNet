using System.Text.Json.Nodes;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Tags;

/// <summary>
/// Static helpers and result types for tag loading. Port of the Java 26.3
/// <c>net.minecraft.tags.TagLoader</c> helpers used by this slice.
/// </summary>
public static class TagLoader
{
    public sealed record EntryWithSource(TagEntry Entry, string Source)
    {
        public override string ToString() => Entry + " (from " + Source + ")";
    }

    public sealed record LoadResult<T>(
        ResourceKey<Registry<T>> Key,
        IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> Tags)
        where T : class;

    public static TagLoader<Holder<T>>.ElementLookup FromFrozenRegistry<T>(Registry<T> registry)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        return new FrozenRegistryLookup<T>(registry);
    }

    public static TagLoader<Holder<T>>.ElementLookup FromWritableRegistry<T>(WritableRegistry<T> registry)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        return FromGetters(registry.Key(), registry.CreateRegistrationLookup(), registry);
    }

    public static TagLoader<Holder<T>>.ElementLookup FromGetters<T>(
        ResourceKey<Registry<T>> registryKey,
        HolderGetter<T> writable,
        HolderGetter<T> immutable)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        ArgumentNullException.ThrowIfNull(writable);
        ArgumentNullException.ThrowIfNull(immutable);
        return new GetterLookup<T>(registryKey, writable, immutable);
    }

    public static IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> LoadTagsForRegistry<T>(
        ResourceManager manager,
        ResourceKey<Registry<T>> registryKey,
        TagLoader<Holder<T>>.ElementLookup lookup)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(registryKey);
        ArgumentNullException.ThrowIfNull(lookup);
        var loader = new TagLoader<Holder<T>>(lookup, Registries.TagsDirPath(registryKey));
        return WrapTags(registryKey, loader.Build(loader.Load(manager)));
    }

    public static IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> LoadTagsForRegistry<T>(
        ResourceManager manager,
        WritableRegistry<T> registry)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        return LoadTagsForRegistry(manager, registry.Key(), FromWritableRegistry(registry));
    }

    public static IReadOnlyList<Registry.IPendingTags> LoadTagsForExistingRegistries(
        ResourceManager manager,
        RegistryAccess layer)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(layer);
        return layer.Registries()
            .Select(entry => entry.Value.LoadPendingTags(manager))
            .Where(pending => pending is not null)
            .Cast<Registry.IPendingTags>()
            .ToList();
    }

    internal static Registry.IPendingTags? LoadPendingTags<T>(
        ResourceManager manager,
        Registry<T> registry)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(registry);
        ResourceKey<Registry<T>> key = registry.Key();
        var loader = new TagLoader<Holder<T>>(
            FromFrozenRegistry(registry),
            Registries.TagsDirPath(key));
        var tags = new LoadResult<T>(key, WrapTags(key, loader.Build(loader.Load(manager))));
        return tags.Tags.Count == 0 ? null : registry.PrepareTagReload(tags);
    }

    public static IReadOnlyList<HolderLookup.IRegistryLookup> BuildUpdatedLookups(
        RegistryAccess.Frozen registries,
        IEnumerable<Registry.IPendingTags> tags)
    {
        ArgumentNullException.ThrowIfNull(registries);
        ArgumentNullException.ThrowIfNull(tags);
        List<Registry.IPendingTags> pending = tags.ToList();
        var result = new List<HolderLookup.IRegistryLookup>();
        foreach (RegistryAccess.RegistryEntry lookup in registries.Registries())
        {
            Registry.IPendingTags? found = FindTagsForRegistry(pending, lookup.Key);
            result.Add(found is not null ? found.Lookup() : lookup.Value);
        }

        return result;
    }

    private static Registry.IPendingTags? FindTagsForRegistry(
        IEnumerable<Registry.IPendingTags> tags,
        IResourceKey registryKey) =>
        tags.FirstOrDefault(tag => ReferenceEquals(tag.Key(), registryKey));

    private static IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> WrapTags<T>(
        ResourceKey<Registry<T>> registryKey,
        IReadOnlyDictionary<Identifier, List<Holder<T>>> tags)
        where T : class
    {
        var wrapped = new Dictionary<TagKey<T>, List<Holder<T>>>();
        foreach (KeyValuePair<Identifier, List<Holder<T>>> pair in tags)
        {
            wrapped.Add(TagKey<T>.Create(registryKey, pair.Key), pair.Value);
        }

        return wrapped;
    }

    private sealed class FrozenRegistryLookup<T>(Registry<T> registry)
        : TagLoader<Holder<T>>.ElementLookup
        where T : class
    {
        public Holder<T>? Get(Identifier id, bool required)
        {
            ArgumentNullException.ThrowIfNull(id);
            return registry.Get(id);
        }
    }

    private sealed class GetterLookup<T>(
        ResourceKey<Registry<T>> registryKey,
        HolderGetter<T> writable,
        HolderGetter<T> immutable)
        : TagLoader<Holder<T>>.ElementLookup
        where T : class
    {
        public Holder<T>? Get(Identifier id, bool required)
        {
            ArgumentNullException.ThrowIfNull(id);
            ResourceKey<T> key = ResourceKey.Create(registryKey, id);
            return (required ? writable : immutable).Get(key);
        }
    }
}

/// <summary>
/// Loads and builds tags for one registry. Port of the Java 26.3
/// <c>net.minecraft.tags.TagLoader</c>. Invalid files and missing required
/// references are dropped without logging, because the C# port has no logging
/// layer yet.
/// </summary>
public class TagLoader<T>
    where T : class
{
    private readonly ElementLookup _elementLookup;
    private readonly string _directory;

    public TagLoader(ElementLookup elementLookup, string directory)
    {
        ArgumentNullException.ThrowIfNull(elementLookup);
        ArgumentNullException.ThrowIfNull(directory);
        _elementLookup = elementLookup;
        _directory = directory;
    }

    public interface ElementLookup
    {
        T? Get(Identifier id, bool required);
    }

    public IReadOnlyDictionary<Identifier, List<TagLoader.EntryWithSource>> Load(ResourceManager resourceManager)
    {
        ArgumentNullException.ThrowIfNull(resourceManager);
        var builders = new Dictionary<Identifier, List<TagLoader.EntryWithSource>>();
        FileToIdConverter lister = FileToIdConverter.Json(_directory);

        foreach (KeyValuePair<Identifier, IReadOnlyList<Resource>> pair in
                 lister.ListMatchingResourceStacks(resourceManager))
        {
            Identifier location = pair.Key;
            Identifier id = lister.FileToId(location);

            foreach (Resource resource in pair.Value)
            {
                try
                {
                    using StreamReader reader = resource.OpenAsReader();
                    JsonNode? element = StrictJsonParser.Parse(reader);
                    if (!builders.TryGetValue(id, out List<TagLoader.EntryWithSource>? tagContents))
                    {
                        tagContents = new List<TagLoader.EntryWithSource>();
                        builders.Add(id, tagContents);
                    }

                    TagFile parsedContents = TagFile.Codec.Parse(JsonOps.Instance, element!).GetOrThrow();
                    if (parsedContents.Replace)
                    {
                        tagContents.Clear();
                    }

                    string sourceId = resource.SourcePackId();
                    foreach (TagEntry entry in parsedContents.Entries)
                    {
                        tagContents.Add(new TagLoader.EntryWithSource(entry, sourceId));
                    }
                }
                catch (Exception)
                {
                    // Java logs and skips unreadable tag files.
                }
            }
        }

        return builders;
    }

    public IReadOnlyDictionary<Identifier, List<T>> Build(
        IReadOnlyDictionary<Identifier, List<TagLoader.EntryWithSource>> builders)
    {
        ArgumentNullException.ThrowIfNull(builders);
        var newTags = new Dictionary<Identifier, List<T>>();
        var lookup = new BuilderLookup(this, newTags);
        var sorter = new DependencySorter<Identifier, SortingEntry>();

        foreach (KeyValuePair<Identifier, List<TagLoader.EntryWithSource>> pair in builders)
        {
            sorter.AddEntry(pair.Key, new SortingEntry(pair.Value));
        }

        sorter.OrderByDependencies((id, contents) =>
        {
            var result = TryBuildTag(lookup, contents.Entries);
            result.IfLeft(_ =>
            {
                // Java logs missing required references and drops the tag.
            });
            result.IfRight(tag => newTags[id] = tag);
        });

        return newTags;
    }

    private static Either<List<TagLoader.EntryWithSource>, List<T>> TryBuildTag(
        TagEntry.Lookup<T> lookup,
        IReadOnlyList<TagLoader.EntryWithSource> entries)
    {
        var values = new List<T>();
        var seen = new HashSet<T>();
        var missingElements = new List<TagLoader.EntryWithSource>();

        void Add(T value)
        {
            if (seen.Add(value))
            {
                values.Add(value);
            }
        }

        foreach (TagLoader.EntryWithSource entry in entries)
        {
            if (!entry.Entry.Build(lookup, Add))
            {
                missingElements.Add(entry);
            }
        }

        return missingElements.Count == 0
            ? Either<List<TagLoader.EntryWithSource>, List<T>>.Right(values)
            : Either<List<TagLoader.EntryWithSource>, List<T>>.Left(missingElements);
    }

    private sealed class BuilderLookup(
        TagLoader<T> owner,
        Dictionary<Identifier, List<T>> newTags) : TagEntry.Lookup<T>
    {
        public T? Element(Identifier key, bool required) =>
            owner._elementLookup.Get(key, required);

        public IEnumerable<T>? Tag(Identifier key) =>
            newTags.TryGetValue(key, out List<T>? values) ? values : null;
    }

    private sealed class SortingEntry(IReadOnlyList<TagLoader.EntryWithSource> entries)
        : IDependencyEntry<Identifier>
    {
        public IReadOnlyList<TagLoader.EntryWithSource> Entries => entries;

        public void VisitRequiredDependencies(Action<Identifier> output)
        {
            foreach (TagLoader.EntryWithSource entry in entries)
            {
                entry.Entry.VisitRequiredDependencies(output);
            }
        }

        public void VisitOptionalDependencies(Action<Identifier> output)
        {
            foreach (TagLoader.EntryWithSource entry in entries)
            {
                entry.Entry.VisitOptionalDependencies(output);
            }
        }
    }
}
