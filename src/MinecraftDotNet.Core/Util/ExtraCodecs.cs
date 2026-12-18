using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Util;

/// <summary>
/// Shared codec helpers on top of the C# codec layer.
/// Partial port of the Java 26.3 <c>net.minecraft.util.ExtraCodecs</c>: only
/// <see cref="IdResolverCodec{E}(Func{E, int}, Func{int, E?}, int)"/> and
/// <see cref="OrCompressed{E}(Codec{E}, Codec{E})"/>, which the
/// <see cref="StringRepresentable"/> codecs need.
/// </summary>
public static class ExtraCodecs
{
    /// <summary>Java <c>ExtraCodecs.TagOrElementLocation</c>.</summary>
    public sealed record TagOrElementLocation(Identifier id, bool tag)
    {
        public string DecoratedId() => tag ? "#" + id : id.ToString();

        public override string ToString() => DecoratedId();
    }

    /// <summary>Java <c>ExtraCodecs.TAG_OR_ELEMENT_ID</c>.</summary>
    public static readonly Codec<TagOrElementLocation> TagOrElementId = Codec.String.ComapFlatMap(
        name => name.StartsWith("#", StringComparison.Ordinal)
            ? Identifier.Read(name[1..]).Map(id => new TagOrElementLocation(id, true))
            : Identifier.Read(name).Map(id => new TagOrElementLocation(id, false)),
        location => location.DecoratedId());

    /// <summary>
    /// A codec that maps values to and from integer ids.
    /// Encoding an id equal to <paramref name="unknownId"/> fails with
    /// <c>Element with unknown id: …</c>; decoding an id with no value fails
    /// with <c>Unknown element id: …</c>.
    /// </summary>
    public static Codec<E> IdResolverCodec<E>(Func<E, int> toInt, Func<int, E?> fromInt, int unknownId)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(toInt);
        ArgumentNullException.ThrowIfNull(fromInt);
        return Codec.Int.FlatXmap(
            id => fromInt(id) is { } value
                ? DataResult<E>.Success(value)
                : DataResult<E>.Error(() => "Unknown element id: " + id),
            value =>
            {
                int id = toInt(value);
                return id == unknownId
                    ? DataResult<int>.Error(() => "Element with unknown id: " + value)
                    : DataResult<int>.Success(id);
            });
    }

    /// <summary>
    /// Java <c>ExtraCodecs.overrideLifecycle(codec, lifecycleGetter)</c>: replaces
    /// the lifecycle of successful results with the value's lifecycle.
    /// </summary>
    public static Codec<E> OverrideLifecycle<E>(Codec<E> codec, Func<E, Lifecycle> lifecycleGetter)
    {
        ArgumentNullException.ThrowIfNull(codec);
        ArgumentNullException.ThrowIfNull(lifecycleGetter);
        return codec.MapResult(new OverrideLifecycleFunction<E>(lifecycleGetter));
    }

    /// <summary>
    /// Java <c>ExtraCodecs.legacyEnum(valueOf)</c>: decodes enum constant names
    /// and encodes with <c>Enum.toString()</c>.
    /// </summary>
    public static Codec<E> LegacyEnum<E>(Func<string, E> valueOf)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(valueOf);
        return Codec.String.ComapFlatMap(
            key =>
            {
                try
                {
                    return DataResult<E>.Success(valueOf(key));
                }
                catch (ArgumentException)
                {
                    return DataResult<E>.Error(() => "No value with id: " + key);
                }
            },
            value => value.ToString() ?? string.Empty);
    }

    private sealed class OverrideLifecycleFunction<E>(Func<E, Lifecycle> lifecycleGetter) : IResultFunction<E>
    {
        public DataResult<Pair<E, TOps>> Apply<TOps>(DynamicOps<TOps> ops, TOps input, DataResult<Pair<E, TOps>> result) =>
            result.IsSuccess ? result.SetLifecycle(lifecycleGetter(result.Result()!.First)) : result;

        public DataResult<TOps> CoApply<TOps>(DynamicOps<TOps> ops, E input, DataResult<TOps> result) =>
            result.SetLifecycle(lifecycleGetter(input));
    }

    /// <summary>
    /// Uses <paramref name="compressed"/> when the ops compress maps, and
    /// <paramref name="normal"/> otherwise.
    /// </summary>
    public static Codec<E> OrCompressed<E>(Codec<E> normal, Codec<E> compressed)
    {
        ArgumentNullException.ThrowIfNull(normal);
        ArgumentNullException.ThrowIfNull(compressed);
        return new OrCompressedCodec<E>(normal, compressed);
    }

    private sealed class OrCompressedCodec<E> : Codec<E>
    {
        private readonly Codec<E> _normal;
        private readonly Codec<E> _compressed;

        public OrCompressedCodec(Codec<E> normal, Codec<E> compressed)
        {
            _normal = normal;
            _compressed = compressed;
        }

        public override DataResult<TOps> Encode<TOps>(E input, DynamicOps<TOps> ops, TOps prefix) =>
            ops.CompressMaps()
                ? _compressed.Encode(input, ops, prefix)
                : _normal.Encode(input, ops, prefix);

        public override DataResult<Pair<E, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
            ops.CompressMaps()
                ? _compressed.Decode(ops, input)
                : _normal.Decode(ops, input);

        public override string ToString() => _normal + " orCompressed " + _compressed;
    }
}
