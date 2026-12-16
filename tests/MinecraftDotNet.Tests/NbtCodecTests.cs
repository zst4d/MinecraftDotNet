using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using Xunit;

namespace MinecraftDotNet.Tests;

public class NbtCodecTests
{
    [Fact]
    public void NbtOps_instance_is_singleton()
    {
        Assert.Same(NbtOps.Instance, NbtOps.Instance);
    }

    [Fact]
    public void Int_codec_round_trips()
    {
        var ops = NbtOps.Instance;
        Tag encoded = Codec.Int.EncodeStart(ops, 42).GetOrThrow();
        Assert.Equal(IntTag.ValueOf(42), encoded);
        Assert.Equal(42, Codec.Int.Parse(ops, encoded).GetOrThrow());
    }

    [Fact]
    public void String_codec_round_trips()
    {
        var ops = NbtOps.Instance;
        Tag encoded = Codec.String.EncodeStart(ops, "hello").GetOrThrow();
        Assert.Equal(StringTag.ValueOf("hello"), encoded);
        Assert.Equal("hello", Codec.String.Parse(ops, encoded).GetOrThrow());
    }

    [Fact]
    public void Compound_store_and_read_codec_values()
    {
        var compound = new CompoundTag();
        compound.Store("value", Codec.Int, 7);
        compound.Store("name", Codec.String, "hello");


        Assert.Equal(7, compound.Read("value", Codec.Int));
        Assert.Equal("hello", compound.Read("name", Codec.String));
        Assert.Equal(0, compound.Read<int>("missing", Codec.Int));
        Assert.Equal(0, compound.Read<int>("absent", Codec.Int));
    }

    [Fact]
    public void Compound_store_and_read_map_codec()
    {
        MapCodec<int> codec = Codec.Int.FieldOf("value");
        var compound = new CompoundTag();
        compound.Store(codec, 9);

        Assert.Equal(9, compound.Read(codec));
        Assert.Equal(0, new CompoundTag().Read(codec));
    }

    [Fact]
    public void Compound_codec_round_trips()
    {
        var original = new CompoundTag();
        original.PutInt("x", 5);
        original.PutString("y", "z");

        Tag encoded = CompoundTag.Codec.EncodeStart(NbtOps.Instance, original).GetOrThrow();
        Assert.Equal(original, encoded);

        CompoundTag decoded = CompoundTag.Codec.Parse(NbtOps.Instance, encoded).GetOrThrow();
        Assert.Equal(original, decoded);
    }

    [Fact]
    public void DataResult_error_without_partial_has_no_result()
    {
        DataResult<int> result = DataResult<int>.Error("boom");
        Assert.False(result.IsSuccess);
        Assert.False(result.HasPartial);
        Assert.Equal(default(int), result.ResultOrPartial());
        Assert.Throws<InvalidOperationException>(() => result.GetOrThrow());
    }
}
