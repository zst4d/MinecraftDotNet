using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Loads a registry from a resource manager. Port of the Java 26.3
/// <c>net.minecraft.resources.ResourceManagerRegistryLoadTask</c>.
/// </summary>
public class ResourceManagerRegistryLoadTask<T> : RegistryLoadTask<T>
    where T : class
{
    private readonly ResourceManager _resourceManager;

    public ResourceManagerRegistryLoadTask(
        RegistryData<T> data,
        Lifecycle lifecycle,
        IDictionary<IResourceKey, Exception> loadingErrors,
        ResourceManager resourceManager)
        : base(data, lifecycle, loadingErrors)
    {
        ArgumentNullException.ThrowIfNull(resourceManager);
        _resourceManager = resourceManager;
    }

    public override Task Load(RegistryOps.RegistryInfoLookup context, Executor? executor)
    {
        ArgumentNullException.ThrowIfNull(context);
        FileToIdConverter lister = FileToIdConverter.Registry(WritableRegistry.Key());
        RegistryOps<JsonNode> ops = RegistryOps.Create(JsonOps.Instance, context);

        return Run(executor, async () =>
        {
            IReadOnlyDictionary<Identifier, Resource> registryResources =
                lister.ListMatchingResources(_resourceManager);

            var entries = new Dictionary<Identifier, PendingRegistration>(registryResources.Count);
            var tasks = new List<Task>();
            foreach (KeyValuePair<Identifier, Resource> pair in registryResources)
            {
                Identifier resourceId = pair.Key;
                Resource resource = pair.Value;
                Task task = Run(executor, () =>
                {
                    ResourceKey<T> elementKey = ResourceKey.Create(
                        WritableRegistry.Key(),
                        lister.FileToId(resourceId));
                    RegistrationInfo registrationInfo = KnownPackRegistrationInfoCache.Get(resource.KnownPackInfo());
                    PendingRegistration pending = new(
                        elementKey,
                        PendingRegistration.LoadFromResource(Data.ElementCodec, ops, elementKey, resource),
                        registrationInfo);
                    lock (entries)
                    {
                        entries[resourceId] = pending;
                    }
                });
                tasks.Add(task);
            }

            await Task.WhenAll(tasks);

            RegisterElements(entries
                .OrderBy(pair => pair.Key)
                .Select(pair => pair.Value));

            TagLoader<Holder<T>>.ElementLookup tagElementLookup =
                TagLoader.FromGetters(
                    WritableRegistry.Key(),
                    (HolderGetter<T>)ConcurrentRegistrationGetter,
                    ReadOnlyRegistry());
            IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> pendingTags =
                TagLoader.LoadTagsForRegistry(_resourceManager, WritableRegistry.Key(), tagElementLookup);
            RegisterTags(pendingTags);
        });
    }

    private static Task Run(Executor? executor, Action action)
    {
        if (executor is null)
        {
            action();
            return Task.CompletedTask;
        }

        var completion = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        executor(() =>
        {
            try
            {
                action();
                completion.SetResult(null);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        return completion.Task;
    }

    private static Task Run(Executor? executor, Func<Task> action)
    {
        if (executor is null)
        {
            return action();
        }

        var completion = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        executor(async () =>
        {
            try
            {
                await action();
                completion.SetResult(null);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
                return completion.Task;
    }
}

internal static class KnownPackRegistrationInfoCache
{
    private static readonly ConcurrentDictionary<KnownPack, RegistrationInfo> Cache = new();
    private static readonly RegistrationInfo NoKnownPackRegistrationInfo = new(null, Lifecycle.Experimental);

    public static RegistrationInfo Get(KnownPack? knownPackInfo)
    {
        if (knownPackInfo is null)
        {
            return NoKnownPackRegistrationInfo;
        }

        // Java 26.3 maps KnownPack::isVanilla and then maps any present value to
        // Lifecycle.stable(); only an empty Optional falls back to experimental.
        return Cache.GetOrAdd(
            knownPackInfo,
            static info => new RegistrationInfo(info, Lifecycle.Stable));
    }
}
