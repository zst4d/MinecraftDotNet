using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Item;
using MinecraftDotNet.World.Level.Material;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// DyeColor and the continuous ByIdMap helper, checked against the Java 26.3
/// <c>DyeColor</c> and <c>ByIdMap</c> sources.
/// </summary>
public class DyeColorTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    private static readonly string[] ConstantNames =
    [
        "WHITE", "ORANGE", "MAGENTA", "LIGHT_BLUE", "YELLOW", "LIME", "PINK", "GRAY",
        "LIGHT_GRAY", "CYAN", "PURPLE", "BLUE", "BROWN", "GREEN", "RED", "BLACK",
    ];

    private static readonly string[] Names =
    [
        "white", "orange", "magenta", "light_blue", "yellow", "lime", "pink", "gray",
        "light_gray", "cyan", "purple", "blue", "brown", "green", "red", "black",
    ];

    private static readonly int[] TextureDiffuseColors =
    [
        unchecked((int)0xFFF9FFFE), unchecked((int)0xFFF9801D), unchecked((int)0xFFC74EBD),
        unchecked((int)0xFF3AB3DA), unchecked((int)0xFFFED83D), unchecked((int)0xFF80C71F),
        unchecked((int)0xFFF38BAA), unchecked((int)0xFF474F52), unchecked((int)0xFF9D9D97),
        unchecked((int)0xFF169C9C), unchecked((int)0xFF8932B8), unchecked((int)0xFF3C44AA),
        unchecked((int)0xFF835432), unchecked((int)0xFF5E7C16), unchecked((int)0xFFB02E26),
        unchecked((int)0xFF1D1D21),
    ];

    private static readonly int[] FireworkColors =
    [
        0x00F0F0F0, 0x00EB8844, 0x00C354CD, 0x006689D3, 0x00DECF2A, 0x0041CD34,
        0x00D88198, 0x00434343, 0x00ABABAB, 0x00287697, 0x007B2FBE, 0x00253192,
        0x0051301A, 0x003B511A, 0x00B3312C, 0x001E1B1B,
    ];

    private static readonly int[] TextColors =
    [
        unchecked((int)0xFFFFFFFF), unchecked((int)0xFFFF681F), unchecked((int)0xFFFF00FF),
        unchecked((int)0xFF9AC0CD), unchecked((int)0xFFFFFF00), unchecked((int)0xFFBFFF00),
        unchecked((int)0xFFFF69B4), unchecked((int)0xFF808080), unchecked((int)0xFFD3D3D3),
        unchecked((int)0xFF00FFFF), unchecked((int)0xFFA020F0), unchecked((int)0xFF0000FF),
        unchecked((int)0xFF8B4513), unchecked((int)0xFF00FF00), unchecked((int)0xFFFF0000),
        unchecked((int)0xFF000000),
    ];

    private static readonly MapColor[] MapColors =
    [
        MapColor.Snow, MapColor.ColorOrange, MapColor.ColorMagenta, MapColor.ColorLightBlue,
        MapColor.ColorYellow, MapColor.ColorLightGreen, MapColor.ColorPink, MapColor.ColorGray,
        MapColor.ColorLightGray, MapColor.ColorCyan, MapColor.ColorPurple, MapColor.ColorBlue,
        MapColor.ColorBrown, MapColor.ColorGreen, MapColor.ColorRed, MapColor.ColorBlack,
    ];

    private static readonly MapColor[] TerracottaColors =
    [
        MapColor.TerracottaWhite, MapColor.TerracottaOrange, MapColor.TerracottaMagenta,
        MapColor.TerracottaLightBlue, MapColor.TerracottaYellow, MapColor.TerracottaLightGreen,
        MapColor.TerracottaPink, MapColor.TerracottaGray, MapColor.TerracottaLightGray,
        MapColor.TerracottaCyan, MapColor.TerracottaPurple, MapColor.TerracottaBlue,
        MapColor.TerracottaBrown, MapColor.TerracottaGreen, MapColor.TerracottaRed,
        MapColor.TerracottaBlack,
    ];

    [Fact]
    public void DyeColor_values_ids_names_and_lookup_match_java()
    {
        DyeColor[] values = DyeColor.Values;
        DyeColor[] secondCall = DyeColor.Values;

        Assert.Equal(16, values.Length);
        Assert.NotSame(values, secondCall);
        Assert.Equal(values, secondCall);
        Assert.Equal(Names, values.Select(static color => color.GetSerializedName()).ToArray());
        Assert.Equal(Names, values.Select(static color => color.GetName()).ToArray());
        Assert.Equal(Names, values.Select(static color => color.ToString()).ToArray());
        Assert.Equal(Enumerable.Range(0, 16), values.Select(static color => color.GetId()).ToArray());

        for (int i = 0; i < values.Length; i++)
        {
            DyeColor color = values[i];
            Assert.Equal(i, color.GetId());
            Assert.Same(color, DyeColor.ById(i));
            Assert.Same(color, DyeColor.ValueOf(ConstantNames[i]));
            Assert.Same(color, DyeColor.ByName(Names[i]));
            Assert.Same(color, DyeColor.Codec.ByName(Names[i]));
            Assert.Null(DyeColor.ByName(ConstantNames[i]));
            Assert.Null(DyeColor.ByName(Names[i].ToUpperInvariant()));
        }

        Assert.Same(DyeColor.White, DyeColor.Values[0]);
        Assert.Same(DyeColor.Orange, DyeColor.Values[1]);
        Assert.Same(DyeColor.Magenta, DyeColor.Values[2]);
        Assert.Same(DyeColor.LightBlue, DyeColor.Values[3]);
        Assert.Same(DyeColor.Yellow, DyeColor.Values[4]);
        Assert.Same(DyeColor.Lime, DyeColor.Values[5]);
        Assert.Same(DyeColor.Pink, DyeColor.Values[6]);
        Assert.Same(DyeColor.Gray, DyeColor.Values[7]);
        Assert.Same(DyeColor.LightGray, DyeColor.Values[8]);
        Assert.Same(DyeColor.Cyan, DyeColor.Values[9]);
        Assert.Same(DyeColor.Purple, DyeColor.Values[10]);
        Assert.Same(DyeColor.Blue, DyeColor.Values[11]);
        Assert.Same(DyeColor.Brown, DyeColor.Values[12]);
        Assert.Same(DyeColor.Green, DyeColor.Values[13]);
        Assert.Same(DyeColor.Red, DyeColor.Values[14]);
        Assert.Same(DyeColor.Black, DyeColor.Values[15]);

        Assert.Null(DyeColor.ByName(null));
        Assert.Null(DyeColor.ByName("nope"));
        Assert.Null(DyeColor.ByName(null, null));
        Assert.Null(DyeColor.ByName("nope", null));
        Assert.Same(DyeColor.Red, DyeColor.ByName(null, DyeColor.Red));
        Assert.Same(DyeColor.Red, DyeColor.ByName("nope", DyeColor.Red));
        Assert.Same(DyeColor.Cyan, DyeColor.ByName("cyan", DyeColor.Red));
        Assert.Same(DyeColor.Cyan, DyeColor.ByName("cyan", null));

        ArgumentException error = Assert.Throws<ArgumentException>(() => DyeColor.ValueOf("NOPE"));
        Assert.StartsWith("No enum constant DyeColor.NOPE", error.Message);
        Assert.Equal("name", error.ParamName);
        Assert.Throws<ArgumentNullException>(() => DyeColor.ValueOf(null!));
    }

    [Fact]
    public void DyeColor_colors_match_java_packing_and_map_colors()
    {
        DyeColor[] values = DyeColor.Values;
        for (int i = 0; i < values.Length; i++)
        {
            DyeColor color = values[i];
            Assert.Equal(TextureDiffuseColors[i], color.GetTextureDiffuseColor());
            Assert.Equal(FireworkColors[i], color.GetFireworkColor());
            Assert.Equal(TextColors[i], color.GetTextColor());
            Assert.Same(MapColors[i], color.GetMapColor());
            Assert.Same(TerracottaColors[i], color.GetTerracottaColor());
            Assert.Equal(0xFF, (color.GetTextureDiffuseColor() >> 24) & 0xFF);
            Assert.Equal(0xFF, (color.GetTextColor() >> 24) & 0xFF);
            Assert.Equal(0x00, (color.GetFireworkColor() >> 24) & 0xFF);
        }

        Assert.Equal(16, values.Select(static color => color.GetMapColor()).Distinct().Count());
        Assert.Equal(16, values.Select(static color => color.GetTerracottaColor()).Distinct().Count());
        Assert.Empty(values.Select(static color => color.GetMapColor()).Intersect(
            values.Select(static color => color.GetTerracottaColor())));
    }

    [Fact]
    public void DyeColor_byId_uses_zero_out_of_bounds_strategy()
    {
        DyeColor[] values = DyeColor.Values;
        for (int i = 0; i < values.Length; i++)
        {
            Assert.Same(values[i], DyeColor.ById(i));
        }

        Assert.Same(DyeColor.White, DyeColor.ById(-1));
        Assert.Same(DyeColor.White, DyeColor.ById(16));
        Assert.Same(DyeColor.White, DyeColor.ById(1000));
        Assert.Same(DyeColor.White, DyeColor.ById(int.MinValue));
        Assert.Same(DyeColor.White, DyeColor.ById(int.MaxValue));
    }

    [Fact]
    public void DyeColor_byFireworkColor_round_trips_all_values_and_rejects_unknowns()
    {
        DyeColor[] values = DyeColor.Values;
        Assert.Equal(16, values.Select(static color => color.GetFireworkColor()).Distinct().Count());

        foreach (DyeColor color in values)
        {
            Assert.Same(color, DyeColor.ByFireworkColor(color.GetFireworkColor()));
        }

        // Firework colors are stored raw without an alpha channel.
        Assert.Null(DyeColor.ByFireworkColor(ARGB.Opaque(DyeColor.White.GetFireworkColor())));
        Assert.Null(DyeColor.ByFireworkColor(DyeColor.White.GetTextColor()));
        Assert.Null(DyeColor.ByFireworkColor(-1));
        Assert.Null(DyeColor.ByFireworkColor(0x00FFFFFF));
        Assert.Null(DyeColor.ByFireworkColor(int.MinValue));
        Assert.Null(DyeColor.ByFireworkColor(int.MaxValue));
    }

    [Fact]
    public void DyeColor_codecs_match_java()
    {
        Tag encoded = DyeColor.Codec.EncodeStart(Ops, DyeColor.LightBlue).GetOrThrow();
        Assert.Equal(StringTag.ValueOf("light_blue"), encoded);
        Assert.Same(DyeColor.LightBlue, DyeColor.Codec.Parse(Ops, encoded).GetOrThrow());

        DataResult<DyeColor> unknown = DyeColor.Codec.Parse(Ops, StringTag.ValueOf("LIGHT_BLUE"));
        Assert.False(unknown.IsSuccess);
        Assert.Equal("Unknown element name: LIGHT_BLUE", unknown.ErrorMessage);
        Assert.False(DyeColor.Codec.Parse(Ops, IntTag.ValueOf(3)).IsSuccess);

        Assert.Equal(
            ByteTag.ValueOf(15),
            DyeColor.LegacyIdCodec.EncodeStart(Ops, DyeColor.Black).GetOrThrow());
        Assert.Equal(
            ByteTag.ValueOf(0),
            DyeColor.LegacyIdCodec.EncodeStart(Ops, DyeColor.White).GetOrThrow());
        Assert.Same(
            DyeColor.Black,
            DyeColor.LegacyIdCodec.Parse(Ops, ByteTag.ValueOf(15)).GetOrThrow());
        Assert.Same(
            DyeColor.White,
            DyeColor.LegacyIdCodec.Parse(Ops, ByteTag.ValueOf((sbyte)-1)).GetOrThrow());
        Assert.Same(
            DyeColor.White,
            DyeColor.LegacyIdCodec.Parse(Ops, ByteTag.ValueOf((sbyte)16)).GetOrThrow());
        Assert.Same(
            DyeColor.White,
            DyeColor.LegacyIdCodec.Parse(Ops, ByteTag.ValueOf(unchecked((sbyte)255))).GetOrThrow());
        Assert.Same(
            DyeColor.LightBlue,
            DyeColor.LegacyIdCodec.Parse(Ops, DoubleTag.ValueOf(3.7)).GetOrThrow());
        Assert.False(DyeColor.LegacyIdCodec.Parse(Ops, StringTag.ValueOf("3")).IsSuccess);
    }

    [Fact]
    public void ByIdMap_continuous_sorts_by_id_and_applies_strategies()
    {
        var zero = new IdValue(0, "zero");
        var one = new IdValue(1, "one");
        var two = new IdValue(2, "two");
        IdValue[] values = [two, zero, one];

        Func<int, IdValue> byZero = ByIdMap.Continuous(
            static value => value.Id, values, ByIdMap.OutOfBoundsStrategy.Zero);
        Func<int, IdValue> byWrap = ByIdMap.Continuous(
            static value => value.Id, values, ByIdMap.OutOfBoundsStrategy.Wrap);
        Func<int, IdValue> byClamp = ByIdMap.Continuous(
            static value => value.Id, values, ByIdMap.OutOfBoundsStrategy.Clamp);

        // Lookups are ordered by id, not by the input array order.
        Assert.Same(zero, byZero(0));
        Assert.Same(one, byZero(1));
        Assert.Same(two, byZero(2));
        Assert.Same(zero, byZero(-1));
        Assert.Same(zero, byZero(3));
        Assert.Same(zero, byZero(int.MinValue));
        Assert.Same(zero, byZero(int.MaxValue));

        Assert.Same(two, byWrap(-1));
        Assert.Same(two, byWrap(-4));
        Assert.Same(zero, byWrap(3));
        Assert.Same(one, byWrap(int.MinValue));
        Assert.Same(one, byWrap(int.MaxValue));

        Assert.Same(zero, byClamp(-1));
        Assert.Same(zero, byClamp(int.MinValue));
        Assert.Same(two, byClamp(3));
        Assert.Same(two, byClamp(int.MaxValue));

        // The id map snapshots the supplied array.
        values[1] = new IdValue(1, "changed");
        Assert.Same(one, byZero(1));
    }

    [Fact]
    public void ByIdMap_continuous_rejects_invalid_definitions_and_arguments()
    {
        ArgumentException empty = Assert.Throws<ArgumentException>(() =>
            ByIdMap.Continuous(static value => value.Id, Array.Empty<IdValue>(), ByIdMap.OutOfBoundsStrategy.Zero));
        Assert.Equal("Empty value list", empty.Message);

        ArgumentException negative = Assert.Throws<ArgumentException>(() =>
            ByIdMap.Continuous(
                static value => value.Id,
                [new IdValue(-1, "negative"), new IdValue(0, "zero")],
                ByIdMap.OutOfBoundsStrategy.Zero));
        Assert.Contains("Values are not continous, found index -1", negative.Message);

        ArgumentException tooHigh = Assert.Throws<ArgumentException>(() =>
            ByIdMap.Continuous(
                static value => value.Id,
                [new IdValue(0, "zero"), new IdValue(2, "two")],
                ByIdMap.OutOfBoundsStrategy.Wrap));
        Assert.Contains("Values are not continous, found index 2", tooHigh.Message);

        ArgumentException duplicate = Assert.Throws<ArgumentException>(() =>
            ByIdMap.Continuous(
                static value => value.Id,
                [new IdValue(0, "first"), new IdValue(0, "second")],
                ByIdMap.OutOfBoundsStrategy.Clamp));
        Assert.StartsWith("Duplicate entry on id 0: current=", duplicate.Message);
        Assert.Contains("previous=", duplicate.Message);

        Assert.Throws<ArgumentNullException>(() =>
            ByIdMap.Continuous<IdValue>(null!, [], ByIdMap.OutOfBoundsStrategy.Zero));
        Assert.Throws<ArgumentNullException>(() =>
            ByIdMap.Continuous<IdValue>(static value => value.Id, null!, ByIdMap.OutOfBoundsStrategy.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ByIdMap.Continuous(
                static value => value.Id,
                [new IdValue(0, "zero")],
                (ByIdMap.OutOfBoundsStrategy)99));
    }

    private sealed record IdValue(int Id, string Name);
}
