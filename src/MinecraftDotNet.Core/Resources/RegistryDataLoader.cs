using System.Collections.Concurrent;
using MinecraftDotNet.Core;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Loads registries from resources or network. Port of the Java 26.3
/// <c>net.minecraft.resources.RegistryDataLoader</c>.
/// </summary>
public static class RegistryDataLoader
{
    public static async Task<RegistryAccess.Frozen> Load(
        ResourceManager resourceManager,
        IEnumerable<HolderLookup.IRegistryLookup> contextRegistries,
        IEnumerable<IRegistryData> registriesToLoad,
        Executor? executor = null)
    {
        ArgumentNullException.ThrowIfNull(resourceManager);
        ArgumentNullException.ThrowIfNull(contextRegistries);
        ArgumentNullException.ThrowIfNull(registriesToLoad);

        var loadingErrors = new ConcurrentDictionary<IResourceKey, Exception>();
        List<RegistryLoadTask> loadTasks = registriesToLoad
            .Select(data => data.CreateTask(Lifecycle.Stable, loadingErrors, resourceManager))
            .ToList();

        RegistryOps.RegistryInfoLookup context = CreateContext(contextRegistries, loadTasks);

        List<Task> loadCompletions = loadTasks
            .Select(task => task.Load(context, executor))
            .ToList();
        await Task.WhenAll(loadCompletions);

        List<RegistryLoadTask> frozenTasks = loadTasks
            .Where(task => task.FreezeRegistry(loadingErrors))
            .ToList();

        if (loadingErrors.Count > 0)
        {
            throw LogErrors(loadingErrors);
        }

        var registries = new List<IRegistry>();
        foreach (RegistryLoadTask task in frozenTasks)
        {
            IRegistry? registry = task.ValidateRegistry(loadingErrors);
            if (registry is not null)
            {
                registries.Add(registry);
            }
        }

        if (loadingErrors.Count > 0)
        {
            throw LogErrors(loadingErrors);
        }

        return new RegistryAccess.ImmutableRegistryAccess(registries).Freeze();
    }

    private static RegistryOps.RegistryInfoLookup CreateContext(
        IEnumerable<HolderLookup.IRegistryLookup> contextRegistries,
        IEnumerable<RegistryLoadTask> loadTasks)
    {
        var map = new Dictionary<IResourceKey, object>();
        foreach (HolderLookup.IRegistryLookup registry in contextRegistries)
        {
            ArgumentNullException.ThrowIfNull(registry);
            map[registry.RegistryKey] = registry;
        }

        foreach (RegistryLoadTask task in loadTasks)
        {
            map[task.RegistryKey] = task.ConcurrentRegistrationGetter;
        }

        return new LoaderContext(map);
    }

    private sealed class LoaderContext(Dictionary<IResourceKey, object> map)
        : RegistryOps.RegistryInfoLookup
    {
        public HolderGetter<T>? Lookup<T>(ResourceKey<Registry<T>> registryKey)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(registryKey);
            if (map.TryGetValue(registryKey, out object? value))
            {
                return value as HolderGetter<T>;
            }

            return null;
        }
    }

    private static ReportedException LogErrors(IDictionary<IResourceKey, Exception> loadingErrors)
    {
        PrintDetails(loadingErrors);
        CrashReport report = CrashReport.ForThrowable(
            new InvalidOperationException("Failed to load registries due to errors"),
            "Registry Loading");
        CrashReportCategory category = report.AddCategory("Loading errors");
        category.SetDetail("Count", () => loadingErrors.Count.ToString());
        category.SetDetail("Errors", () => string.Concat(loadingErrors
            .OrderBy(pair => pair.Key.Registry)
            .ThenBy(pair => pair.Key.Identifier)
            .Select(pair => "\n\t\t" + pair.Key.Registry + "/" + pair.Key.Identifier + ": " + pair.Value.Message)));
        return new ReportedException(report);
    }

    private static void PrintDetails(IDictionary<IResourceKey, Exception> loadingErrors)
    {
        foreach (IGrouping<IResourceKey, KeyValuePair<IResourceKey, Exception>> group in
                 loadingErrors.GroupBy(pair => pair.Key.Registry).OrderBy(group => group.Key))
        {
            Console.Error.WriteLine("> Errors in registry " + group.Key + ":");
            foreach (KeyValuePair<IResourceKey, Exception> pair in group.OrderBy(pair => pair.Key.Identifier))
            {
                Console.Error.WriteLine(">> Errors in element " + pair.Key.Identifier + ":");
                Console.Error.WriteLine(pair.Value);
            }
        }
    }
}