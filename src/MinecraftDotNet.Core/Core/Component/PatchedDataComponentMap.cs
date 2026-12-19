using System.Collections;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// A mutable component map layered over an immutable prototype.
/// Port of the Java 26.3 <c>net.minecraft.core.component.PatchedDataComponentMap</c>.
/// </summary>
public sealed class PatchedDataComponentMap : DataComponentMap, IEquatable<PatchedDataComponentMap>
{
    private readonly DataComponentMap _prototype;
    private Dictionary<DataComponentType, object?> _patch;
    private bool _copyOnWrite;

    public PatchedDataComponentMap(DataComponentMap prototype)
        : this(prototype, new Dictionary<DataComponentType, object?>(), true)
    {
    }

    private PatchedDataComponentMap(
        DataComponentMap prototype,
        Dictionary<DataComponentType, object?> patch,
        bool copyOnWrite)
    {
        ArgumentNullException.ThrowIfNull(prototype);
        ArgumentNullException.ThrowIfNull(patch);
        _prototype = prototype;
        _patch = patch;
        _copyOnWrite = copyOnWrite;
    }

    public static PatchedDataComponentMap FromPatch(DataComponentMap prototype, DataComponentPatch patch)
    {
        ArgumentNullException.ThrowIfNull(prototype);
        ArgumentNullException.ThrowIfNull(patch);
        if (IsPatchSanitized(prototype, patch.RawMap))
        {
            return new PatchedDataComponentMap(prototype, patch.RawMap, true);
        }

        var map = new PatchedDataComponentMap(prototype);
        map.ApplyPatch(patch);
        return map;
    }

    private static bool IsPatchSanitized(
        DataComponentMap prototype,
        IReadOnlyDictionary<DataComponentType, object?> patch)
    {
        foreach (KeyValuePair<DataComponentType, object?> entry in patch)
        {
            object? defaultValue = prototype.GetUntyped(entry.Key);
            object? value = entry.Value;
            if (Equals(value, defaultValue))
            {
                return false;
            }

            if (Removed.IsRemoved(value) && defaultValue is null)
            {
                return false;
            }
        }

        return true;
    }

    public object? GetUntyped(DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return DataComponentPatch.GetUntypedFromPatchAndPrototype(_patch, _prototype, type);
    }

    public bool HasNonDefault(DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _patch.ContainsKey(type);
    }

    public Optional<T> Set<T>(DataComponentType<T> type, T? value)
    {
        ArgumentNullException.ThrowIfNull(type);
        EnsureMapOwnership();

        object? defaultValue = _prototype.GetUntyped(type);
        object? boxedValue = value;
        object? lastValue;
        bool hadPrevious;
        if (Equals(boxedValue, defaultValue))
        {
            hadPrevious = _patch.Remove(type, out lastValue);
        }
        else
        {
            hadPrevious = _patch.TryGetValue(type, out lastValue);
            _patch[type] = Removed.NullToRemoved(boxedValue);
        }

        object? oldValue = hadPrevious ? Removed.RemovedToNull(lastValue) : defaultValue;
        if (hadPrevious && oldValue is null)
        {
            oldValue = defaultValue;
        }

        return oldValue is null ? Optional<T>.Empty : Optional<T>.Of((T)oldValue);
    }

    public Optional<T> Set<T>(TypedDataComponent<T> value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Set(value.Type, value.Value);
    }

    public Optional<T> Remove<T>(DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(type);
        EnsureMapOwnership();

        object? defaultValue = _prototype.GetUntyped(type);
        object? lastValue = null;
        if (defaultValue is not null)
        {
            if (_patch.TryGetValue(type, out object? previous))
            {
                lastValue = previous;
            }

            _patch[type] = Removed.Instance;
        }
        else if (_patch.Remove(type, out object? previous))
        {
            lastValue = previous;
        }

        object? oldValue = lastValue is not null ? Removed.RemovedToNull(lastValue) : defaultValue;
        return oldValue is null ? Optional<T>.Empty : Optional<T>.Of((T)oldValue);
    }

    public void ApplyPatch(DataComponentPatch patch)
    {
        ArgumentNullException.ThrowIfNull(patch);
        EnsureMapOwnership();
        foreach (KeyValuePair<DataComponentType, object?> entry in patch.RawMap)
        {
            ApplyPatch(entry.Key, entry.Value);
        }
    }

    private void ApplyPatch(DataComponentType type, object? value)
    {
        object? defaultValue = _prototype.GetUntyped(type);
        if (Removed.IsNotRemoved(value))
        {
            if (Equals(value, defaultValue))
            {
                _patch.Remove(type);
            }
            else
            {
                _patch[type] = value;
            }
        }
        else if (defaultValue is not null)
        {
            _patch[type] = Removed.Instance;
        }
        else
        {
            _patch.Remove(type);
        }
    }

    public void RestorePatch(DataComponentPatch patch)
    {
        ArgumentNullException.ThrowIfNull(patch);
        EnsureMapOwnership();
        _patch.Clear();
        foreach (KeyValuePair<DataComponentType, object?> entry in patch.RawMap)
        {
            _patch[entry.Key] = entry.Value;
        }
    }

    public void ClearPatch()
    {
        EnsureMapOwnership();
        _patch.Clear();
    }

    public void SetAll(DataComponentMap components)
    {
        ArgumentNullException.ThrowIfNull(components);
        foreach (ITypedDataComponent entry in components)
        {
            entry.ApplyTo(this);
        }
    }

    private void EnsureMapOwnership()
    {
        if (_copyOnWrite)
        {
            _patch = new Dictionary<DataComponentType, object?>(_patch);
            _copyOnWrite = false;
        }
    }

    public IReadOnlySet<DataComponentType> KeySet()
    {
        if (_patch.Count == 0)
        {
            return _prototype.KeySet();
        }

        var components = new HashSet<DataComponentType>(_prototype.KeySet());
        foreach (KeyValuePair<DataComponentType, object?> entry in _patch)
        {
            if (Removed.IsNotRemoved(entry.Value))
            {
                components.Add(entry.Key);
            }
            else
            {
                components.Remove(entry.Key);
            }
        }

        return components;
    }

    public IEnumerator<ITypedDataComponent> GetEnumerator()
    {
        if (_patch.Count == 0)
        {
            return _prototype.GetEnumerator();
        }

        var components = new List<ITypedDataComponent>(_patch.Count + _prototype.Size());
        foreach (KeyValuePair<DataComponentType, object?> entry in _patch)
        {
            if (Removed.IsNotRemoved(entry.Value))
            {
                components.Add(entry.Key.CreateTypedComponent(entry.Value));
            }
        }

        foreach (ITypedDataComponent component in _prototype)
        {
            if (!_patch.ContainsKey(component.Type))
            {
                components.Add(component);
            }
        }

        return components.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public int Size()
    {
        int size = _prototype.Size();
        foreach (KeyValuePair<DataComponentType, object?> entry in _patch)
        {
            bool inPatch = Removed.IsNotRemoved(entry.Value);
            bool inPrototype = _prototype.Has(entry.Key);
            if (inPatch != inPrototype)
            {
                size += inPatch ? 1 : -1;
            }
        }

        return size;
    }

    public DataComponentPatch AsPatch()
    {
        if (_patch.Count == 0)
        {
            return DataComponentPatch.EMPTY;
        }

        _copyOnWrite = true;
        return new DataComponentPatch(_patch);
    }

    public PatchedDataComponentMap Copy()
    {
        _copyOnWrite = true;
        return new PatchedDataComponentMap(_prototype, _patch, true);
    }

    public DataComponentMap ToImmutableMap() =>
        _patch.Count == 0 ? _prototype : Copy();

    public bool Equals(PatchedDataComponentMap? other) =>
        other is not null &&
        _prototype.Equals(other._prototype) &&
        ComponentMaps.DictionaryEquals(_patch, other._patch);

    public override bool Equals(object? obj) => Equals(obj as PatchedDataComponentMap);

    public override int GetHashCode() =>
        unchecked(_prototype.GetHashCode() + ComponentMaps.DictionaryHashCode(_patch) * 31);

    public override string ToString() =>
        "{" + string.Join(", ", this.Select(static component => component.ToString())) + "}";
}
