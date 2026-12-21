using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Util.ValueProviders;

/// <summary>
/// A uniform integer distribution. Port of the Java 26.3
/// <c>net.minecraft.util.valueproviders.UniformInt</c>.
/// </summary>
public sealed record UniformInt(int Min, int Max) : IntProvider
{
    /// <summary>Java <c>UniformInt.MAP_CODEC</c>.</summary>
    public static readonly MapCodec<UniformInt> MapCodec = RecordCodecBuilder.MapCodec<UniformInt>(instance =>
        instance.Group(
                instance.Field("min_inclusive", MinecraftDotNet.Serialization.Codec.Int, static value => value.Min),
                instance.Field("max_inclusive", MinecraftDotNet.Serialization.Codec.Int, static value => value.Max))
            .Apply(static (min, max) => new UniformInt(min, max)))
        .Validate(static value => value.Max < value.Min
            ? DataResult<UniformInt>.Error(
                () => "Max must be at least min, min_inclusive: " + value.Min
                    + ", max_inclusive: " + value.Max)
            : DataResult<UniformInt>.Success(value));

    public static UniformInt Of(int minInclusive, int maxInclusive) => new(minInclusive, maxInclusive);

    public int Sample(RandomSource random) => Mth.RandomBetweenInclusive(random, Min, Max);

    public int MinInclusive() => Min;

    public int MaxInclusive() => Max;

    /// <summary>Java <c>UniformInt.codec()</c>: returns the concrete codec.</summary>
    public MapCodec<UniformInt> Codec() => MapCodec;

    MapCodec<IntProvider> IntProvider.Codec() =>
        MapCodec.Xmap(static value => (IntProvider)value, static value => (UniformInt)value);

    public override string ToString() => "[" + Min + "-" + Max + "]";
}
