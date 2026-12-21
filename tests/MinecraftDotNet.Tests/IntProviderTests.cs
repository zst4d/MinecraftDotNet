using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.Util.ValueProviders;
using Xunit;

namespace MinecraftDotNet.Tests;

public class IntProviderTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    [Fact]
    public void UniformInt_accessors_sampling_and_to_string_match_java()
    {
        UniformInt value = UniformInt.Of(2, 5);
        Assert.Equal(2, value.MinInclusive());
        Assert.Equal(5, value.MaxInclusive());
        Assert.Equal("[2-5]", value.ToString());
        Assert.Equal(new UniformInt(2, 5), UniformInt.Of(2, 5));

        Assert.Equal(-1, UniformInt.Of(-1, -1).Sample(RandomSource.Create(0)));

        UniformInt range = UniformInt.Of(1, 3);
        RandomSource first = RandomSource.Create(0);
        RandomSource second = RandomSource.Create(0);
        for (int i = 0; i < 100; i++)
        {
            int sample = range.Sample(first);
            Assert.InRange(sample, 1, 3);
            Assert.Equal(sample, range.Sample(second));
        }
    }

    [Fact]
    public void UniformInt_codec_round_trips_validates_and_xmaps_to_int_provider()
    {
        Codec<UniformInt> codec = UniformInt.MapCodec.Codec();
        var valid = new CompoundTag();
        valid.PutInt("min_inclusive", 3);
        valid.PutInt("max_inclusive", 7);

        Assert.Equal(UniformInt.Of(3, 7), codec.Parse(Ops, valid).GetOrThrow());
        Assert.Equal(valid, codec.EncodeStart(Ops, UniformInt.Of(3, 7)).GetOrThrow());

        var invalid = new CompoundTag();
        invalid.PutInt("min_inclusive", 5);
        invalid.PutInt("max_inclusive", 2);
        DataResult<UniformInt> error = codec.Parse(Ops, invalid);
        Assert.False(error.IsSuccess);
        Assert.Equal(
            "Max must be at least min, min_inclusive: 5, max_inclusive: 2",
            error.ErrorMessage);

        UniformInt providerValue = UniformInt.Of(1, 2);
        var pair = new CompoundTag();
        pair.PutInt("min_inclusive", 1);
        pair.PutInt("max_inclusive", 2);
        Assert.Equal(providerValue, providerValue.Codec().Codec().Parse(Ops, pair).GetOrThrow());

        IntProvider provider = providerValue;
        MapCodec<IntProvider> interfaceCodec = provider.Codec();
        Assert.Equal(providerValue, interfaceCodec.Codec().Parse(Ops, pair).GetOrThrow());
        Assert.Equal(pair, interfaceCodec.Codec().EncodeStart(Ops, providerValue).GetOrThrow());
    }

    [Fact]
    public void TimeUtil_constants_and_range_of_seconds_match_java()
    {
        Assert.Equal(1_000_000_000L, TimeUtil.NanosecondsPerSecond);
        Assert.Equal(1_000_000L, TimeUtil.NanosecondsPerMillisecond);
        Assert.Equal(1_000L, TimeUtil.MillisecondsPerSecond);
        Assert.Equal(3_600L, TimeUtil.SecondsPerHour);
        Assert.Equal(60, TimeUtil.SecondsPerMinute);

        UniformInt range = TimeUtil.RangeOfSeconds(1, 3);
        Assert.Equal("[20-60]", range.ToString());
        Assert.Equal(20, range.MinInclusive());
        Assert.Equal(60, range.MaxInclusive());

        // Java int multiplication wraps on overflow.
        UniformInt overflowMax = TimeUtil.RangeOfSeconds(int.MaxValue, int.MaxValue);
        Assert.Equal(unchecked(int.MaxValue * 20), overflowMax.MinInclusive());
        Assert.Equal(overflowMax.MinInclusive(), overflowMax.MaxInclusive());
    }
}
