namespace MinecraftDotNet.Core;

/// <summary>
/// A map from values to numeric ids. Port of the Java 26.3
/// <c>net.minecraft.core.IdMap</c>.
/// </summary>
public interface IdMap<T> : IEnumerable<T>
    where T : class
{
    public const int Default = -1;

    int GetId(T? thing);

    T? ById(int id);

    T ByIdOrThrow(int id) =>
        ById(id) ?? throw new ArgumentException("No value with id " + id);

    int GetIdOrThrow(T value)
    {
        int id = GetId(value);
        if (id == -1)
        {
            throw new ArgumentException("Can't find id for '" + value + "' in map " + this);
        }

        return id;
    }

    int Size();
}

/// <summary>
/// A simple reference-identity id map with explicit and automatic ids.
/// Port of the Java 26.3 <c>net.minecraft.core.IdMapper</c>.
/// </summary>
public class IdMapper<T> : IdMap<T>
    where T : class
{
    private int _nextId;
    private readonly Dictionary<T, int> _toId = new(ReferenceEqualityComparer.Instance);
    private readonly List<T?> _idToValue = new();

    public IdMapper()
        : this(512)
    {
    }

    public IdMapper(int expectedSize)
    {
        _idToValue.Capacity = expectedSize;
    }

    public void AddMapping(T thing, int id)
    {
        ArgumentNullException.ThrowIfNull(thing);
        _toId[thing] = id;
        while (_idToValue.Count <= id)
        {
            _idToValue.Add(null);
        }

        _idToValue[id] = thing;
        if (_nextId <= id)
        {
            _nextId = id + 1;
        }
    }

    public void Add(T thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        AddMapping(thing, _nextId);
    }

    public int GetId(T? thing) =>
        thing is not null && _toId.TryGetValue(thing, out int id) ? id : -1;

    public T? ById(int id) =>
        id >= 0 && id < _idToValue.Count ? _idToValue[id] : null;

    public IEnumerator<T> GetEnumerator()
    {
        foreach (T? value in _idToValue)
        {
            if (value is not null)
            {
                yield return value;
            }
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(int id) => ById(id) is not null;

    public int Size() => _toId.Count;
}

/// <summary>
/// Adapters that make Java's <see cref="IdMap{T}"/> default methods available
/// on concrete implementers. C# default interface methods are not visible on
/// class references.
/// </summary>
public static class IdMapExtensions
{
    public static T ByIdOrThrow<T>(this IdMap<T> map, int id)
        where T : class =>
        ((IdMap<T>)map).ByIdOrThrow(id);

    public static int GetIdOrThrow<T>(this IdMap<T> map, T value)
        where T : class =>
        ((IdMap<T>)map).GetIdOrThrow(value);
}
