using System.Globalization;
using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block;
using Xunit;

namespace MinecraftDotNet.Tests;

public class StringRepresentableTests
{
    public static TheoryData<StringRepresentable, string> Values => new()
    {
        { Direction.Down, "down" },
        { Direction.Up, "up" },
        { Direction.North, "north" },
        { Direction.South, "south" },
        { Direction.West, "west" },
        { Direction.East, "east" },
        { Direction.Axis.X, "x" },
        { Direction.Axis.Y, "y" },
        { Direction.Axis.Z, "z" },
        { FrontAndTop.DownEast, "down_east" },
        { FrontAndTop.DownNorth, "down_north" },
        { FrontAndTop.DownSouth, "down_south" },
        { FrontAndTop.DownWest, "down_west" },
        { FrontAndTop.UpEast, "up_east" },
        { FrontAndTop.UpNorth, "up_north" },
        { FrontAndTop.UpSouth, "up_south" },
        { FrontAndTop.UpWest, "up_west" },
        { FrontAndTop.WestUp, "west_up" },
        { FrontAndTop.EastUp, "east_up" },
        { FrontAndTop.NorthUp, "north_up" },
        { FrontAndTop.SouthUp, "south_up" },
        { Rotation.None, "none" },
        { Rotation.Clockwise90, "clockwise_90" },
        { Rotation.Clockwise180, "180" },
        { Rotation.CounterClockwise90, "counterclockwise_90" },
        { Mirror.None, "none" },
        { Mirror.LeftRight, "left_right" },
        { Mirror.FrontBack, "front_back" },
    };

    [Theory]
    [MemberData(nameof(Values))]
    public void Existing_enum_like_types_implement_StringRepresentable(StringRepresentable value, string name)
    {
        Assert.Equal(name, value.GetSerializedName());
    }

    [Fact]
    public void Threshold_matches_java()
    {
        Assert.Equal(16, StringRepresentable.PreBuiltMapThreshold);
    }

    [Fact]
    public void CreateNameLookup_finds_values_in_small_arrays()
    {
        TestValue[] values =
        [
            new("alpha"),
            new("beta"),
            new("gamma"),
        ];

        Func<string, TestValue?> lookup = StringRepresentable.CreateNameLookup(values);
        Assert.Same(values[0], lookup("alpha"));
        Assert.Same(values[1], lookup("beta"));
        Assert.Same(values[2], lookup("gamma"));
        Assert.Null(lookup("missing"));
        Assert.Null(lookup("ALPHA"));
        Assert.Null(lookup(null!));
    }

    [Fact]
    public void CreateNameLookup_uses_custom_converter()
    {
        TestValue[] values =
        [
            new("Alpha"),
            new("Beta"),
        ];

        Func<string, TestValue?> lookup =
            StringRepresentable.CreateNameLookup(values, value => value.GetSerializedName().ToUpperInvariant());
        Assert.Same(values[0], lookup("ALPHA"));
        Assert.Same(values[1], lookup("BETA"));
        Assert.Null(lookup("Alpha"));
    }

    [Fact]
    public void CreateNameLookup_finds_values_in_arrays_above_threshold()
    {
        TestValue[] values = NamedValues(17);

        Func<string, TestValue?> lookup = StringRepresentable.CreateNameLookup(values);
        Assert.Same(values[0], lookup("v0"));
        Assert.Same(values[16], lookup("v16"));
        Assert.Null(lookup("missing"));
        Assert.Null(lookup(null!));
    }

    [Fact]
    public void CreateNameLookup_uses_linear_scan_at_threshold()
    {
        // At exactly 16 values Java scans linearly, so a duplicate name returns the first match.
        TestValue[] values = [.. NamedValues(15), new TestValue("v0")];

        Func<string, TestValue?> lookup = StringRepresentable.CreateNameLookup(values);
        Assert.Same(values[0], lookup("v0"));
    }

    [Fact]
    public void CreateNameLookup_rejects_duplicate_names_above_threshold()
    {
        TestValue[] values = [.. NamedValues(16), new TestValue("v0")];

        Assert.Throws<InvalidOperationException>(() => StringRepresentable.CreateNameLookup(values));
    }

    [Fact]
    public void CreateNameLookup_rejects_null_arguments()
    {
        TestValue[] values = [new("alpha")];
        Assert.Throws<ArgumentNullException>(() => StringRepresentable.CreateNameLookup<TestValue>(null!));
        Assert.Throws<ArgumentNullException>(() => StringRepresentable.CreateNameLookup(values, null!));
    }

    [Fact]
    public void FromEnum_round_trips_names_and_looks_up_by_name()
    {
        StringRepresentable.EnumCodec<TestKind> codec = StringRepresentable.FromEnum(() => TestKind.Values);
        var ops = NbtOps.Instance;

        Tag encoded = codec.EncodeStart(ops, TestKind.Beta).GetOrThrow();
        Assert.Equal(StringTag.ValueOf("beta"), encoded);
        Assert.Same(TestKind.Beta, codec.Parse(ops, encoded).GetOrThrow());

        DataResult<TestKind> unknown = codec.Parse(ops, StringTag.ValueOf("missing"));
        Assert.False(unknown.IsSuccess);
        Assert.Equal("Unknown element name: missing", unknown.ErrorMessage);

        Assert.Same(TestKind.Gamma, codec.ByName("gamma"));
        Assert.Null(codec.ByName("missing"));
        Assert.Same(TestKind.Alpha, codec.ByName("missing", TestKind.Alpha));
        Assert.Same(TestKind.Alpha, codec.ByName("missing", () => TestKind.Alpha));
    }

    [Fact]
    public void FromEnumWithMapping_decodes_mapped_names_and_encodes_serialized_names()
    {
        StringRepresentable.EnumCodec<TestKind> codec = StringRepresentable.FromEnumWithMapping(
            () => TestKind.Values, name => name.ToUpperInvariant());
        var ops = NbtOps.Instance;

        Assert.Same(TestKind.Beta, codec.Parse(ops, StringTag.ValueOf("BETA")).GetOrThrow());
        Assert.Same(TestKind.Beta, codec.ByName("BETA"));
        Assert.Equal(StringTag.ValueOf("beta"), codec.EncodeStart(ops, TestKind.Beta).GetOrThrow());
        Assert.False(codec.Parse(ops, StringTag.ValueOf("beta")).IsSuccess);
    }

    [Fact]
    public void FromValues_round_trips_and_reports_unknown_names()
    {
        TestValue alpha = new("alpha");
        TestValue beta = new("beta");
        TestValue[] values = [alpha, beta];
        Codec<TestValue> codec = StringRepresentable.FromValues(() => values);
        var ops = NbtOps.Instance;

        Tag encoded = codec.EncodeStart(ops, beta).GetOrThrow();
        Assert.Equal(StringTag.ValueOf("beta"), encoded);
        Assert.Same(beta, codec.Parse(ops, encoded).GetOrThrow());

        DataResult<TestValue> unknownName = codec.Parse(ops, StringTag.ValueOf("missing"));
        Assert.False(unknownName.IsSuccess);
        Assert.Equal("Unknown element name: missing", unknownName.ErrorMessage);

        // As in Java, the normal string path encodes any value with a non-null serialized name.
        Assert.Equal(StringTag.ValueOf("other"), codec.EncodeStart(ops, new TestValue("other")).GetOrThrow());
    }

    [Fact]
    public void FromEnum_uses_integer_ids_when_maps_are_compressed()
    {
        StringRepresentable.EnumCodec<TestKind> codec = StringRepresentable.FromEnum(() => TestKind.Values);
        var ops = new CompressingNbtOps();

        Tag encoded = codec.EncodeStart(ops, TestKind.Gamma).GetOrThrow();
        Assert.Equal(IntTag.ValueOf(2), encoded);
        Assert.Same(TestKind.Gamma, codec.Parse(ops, encoded).GetOrThrow());
        Assert.Same(TestKind.Alpha, codec.Parse(ops, IntTag.ValueOf(0)).GetOrThrow());

        DataResult<TestKind> unknownId = codec.Parse(ops, IntTag.ValueOf(9));
        Assert.False(unknownId.IsSuccess);
        Assert.Equal("Unknown element id: 9", unknownId.ErrorMessage);
    }

    [Fact]
    public void FromValues_rejects_unknown_value_ids_when_maps_are_compressed()
    {
        TestValue alpha = new("alpha");
        TestValue[] values = [alpha];
        Codec<TestValue> codec = StringRepresentable.FromValues(() => values);
        var ops = new CompressingNbtOps();

        Assert.Same(alpha, codec.Parse(ops, IntTag.ValueOf(0)).GetOrThrow());

        DataResult<TestValue> badId = codec.Parse(ops, IntTag.ValueOf(3));
        Assert.False(badId.IsSuccess);
        Assert.Equal("Unknown element id: 3", badId.ErrorMessage);

        DataResult<Tag> unknownValue = codec.EncodeStart(ops, new TestValue("other"));
        Assert.False(unknownValue.IsSuccess);
        Assert.StartsWith("Element with unknown id: ", unknownValue.ErrorMessage);
    }

    [Fact]
    public void CreateIndexLookup_matches_java_lookup_rules()
    {
        var small = new List<string> { "a", "b", "a" };
        Func<string, int> smallLookup = MinecraftDotNet.Util.Util.CreateIndexLookup(small);
        Assert.Equal(0, smallLookup("a"));
        Assert.Equal(1, smallLookup("b"));
        Assert.Equal(-1, smallLookup("missing"));

        var large = new List<string> { "a", "b", "c", "d", "e", "f", "g", "a" };
        Func<string, int> largeLookup = MinecraftDotNet.Util.Util.CreateIndexLookup(large);
        Assert.Equal(7, largeLookup("a"));
        Assert.Equal(4, largeLookup("e"));
        Assert.Equal(-1, largeLookup("missing"));
    }

    [Fact]
    public void Keys_returns_serialized_names_in_order_as_ops_strings()
    {
        Keyable keyable = StringRepresentable.Keys(TestKind.Values);
        List<Tag> keys = keyable.Keys(NbtOps.Instance).ToList();

        Assert.Equal(
            new[] { StringTag.ValueOf("alpha"), StringTag.ValueOf("beta"), StringTag.ValueOf("gamma") },
            keys);
        Assert.Throws<ArgumentNullException>(() => StringRepresentable.Keys(null!));
    }

    [Fact]
    public void Keys_uses_the_provided_ops()
    {
        Keyable keyable = StringRepresentable.Keys([Direction.North, Direction.East]);

        Assert.Equal(
            new[] { StringTag.ValueOf("north"), StringTag.ValueOf("east") },
            keyable.Keys(NbtOps.Instance).ToList());
    }

    private static TestValue[] NamedValues(int count) =>
        Enumerable.Range(0, count)
            .Select(i => new TestValue("v" + i.ToString(CultureInfo.InvariantCulture)))
            .ToArray();

    private sealed class TestKind : StringRepresentable
    {
        public static readonly TestKind Alpha = new("alpha");
        public static readonly TestKind Beta = new("beta");
        public static readonly TestKind Gamma = new("gamma");
        public static readonly TestKind[] Values = [Alpha, Beta, Gamma];

        private readonly string _name;

        private TestKind(string name) => _name = name;

        public string GetSerializedName() => _name;

        public override string ToString() => _name;
    }

    private sealed class CompressingNbtOps : DynamicOps<Tag>
    {
        private static readonly NbtOps Inner = NbtOps.Instance;

        public override bool CompressMaps() => true;

        public override Tag Empty() => Inner.Empty();

        public override U ConvertTo<U>(DynamicOps<U> outOps, Tag input) => Inner.ConvertTo(outOps, input);

        public override DataResult<object> GetNumberValue(Tag input) => Inner.GetNumberValue(input);

        public override Tag CreateNumeric(object value) => Inner.CreateNumeric(value);

        public override Tag CreateByte(sbyte value) => Inner.CreateByte(value);

        public override Tag CreateShort(short value) => Inner.CreateShort(value);

        public override Tag CreateInt(int value) => Inner.CreateInt(value);

        public override Tag CreateLong(long value) => Inner.CreateLong(value);

        public override Tag CreateFloat(float value) => Inner.CreateFloat(value);

        public override Tag CreateDouble(double value) => Inner.CreateDouble(value);

        public override DataResult<bool> GetBooleanValue(Tag input) => Inner.GetBooleanValue(input);

        public override Tag CreateBoolean(bool value) => Inner.CreateBoolean(value);

        public override DataResult<string> GetStringValue(Tag input) => Inner.GetStringValue(input);

        public override Tag CreateString(string value) => Inner.CreateString(value);

        public override DataResult<Tag> MergeToList(Tag list, Tag value) => Inner.MergeToList(list, value);

        public override DataResult<Tag> MergeToMap(Tag map, Tag key, Tag value) => Inner.MergeToMap(map, key, value);

        public override DataResult<IEnumerable<Pair<Tag, Tag>>> GetMapValues(Tag input) => Inner.GetMapValues(input);

        public override Tag CreateMap(IEnumerable<Pair<Tag, Tag>> map) => Inner.CreateMap(map);

        public override DataResult<IEnumerable<Tag>> GetStream(Tag input) => Inner.GetStream(input);

        public override Tag CreateList(IEnumerable<Tag> input) => Inner.CreateList(input);

        public override Tag Remove(Tag input, string key) => Inner.Remove(input, key);
    }

    private sealed record TestValue(string Name) : StringRepresentable
    {
        public string GetSerializedName() => Name;
    }
}
