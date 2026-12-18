using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Data.WorldGen;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core;

/// <summary>
/// Builds a registry provider from bootstrap callbacks. Partial port of the
/// Java 26.3 <c>net.minecraft.core.RegistrySetBuilder</c>.
/// Ported: adding single- and multi-registry bootstraps, building a provider
/// from a bootstrap context and building registry patches.
/// </summary>
public class RegistrySetBuilder
{
    private readonly List<IRegistryStub> _entries = new();

    public RegistrySetBuilder Add<T>(ResourceKey<Registry<T>> key, SingleRegistryBootstrap<T> bootstrap)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(bootstrap);
        _entries.Add(new SingleRegistryStub<T>(key, bootstrap));
        return this;
    }

    public RegistrySetBuilder Add(MultiRegistryBootstrap bootstrap)
    {
        ArgumentNullException.ThrowIfNull(bootstrap);
        _entries.Add(new MultiRegistryStub(bootstrap));
        return this;
    }

    public HolderLookup.Provider Build(HolderLookup.Provider context)
    {
        ArgumentNullException.ThrowIfNull(context);
        BuildState state = BuildState.CreateAndApply(context, _entries);
        var bootstrappedRegistries = new List<HolderLookup.IRegistryLookup>(state.BootstrappedRegistries.Count);

        foreach (IBootstrappedRegistryState newRegistry in state.BootstrappedRegistries.Values)
        {
            newRegistry.BindHolders();
            newRegistry.Freeze();
            newRegistry.ErrorOnMissingHolders(state.AddError);
            bootstrappedRegistries.Add(newRegistry.RegistryLookup);
        }

        state.ThrowOnError();
        return BuildProviderWithContext(context, bootstrappedRegistries);
    }

    public PatchedRegistries BuildPatch(
        HolderLookup.Provider context,
        HolderLookup.Provider fallbackProvider,
        Cloner.Factory clonerFactory)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(fallbackProvider);
        ArgumentNullException.ThrowIfNull(clonerFactory);
        List<IResourceKey> missingFromPatch =
            FindRegistriesMissingFromPatch(context, fallbackProvider, _entries);
        var expandedEntries = new List<IRegistryStub>(_entries.Count + missingFromPatch.Count);
        expandedEntries.AddRange(_entries);
        foreach (IResourceKey key in missingFromPatch)
        {
            expandedEntries.Add(new PlaceholderRegistryStub(key, clonerFactory));
        }

        BuildState state = BuildState.CreateAndApply(context, expandedEntries);
        var bootstrappedRegistries = new List<HolderLookup.IRegistryLookup>(state.BootstrappedRegistries.Count);
        foreach (IBootstrappedRegistryState newRegistry in state.BootstrappedRegistries.Values)
        {
            newRegistry.BindHolders();
            newRegistry.ValidatePatchHolders(state.AddError, fallbackProvider);
            newRegistry.Freeze();
            bootstrappedRegistries.Add(newRegistry.RegistryLookup);
        }

        HolderLookup.Provider patchOnlyRegistries = BuildProviderWithContext(context, bootstrappedRegistries);
        state.ThrowOnError();
        HolderLookup.Provider fullPatchedRegistries = EmptyTagLookupWrapper.Wrap(
            PatchedRegistry.ApplyPatches(
                context,
                fallbackProvider,
                patchOnlyRegistries,
                clonerFactory,
                new RegistryKeySet(state.BootstrappedDeclarations)));
        return new PatchedRegistries(fullPatchedRegistries, patchOnlyRegistries);
    }

    private static List<IResourceKey> FindRegistriesMissingFromPatch(
        HolderLookup.Provider contextRegistries,
        HolderLookup.Provider baseRegistries,
        List<IRegistryStub> entries)
    {
        var existingIdentifiers = new HashSet<Identifier>();
        foreach (IRegistryStub entry in entries)
        {
            foreach (RegistryDeclaration declaration in entry.RequiredRegistries())
            {
                existingIdentifiers.Add(declaration.Key.Identifier);
            }
        }

        foreach (IResourceKey key in contextRegistries.ListRegistryKeys())
        {
            existingIdentifiers.Add(key.Identifier);
        }

        var missing = new List<IResourceKey>();
        var seen = new HashSet<Identifier>();
        foreach (IResourceKey key in baseRegistries.ListRegistryKeys())
        {
            if (!existingIdentifiers.Contains(key.Identifier) && seen.Add(key.Identifier))
            {
                missing.Add(key);
            }
        }

        return missing;
    }

    private static HolderLookup.Provider BuildProviderWithContext(
        HolderLookup.Provider context,
        IEnumerable<HolderLookup.IRegistryLookup> newRegistries)
    {
        var lookups = new Dictionary<Identifier, HolderLookup.IRegistryLookup>();
        foreach (HolderLookup.IRegistryLookup contextRegistry in context.ListRegistries())
        {
            lookups[contextRegistry.RegistryKey.Identifier] = EmptyTagLookupWrapper.Wrap(contextRegistry);
        }

        foreach (HolderLookup.IRegistryLookup newRegistry in newRegistries)
        {
            lookups[newRegistry.RegistryKey.Identifier] = EmptyTagLookupWrapper.Wrap(newRegistry);
        }

        return HolderLookup.CreateProvider(lookups.Values);
    }

    /// <summary>
    /// Ordered set of requested registry keys. C# adapter for Java's wildcard
    /// <c>Set&lt;ResourceKey&lt;? extends Registry&lt;?&gt;&gt;&gt;</c>.
    /// </summary>
    public sealed class RegistryKeySet
    {
        private readonly Dictionary<Identifier, RegistryDeclaration> _entries = new();

        public RegistryKeySet()
        {
        }

        internal RegistryKeySet(IEnumerable<RegistryDeclaration> declarations)
        {
            foreach (RegistryDeclaration declaration in declarations)
            {
                _entries.Add(declaration.Key.Identifier, declaration);
            }
        }

        public RegistryKeySet Add<T>(ResourceKey<Registry<T>> key)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(key);
            _entries.TryAdd(key.Identifier, CreateDeclaration(key));
            return this;
        }

        internal IEnumerable<RegistryDeclaration> Declarations => _entries.Values;
    }

    private interface IRegistryStub
    {
        IEnumerable<RegistryDeclaration> RequiredRegistries();

        void Apply(BuildState state);
    }

    internal sealed record RegistryDeclaration(
        IResourceKey Key,
        Func<IBootstrappedRegistryState> CreateState,
        Func<HolderLookup.Provider, HolderLookup.Provider, Cloner.Factory, Func<HolderLookup.Provider>, HolderLookup.IRegistryLookup> CreatePatched);

    private static RegistryDeclaration CreateDeclaration<T>(ResourceKey<Registry<T>> key)
        where T : class =>
        new(
            key,
            () => BootstrappedRegistryState<T>.Create(key, Lifecycle.Stable),
            (baseProvider, patchProvider, clonerFactory, clonedRegistriesProvider) =>
                PatchedRegistry<T>.CreateLazyFullPatchedRegistries(
                    key,
                    clonerFactory,
                    baseProvider,
                    patchProvider,
                    clonedRegistriesProvider));

    private sealed class SingleRegistryStub<T>(
        ResourceKey<Registry<T>> key,
        SingleRegistryBootstrap<T> bootstrap) : IRegistryStub
        where T : class
    {
        public IEnumerable<RegistryDeclaration> RequiredRegistries()
        {
            yield return CreateDeclaration(key);
        }

        public void Apply(BuildState state)
        {
            bootstrap(state.CreateBootstrap(key));
        }
    }

    private sealed class MultiRegistryStub(MultiRegistryBootstrap bootstrap) : IRegistryStub
    {
        public IEnumerable<RegistryDeclaration> RequiredRegistries() =>
            bootstrap.RequestedRegistries().Declarations;

        public void Apply(BuildState state) => bootstrap.Run(state);
    }

    private sealed class PlaceholderRegistryStub(
        IResourceKey key,
        Cloner.Factory clonerFactory) : IRegistryStub
    {
        public IEnumerable<RegistryDeclaration> RequiredRegistries()
        {
            if (clonerFactory.TryGetEntry(key, out Cloner.Factory.IClonerEntry? entry) && entry is not null)
            {
                yield return new RegistryDeclaration(
                    entry.Key,
                    () => new PlaceholderBootstrappedRegistryState(entry.CreateEmptyLookup()),
                    entry.CreatePatchedLookup);
                yield break;
            }

            yield return new RegistryDeclaration(
                key,
                () => new PlaceholderBootstrappedRegistryState(new MissingClonerLookup(key)),
                (_, _, _, _) => throw new InvalidOperationException("No cloner for " + key.Identifier));
        }

        public void Apply(BuildState state)
        {
        }
    }

    private sealed class MissingClonerLookup(IResourceKey key) : HolderLookup.IRegistryLookup
    {
        public IResourceKey RegistryKey => key;

        public Lifecycle RegistryLifecycle() => Lifecycle.Stable;

        public HolderLookup.RegistryLookup<T>? Typed<T>()
            where T : class => null;

        public HolderLookup.IRegistryLookup WrapWithEmptyTags() => this;
    }

    private sealed class PlaceholderBootstrappedRegistryState(HolderLookup.IRegistryLookup registryLookup)
        : IBootstrappedRegistryState
    {
        public HolderLookup.IRegistryLookup RegistryLookup => registryLookup;

        public void BindHolders()
        {
        }

        public void Freeze()
        {
        }

        public void ErrorOnMissingHolders(Action<Exception> addError)
        {
        }

        public void ValidatePatchHolders(Action<Exception> addError, HolderLookup.Provider fallback)
        {
        }
    }

    internal interface IBootstrappedRegistryState
    {
        HolderLookup.IRegistryLookup RegistryLookup { get; }

        void BindHolders();

        void Freeze();

        void ErrorOnMissingHolders(Action<Exception> addError);

        void ValidatePatchHolders(Action<Exception> addError, HolderLookup.Provider fallback);
    }

    private sealed class BootstrappedRegistryState<T> : IBootstrappedRegistryState
        where T : class
    {
        private readonly BootstrapRegistry<T> _registry;
        private readonly Dictionary<ResourceKey<T>, T> _registeredValues = new();

        private BootstrappedRegistryState(BootstrapRegistry<T> registry)
        {
            _registry = registry;
        }

        public HolderLookup.IRegistryLookup RegistryLookup => _registry;

        public static BootstrappedRegistryState<T> Create(
            ResourceKey<Registry<T>> key,
            Lifecycle lifecycle) =>
            new(new BootstrapRegistry<T>(key, lifecycle));

        public BootstrapContext<T> CreateBootstrapContext(BuildState state) =>
            new Context(this, state);

        public void BindHolders()
        {
            foreach (KeyValuePair<ResourceKey<T>, T> pair in _registeredValues)
            {
                Holder<T>.Reference holder = _registry.Get(pair.Key)
                    ?? throw new InvalidOperationException("Missing element " + pair.Key);
                holder.BindValue(pair.Value);
            }
        }

        public void Freeze() => _registry.Freeze();

        public void ErrorOnMissingHolders(Action<Exception> addError)
        {
            foreach (Holder<T>.Reference element in _registry.ListElements())
            {
                if (!element.IsBound())
                {
                    addError(new InvalidOperationException(
                        "No value registered for key " + element.Key().Identifier));
                }
            }
        }

        public void ValidatePatchHolders(Action<Exception> addError, HolderLookup.Provider fallback)
        {
            HolderLookup.RegistryLookup<T> baseRegistry = fallback.LookupOrThrow(_registry.Key());
            _registry.RemoveIf(element =>
            {
                if (element.IsBound())
                {
                    return false;
                }

                if (baseRegistry.Get(element.Key()) is null)
                {
                    addError(new InvalidOperationException(
                        "Value " + element.Key().Identifier +
                        " referenced by patched element is not present in base"));
                }

                return true;
            });
        }

        private sealed class Context(
            BootstrappedRegistryState<T> owner,
            BuildState state) : BootstrapContext<T>
        {
            public Holder<T>.Reference Register(ResourceKey<T> key, T value)
            {
                ArgumentNullException.ThrowIfNull(key);
                ArgumentNullException.ThrowIfNull(value);
                if (owner._registeredValues.TryGetValue(key, out T? previousValue))
                {
                    state.AddError(new InvalidOperationException(
                        "Duplicate registration for " + key + ", new=" + value + ", old=" + previousValue));
                }

                owner._registeredValues[key] = value;
                return owner._registry.Get(key)
                    ?? throw new InvalidOperationException("Missing element " + key);
            }

            public HolderGetter<S> Lookup<S>(ResourceKey<Registry<S>> key)
                where S : class =>
                state.AllRegistries.LookupOrThrow(key);

            public IEnumerable<Holder<S>.Reference> ListContextElements<S>(ResourceKey<Registry<S>> key)
                where S : class =>
                state.ContextRegistries.LookupOrThrow(key).ListElements();
        }
    }

    private sealed class BuildState(
        HolderLookup.Provider contextRegistries,
        HolderLookup.Provider allRegistries,
        Dictionary<Identifier, IBootstrappedRegistryState> bootstrappedRegistries,
        IReadOnlyList<RegistryDeclaration> bootstrappedDeclarations,
        List<Exception> errors) : MultiRegistryBootstrap.BootstrapGetter
    {
        public HolderLookup.Provider ContextRegistries => contextRegistries;

        public HolderLookup.Provider AllRegistries => allRegistries;

        public Dictionary<Identifier, IBootstrappedRegistryState> BootstrappedRegistries => bootstrappedRegistries;

        public IReadOnlyList<RegistryDeclaration> BootstrappedDeclarations => bootstrappedDeclarations;

        public static BuildState CreateAndApply(
            HolderLookup.Provider context,
            List<IRegistryStub> entries)
        {
            BuildState state = Create(context, entries);
            foreach (IRegistryStub entry in entries)
            {
                entry.Apply(state);
            }

            return state;
        }

        private static BuildState Create(
            HolderLookup.Provider context,
            List<IRegistryStub> entries)
        {
            var errors = new List<Exception>();
            var allRegistries = new Dictionary<Identifier, HolderLookup.IRegistryLookup>();
            var bootstrappedRegistries = new Dictionary<Identifier, IBootstrappedRegistryState>();
            var bootstrappedDeclarations = new List<RegistryDeclaration>();
            foreach (HolderLookup.IRegistryLookup contextRegistry in context.ListRegistries())
            {
                AddUniqueRegistry(
                    allRegistries,
                    contextRegistry.RegistryKey,
                    EmptyTagLookupWrapper.Wrap(contextRegistry));
            }

            foreach (RegistryDeclaration declaration in NewRegistryDeclarations(entries))
            {
                IBootstrappedRegistryState newRegistryEntry = declaration.CreateState();
                HolderLookup.IRegistryLookup newRegistry = newRegistryEntry.RegistryLookup;
                bootstrappedRegistries.Add(newRegistry.RegistryKey.Identifier, newRegistryEntry);
                bootstrappedDeclarations.Add(declaration);
                AddUniqueRegistry(allRegistries, newRegistry.RegistryKey, newRegistry);
            }

            return new BuildState(
                context,
                HolderLookup.CreateProvider(allRegistries.Values),
                bootstrappedRegistries,
                bootstrappedDeclarations,
                errors);
        }

        private static void AddUniqueRegistry<TValue>(
            Dictionary<Identifier, TValue> registries,
            IResourceKey key,
            TValue value)
        {
            if (!registries.TryAdd(key.Identifier, value))
            {
                throw new ArgumentException(
                    "Multiple entries with same key: " + key + "=" + value + " and " +
                    key + "=" + registries[key.Identifier]);
            }
        }

        private static IEnumerable<RegistryDeclaration> NewRegistryDeclarations(List<IRegistryStub> entries)
        {
            var seen = new HashSet<Identifier>();
            foreach (IRegistryStub entry in entries)
            {
                foreach (RegistryDeclaration declaration in entry.RequiredRegistries())
                {
                    if (seen.Add(declaration.Key.Identifier))
                    {
                        yield return declaration;
                    }
                }
            }
        }

        public void AddError(Exception error) => errors.Add(error);

        public void ThrowOnError()
        {
            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    "Errors during registry creation",
                    new AggregateException(errors));
            }
        }

        public BootstrapContext<T> CreateBootstrap<T>(ResourceKey<Registry<T>> key)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(key);
            if (!bootstrappedRegistries.TryGetValue(key.Identifier, out IBootstrappedRegistryState? entry)
                || entry is not BootstrappedRegistryState<T> targetRegistry)
            {
                throw new InvalidOperationException("No registry named " + key.Identifier);
            }

            return targetRegistry.CreateBootstrapContext(this);
        }

        BootstrapContext<T> MultiRegistryBootstrap.BootstrapGetter.Get<T>(ResourceKey<Registry<T>> key) =>
            CreateBootstrap(key);
    }

    public sealed record PatchedRegistries(HolderLookup.Provider Full, HolderLookup.Provider Patches);
}
