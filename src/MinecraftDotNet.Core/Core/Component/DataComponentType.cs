using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// Untyped base for component type keys. Port of the Java 26.3
/// <c>net.minecraft.core.component.DataComponentType</c>.
/// </summary>
/// <remarks>
/// C# cannot express Java's wildcard <c>DataComponentType&lt;? extends T&gt;</c>
/// for typed component lookups, so the non-generic base key is used for
/// untyped maps and codecs and <see cref="DataComponentType{T}"/> carries the
/// value codec. Network stream codec members are deferred until a network
/// layer exists.
/// </remarks>
public abstract class DataComponentType
{
    public static readonly Serialization.Codec<DataComponentType> Codec =
        Serialization.Codec.LazyInitialized(() => BuiltInRegistries.DataComponentType.ByNameCodec());

    public static readonly Serialization.Codec<DataComponentType> PersistentCodec =
        Codec.Validate(type => type.IsTransient()
            ? DataResult<DataComponentType>.Error(() =>
                "Encountered transient component " + (BuiltInRegistries.DataComponentType.GetKey(type)?.ToString() ?? "null"))
            : DataResult<DataComponentType>.Success(type));

    public static readonly Serialization.Codec<Dictionary<DataComponentType, object?>> ValueMapCodec =
        Serialization.Codec.DispatchedMap(PersistentCodec, static type => type.CodecOrThrowUntyped());

    public abstract bool IgnoreSwapAnimation();

    public abstract bool IsTransient();

    internal abstract Serialization.Codec<object?>? UntypedCodec();

    internal abstract ITypedDataComponent CreateTypedComponent(object? value);

    internal Serialization.Codec<object?> CodecOrThrowUntyped() =>
        UntypedCodec() ?? throw new InvalidOperationException(ToString() + " is not a persistent component");

    public static Builder<T> CreateBuilder<T>() => new();

    public sealed class Builder<T>
    {
        private Serialization.Codec<T>? _codec;
        private bool _ignoreSwapAnimation;

        public Builder<T> Persistent(Serialization.Codec<T> codec)
        {
            ArgumentNullException.ThrowIfNull(codec);
            _codec = codec;
            return this;
        }

        public Builder<T> IgnoreSwapAnimation()
        {
            _ignoreSwapAnimation = true;
            return this;
        }

        public DataComponentType<T> Build() => new(_codec, _ignoreSwapAnimation);
    }
}

/// <summary>
/// A typed component type key with an optional persistent codec.
/// Port of the Java 26.3 <c>net.minecraft.core.component.DataComponentType</c>.
/// </summary>
public sealed class DataComponentType<T> : DataComponentType
{
    private readonly Serialization.Codec<T>? _codec;
    private readonly bool _ignoreSwapAnimation;

    internal DataComponentType(Serialization.Codec<T>? codec, bool ignoreSwapAnimation)
    {
        _codec = codec;
        _ignoreSwapAnimation = ignoreSwapAnimation;
    }

    /// <summary>Java <c>codec()</c>: the persistent codec, or <c>null</c> when transient.</summary>
    public new Serialization.Codec<T>? Codec() => _codec;

    /// <summary>Java <c>codecOrThrow()</c>.</summary>
    public Serialization.Codec<T> CodecOrThrow() =>
        _codec ?? throw new InvalidOperationException(ToString() + " is not a persistent component");

    public override bool IsTransient() => _codec is null;

    public override bool IgnoreSwapAnimation() => _ignoreSwapAnimation;

    internal override Serialization.Codec<object?>? UntypedCodec() =>
        _codec?.Xmap<object?>(static value => value, static value => (T)value!);

    internal override ITypedDataComponent CreateTypedComponent(object? value) =>
        new TypedDataComponent<T>(this, (T)value!);

    public override string ToString() =>
        BuiltInRegistries.DataComponentType.GetKey(this)?.ToString() ?? "[unregistered]";
}
