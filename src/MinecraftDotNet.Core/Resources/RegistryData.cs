using MinecraftDotNet.Core;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Data describing one registry to load. Port of the Java 26.3
/// <c>RegistryDataLoader.RegistryData</c>.
/// </summary>
public interface IRegistryData
{
    IResourceKey RegistryKey { get; }

    RegistryLoadTask CreateTask(
        Lifecycle lifecycle,
        IDictionary<IResourceKey, Exception> loadingErrors,
        ResourceManager resourceManager);
}

/// <summary>
/// Typed registry data.
/// </summary>
public sealed record RegistryData<T>(
    ResourceKey<Registry<T>> Key,
    Codec<T> ElementCodec,
    RegistryValidator<T> Validator) : IRegistryData
    where T : class
{
    public RegistryData(ResourceKey<Registry<T>> key, Codec<T> elementCodec)
        : this(key, elementCodec, RegistryValidator<T>.None())
    {
    }

    public IResourceKey RegistryKey => Key;

    public void RunWithArguments(Action<ResourceKey<Registry<T>>, Codec<T>> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output(Key, ElementCodec);
    }

    public RegistryLoadTask CreateTask(
        Lifecycle lifecycle,
        IDictionary<IResourceKey, Exception> loadingErrors,
        ResourceManager resourceManager)
    {
        ArgumentNullException.ThrowIfNull(loadingErrors);
        ArgumentNullException.ThrowIfNull(resourceManager);
        return new ResourceManagerRegistryLoadTask<T>(this, lifecycle, loadingErrors, resourceManager);
    }
}