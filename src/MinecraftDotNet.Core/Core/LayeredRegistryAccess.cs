using MinecraftDotNet.Resources;

namespace MinecraftDotNet.Core;

/// <summary>
/// A stack of registry access layers. Port of the Java 26.3
/// <c>net.minecraft.core.LayeredRegistryAccess</c>.
/// </summary>
public class LayeredRegistryAccess<T>
{
    private readonly IReadOnlyList<T> _keys;
    private readonly IReadOnlyList<RegistryAccess.Frozen> _values;
    private readonly RegistryAccess.Frozen _composite;

    public LayeredRegistryAccess(IReadOnlyList<T> keys)
        : this(keys, CreateEmptyLayers(keys))
    {
    }

    private LayeredRegistryAccess(
        IReadOnlyList<T> keys,
        IReadOnlyList<RegistryAccess.Frozen> values)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(values);
        _keys = keys.ToArray();
        _values = values.ToArray();
        foreach (T key in _keys)
        {
            ArgumentNullException.ThrowIfNull(key);
        }

        foreach (RegistryAccess.Frozen value in _values)
        {
            ArgumentNullException.ThrowIfNull(value);
        }

        _composite = new RegistryAccess.ImmutableRegistryAccess(CollectRegistries(_values)).Freeze();
    }

    private static IReadOnlyList<RegistryAccess.Frozen> CreateEmptyLayers(IReadOnlyList<T> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var layers = new RegistryAccess.Frozen[keys.Count];
        Array.Fill(layers, RegistryAccess.Empty);
        return layers;
    }

    private int GetLayerIndexOrThrow(T layer)
    {
        for (int i = 0; i < _keys.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(_keys[i], layer))
            {
                return i;
            }
        }

        throw new InvalidOperationException(
            "Can't find " + layer + " inside [" + string.Join(", ", _keys) + "]");
    }

    public RegistryAccess.Frozen GetLayer(T layer) =>
        _values[GetLayerIndexOrThrow(layer)];

    /// <summary>Java <c>getAccessForLoading(forLayer)</c>.</summary>
    public RegistryAccess.Frozen GetAccessForLoading(T forLayer)
    {
        int index = GetLayerIndexOrThrow(forLayer);
        return GetCompositeAccessForLayers(0, index);
    }

    /// <summary>Java <c>getAccessFrom(forLayer)</c>.</summary>
    public RegistryAccess.Frozen GetAccessFrom(T forLayer)
    {
        int index = GetLayerIndexOrThrow(forLayer);
        return GetCompositeAccessForLayers(index, _values.Count);
    }

    private RegistryAccess.Frozen GetCompositeAccessForLayers(int from, int to)
    {
        var layers = new List<RegistryAccess>(to - from);
        for (int i = from; i < to; i++)
        {
            layers.Add(_values[i]);
        }

        return new RegistryAccess.ImmutableRegistryAccess(CollectRegistries(layers)).Freeze();
    }

    public LayeredRegistryAccess<T> ReplaceFrom(
        T fromLayer,
        params RegistryAccess.Frozen[] layers) =>
        ReplaceFrom(fromLayer, (IReadOnlyList<RegistryAccess.Frozen>)layers);

    public LayeredRegistryAccess<T> ReplaceFrom(
        T fromLayer,
        IReadOnlyList<RegistryAccess.Frozen> layers)
    {
        ArgumentNullException.ThrowIfNull(layers);
        int index = GetLayerIndexOrThrow(fromLayer);
        if (layers.Count > _values.Count - index)
        {
            throw new InvalidOperationException("Too many values to replace");
        }

        var newValues = new List<RegistryAccess.Frozen>(_values.Count);
        for (int i = 0; i < index; i++)
        {
            newValues.Add(_values[i]);
        }

        newValues.AddRange(layers);
        while (newValues.Count < _values.Count)
        {
            newValues.Add(RegistryAccess.Empty);
        }

        return new LayeredRegistryAccess<T>(_keys, newValues);
    }

    public RegistryAccess.Frozen CompositeAccess() => _composite;

    private static List<RegistryAccess.RegistryEntry> CollectRegistries(
        IEnumerable<RegistryAccess> registries)
    {
        var result = new Dictionary<Identifier, RegistryAccess.RegistryEntry>();
        foreach (RegistryAccess access in registries)
        {
            foreach (RegistryAccess.RegistryEntry entry in access.Registries())
            {
                if (!result.TryAdd(entry.Key.Identifier, entry))
                {
                    throw new InvalidOperationException("Duplicated registry " + entry.Key);
                }
            }
        }

        return result.Values.ToList();
    }
}
