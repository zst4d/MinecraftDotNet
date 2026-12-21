using System.Collections;
using MinecraftDotNet.Core.Component;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core;

/// <summary>
/// Default writable registry with ordered numeric ids.
/// Port of the practical subset of the Java 26.3 <c>net.minecraft.core.MappedRegistry</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: registration by key with duplicate key and duplicate value checks,
/// <see cref="Holder{T}.Reference"/> holders, ids in insertion order, lookups by
/// id, identifier, key and value identity, key and entry views, registration
/// info, lifecycle folding, freeze checks, tag binding, registration lookups,
/// random lookup and <c>wrapAsHolder</c>.
/// </para>
/// <para>
/// As in Java 26.3, registered stand-alone holders get their value when the
/// registry is frozen. The temporary holder bridge for values shaped like
/// Java's intrusive block holder binds the holder value at registration, so it
/// stays bound before freeze. Reading an unbound value before <see cref="Freeze"/>
/// throws <see cref="InvalidOperationException"/>. Component lookups are created
/// when the registry freezes. Not ported: synchronization. See
/// <c>docs/COMPATIBILITY.md</c>.
/// </para>
/// </remarks>
public class MappedRegistry<T> : WritableRegistry<T>
    where T : class
{
    private readonly ResourceKey<Registry<T>> _key;
    private readonly List<Holder<T>.Reference> _byId = new(256);
    private readonly Dictionary<T, int> _toId = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Identifier, Holder<T>.Reference> _byLocation = new();
    private readonly Dictionary<ResourceKey<T>, Holder<T>.Reference> _byKey = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<T, Holder<T>.Reference> _byValue = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ResourceKey<T>, RegistrationInfo> _registrationInfos = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<TagKey<T>, HolderSet<T>.Named> _frozenTags = new();
    private Dictionary<TagKey<T>, HolderSet<T>.Named>? _reloadedTags;
    private Lifecycle _registryLifecycle;
    private bool _frozen;
    private bool _tagsBound;
    private Dictionary<T, Holder<T>.Reference>? _unregisteredIntrusiveHolders;
    private DataComponentLookup<T>? _componentLookup;

    public MappedRegistry(ResourceKey<Registry<T>> key, Lifecycle lifecycle)
        : this(key, lifecycle, false)
    {
    }

    public MappedRegistry(
        ResourceKey<Registry<T>> key,
        Lifecycle lifecycle,
        bool intrusiveHolders)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(lifecycle);
        _key = key;
        _registryLifecycle = lifecycle;
        if (intrusiveHolders)
        {
            _unregisteredIntrusiveHolders = new(ReferenceEqualityComparer.Instance);
        }
    }

    public virtual ResourceKey<Registry<T>> Key() => _key;

    public override string ToString() => "Registry[" + _key + " (" + _registryLifecycle + ")]";

    private void ValidateWrite()
    {
        if (_frozen)
        {
            throw new InvalidOperationException("Registry is already frozen");
        }
    }

    private void ValidateWrite(ResourceKey<T>? key)
    {
        if (_frozen)
        {
            throw new InvalidOperationException(
                "Registry is already frozen (trying to add key " + (key?.ToString() ?? "null") + ")");
        }
    }

    public virtual Holder<T>.Reference Register(ResourceKey<T> key, T value, RegistrationInfo registrationInfo)
    {
        ValidateWrite(key);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(registrationInfo);

        if (_byLocation.ContainsKey(key.Identifier))
        {
            throw new InvalidOperationException("Adding duplicate key '" + key + "' to registry");
        }

        if (_byValue.ContainsKey(value))
        {
            throw new InvalidOperationException("Adding duplicate value '" + value + "' to registry");
        }

        Holder<T>.Reference holder;
        if (_unregisteredIntrusiveHolders is not null)
        {
            if (!_unregisteredIntrusiveHolders.Remove(value, out Holder<T>.Reference? intrusiveHolder))
            {
                throw new InvalidOperationException(
                    "Missing intrusive holder for " + key + ":" + value);
            }

            holder = intrusiveHolder;
            holder.BindKey(key);
        }
        else
        {
            holder = _byKey.TryGetValue(key, out Holder<T>.Reference? existing)
                ? existing
                : Holder<T>.Reference.CreateStandAlone(this, key);
        }

        _byKey[key] = holder;
        _byLocation.Add(key.Identifier, holder);
        _byValue.Add(value, holder);
        int newId = _byId.Count;
        _byId.Add(holder);
        _toId.Add(value, newId);
        _registrationInfos.Add(key, registrationInfo);
        _registryLifecycle = _registryLifecycle.Add(registrationInfo.Lifecycle);
        if (value is IRegistryHolderAware<T> holderAware)
        {
            // Stand-in for a Java intrusive holder: keep the value bound when
            // the registry adopts the holder.
            holder.BindValue(value);
            holderAware.BindRegistryHolder(holder);
        }

        return holder;
    }

    /// <summary>Convenience overload using <see cref="RegistrationInfo.BuiltIn"/>.</summary>
    public Holder<T>.Reference Register(ResourceKey<T> key, T value) =>
        Register(key, value, RegistrationInfo.BuiltIn);

    public void BindTags(IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> pendingTags)
    {
        ArgumentNullException.ThrowIfNull(pendingTags);
        ValidateWrite();
        foreach (KeyValuePair<TagKey<T>, List<Holder<T>>> pair in pendingTags)
        {
            GetOrCreateTagForRegistration(pair.Key).Bind(pair.Value);
        }
    }

    public void BindAllTagsToEmpty()
    {
        ValidateWrite();
        foreach (HolderSet<T>.Named tag in _frozenTags.Values)
        {
            tag.Bind(Array.Empty<Holder<T>>());
        }
    }

    public virtual Identifier? GetKey(T thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return _byValue.TryGetValue(thing, out Holder<T>.Reference? holder) ? holder.Key().Identifier : null;
    }

    public virtual ResourceKey<T>? GetResourceKey(T thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return _byValue.TryGetValue(thing, out Holder<T>.Reference? holder) ? holder.Key() : null;
    }

    public virtual int GetId(T? thing)
    {
        if (thing is null)
        {
            return -1;
        }

        return _toId.TryGetValue(thing, out int id) ? id : -1;
    }

    public virtual T? GetValue(ResourceKey<T>? key)
    {
        if (key is null)
        {
            return null;
        }

        return _byKey.TryGetValue(key, out Holder<T>.Reference? holder) ? holder.Value() : null;
    }

    public virtual T? GetValue(Identifier? key)
    {
        if (key is null)
        {
            return null;
        }

        return _byLocation.TryGetValue(key, out Holder<T>.Reference? holder) ? holder.Value() : null;
    }

    public T GetValueOrThrow(ResourceKey<T> key)
    {
        ArgumentNullException.ThrowIfNull(key);
        T? value = GetValue(key);
        if (value is null)
        {
            throw new InvalidOperationException("Missing key in " + _key + ": " + key);
        }

        return value;
    }

    public virtual T? ById(int id) =>
        id >= 0 && id < _byId.Count ? _byId[id].Value() : null;

    public virtual Holder<T>.Reference? Get(int id) =>
        id >= 0 && id < _byId.Count ? _byId[id] : null;

    public virtual Holder<T>.Reference? Get(Identifier id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _byLocation.TryGetValue(id, out Holder<T>.Reference? holder) ? holder : null;
    }

    public virtual Holder<T>.Reference? Get(ResourceKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _byKey.TryGetValue(id, out Holder<T>.Reference? holder) ? holder : null;
    }

    public virtual Holder<T>.Reference? GetAny() =>
        _byId.Count == 0 ? null : _byId[0];

    public Holder<T> WrapAsHolder(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return _byValue.TryGetValue(value, out Holder<T>.Reference? holder)
            ? holder
            : Holder.Direct(value);
    }

    public int Size() => _byKey.Count;

    public bool IsEmpty() => _byKey.Count == 0;

    public virtual RegistrationInfo? GetRegistrationInfo(ResourceKey<T> element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return _registrationInfos.TryGetValue(element, out RegistrationInfo? info) ? info : null;
    }

    public Lifecycle RegistryLifecycle() => _registryLifecycle;

    public virtual Holder<T>.Reference? GetRandom(RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(random);
        return MinecraftDotNet.Util.Util.GetRandomSafe(_byId, random);
    }

    public bool ContainsKey(Identifier key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _byLocation.ContainsKey(key);
    }

    public bool ContainsKey(ResourceKey<T> key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _byKey.ContainsKey(key);
    }

    public IReadOnlySet<Identifier> KeySet() => new ReadOnlySetView<Identifier>(_byLocation.Keys);

    public IReadOnlySet<ResourceKey<T>> RegistryKeySet() =>
        new ReadOnlySetView<ResourceKey<T>>(_byKey.Keys);

    public IEnumerable<KeyValuePair<ResourceKey<T>, T>> EntrySet()
    {
        foreach (KeyValuePair<ResourceKey<T>, Holder<T>.Reference> pair in _byKey)
        {
            yield return new KeyValuePair<ResourceKey<T>, T>(pair.Key, pair.Value.Value());
        }
    }

    public IEnumerable<Holder<T>.Reference> ListElements() => _byId;

    public HolderSet<T>.Named? Get(TagKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!_tagsBound)
        {
            throw new InvalidOperationException("Tags not bound, trying to access " + id);
        }

        return CurrentTags().TryGetValue(id, out HolderSet<T>.Named? tag) ? tag : null;
    }

    public IEnumerable<HolderSet<T>.Named> ListTags()
    {
        if (!_tagsBound)
        {
            throw new InvalidOperationException("Tags not bound");
        }

        return CurrentTags().Values;
    }

    private Dictionary<TagKey<T>, HolderSet<T>.Named> CurrentTags() =>
        _reloadedTags ?? _frozenTags;

    public HolderGetter<T> CreateRegistrationLookup()
    {
        ValidateWrite();
        return new RegistrationLookup(this);
    }

    public virtual DataComponentLookup<T> ComponentLookup() =>
        _componentLookup ?? throw new InvalidOperationException("Registry not frozen yet");

    private Holder<T>.Reference GetOrCreateHolderOrThrow(ResourceKey<T> key)
    {
        if (_byKey.TryGetValue(key, out Holder<T>.Reference? existing))
        {
            return existing;
        }

        if (_unregisteredIntrusiveHolders is not null)
        {
            throw new InvalidOperationException("This registry can't create new holders without value");
        }

        ValidateWrite(key);
        var holder = Holder<T>.Reference.CreateStandAlone(this, key);
        _byKey.Add(key, holder);
        return holder;
    }

    public Holder<T>.Reference CreateIntrusiveHolder(T value)
    {
        if (_unregisteredIntrusiveHolders is null)
        {
            throw new InvalidOperationException("This registry can't create intrusive holders");
        }

        ValidateWrite();
        ArgumentNullException.ThrowIfNull(value);
        if (!_unregisteredIntrusiveHolders.TryGetValue(value, out Holder<T>.Reference? holder))
        {
            holder = Holder<T>.Reference.CreateIntrusive(this, value);
            _unregisteredIntrusiveHolders.Add(value, holder);
        }

        return holder;
    }

    private HolderSet<T>.Named GetOrCreateTagForRegistration(TagKey<T> tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (_frozenTags.TryGetValue(tag, out HolderSet<T>.Named? existing))
        {
            return existing;
        }

        HolderSet<T>.Named named = CreateTag(tag);
        _frozenTags.Add(tag, named);
        return named;
    }

    private HolderSet<T>.Named CreateTag(TagKey<T> tag) => new(this, tag);

    public virtual Registry<T> Freeze()
    {
        if (_frozen)
        {
            return this;
        }

        _frozen = true;
        foreach (KeyValuePair<T, Holder<T>.Reference> pair in _byValue)
        {
            pair.Value.BindValue(pair.Key);
        }

        List<Identifier> unboundEntries = _byKey
            .Where(static pair => !pair.Value.IsBound())
            .Select(static pair => pair.Key.Identifier)
            .OrderBy(static id => id)
            .ToList();
        if (unboundEntries.Count > 0)
        {
            throw new InvalidOperationException(
                "Unbound values in registry " + _key + ": " + JoinIdentifiers(unboundEntries));
        }

        if (_unregisteredIntrusiveHolders is not null)
        {
            if (_unregisteredIntrusiveHolders.Count > 0)
            {
                throw new InvalidOperationException(
                    "Some intrusive holders were not registered: [" +
                    string.Join(", ", _unregisteredIntrusiveHolders.Values) + "]");
            }

            _unregisteredIntrusiveHolders = null;
        }

        if (_tagsBound)
        {
            throw new InvalidOperationException("Tags already present before freezing");
        }

        List<Identifier> unboundTags = _frozenTags
            .Where(static pair => !pair.Value.IsBound())
            .Select(static pair => pair.Key.Location)
            .OrderBy(static id => id)
            .ToList();
        if (unboundTags.Count > 0)
        {
            throw new InvalidOperationException(
                "Unbound tags in registry " + _key + ": " + JoinIdentifiers(unboundTags));
        }

        _componentLookup = new DataComponentLookup<T>(_byId);
        _tagsBound = true;
        RefreshTagsInHolders();
        return this;
    }

    private void RefreshTagsInHolders()
    {
        var tagsForElement = new Dictionary<Holder<T>.Reference, List<TagKey<T>>>(ReferenceEqualityComparer.Instance);
        foreach (Holder<T>.Reference holder in _byKey.Values)
        {
            tagsForElement.Add(holder, new List<TagKey<T>>());
        }

        foreach (KeyValuePair<TagKey<T>, HolderSet<T>.Named> tag in CurrentTags())
        {
            foreach (Holder<T> value in tag.Value)
            {
                if (!value.CanSerializeIn(this))
                {
                    throw new InvalidOperationException(
                        "Can't create named set " + tag.Key + " containing value " + value +
                        " from outside registry " + this);
                }

                if (value is not Holder<T>.Reference reference)
                {
                    throw new InvalidOperationException(
                        "Found direct holder " + value + " value in tag " + tag.Key);
                }

                tagsForElement[reference].Add(tag.Key);
            }
        }

        foreach (KeyValuePair<Holder<T>.Reference, List<TagKey<T>>> pair in tagsForElement)
        {
            pair.Key.BindTags(pair.Value);
        }
    }

    private static string JoinIdentifiers(List<Identifier> identifiers) =>
        "[" + string.Join(", ", identifiers) + "]";

    public virtual Registry.IPendingTags? LoadPendingTags(ResourceManager manager) =>
        TagLoader.LoadPendingTags(manager, this);

    public virtual Registry.PendingTags<T> PrepareTagReload(TagLoader.LoadResult<T> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        if (!_frozen)
        {
            throw new InvalidOperationException("Invalid method used for tag loading");
        }

        var pendingTags = new Dictionary<TagKey<T>, HolderSet<T>.Named>();
        var pendingContents = new Dictionary<TagKey<T>, List<Holder<T>>>();
        foreach (KeyValuePair<TagKey<T>, List<Holder<T>>> pair in tags.Tags)
        {
            if (!_frozenTags.TryGetValue(pair.Key, out HolderSet<T>.Named? tagToAdd))
            {
                tagToAdd = CreateTag(pair.Key);
            }

            pendingTags.Add(pair.Key, tagToAdd);
            pendingContents.Add(pair.Key, new List<Holder<T>>(pair.Value));
        }

        var patchedLookup = new PendingTagLookup(this, pendingTags);
        return new PendingTagsImpl(this, _key, pendingTags, pendingContents, patchedLookup);
    }

    public IEnumerable<TOps> Keys<TOps>(DynamicOps<TOps> ops)
    {
        ArgumentNullException.ThrowIfNull(ops);
        foreach (Identifier key in KeySet())
        {
            yield return ops.CreateString(key.ToString());
        }
    }

    public IEnumerator<T> GetEnumerator() =>
        _byId.Select(static holder => holder.Value()).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class RegistrationLookup(MappedRegistry<T> registry) : HolderGetter<T>
    {
        public Holder<T>.Reference? Get(ResourceKey<T> id) => registry.GetOrCreateHolderOrThrow(id);

        public HolderSet<T>.Named? Get(TagKey<T> id) => registry.GetOrCreateTagForRegistration(id);
    }

    private sealed class PendingTagLookup(
        MappedRegistry<T> registry,
        IReadOnlyDictionary<TagKey<T>, HolderSet<T>.Named> pendingTags)
        : HolderLookup.RegistryLookupDelegate<T>
    {
        public HolderLookup.RegistryLookup<T> Parent() => registry;

        public HolderSet<T>.Named? Get(TagKey<T> id) =>
            pendingTags.TryGetValue(id, out HolderSet<T>.Named? tag) ? tag : null;

        public IEnumerable<HolderSet<T>.Named> ListTags() => pendingTags.Values;
    }

    private sealed class PendingTagsImpl(
        MappedRegistry<T> registry,
        ResourceKey<Registry<T>> key,
        Dictionary<TagKey<T>, HolderSet<T>.Named> pendingTags,
        Dictionary<TagKey<T>, List<Holder<T>>> pendingContents,
        HolderLookup.RegistryLookup<T> lookup) : Registry.PendingTags<T>
    {
        public ResourceKey<Registry<T>> Key() => key;

        public int Size() => pendingContents.Count;

        public HolderLookup.RegistryLookup<T> Lookup() => lookup;

        public void Apply()
        {
            foreach (KeyValuePair<TagKey<T>, HolderSet<T>.Named> pair in pendingTags)
            {
                List<Holder<T>> values = pendingContents.TryGetValue(pair.Key, out List<Holder<T>>? list)
                    ? list
                    : new List<Holder<T>>();
                pair.Value.Bind(values);
            }

            registry._reloadedTags = new Dictionary<TagKey<T>, HolderSet<T>.Named>(pendingTags);
            registry.RefreshTagsInHolders();
        }
    }
}

/// <summary>Read-only live set view over a dictionary key collection.</summary>
internal sealed class ReadOnlySetView<T> : IReadOnlySet<T>
    where T : notnull
{
    private readonly ICollection<T> _source;

    public ReadOnlySetView(ICollection<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
    }

    public int Count => _source.Count;

    public bool Contains(T item) => _source.Contains(item);

    public IEnumerator<T> GetEnumerator() => _source.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool IsProperSubsetOf(IEnumerable<T> other) => AsSet().IsProperSubsetOf(other);

    public bool IsProperSupersetOf(IEnumerable<T> other) => AsSet().IsProperSupersetOf(other);

    public bool IsSubsetOf(IEnumerable<T> other) => AsSet().IsSubsetOf(other);

    public bool IsSupersetOf(IEnumerable<T> other) => AsSet().IsSupersetOf(other);

    public bool Overlaps(IEnumerable<T> other) => AsSet().Overlaps(other);

    public bool SetEquals(IEnumerable<T> other) => AsSet().SetEquals(other);

    private HashSet<T> AsSet() => new(_source);
}
