namespace MinecraftDotNet.Util;

/// <summary>
/// An entry with required and optional dependencies on other keys.
/// Port of the Java 26.3 <c>net.minecraft.util.DependencySorter.Entry</c>.
/// </summary>
public interface IDependencyEntry<K>
{
    void VisitRequiredDependencies(Action<K> output);

    void VisitOptionalDependencies(Action<K> output);
}

/// <summary>
/// Orders values so that dependencies come before their dependents. Port of the
/// Java 26.3 <c>net.minecraft.util.DependencySorter</c>.
/// </summary>
public sealed class DependencySorter<K, V>
    where K : notnull
    where V : IDependencyEntry<K>
{
    private readonly Dictionary<K, V> _contents = new();

    public DependencySorter<K, V> AddEntry(K id, V value)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(value);
        _contents[id] = value;
        return this;
    }

    public void OrderByDependencies(Action<K, V> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        var directDependencies = new Dictionary<K, HashSet<K>>();
        foreach (KeyValuePair<K, V> pair in _contents)
        {
            V value = pair.Value;
            value.VisitRequiredDependencies(dependency =>
                AddDependencyIfNotCyclic(directDependencies, pair.Key, dependency));
        }

        foreach (KeyValuePair<K, V> pair in _contents)
        {
            V value = pair.Value;
            value.VisitOptionalDependencies(dependency =>
                AddDependencyIfNotCyclic(directDependencies, pair.Key, dependency));
        }

        var visited = new HashSet<K>();
        foreach (K key in _contents.Keys.ToList())
        {
            VisitDependenciesAndElement(directDependencies, visited, key, output);
        }
    }

    private static void AddDependencyIfNotCyclic(
        Dictionary<K, HashSet<K>> directDependencies,
        K from,
        K to)
    {
        ArgumentNullException.ThrowIfNull(to);
        if (IsCyclic(directDependencies, from, to))
        {
            return;
        }

        if (!directDependencies.TryGetValue(from, out HashSet<K>? dependencies))
        {
            dependencies = new HashSet<K>();
            directDependencies.Add(from, dependencies);
        }

        dependencies.Add(to);
    }

    private static bool IsCyclic(
        Dictionary<K, HashSet<K>> directDependencies,
        K from,
        K to)
    {
        if (!directDependencies.TryGetValue(to, out HashSet<K>? dependencies))
        {
            return false;
        }

        return dependencies.Contains(from)
            || dependencies.Any(dependency => IsCyclic(directDependencies, from, dependency));
    }

    private void VisitDependenciesAndElement(
        Dictionary<K, HashSet<K>> directDependencies,
        HashSet<K> visited,
        K key,
        Action<K, V> output)
    {
        if (!visited.Add(key))
        {
            return;
        }

        if (directDependencies.TryGetValue(key, out HashSet<K>? dependencies))
        {
            foreach (K dependency in dependencies)
            {
                VisitDependenciesAndElement(directDependencies, visited, dependency, output);
            }
        }

        if (_contents.TryGetValue(key, out V? value))
        {
            output(key, value);
        }
    }
}
