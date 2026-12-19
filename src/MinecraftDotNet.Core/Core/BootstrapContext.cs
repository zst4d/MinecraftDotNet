using MinecraftDotNet.Core;
using MinecraftDotNet.Resources;

namespace MinecraftDotNet.Data.WorldGen;

/// <summary>
/// Context access available while bootstrapping registries.
/// Partial port of the Java 26.3 <c>net.minecraft.data.worldgen.BootstrapContextAccess</c>.
/// Java wildcard registry keys map to typed <see cref="ResourceKey{Registry}"/> values.
/// </summary>
public interface BootstrapContextAccess
{
    HolderGetter<S> Lookup<S>(ResourceKey<Registry<S>> key)
        where S : class;

    IEnumerable<Holder<S>.Reference> ListContextElements<S>(ResourceKey<Registry<S>> key)
        where S : class;
}

/// <summary>
/// Registration context for one registry. Port of the Java 26.3
/// <c>net.minecraft.data.worldgen.BootstrapContext</c>.
/// </summary>
public interface BootstrapContext<T> : BootstrapContextAccess
    where T : class
{
    Holder<T>.Reference Register(ResourceKey<T> key, T value);
}
