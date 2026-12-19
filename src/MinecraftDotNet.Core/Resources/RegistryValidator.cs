using MinecraftDotNet.Core;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Validates a loaded registry before it is accepted. Port of the Java 26.3
/// <c>net.minecraft.resources.RegistryValidator</c>.
/// </summary>
public interface RegistryValidator<T>
    where T : class
{
    void Validate(Registry<T> registry, IDictionary<IResourceKey, Exception> loadingErrors);

    static RegistryValidator<T> None() => new NoneValidator<T>();

    static RegistryValidator<T> NonEmpty() => new NonEmptyValidator<T>();

    private sealed class NoneValidator<U> : RegistryValidator<U>
        where U : class
    {
        public void Validate(Registry<U> registry, IDictionary<IResourceKey, Exception> loadingErrors)
        {
        }
    }

    private sealed class NonEmptyValidator<U> : RegistryValidator<U>
        where U : class
    {
        public void Validate(Registry<U> registry, IDictionary<IResourceKey, Exception> loadingErrors)
        {
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(loadingErrors);
            if (registry.Size() == 0)
            {
                loadingErrors[registry.Key()] = new InvalidOperationException(
                    "Registry must be non-empty: " + registry.Key().Identifier);
            }
        }
    }
}