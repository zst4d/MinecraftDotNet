using System.Text.Json.Nodes;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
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
    public void Numeric_codecs_and_streams_use_java_number_conversions()
    {
        var ops = NbtOps.Instance;
        Assert.Equal(-3, Codec.Int.Parse(ops, DoubleTag.ValueOf(-3.7)).GetOrThrow());
        Assert.Equal(-3, Codec.Int.Parse(ops, FloatTag.ValueOf(-3.7F)).GetOrThrow());
        Assert.Equal((sbyte)-3, Codec.Byte.Parse(ops, DoubleTag.ValueOf(-3.7)).GetOrThrow());
        Assert.Equal((sbyte)44, Codec.Byte.Parse(ops, DoubleTag.ValueOf(300.7)).GetOrThrow());
        Assert.Equal((short)-3, Codec.Short.Parse(ops, DoubleTag.ValueOf(-3.7)).GetOrThrow());
        Assert.Equal(-3L, Codec.Long.Parse(ops, DoubleTag.ValueOf(-3.7)).GetOrThrow());
        Assert.Equal(long.MaxValue, Codec.Long.Parse(ops, DoubleTag.ValueOf(double.PositiveInfinity)).GetOrThrow());
        Assert.Equal(long.MinValue, Codec.Long.Parse(ops, DoubleTag.ValueOf(double.NegativeInfinity)).GetOrThrow());
        Assert.Equal(0L, Codec.Long.Parse(ops, DoubleTag.ValueOf(double.NaN)).GetOrThrow());
        Assert.Equal(int.MinValue, Codec.Int.Parse(ops, DoubleTag.ValueOf(-1e30)).GetOrThrow());
        Assert.Equal(int.MaxValue, Codec.Int.Parse(ops, DoubleTag.ValueOf(1e30)).GetOrThrow());
        Assert.Equal(0, Codec.Int.Parse(ops, DoubleTag.ValueOf(double.NaN)).GetOrThrow());
        Assert.Equal(-3, Codec.Int.Parse(JsonOps.Instance, JsonNode.Parse("-3.7")!).GetOrThrow());

        var list = new ListTag
        {
            DoubleTag.ValueOf(-3.7),
            DoubleTag.ValueOf(1e30),
            DoubleTag.ValueOf(double.NaN),
        };
        Assert.Equal(new[] { -3, int.MaxValue, 0 }, ops.GetIntStream(list).GetOrThrow());
        Assert.Equal(new[] { -3L, long.MaxValue, 0L }, ops.GetLongStream(list).GetOrThrow());
        var bytes = new ListTag { DoubleTag.ValueOf(-3.7), DoubleTag.ValueOf(300.7) };
        Assert.Equal(new byte[] { unchecked((byte)-3), 44 }, ops.GetByteBuffer(bytes).GetOrThrow());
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

    [Fact]
    public void Error_message_supplier_runs_only_when_message_is_read()
    {
        int calls = 0;
        DataResult<int> error = DataResult<int>.Error(() =>
        {
            calls++;
            return "boom " + calls;
        });

        Assert.Equal(0, calls);
        Assert.Equal("boom 1", error.ErrorMessage);
        Assert.Equal(1, calls);
        Assert.Equal("boom 2", error.ErrorMessage);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Error_message_stays_lazy_through_map_map_error_set_partial_and_lifecycle()
    {
        int calls = 0;
        DataResult<int> error = DataResult<int>.Error(() =>
        {
            calls++;
            return "boom";
        }, 5);
        DataResult<string> mapped = error
            .Map(value => (value * 2).ToString())
            .MapError(message => message + "!")
            .SetPartial("partial")
            .SetLifecycle(Lifecycle.Stable);

        Assert.Equal(0, calls);
        Assert.Equal("partial", mapped.PartialValue);
        Assert.Same(Lifecycle.Stable, mapped.Lifecycle);
        Assert.Equal("boom!", mapped.ErrorMessage);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Combined_flat_map_error_message_is_built_only_when_read()
    {
        int firstCalls = 0;
        int secondCalls = 0;
        DataResult<int> first = DataResult<int>.Error(() =>
        {
            firstCalls++;
            return "first";
        }, 1);
        DataResult<int> combined = first.FlatMap(value => DataResult<int>.Error(() =>
        {
            secondCalls++;
            return "second";
        }, value + 1));

        Assert.Equal(0, firstCalls);
        Assert.Equal(0, secondCalls);
        Assert.Equal("first; second", combined.ErrorMessage);
        Assert.Equal(1, firstCalls);
        Assert.Equal(1, secondCalls);
        Assert.Equal(2, combined.PartialValue);
    }

    [Fact]
    public void DynamicOps_error_forwarding_preserves_lifecycle_and_lazy_message()
    {
        Lifecycle deprecated = Lifecycle.Deprecated(4);
        var emptyMap = DataResult<IEnumerable<Pair<string, string>>>.Success(Array.Empty<Pair<string, string>>());
        var emptyStream = DataResult<IEnumerable<string>>.Success(Array.Empty<string>());

        int mapReads = 0;
        var mapOps = new ForwardingOps(
            _ => DataResult<IEnumerable<Pair<string, string>>>.Error(() =>
            {
                mapReads++;
                return "map failed";
            }, deprecated),
            _ => emptyStream);
        DataResult<MapLike<string>> map = mapOps.GetMap("input");
        Assert.False(map.IsSuccess);
        Assert.Equal(0, mapReads);
        Assert.Equal("map failed", map.ErrorMessage);
        Assert.Equal(1, mapReads);
        Assert.Same(deprecated, map.Lifecycle);

        int entryReads = 0;
        var entryOps = new ForwardingOps(
            _ => DataResult<IEnumerable<Pair<string, string>>>.Error(() =>
            {
                entryReads++;
                return "entries failed";
            }, deprecated),
            _ => emptyStream);
        DataResult<Action<Action<string, string>>> entries = entryOps.GetMapEntries("input");
        Assert.False(entries.IsSuccess);
        Assert.Equal(0, entryReads);
        Assert.Equal("entries failed", entries.ErrorMessage);
        Assert.Equal(1, entryReads);
        Assert.Same(deprecated, entries.Lifecycle);

        int listReads = 0;
        var listOps = new ForwardingOps(
            _ => emptyMap,
            _ => DataResult<IEnumerable<string>>.Error(() =>
            {
                listReads++;
                return "list failed";
            }, deprecated));
        DataResult<Action<Action<string>>> list = listOps.GetList("input");
        Assert.False(list.IsSuccess);
        Assert.Equal(0, listReads);
        Assert.Equal("list failed", list.ErrorMessage);
        Assert.Equal(1, listReads);
        Assert.Same(deprecated, list.Lifecycle);
    }

    [Fact]
    public void DynamicOps_get_map_reports_duplicate_keys_like_java()
    {
        // Distinct equal keys prove detection uses equality, not reference identity.
        string firstKey = new("key".ToCharArray());
        string secondKey = new("key".ToCharArray());
        Assert.NotSame(firstKey, secondKey);
        Assert.Equal(firstKey, secondKey);

        var ops = new ForwardingOps(
            _ => DataResult<IEnumerable<Pair<string, string>>>.Success(new[]
            {
                Pair<string, string>.Of(firstKey, "first"),
                Pair<string, string>.Of("other", "middle"),
                Pair<string, string>.Of(secondKey, "second"),
                Pair<string, string>.Of("other", "later"),
            }),
            _ => DataResult<IEnumerable<string>>.Success(Array.Empty<string>()));

        DataResult<MapLike<string>> map = ops.GetMap("input");

        Assert.False(map.IsSuccess);
        Assert.Equal(
            "Error while building map: Duplicate key key (attempted merging values first and second)",
            map.ErrorMessage);
    }

    [Fact]
    public void DynamicOps_get_map_builds_map_from_unique_keys()
    {
        var ops = new ForwardingOps(
            _ => DataResult<IEnumerable<Pair<string, string>>>.Success(new[]
            {
                Pair<string, string>.Of("key", "first"),
                Pair<string, string>.Of("other", "second"),
            }),
            _ => DataResult<IEnumerable<string>>.Success(Array.Empty<string>()));

        MapLike<string> map = ops.GetMap("input").GetOrThrow();

        Assert.Equal("first", map.Get("key"));
        Assert.Equal("second", map.Get("other"));
        Assert.Equal(
            new[]
            {
                Pair<string, string>.Of("key", "first"),
                Pair<string, string>.Of("other", "second"),
            },
            map.Entries());
    }

    [Fact]
    public void DynamicOps_stream_helpers_forward_stream_error_lifecycle_and_lazy_message()
    {
        Lifecycle deprecated = Lifecycle.Deprecated(6);
        AssertStreamErrorForwarded(ops => ops.GetByteBuffer("input"), deprecated);
        AssertStreamErrorForwarded(ops => ops.GetIntStream("input"), deprecated);
        AssertStreamErrorForwarded(ops => ops.GetLongStream("input"), deprecated);
    }

    [Fact]
    public void DynamicOps_stream_helpers_reject_non_numeric_elements()
    {
        var ops = new ForwardingOps(
            _ => DataResult<IEnumerable<Pair<string, string>>>.Success(Array.Empty<Pair<string, string>>()),
            _ => DataResult<IEnumerable<string>>.Success(new[] { "number", "bad" }));

        Assert.Equal("Some elements are not bytes: input", ops.GetByteBuffer("input").ErrorMessage);
        Assert.Equal("Some elements are not ints: input", ops.GetIntStream("input").ErrorMessage);
        Assert.Equal("Some elements are not longs: input", ops.GetLongStream("input").ErrorMessage);
    }

    private static void AssertStreamErrorForwarded<TValue>(
        Func<ForwardingOps, DataResult<TValue>> read,
        Lifecycle lifecycle)
    {
        int reads = 0;
        var ops = new ForwardingOps(
            _ => DataResult<IEnumerable<Pair<string, string>>>.Success(Array.Empty<Pair<string, string>>()),
            _ => DataResult<IEnumerable<string>>.Error(() =>
            {
                reads++;
                return "stream failed";
            }, lifecycle));

        DataResult<TValue> result = read(ops);
        Assert.False(result.IsSuccess);
        Assert.Equal(0, reads);
        Assert.Equal("stream failed", result.ErrorMessage);
        Assert.Equal(1, reads);
        Assert.Same(lifecycle, result.Lifecycle);
    }

    [Fact]
    public void Lifecycle_add_follows_java_rules()
    {
        Lifecycle deprecatedFive = Lifecycle.Deprecated(5);
        Lifecycle deprecatedTwo = Lifecycle.Deprecated(2);

        Assert.Same(Lifecycle.Stable, Lifecycle.Stable.Add(Lifecycle.Stable));
        Assert.Same(Lifecycle.Experimental, Lifecycle.Stable.Add(Lifecycle.Experimental));
        Assert.Same(Lifecycle.Experimental, Lifecycle.Experimental.Add(Lifecycle.Stable));
        Assert.Same(deprecatedFive, Lifecycle.Stable.Add(deprecatedFive));
        Assert.Same(deprecatedFive, deprecatedFive.Add(Lifecycle.Stable));
        Assert.Same(deprecatedTwo, deprecatedFive.Add(deprecatedTwo));
        Assert.Same(deprecatedTwo, deprecatedTwo.Add(deprecatedFive));
        Assert.Same(Lifecycle.Experimental, deprecatedFive.Add(Lifecycle.Experimental));
    }

    [Fact]
    public void DataResult_set_and_add_lifecycle()
    {
        DataResult<int> stable = DataResult<int>.Success(1).SetLifecycle(Lifecycle.Stable);
        Assert.Same(Lifecycle.Stable, stable.Lifecycle);
        Assert.Equal(1, stable.Result());

        Lifecycle deprecated = Lifecycle.Deprecated(3);
        DataResult<int> combined = stable.AddLifecycle(deprecated);
        Assert.Same(deprecated, combined.Lifecycle);
        Assert.Equal(1, combined.Result());

        DataResult<int> error = DataResult<int>.Error("bad", 7)
            .SetLifecycle(Lifecycle.Stable)
            .AddLifecycle(Lifecycle.Experimental);
        Assert.False(error.IsSuccess);
        Assert.Equal("bad", error.ErrorMessage);
        Assert.Equal(7, error.PartialValue);
        Assert.True(error.HasPartial);
        Assert.Same(Lifecycle.Experimental, error.Lifecycle);
    }

    [Fact]
    public void DataResult_map_and_flat_map_propagate_lifecycle()
    {
        DataResult<int> stable = DataResult<int>.Success(2, Lifecycle.Stable);
        Assert.Same(Lifecycle.Stable, stable.Map(value => value * 2).Lifecycle);

        DataResult<int> same = stable.FlatMap(value => DataResult<int>.Success(value * 3, Lifecycle.Stable));
        Assert.Same(Lifecycle.Stable, same.Lifecycle);
        Assert.Equal(6, same.Result());

        DataResult<int> experimental = stable.FlatMap(value => DataResult<int>.Success(value + 1));
        Assert.Same(Lifecycle.Experimental, experimental.Lifecycle);
        Assert.Equal(3, experimental.Result());
    }

    [Fact]
    public void DataResult_partial_flat_map_combines_errors_and_lifecycles()
    {
        Lifecycle deprecated = Lifecycle.Deprecated(1);
        DataResult<int> first = DataResult<int>.Error("first", 1, Lifecycle.Stable);
        DataResult<int> second = first.FlatMap(value =>
            DataResult<int>.Error("second", value + 1, deprecated));

        Assert.False(second.IsSuccess);
        Assert.Equal("first; second", second.ErrorMessage);
        Assert.Equal(2, second.PartialValue);
        Assert.True(second.HasPartial);
        Assert.Same(deprecated, second.Lifecycle);
    }

    [Fact]
    public void Apply2stable_combines_success_values_and_lifecycles()
    {
        Lifecycle firstLifecycle = Lifecycle.Deprecated(4);
        Lifecycle secondLifecycle = Lifecycle.Deprecated(2);
        DataResult<int> first = DataResult<int>.Success(3, firstLifecycle);
        DataResult<int> second = DataResult<int>.Success(4, secondLifecycle);

        DataResult<int> result = first.Apply2stable((a, b) => a * 10 + b, second);

        Assert.True(result.IsSuccess);
        Assert.Equal(34, result.Result());
        Assert.Same(secondLifecycle, result.Lifecycle);
    }

    [Fact]
    public void Apply2stable_reports_second_error_before_first_error_lazily()
    {
        int firstCalls = 0;
        int secondCalls = 0;
        DataResult<int> first = DataResult<int>.Error(() =>
        {
            firstCalls++;
            return "first";
        });
        DataResult<int> second = DataResult<int>.Error(() =>
        {
            secondCalls++;
            return "second";
        });

        DataResult<int> result = first.Apply2stable((a, b) => a + b, second);

        Assert.False(result.IsSuccess);
        Assert.Equal(0, firstCalls);
        Assert.Equal(0, secondCalls);
        Assert.Equal("second; first", result.ErrorMessage);
        Assert.Equal(1, firstCalls);
        Assert.Equal(1, secondCalls);
    }

    [Fact]
    public void Apply2stable_combines_error_partials_and_lifecycles()
    {
        Lifecycle firstLifecycle = Lifecycle.Deprecated(5);
        Lifecycle secondLifecycle = Lifecycle.Deprecated(3);
        DataResult<int> first = DataResult<int>.Error("first", 2, firstLifecycle);
        DataResult<int> second = DataResult<int>.Error("second", 4, secondLifecycle);

        DataResult<int> bothPartial = first.Apply2stable((a, b) => a + b, second);
        Assert.Equal("second; first", bothPartial.ErrorMessage);
        Assert.True(bothPartial.HasPartial);
        Assert.Equal(6, bothPartial.PartialValue);
        Assert.Same(secondLifecycle, bothPartial.Lifecycle);

        DataResult<int> firstSuccess = DataResult<int>.Success(5, firstLifecycle);
        DataResult<int> secondFailed = firstSuccess.Apply2stable((a, b) => a + b, second);
        Assert.Equal("second", secondFailed.ErrorMessage);
        Assert.True(secondFailed.HasPartial);
        Assert.Equal(9, secondFailed.PartialValue);
        Assert.Same(secondLifecycle, secondFailed.Lifecycle);

        DataResult<int> firstFailedNoPartial = DataResult<int>.Error("first", firstLifecycle);
        DataResult<int> secondSuccess = firstFailedNoPartial.Apply2stable(
            (a, b) => a + b,
            DataResult<int>.Success(1, secondLifecycle));
        Assert.Equal("first", secondSuccess.ErrorMessage);
        Assert.False(secondSuccess.HasPartial);
        Assert.Same(secondLifecycle, secondSuccess.Lifecycle);
    }

    [Fact]
    public void DataResult_promote_partial_keeps_lifecycle()
    {
        Lifecycle deprecated = Lifecycle.Deprecated(4);
        DataResult<int> error = DataResult<int>.Error("bad", 5, deprecated);
        string? seen = null;
        DataResult<int> promoted = error.PromotePartial(message => seen = message);

        Assert.Equal("bad", seen);
        Assert.True(promoted.IsSuccess);
        Assert.Equal(5, promoted.Result());
        Assert.Same(deprecated, promoted.Lifecycle);
    }

    [Fact]
    public void MapCodec_xmap_transforms_encode_and_decode()
    {
        MapCodec<string> text = Codec.Int.FieldOf("value")
            .Xmap(value => value.ToString(), text => int.Parse(text));
        var compound = new CompoundTag();
        compound.Store(text, "42");

        Assert.Equal(42, compound.GetInt("value"));
        Assert.Equal("42", compound.Read(text));
    }

    [Fact]
    public void MapCodec_codec_encodes_and_decodes_a_compound()
    {
        Codec<int> codec = Codec.Int.FieldOf("value").Codec();
        var ops = NbtOps.Instance;

        Tag encoded = codec.EncodeStart(ops, 5).GetOrThrow();
        var compound = Assert.IsType<CompoundTag>(encoded);
        Assert.Equal(5, compound.GetInt("value"));
        Assert.Equal(5, codec.Parse(ops, encoded).GetOrThrow());
        Assert.False(codec.Parse(ops, StringTag.ValueOf("nope")).IsSuccess);
    }

    [Fact]
    public void MapCodec_codec_nests_as_compound_field()
    {
        Codec<int> point = Codec.Int.FieldOf("x").Codec();
        var outer = new CompoundTag();
        outer.Store("pos", point, 7);

        var inner = Assert.IsType<CompoundTag>(outer.Get("pos"));
        Assert.Equal(7, inner.GetInt("x"));
        Assert.Equal(7, outer.Read("pos", point));
    }

    [Fact]
    public void Optional_field_codec_handles_missing_present_and_absent_keys()
    {
        MapCodec<Optional<int>> codec = Codec.Int.OptionalFieldOf("value");
        var ops = NbtOps.Instance;

        var empty = new CompoundTag();
        DataResult<Optional<int>> missing = codec.Decode(ops, ops.GetMap(empty).GetOrThrow());
        Assert.True(missing.IsSuccess);
        Assert.False(missing.GetOrThrow().IsPresent);
        Assert.Equal(empty, codec.EncodeStart(ops, Optional<int>.Empty).GetOrThrow());

        var withValue = new CompoundTag();
        withValue.PutInt("value", 11);
        Assert.Equal(11, codec.Decode(ops, ops.GetMap(withValue).GetOrThrow()).GetOrThrow().Value);
        Assert.Equal(withValue, codec.EncodeStart(ops, Optional<int>.Of(11)).GetOrThrow());
    }

    [Fact]
    public void Lenient_optional_field_ignores_invalid_values()
    {
        MapCodec<Optional<int>> strict = Codec.Int.OptionalFieldOf("value");
        MapCodec<Optional<int>> lenient = Codec.Int.LenientOptionalFieldOf("value");
        var compound = new CompoundTag();
        compound.PutString("value", "text");
        MapLike<Tag> map = NbtOps.Instance.GetMap(compound).GetOrThrow();

        Assert.False(strict.Decode(NbtOps.Instance, map).IsSuccess);
        DataResult<Optional<int>> result = lenient.Decode(NbtOps.Instance, map);
        Assert.True(result.IsSuccess);
        Assert.False(result.GetOrThrow().IsPresent);
    }

    [Fact]
    public void Strict_optional_field_error_has_empty_optional_partial()
    {
        MapCodec<Optional<int>> codec = Codec.Int.OptionalFieldOf("value");
        var compound = new CompoundTag();
        compound.PutString("value", "text");

        DataResult<Optional<int>> result = codec.Decode(NbtOps.Instance, NbtOps.Instance.GetMap(compound).GetOrThrow());
        Assert.False(result.IsSuccess);
        Assert.True(result.HasPartial);
        Assert.False(result.PartialValue.IsPresent);
    }

    [Fact]
    public void Optional_field_with_default_uses_default_when_missing()
    {
        MapCodec<int> codec = Codec.Int.OptionalFieldOf("value", 99);
        var ops = NbtOps.Instance;
        var empty = new CompoundTag();

        Assert.Equal(99, codec.Decode(ops, ops.GetMap(empty).GetOrThrow()).GetOrThrow());
        Assert.True(Assert.IsType<CompoundTag>(codec.EncodeStart(ops, 99).GetOrThrow()).IsEmpty());

        var withValue = new CompoundTag();
        withValue.PutInt("value", 3);
        Assert.Equal(3, codec.Decode(ops, ops.GetMap(withValue).GetOrThrow()).GetOrThrow());
        Assert.Equal(withValue, codec.EncodeStart(ops, 3).GetOrThrow());
    }

    [Fact]
    public void List_codec_round_trips()
    {
        Codec<List<int>> codec = Codec.Int.ListOf();
        var ops = NbtOps.Instance;
        var values = new List<int> { 1, 2, 3 };

        Tag encoded = codec.EncodeStart(ops, values).GetOrThrow();
        Assert.Equal(new ListTag { IntTag.ValueOf(1), IntTag.ValueOf(2), IntTag.ValueOf(3) }, encoded);
        Assert.Equal(values, codec.Parse(ops, encoded).GetOrThrow());
    }

    [Fact]
    public void List_codec_reports_size_errors()
    {
        Codec<List<int>> codec = Codec.List(Codec.Int, 2, 3);
        var ops = NbtOps.Instance;

        DataResult<Tag> tooShort = codec.EncodeStart(ops, new List<int> { 1 });
        Assert.False(tooShort.IsSuccess);
        Assert.Contains("List is too short: 1, expected range [2-3]", tooShort.ErrorMessage);

        DataResult<Tag> tooLong = codec.EncodeStart(ops, new List<int> { 1, 2, 3, 4 });
        Assert.False(tooLong.IsSuccess);
        Assert.Contains("List is too long: 4, expected range [2-3]", tooLong.ErrorMessage);

        var shortTag = new ListTag { IntTag.ValueOf(1) };
        DataResult<List<int>> decodedShort = codec.Parse(ops, shortTag);
        Assert.False(decodedShort.IsSuccess);
        Assert.Contains("List is too short: 1, expected range [2-3]", decodedShort.ErrorMessage);

        var longTag = new ListTag
        {
            IntTag.ValueOf(1), IntTag.ValueOf(2), IntTag.ValueOf(3), IntTag.ValueOf(4),
        };
        DataResult<List<int>> decodedLong = codec.Parse(ops, longTag);
        Assert.False(decodedLong.IsSuccess);
        Assert.Contains("List is too long: 4, expected range [2-3]", decodedLong.ErrorMessage);
        Assert.True(decodedLong.HasPartial);
        Assert.Equal(new List<int> { 1, 2, 3 }, decodedLong.PartialValue);
    }

    [Fact]
    public void List_codec_records_failed_elements_in_partial_result()
    {
        Codec<List<int>> codec = Codec.Int.ListOf();
        var ops = NbtOps.Instance;
        var tag = new ListTag { IntTag.ValueOf(1), StringTag.ValueOf("bad"), IntTag.ValueOf(3) };

        DataResult<Pair<List<int>, Tag>> decoded = codec.Decode(ops, tag);
        Assert.False(decoded.IsSuccess);
        Assert.True(decoded.HasPartial);

        Pair<List<int>, Tag> partial = decoded.PartialValue!;
        Assert.Equal(new List<int> { 1, 3 }, partial.First);
        Assert.Equal(new ListTag { StringTag.ValueOf("bad") }, partial.Second);
    }

    [Fact]
    public void List_codec_combines_multiple_element_errors_in_java_apply2stable_order()
    {
        Codec<List<int>> codec = Codec.List(new LabelledErrorCodec());
        var tag = new ListTag
        {
            IntTag.ValueOf(1),
            StringTag.ValueOf("first"),
            IntTag.ValueOf(2),
            StringTag.ValueOf("second"),
            StringTag.ValueOf("third"),
        };

        DataResult<Pair<List<int>, Tag>> decoded = codec.Decode(NbtOps.Instance, tag);

        Assert.False(decoded.IsSuccess);
        Assert.Equal("bad third; bad second; bad first", decoded.ErrorMessage);
        Assert.True(decoded.HasPartial);
        Assert.Equal(new List<int> { 1, 2 }, decoded.PartialValue!.First);
        Assert.Equal(
            new ListTag { StringTag.ValueOf("first"), StringTag.ValueOf("second"), StringTag.ValueOf("third") },
            decoded.PartialValue.Second);
    }

    [Fact]
    public void List_codec_encode_fails_when_an_element_fails()
    {
        DataResult<Tag> encoded = Codec.List(new FailingEncodeIntCodec())
            .EncodeStart(NbtOps.Instance, new List<int> { 1, -1 });

        Assert.False(encoded.IsSuccess);
        Assert.Equal("negative", encoded.ErrorMessage);
    }

    [Fact]
    public void FlatXmap_round_trips_and_combines_lifecycles()
    {
        Lifecycle innerDecode = Lifecycle.Deprecated(5);
        Lifecycle innerEncode = Lifecycle.Deprecated(4);
        Lifecycle toLifecycle = Lifecycle.Deprecated(2);
        Lifecycle fromLifecycle = Lifecycle.Deprecated(3);
        Codec<string> codec = new LifecycleIntCodec(innerDecode, innerEncode).FlatXmap(
            value => DataResult<string>.Success(value.ToString(), toLifecycle),
            text => DataResult<int>.Success(int.Parse(text), fromLifecycle));
        var ops = NbtOps.Instance;

        DataResult<string> decoded = codec.Parse(ops, IntTag.ValueOf(7));
        Assert.True(decoded.IsSuccess);
        Assert.Equal("7", decoded.Result());
        Assert.Same(toLifecycle, decoded.Lifecycle);

        DataResult<Tag> encoded = codec.EncodeStart(ops, "9");
        Assert.True(encoded.IsSuccess);
        Assert.Equal(IntTag.ValueOf(9), encoded.Result());
        Assert.Same(fromLifecycle, encoded.Lifecycle);
    }

    [Fact]
    public void FlatXmap_error_paths_keep_messages_and_lifecycles()
    {
        var ops = NbtOps.Instance;
        Lifecycle errorLifecycle = Lifecycle.Deprecated(7);

        bool toCalled = false;
        Codec<int> rejectingTo = new LifecycleIntCodec(Lifecycle.Stable, Lifecycle.Stable).FlatXmap(
            value =>
            {
                toCalled = true;
                return DataResult<int>.Error("to failed", errorLifecycle);
            },
            value => DataResult<int>.Success(value, Lifecycle.Stable));
        DataResult<int> toError = rejectingTo.Parse(ops, IntTag.ValueOf(1));
        Assert.False(toError.IsSuccess);
        Assert.Equal("to failed", toError.ErrorMessage);
        Assert.Same(errorLifecycle, toError.Lifecycle);
        Assert.True(toCalled);

        Codec<int> rejectingFrom = new LifecycleIntCodec(Lifecycle.Experimental, Lifecycle.Experimental).FlatXmap(
            value => DataResult<int>.Success(value, Lifecycle.Stable),
            value => DataResult<int>.Error("from failed", errorLifecycle));
        DataResult<Tag> fromError = rejectingFrom.EncodeStart(ops, 1);
        Assert.False(fromError.IsSuccess);
        Assert.Equal("from failed", fromError.ErrorMessage);
        Assert.Same(errorLifecycle, fromError.Lifecycle);

        bool innerToCalled = false;
        Codec<int> failingDecode = Codec.Int.FlatXmap(
            value =>
            {
                innerToCalled = true;
                return DataResult<int>.Success(value);
            },
            value => DataResult<int>.Success(value));
        DataResult<int> innerError = failingDecode.Parse(ops, StringTag.ValueOf("x"));
        Assert.False(innerError.IsSuccess);
        Assert.Equal("Not a number", innerError.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, innerError.Lifecycle);
        Assert.False(innerToCalled);

        Codec<int> failingEncode = new FailingEncodeIntCodec().FlatXmap(
            value => DataResult<int>.Success(value, Lifecycle.Stable),
            value => DataResult<int>.Success(value, Lifecycle.Deprecated(2)));
        DataResult<Tag> innerEncodeError = failingEncode.EncodeStart(ops, -1);
        Assert.False(innerEncodeError.IsSuccess);
        Assert.Equal("negative", innerEncodeError.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, innerEncodeError.Lifecycle);
    }

    [Fact]
    public void StringResolver_round_trips_and_reports_unknown_names()
    {
        Codec<string> codec = Codec.StringResolver<string>(
            value => value == "unknown" ? null : value,
            name => name == "bad" ? null : name);
        var ops = NbtOps.Instance;

        Tag encoded = codec.EncodeStart(ops, "hello").GetOrThrow();
        Assert.Equal(StringTag.ValueOf("hello"), encoded);
        DataResult<string> decoded = codec.Parse(ops, encoded);
        Assert.True(decoded.IsSuccess);
        Assert.Equal("hello", decoded.Result());
        Assert.Same(Lifecycle.Experimental, decoded.Lifecycle);

        DataResult<string> unknownName = codec.Parse(ops, StringTag.ValueOf("bad"));
        Assert.False(unknownName.IsSuccess);
        Assert.Equal("Unknown element name: bad", unknownName.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, unknownName.Lifecycle);

        DataResult<Tag> unknownValue = codec.EncodeStart(ops, "unknown");
        Assert.False(unknownValue.IsSuccess);
        Assert.Equal("Element with unknown name: unknown", unknownValue.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, unknownValue.Lifecycle);
    }

    [Fact]
    public void StringResolver_keeps_inner_errors_and_does_not_call_mappers()
    {
        bool toStringCalled = false;
        bool fromStringCalled = false;
        Codec<string> codec = Codec.StringResolver<string>(
            value => { toStringCalled = true; return value; },
            name => { fromStringCalled = true; return name; });

        DataResult<string> decoded = codec.Parse(NbtOps.Instance, IntTag.ValueOf(1));
        Assert.False(decoded.IsSuccess);
        Assert.Equal("Not a string", decoded.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, decoded.Lifecycle);
        Assert.False(fromStringCalled);
        Assert.False(toStringCalled);
    }

    [Fact]
    public void IdResolverCodec_round_trips_and_reports_unknown_ids()
    {
        string[] names = ["zero", "one"];
        Codec<string> codec = ExtraCodecs.IdResolverCodec<string>(
            value => Array.IndexOf(names, value),
            id => id >= 0 && id < names.Length ? names[id] : null,
            -1);
        var ops = NbtOps.Instance;

        Tag encoded = codec.EncodeStart(ops, "one").GetOrThrow();
        Assert.Equal(IntTag.ValueOf(1), encoded);
        DataResult<string> decoded = codec.Parse(ops, IntTag.ValueOf(0));
        Assert.True(decoded.IsSuccess);
        Assert.Equal("zero", decoded.Result());
        Assert.Same(Lifecycle.Experimental, decoded.Lifecycle);

        DataResult<string> unknownId = codec.Parse(ops, IntTag.ValueOf(5));
        Assert.False(unknownId.IsSuccess);
        Assert.Equal("Unknown element id: 5", unknownId.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, unknownId.Lifecycle);

        DataResult<Tag> unknownValue = codec.EncodeStart(ops, "other");
        Assert.False(unknownValue.IsSuccess);
        Assert.Equal("Element with unknown id: other", unknownValue.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, unknownValue.Lifecycle);
    }

    [Fact]
    public void IdResolverCodec_keeps_inner_error_and_does_not_call_from_int()
    {
        bool fromIntCalled = false;
        Codec<string> codec = ExtraCodecs.IdResolverCodec<string>(
            value => value.Length,
            id => { fromIntCalled = true; return id.ToString(); },
            -1);

        DataResult<string> decoded = codec.Parse(NbtOps.Instance, StringTag.ValueOf("x"));
        Assert.False(decoded.IsSuccess);
        Assert.Equal("Not a number", decoded.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, decoded.Lifecycle);
        Assert.False(fromIntCalled);
    }

    [Fact]
    public void FlatComapMap_round_trips_and_combines_lifecycles()
    {
        Lifecycle innerDecode = Lifecycle.Deprecated(5);
        Lifecycle innerEncode = Lifecycle.Deprecated(4);
        Lifecycle fromLifecycle = Lifecycle.Deprecated(3);
        Codec<string> codec = new LifecycleIntCodec(innerDecode, innerEncode).FlatComapMap(
            value => value.ToString(),
            text => DataResult<int>.Success(int.Parse(text), fromLifecycle));
        var ops = NbtOps.Instance;

        DataResult<string> decoded = codec.Parse(ops, IntTag.ValueOf(7));
        Assert.True(decoded.IsSuccess);
        Assert.Equal("7", decoded.Result());
        Assert.Same(innerDecode, decoded.Lifecycle);

        DataResult<Tag> encoded = codec.EncodeStart(ops, "9");
        Assert.True(encoded.IsSuccess);
        Assert.Equal(IntTag.ValueOf(9), encoded.Result());
        Assert.Same(fromLifecycle, encoded.Lifecycle);
    }

    [Fact]
    public void FlatComapMap_error_paths_keep_messages_and_lifecycles()
    {
        var ops = NbtOps.Instance;
        Lifecycle errorLifecycle = Lifecycle.Deprecated(7);
        Codec<string> rejectingFrom = new LifecycleIntCodec(Lifecycle.Experimental, Lifecycle.Experimental).FlatComapMap<string>(
            value => value.ToString(),
            value => DataResult<int>.Error("from failed", errorLifecycle));
        DataResult<Tag> fromError = rejectingFrom.EncodeStart(ops, "1");
        Assert.False(fromError.IsSuccess);
        Assert.Equal("from failed", fromError.ErrorMessage);
        Assert.Same(errorLifecycle, fromError.Lifecycle);

        bool toCalled = false;
        Codec<string> failingDecode = Codec.Int.FlatComapMap(
            value =>
            {
                toCalled = true;
                return value.ToString();
            },
            text => DataResult<int>.Success(int.Parse(text)));
        DataResult<string> innerError = failingDecode.Parse(ops, StringTag.ValueOf("x"));
        Assert.False(innerError.IsSuccess);
        Assert.Equal("Not a number", innerError.ErrorMessage);
        Assert.Same(Lifecycle.Experimental, innerError.Lifecycle);
        Assert.False(toCalled);
    }

    [Fact]
    public void Validate_checks_values_and_combines_lifecycles()
    {
        Lifecycle innerDecode = Lifecycle.Deprecated(5);
        Lifecycle innerEncode = Lifecycle.Deprecated(4);
        Lifecycle acceptedLifecycle = Lifecycle.Deprecated(2);
        Lifecycle rejectedLifecycle = Lifecycle.Deprecated(6);
        Codec<int> codec = new LifecycleIntCodec(innerDecode, innerEncode).Validate(value =>
            value >= 0
                ? DataResult<int>.Success(value, acceptedLifecycle)
                : DataResult<int>.Error("negative", rejectedLifecycle));
        var ops = NbtOps.Instance;

        DataResult<int> decoded = codec.Parse(ops, IntTag.ValueOf(7));
        Assert.True(decoded.IsSuccess);
        Assert.Equal(7, decoded.Result());
        Assert.Same(acceptedLifecycle, decoded.Lifecycle);

        DataResult<int> decodeRejected = codec.Parse(ops, IntTag.ValueOf(-1));
        Assert.False(decodeRejected.IsSuccess);
        Assert.Equal("negative", decodeRejected.ErrorMessage);
        Assert.Same(innerDecode, decodeRejected.Lifecycle);

        DataResult<Tag> encoded = codec.EncodeStart(ops, 7);
        Assert.True(encoded.IsSuccess);
        Assert.Equal(IntTag.ValueOf(7), encoded.Result());
        Assert.Same(acceptedLifecycle, encoded.Lifecycle);

        DataResult<Tag> encodeRejected = codec.EncodeStart(ops, -1);
        Assert.False(encodeRejected.IsSuccess);
        Assert.Equal("negative", encodeRejected.ErrorMessage);
        Assert.Same(rejectedLifecycle, encodeRejected.Lifecycle);
    }

    [Fact]
    public void MapCodec_flat_xmap_transforms_encode_and_decode_and_reports_errors()
    {
        MapCodec<string> text = Codec.Int.FieldOf("value").FlatXmap(
            value => value >= 0
                ? DataResult<string>.Success(value.ToString())
                : DataResult<string>.Error("negative value"),
            text => int.TryParse(text, out int value)
                ? DataResult<int>.Success(value)
                : DataResult<int>.Error("not an int"));
        var ops = NbtOps.Instance;

        var compound = new CompoundTag();
        compound.Store(text, "42");
        Assert.Equal(42, compound.GetInt("value"));
        Assert.Equal("42", compound.Read(text));

        var invalidValue = new CompoundTag();
        invalidValue.PutInt("value", -1);
        DataResult<string> decodeError = text.Decode(ops, ops.GetMap(invalidValue).GetOrThrow());
        Assert.False(decodeError.IsSuccess);
        Assert.Equal("negative value", decodeError.ErrorMessage);

        DataResult<Tag> encodeError = text.EncodeStart(ops, "bad");
        Assert.False(encodeError.IsSuccess);
        Assert.Equal("not an int", encodeError.ErrorMessage);
    }

    [Fact]
    public void MapCodec_validate_checks_values_and_keeps_lifecycle()
    {
        Lifecycle innerLifecycle = Lifecycle.Deprecated(5);
        Lifecycle acceptedLifecycle = Lifecycle.Deprecated(2);
        Lifecycle rejectedLifecycle = Lifecycle.Deprecated(6);
        MapCodec<int> codec = new LifecycleIntCodec(innerLifecycle, innerLifecycle).FieldOf("value").Validate(value =>
            value >= 0
                ? DataResult<int>.Success(value, acceptedLifecycle)
                : DataResult<int>.Error("negative", rejectedLifecycle));
        var ops = NbtOps.Instance;

        var valid = new CompoundTag();
        valid.PutInt("value", 4);
        DataResult<int> decoded = codec.Decode(ops, ops.GetMap(valid).GetOrThrow());
        Assert.True(decoded.IsSuccess);
        Assert.Equal(4, decoded.Result());
        Assert.Same(acceptedLifecycle, decoded.Lifecycle);
        Assert.Equal(valid, codec.EncodeStart(ops, 4).GetOrThrow());

        var invalid = new CompoundTag();
        invalid.PutInt("value", -1);
        DataResult<int> decodeError = codec.Decode(ops, ops.GetMap(invalid).GetOrThrow());
        Assert.False(decodeError.IsSuccess);
        Assert.Equal("negative", decodeError.ErrorMessage);
        Assert.Same(innerLifecycle, decodeError.Lifecycle);

        DataResult<Tag> encodeError = codec.EncodeStart(ops, -1);
        Assert.False(encodeError.IsSuccess);
        Assert.Equal("negative", encodeError.ErrorMessage);
    }

    private sealed class ForwardingOps : DynamicOps<string>
    {
        private readonly Func<string, DataResult<IEnumerable<Pair<string, string>>>> _mapValues;
        private readonly Func<string, DataResult<IEnumerable<string>>> _stream;

        public ForwardingOps(
            Func<string, DataResult<IEnumerable<Pair<string, string>>>> mapValues,
            Func<string, DataResult<IEnumerable<string>>> stream)
        {
            _mapValues = mapValues;
            _stream = stream;
        }

        public override string Empty() => "";

        public override U ConvertTo<U>(DynamicOps<U> outOps, string input) =>
            throw new NotSupportedException();

        public override DataResult<object> GetNumberValue(string input) =>
            input == "number"
                ? DataResult<object>.Success(1)
                : DataResult<object>.Error("not a number");

        public override string CreateNumeric(object value) => value.ToString() ?? "";

        public override DataResult<bool> GetBooleanValue(string input) => throw new NotSupportedException();

        public override string CreateBoolean(bool value) => throw new NotSupportedException();

        public override DataResult<string> GetStringValue(string input) => throw new NotSupportedException();

        public override string CreateString(string value) => value;

        public override DataResult<string> MergeToList(string list, string value) =>
            throw new NotSupportedException();

        public override DataResult<string> MergeToMap(string map, string key, string value) =>
            throw new NotSupportedException();

        public override DataResult<IEnumerable<Pair<string, string>>> GetMapValues(string input) =>
            _mapValues(input);

        public override string CreateMap(IEnumerable<Pair<string, string>> map) =>
            throw new NotSupportedException();

        public override DataResult<IEnumerable<string>> GetStream(string input) => _stream(input);

        public override string CreateList(IEnumerable<string> input) => throw new NotSupportedException();

        public override string Remove(string input, string key) => throw new NotSupportedException();
    }

    private sealed class LifecycleIntCodec : Codec<int>
    {
        private readonly Lifecycle _decodeLifecycle;
        private readonly Lifecycle _encodeLifecycle;

        public LifecycleIntCodec(Lifecycle decodeLifecycle, Lifecycle encodeLifecycle)
        {
            _decodeLifecycle = decodeLifecycle;
            _encodeLifecycle = encodeLifecycle;
        }

        public override DataResult<Pair<int, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input)
        {
            DataResult<object> number = ops.GetNumberValue(input);
            return number.IsSuccess
                ? DataResult<Pair<int, TOps>>.Success(
                    Pair<int, TOps>.Of(Convert.ToInt32(number.Result()!), input),
                    _decodeLifecycle)
                : DataResult<Pair<int, TOps>>.Error(number.ErrorMessage!, number.Lifecycle);
        }

        public override DataResult<TOps> Encode<TOps>(int input, DynamicOps<TOps> ops, TOps prefix) =>
            DataResult<TOps>.Success(ops.CreateInt(input), _encodeLifecycle);
    }

    private sealed class LabelledErrorCodec : Codec<int>
    {
        public override DataResult<Pair<int, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input)
        {
            DataResult<object> number = ops.GetNumberValue(input);
            if (number.IsSuccess)
            {
                return DataResult<Pair<int, TOps>>.Success(
                    Pair<int, TOps>.Of(Convert.ToInt32(number.Result()), input));
            }

            DataResult<string> label = ops.GetStringValue(input);
            return label.IsSuccess
                ? DataResult<Pair<int, TOps>>.Error("bad " + label.Result())
                : DataResult<Pair<int, TOps>>.Error(label.ErrorMessage!);
        }

        public override DataResult<TOps> Encode<TOps>(int input, DynamicOps<TOps> ops, TOps prefix) =>
            DataResult<TOps>.Error("unused");
    }

    private sealed class FailingEncodeIntCodec : Codec<int>
    {
        public override DataResult<Pair<int, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
            DataResult<Pair<int, TOps>>.Error("unused");

        public override DataResult<TOps> Encode<TOps>(int input, DynamicOps<TOps> ops, TOps prefix) =>
            input >= 0
                ? DataResult<TOps>.Success(ops.CreateInt(input))
                : DataResult<TOps>.Error("negative");
    }
}
