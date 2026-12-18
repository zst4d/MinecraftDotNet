using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core.Registries;

/// <summary>Static entry points for <see cref="PatchedRegistry{T}"/>.</summary>
public static class PatchedRegistry
{
    /// <summary>Java <c>PatchedRegistry.applyPatches</c>.</summary>
    public static HolderLookup.Provider ApplyPatches(
        HolderLookup.Provider context,
        HolderLookup.Provider baseRegistries,
        HolderLookup.Provider patchRegistries,
        Cloner.Factory clonerFactory,
        RegistrySetBuilder.RegistryKeySet registriesToClone)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(baseRegistries);
        ArgumentNullException.ThrowIfNull(patchRegistries);
        ArgumentNullException.ThrowIfNull(clonerFactory);
        ArgumentNullException.ThrowIfNull(registriesToClone);
        var resultHolder = new ProviderBox();
        var lazyFullRegistries = new List<HolderLookup.IRegistryLookup>();
        foreach (RegistrySetBuilder.RegistryDeclaration declaration in registriesToClone.Declarations)
        {
            lazyFullRegistries.Add(declaration.CreatePatched(
                baseRegistries,
                patchRegistries,
                clonerFactory,
                () => resultHolder.Value
                    ?? throw new InvalidOperationException("Patched registry provider is not ready")));
        }

        HolderLookup.Provider result = HolderLookup.CreateProvider(
            context.ListRegistries().Concat(lazyFullRegistries));
        resultHolder.Value = result;
        return result;
    }

    private sealed class ProviderBox
    {
        public HolderLookup.Provider? Value { get; set; }
    }
}

/// <summary>
/// A lazy lookup for a registry patched over a base registry. Port of the Java
/// 26.3 <c>net.minecraft.core.registries.PatchedRegistry</c>.
/// </summary>
public class PatchedRegistry<T> : HolderLookup.RegistryLookup<T>
    where T : class
{
    private readonly ResourceKey<Registry<T>> _key;
    private readonly Lifecycle _lifecycle;
    private readonly Dictionary<ResourceKey<T>, Holder<T>.Reference> _entries = new();

    private PatchedRegistry(ResourceKey<Registry<T>> key, Lifecycle lifecycle)
    {
        _key = key;
        _lifecycle = lifecycle;
    }

    public ResourceKey<Registry<T>> Key() => _key;

    public Lifecycle RegistryLifecycle() => _lifecycle;

    public IEnumerable<Holder<T>.Reference> ListElements() => _entries.Values;

    public Holder<T>.Reference? Get(ResourceKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _entries.TryGetValue(id, out Holder<T>.Reference? holder) ? holder : null;
    }

    public IEnumerable<HolderSet<T>.Named> ListTags() =>
        throw new NotSupportedException("Tags cloning is not supported");

    public HolderSet<T>.Named? Get(TagKey<T> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return HolderSet.EmptyNamed(this, id);
    }

    internal static PatchedRegistry<T> CreateLazyFullPatchedRegistries(
        ResourceKey<Registry<T>> registryKey,
        Cloner.Factory clonerFactory,
        HolderLookup.Provider baseProvider,
        HolderLookup.Provider patchProvider,
        Func<HolderLookup.Provider> clonedRegistriesProvider)
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        ArgumentNullException.ThrowIfNull(clonerFactory);
        ArgumentNullException.ThrowIfNull(baseProvider);
        ArgumentNullException.ThrowIfNull(patchProvider);
        ArgumentNullException.ThrowIfNull(clonedRegistriesProvider);
        Cloner<T> cloner = clonerFactory.GetCloner(registryKey)
            ?? throw new InvalidOperationException("No cloner for " + registryKey.Identifier);
        HolderLookup.RegistryLookup<T> patchContents = patchProvider.LookupOrThrow(registryKey);
        HolderLookup.RegistryLookup<T> baseContents = baseProvider.LookupOrThrow(registryKey);
        Lifecycle lifecycle = patchContents.RegistryLifecycle().Add(baseContents.RegistryLifecycle());
        var result = new PatchedRegistry<T>(registryKey, lifecycle);

        foreach (Holder<T>.Reference elementHolder in patchContents.ListElements())
        {
            ResourceKey<T> elementKey = elementHolder.Key();
            var holder = new LazyHolder(result, elementKey);
            holder.SetSupplier(() => cloner.Clone(
                elementHolder.Value(),
                patchProvider,
                clonedRegistriesProvider()));
            result._entries[elementKey] = holder;
        }

        foreach (Holder<T>.Reference elementHolder in baseContents.ListElements())
        {
            ResourceKey<T> elementKey = elementHolder.Key();
            if (result._entries.ContainsKey(elementKey))
            {
                continue;
            }

            var holder = new LazyHolder(result, elementKey);
            holder.SetSupplier(() => cloner.Clone(
                elementHolder.Value(),
                baseProvider,
                clonedRegistriesProvider()));
            result._entries[elementKey] = holder;
        }

        return result;
    }

    private sealed class LazyHolder(HolderOwner<T> owner, ResourceKey<T> key)
        : Holder<T>.Reference(owner, key, null)
    {
        private Func<T>? _supplier;

        public void SetSupplier(Func<T> supplier)
        {
            ArgumentNullException.ThrowIfNull(supplier);
            _supplier = supplier;
        }

        protected internal override void BindValue(T value)
        {
            base.BindValue(value);
            _supplier = null;
        }

        public override T Value()
        {
            if (_supplier is not null)
            {
                BindValue(_supplier());
            }

            return base.Value();
        }
    }
}
