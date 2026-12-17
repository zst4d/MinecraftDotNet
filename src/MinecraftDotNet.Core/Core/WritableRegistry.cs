using MinecraftDotNet.Resources;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core;

/// <summary>
/// A registry that can be filled before it is frozen. Partial port of the Java
/// 26.3 <c>net.minecraft.core.WritableRegistry</c>. Tag reload is not ported.
/// </summary>
public interface WritableRegistry<T> : Registry<T>
    where T : class
{
    Holder<T>.Reference Register(ResourceKey<T> key, T value, RegistrationInfo registrationInfo);

    void BindTags(IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> pendingTags);

    bool IsEmpty();

    HolderGetter<T> CreateRegistrationLookup();
}

/// <summary>
/// A registry with a fallback value for unknown keys and ids.
/// Port of the Java 26.3 <c>net.minecraft.core.DefaultedRegistry</c>.
/// </summary>
public interface DefaultedRegistry<T> : Registry<T>
    where T : class
{
    Identifier GetDefaultKey();
}
