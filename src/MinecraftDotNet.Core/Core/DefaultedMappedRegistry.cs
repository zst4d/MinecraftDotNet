using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Core;

/// <summary>
/// A <see cref="MappedRegistry{T}"/> with a default value for unknown keys and ids.
/// Port of the Java 26.3 <c>net.minecraft.core.DefaultedMappedRegistry</c>.
/// The intrusive-holders constructor flag is not ported.
/// </summary>
public class DefaultedMappedRegistry<T> : MappedRegistry<T>, DefaultedRegistry<T>
    where T : class
{
    private readonly Identifier _defaultKey;
    private Holder<T>.Reference? _defaultValue;

    public DefaultedMappedRegistry(string defaultKey, ResourceKey<Registry<T>> key, Lifecycle lifecycle)
        : this(defaultKey, key, lifecycle, false)
    {
    }

    public DefaultedMappedRegistry(
        string defaultKey,
        ResourceKey<Registry<T>> key,
        Lifecycle lifecycle,
        bool intrusiveHolders)
        : base(key, lifecycle, intrusiveHolders)
    {
        ArgumentNullException.ThrowIfNull(defaultKey);
        _defaultKey = Identifier.Parse(defaultKey);
    }

    public override Holder<T>.Reference Register(ResourceKey<T> key, T value, RegistrationInfo registrationInfo)
    {
        Holder<T>.Reference result = base.Register(key, value, registrationInfo);
        if (_defaultKey.Equals(key.Identifier))
        {
            _defaultValue = result;
        }

        return result;
    }

    private Holder<T>.Reference DefaultHolderOrThrow() =>
        _defaultValue ?? throw new InvalidOperationException(
            "Default value not registered: " + _defaultKey);

    public override int GetId(T? thing)
    {
        int id = base.GetId(thing);
        return id == -1 ? base.GetId(DefaultHolderOrThrow().Value()) : id;
    }

    public override Identifier? GetKey(T thing)
    {
        Identifier? key = base.GetKey(thing);
        return key ?? _defaultKey;
    }

    public override T? GetValue(Identifier? key)
    {
        T? value = base.GetValue(key);
        return value ?? DefaultHolderOrThrow().Value();
    }

    public T? GetOptional(Identifier? key) => base.GetValue(key);

    public override Holder<T>.Reference? GetAny() => _defaultValue;

    public override T? ById(int id)
    {
        T? value = base.ById(id);
        return value ?? DefaultHolderOrThrow().Value();
    }

    public override Holder<T>.Reference? GetRandom(RandomSource random) =>
        base.GetRandom(random) ?? DefaultHolderOrThrow();

    public Identifier GetDefaultKey() => _defaultKey;
}
