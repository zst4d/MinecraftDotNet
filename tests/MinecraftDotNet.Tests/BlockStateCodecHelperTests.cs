using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using Xunit;

namespace MinecraftDotNet.Tests;

public class BlockStateCodecHelperTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    [Fact]
    public void MapPair_decodes_both_fields_and_encodes_second_before_first()
    {
        MapCodec<Pair<int, bool>> codec = Codec.MapPair(
            Codec.Int.FieldOf("age"),
            Codec.Bool.FieldOf("lit"));

        var input = new CompoundTag();
        input.PutInt("age", 2);
        input.PutBoolean("lit", false);
        Pair<int, bool> decoded = codec.Codec().Parse(Ops, input).GetOrThrow();
        Assert.Equal(2, decoded.First);
        Assert.False(decoded.Second);

        Tag encoded = codec.Codec().EncodeStart(Ops, Pair<int, bool>.Of(2, false)).GetOrThrow();
        var expected = new CompoundTag();
        expected.PutInt("age", 2);
        expected.PutBoolean("lit", false);
        Assert.Equal(expected, encoded);
        Assert.Equal(
            new[] { "lit", "age" },
            Assert.IsType<CompoundTag>(encoded).EntrySet().Select(entry => entry.Key).ToArray());

        DataResult<Pair<int, bool>> missingFirst = codec.Codec().Parse(Ops, new CompoundTag());
        Assert.False(missingFirst.IsSuccess);
        Assert.StartsWith("No key age in ", missingFirst.ErrorMessage!);
    }

    [Fact]
    public void MapCodec_unit_supplier_is_lazy_and_unit_codec_validates_map_input()
    {
        int calls = 0;
        MapCodec<int> unit = MapCodec.Unit(() =>
        {
            calls++;
            return calls;
        });

        Assert.Equal(0, calls);
        Codec<int> codec = unit.Codec();
        Assert.Equal(0, calls);
        Assert.Equal(1, codec.Parse(Ops, new CompoundTag()).GetOrThrow());
        Assert.Equal(2, codec.Parse(Ops, new CompoundTag()).GetOrThrow());
        Assert.Equal(2, calls);

        Assert.Equal(new CompoundTag(), codec.EncodeStart(Ops, 99).GetOrThrow());
        DataResult<int> nonMap = codec.Parse(Ops, IntTag.ValueOf(1));
        Assert.False(nonMap.IsSuccess);
        Assert.Equal("Not a map: 1", nonMap.ErrorMessage);

        Codec<int> constant = MapCodec.UnitCodec(7);
        Assert.Equal(7, constant.Parse(Ops, new CompoundTag()).GetOrThrow());
        Assert.Equal(8, MapCodec.UnitCodec(() => 8).Parse(Ops, new CompoundTag()).GetOrThrow());
    }

    [Fact]
    public void MapCodec_orElseGet_falls_back_on_decode_and_maps_encode_errors()
    {
        var decodeErrors = new List<string>();
        int fallbackCalls = 0;
        MapCodec<int> fallback = Codec.Int.FieldOf("x")
            .OrElseGet(decodeErrors.Add, () =>
            {
                fallbackCalls++;
                return 42;
            });

        Assert.Equal(42, fallback.Codec().Parse(Ops, new CompoundTag()).GetOrThrow());
        Assert.Equal(1, fallbackCalls);
        Assert.Empty(decodeErrors);

        var withValue = new CompoundTag();
        withValue.PutInt("x", 5);
        Assert.Equal(5, fallback.Codec().Parse(Ops, withValue).GetOrThrow());
        Assert.Equal(1, fallbackCalls);

        var encodeErrors = new List<string>();
        Codec<int> failingEncode = Codec.Int
            .FlatXmap(
                value => DataResult<int>.Success(value),
                value => DataResult<int>.Error("bad encode " + value))
            .FieldOf("x")
            .OrElseGet(encodeErrors.Add, () => 0)
            .Codec();
        DataResult<Tag> encoded = failingEncode.EncodeStart(Ops, 5);
        Assert.False(encoded.IsSuccess);
        Assert.Empty(encodeErrors);
        Assert.Equal("bad encode 5", encoded.ErrorMessage);
        Assert.Equal(new[] { "bad encode 5" }, encodeErrors);

        Codec<int> simpleFallback = Codec.Int.FieldOf("x").OrElseGet(() => 9).Codec();
        Assert.Equal(9, simpleFallback.Parse(Ops, new CompoundTag()).GetOrThrow());
    }

    [Fact]
    public void Codec_dispatch_uses_type_field_and_encodes_type_after_value()
    {
        Codec<int> codec = Codec.String.Dispatch(
            "type",
            value => value == 0 ? "zero" : "positive",
            type => type switch
            {
                "zero" => MapCodec.Unit(0),
                "positive" => Codec.Int.FieldOf("value"),
                _ => MapCodec.Unit(-1),
            });

        Tag positiveTag = codec.EncodeStart(Ops, 5).GetOrThrow();
        var expectedPositive = new CompoundTag();
        expectedPositive.PutInt("value", 5);
        expectedPositive.PutString("type", "positive");
        Assert.Equal(expectedPositive, positiveTag);
        Assert.Equal(
            new[] { "value", "type" },
            Assert.IsType<CompoundTag>(positiveTag).EntrySet().Select(entry => entry.Key).ToArray());
        Assert.Equal(5, codec.Parse(Ops, positiveTag).GetOrThrow());

        Tag zeroTag = codec.EncodeStart(Ops, 0).GetOrThrow();
        var expectedZero = new CompoundTag();
        expectedZero.PutString("type", "zero");
        Assert.Equal(expectedZero, zeroTag);
        Assert.Equal(0, codec.Parse(Ops, zeroTag).GetOrThrow());

        var missingType = new CompoundTag();
        DataResult<int> missing = codec.Parse(Ops, missingType);
        Assert.False(missing.IsSuccess);
        Assert.StartsWith("No key type in ", missing.ErrorMessage!);

        var badType = new CompoundTag();
        badType.PutInt("type", 1);
        DataResult<int> badTypeResult = codec.Parse(Ops, badType);
        Assert.False(badTypeResult.IsSuccess);
        Assert.Equal("Not a string", badTypeResult.ErrorMessage);
    }
}
