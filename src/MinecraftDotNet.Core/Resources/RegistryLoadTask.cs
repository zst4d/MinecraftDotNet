using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Resources;

/// <summary>Java <c>java.util.concurrent.Executor</c> adapter.</summary>
public delegate void Executor(Action action);

/// <summary>
/// Loads one registry. Port of the Java 26.3
/// <c>net.minecraft.resources.RegistryLoadTask</c>.
/// </summary>
public abstract class RegistryLoadTask
{
    public abstract IResourceKey RegistryKey { get; }

    public abstract Task Load(RegistryOps.RegistryInfoLookup context, Executor? executor);

    public abstract bool FreezeRegistry(IDictionary<IResourceKey, Exception> loadingErrors);

    public abstract IRegistry? ValidateRegistry(IDictionary<IResourceKey, Exception> loadingErrors);

    public object ConcurrentRegistrationGetter { get; protected set; } = null!;

}

/// <summary>
/// Generic registry load task.
/// </summary>
public abstract class RegistryLoadTask<T> : RegistryLoadTask
    where T : class
{
    protected readonly object RegistryWriteLock = new();
    protected readonly RegistryData<T> Data;
    protected readonly WritableRegistry<T> RegistryField;
    protected readonly IDictionary<IResourceKey, Exception> LoadingErrors;
    private volatile bool _elementsRegistered;

    protected RegistryLoadTask(
        RegistryData<T> data,
        Lifecycle lifecycle,
        IDictionary<IResourceKey, Exception> loadingErrors)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(loadingErrors);
        Data = data;
        RegistryField = new MappedRegistry<T>(data.Key, lifecycle);
        LoadingErrors = loadingErrors;
        ConcurrentRegistrationGetter = new ConcurrentHolderGetter<T>(RegistryWriteLock, RegistryField.CreateRegistrationLookup());
    }

    public override IResourceKey RegistryKey => Data.Key;

    public WritableRegistry<T> WritableRegistry => RegistryField;

    public Registry<T> ReadOnlyRegistry()
    {
        if (!_elementsRegistered)
        {
            throw new InvalidOperationException("Elements not registered");
        }

        return RegistryField;
    }

    protected void RegisterElements(IEnumerable<PendingRegistration> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        lock (RegistryWriteLock)
        {
            foreach (PendingRegistration element in elements)
            {
                if (element.Value.IsLeft)
                {
                    RegistryField.Register(element.Key, element.Value.LeftValue()!, element.RegistrationInfo);
                }
                else
                {
                    LoadingErrors[element.Key] = element.Value.RightValue()!;
                }
            }

            _elementsRegistered = true;
        }
    }

    protected void RegisterTags(IReadOnlyDictionary<TagKey<T>, List<Holder<T>>> pendingTags)
    {
        ArgumentNullException.ThrowIfNull(pendingTags);
        lock (RegistryWriteLock)
        {
            RegistryField.BindTags(pendingTags);
        }
    }

    public override bool FreezeRegistry(IDictionary<IResourceKey, Exception> loadingErrors)
    {
        try
        {
            RegistryField.Freeze();
            return true;
        }
        catch (Exception exception)
        {
            loadingErrors[RegistryField.Key()] = exception;
            return false;
        }
    }

    public override IRegistry? ValidateRegistry(IDictionary<IResourceKey, Exception> loadingErrors)
    {
        ArgumentNullException.ThrowIfNull(loadingErrors);
        var registryErrors = new Dictionary<IResourceKey, Exception>();
        Data.Validator.Validate(RegistryField, registryErrors);
        if (registryErrors.Count == 0)
        {
            return RegistryField;
        }

        foreach (KeyValuePair<IResourceKey, Exception> error in registryErrors)
        {
            loadingErrors[error.Key] = error.Value;
        }

        return null;
    }

    public sealed record PendingRegistration(
        ResourceKey<T> Key,
        Either<T, Exception> Value,
        RegistrationInfo RegistrationInfo)
    {
        public static Either<T, Exception> LoadFromResource(
            Codec<T> elementDecoder,
            RegistryOps<JsonNode> ops,
            ResourceKey<T> elementKey,
            Resource resource)
        {
            ArgumentNullException.ThrowIfNull(elementDecoder);
            ArgumentNullException.ThrowIfNull(ops);
            ArgumentNullException.ThrowIfNull(elementKey);
            ArgumentNullException.ThrowIfNull(resource);
            try
            {
                using StreamReader reader = resource.OpenAsReader();
                JsonNode? json = StrictJsonParser.Parse(reader);
                if (json is null)
                {
                    throw new InvalidOperationException("JSON was null");
                }

                return Either<T, Exception>.Left(elementDecoder.Parse(ops, json).GetOrThrow());
            }
            catch (Exception exception)
            {
                return Either<T, Exception>.Right(new InvalidOperationException(
                    $"Failed to parse {elementKey.Identifier} from pack {resource.SourcePackId()}",
                    exception));
            }
        }

        public static Either<T, Exception> FindAndLoadFromResource(
            Codec<T> elementDecoder,
            RegistryOps<JsonNode> ops,
            ResourceKey<T> elementKey,
            FileToIdConverter converter,
            ResourceProvider resourceProvider)
        {
            ArgumentNullException.ThrowIfNull(elementDecoder);
            ArgumentNullException.ThrowIfNull(ops);
            ArgumentNullException.ThrowIfNull(elementKey);
            ArgumentNullException.ThrowIfNull(converter);
            ArgumentNullException.ThrowIfNull(resourceProvider);
            Identifier resourceId = converter.IdToFile(elementKey.Identifier);
            Resource? resource = resourceProvider.GetResource(resourceId);
            if (resource is null)
            {
                return Either<T, Exception>.Right(new InvalidOperationException(
                    $"Failed to find resource {resourceId} for element {elementKey.Identifier}"));
            }

            return LoadFromResource(elementDecoder, ops, elementKey, resource);
        }

        public static Either<T, Exception> LoadFromNetwork(
            Codec<T> elementDecoder,
            RegistryOps<Tag> ops,
            ResourceKey<T> elementKey,
            Tag contents)
        {
            ArgumentNullException.ThrowIfNull(elementDecoder);
            ArgumentNullException.ThrowIfNull(ops);
            ArgumentNullException.ThrowIfNull(elementKey);
            ArgumentNullException.ThrowIfNull(contents);
            try
            {
                return Either<T, Exception>.Left(elementDecoder.Parse(ops, contents).GetOrThrow());
            }
            catch (Exception exception)
            {
                return Either<T, Exception>.Right(new InvalidOperationException(
                    $"Failed to parse value {contents} for key {elementKey.Identifier} from server",
                    exception));
            }
        }
    }
}