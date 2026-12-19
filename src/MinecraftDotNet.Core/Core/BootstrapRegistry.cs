using MinecraftDotNet.Core;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// A temporary registry lookup used during registry bootstrap.
/// Port of the Java 26.3 <c>net.minecraft.core.registries.BootstrapRegistry</c>.
/// Before <see cref="Freeze"/>, lookups create stand-alone holders and empty
/// named tags on demand, and listings throw. After freezing, lookups read a
/// snapshot and removal throws.
/// </summary>
public class BootstrapRegistry<T> : HolderLookup.RegistryLookup<T>
    where T : class
{
    private readonly ResourceKey<Registry<T>> _key;
    private readonly Lifecycle _lifecycle;
    private IStorage _storage;

    public BootstrapRegistry(ResourceKey<Registry<T>> key, Lifecycle lifecycle)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(lifecycle);
        _key = key;
        _lifecycle = lifecycle;
        _storage = new RegistrationStorage(this);
    }

    public ResourceKey<Registry<T>> Key() => _key;

    public Lifecycle RegistryLifecycle() => _lifecycle;

    public void Freeze()
    {
        _storage = _storage.Freeze();
    }

    public void RemoveIf(Func<Holder<T>.Reference, bool> predicate) =>
        _storage.RemoveIf(predicate);

    public Holder<T>.Reference? Get(ResourceKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _storage.Get(id);
    }

    public IEnumerable<Holder<T>.Reference> ListElements() => _storage.ListElements();

    public HolderSet<T>.Named? Get(TagKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _storage.Get(id);
    }

    public IEnumerable<HolderSet<T>.Named> ListTags() => _storage.ListTags();

    private interface IStorage
    {
        IStorage Freeze();

        void RemoveIf(Func<Holder<T>.Reference, bool> predicate);

        Holder<T>.Reference? Get(ResourceKey<T> id);

        IEnumerable<Holder<T>.Reference> ListElements();

        HolderSet<T>.Named? Get(TagKey<T> id);

        IEnumerable<HolderSet<T>.Named> ListTags();
    }

    private sealed class FrozenStorage : IStorage
    {
        private readonly Dictionary<ResourceKey<T>, Holder<T>.Reference> _holders;
        private readonly Dictionary<TagKey<T>, HolderSet<T>.Named> _holderSets;

        public FrozenStorage(
            Dictionary<ResourceKey<T>, Holder<T>.Reference> holders,
            Dictionary<TagKey<T>, HolderSet<T>.Named> holderSets)
        {
            _holders = new Dictionary<ResourceKey<T>, Holder<T>.Reference>(holders);
            _holderSets = new Dictionary<TagKey<T>, HolderSet<T>.Named>(holderSets);
        }

        public IStorage Freeze() => this;

        public void RemoveIf(Func<Holder<T>.Reference, bool> predicate) =>
            throw new NotSupportedException("Registry is already frozen");

        public Holder<T>.Reference? Get(ResourceKey<T> id) =>
            _holders.TryGetValue(id, out Holder<T>.Reference? holder) ? holder : null;

        public IEnumerable<Holder<T>.Reference> ListElements() => _holders.Values;

        public HolderSet<T>.Named? Get(TagKey<T> id) =>
            _holderSets.TryGetValue(id, out HolderSet<T>.Named? tag) ? tag : null;

        public IEnumerable<HolderSet<T>.Named> ListTags() => _holderSets.Values;
    }

    private sealed class RegistrationStorage(BootstrapRegistry<T> owner) : IStorage
    {
        private readonly Dictionary<ResourceKey<T>, Holder<T>.Reference> _holders = new();
        private readonly Dictionary<TagKey<T>, HolderSet<T>.Named> _holderSets = new();

        public IStorage Freeze() => new FrozenStorage(_holders, _holderSets);

        public void RemoveIf(Func<Holder<T>.Reference, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            var removals = new List<ResourceKey<T>>();
            foreach (KeyValuePair<ResourceKey<T>, Holder<T>.Reference> pair in _holders)
            {
                if (predicate(pair.Value))
                {
                    removals.Add(pair.Key);
                }
            }

            foreach (ResourceKey<T> key in removals)
            {
                _holders.Remove(key);
            }
        }

        public Holder<T>.Reference? Get(ResourceKey<T> id)
        {
            if (!_holders.TryGetValue(id, out Holder<T>.Reference? holder))
            {
                holder = Holder<T>.Reference.CreateStandAlone(owner, id);
                _holders.Add(id, holder);
            }

            return holder;
        }

        public IEnumerable<Holder<T>.Reference> ListElements() =>
            throw new NotSupportedException("List is not available during bootstrap");

        public HolderSet<T>.Named? Get(TagKey<T> id)
        {
            if (!_holderSets.TryGetValue(id, out HolderSet<T>.Named? tag))
            {
                tag = HolderSet.EmptyNamed(owner, id);
                _holderSets.Add(id, tag);
            }

            return tag;
        }

        public IEnumerable<HolderSet<T>.Named> ListTags() =>
            throw new NotSupportedException("List is not available during bootstrap");
    }
}
