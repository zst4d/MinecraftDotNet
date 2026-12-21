using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Material;

namespace MinecraftDotNet.World.Item;

/// <summary>
/// The sixteen dye colors. Partial port of the Java 26.3
/// <c>net.minecraft.world.item.DyeColor</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: the sixteen values with ids, serialized names, map/terracotta
/// colors, opaqued texture diffuse and text colors, raw firework colors,
/// cloned <see cref="Values"/>, <see cref="ValueOf"/>, <see cref="ByName(string?)"/>,
/// <see cref="ById"/> (continuous with Java's ZERO out-of-bounds strategy),
/// <see cref="ByFireworkColor"/>, <see cref="Codec"/>, deprecated
/// <see cref="LegacyIdCodec"/>, <see cref="GetSerializedName"/> and
/// <see cref="ToString"/>.
/// </para>
/// <para>
/// Deferred until its dependencies exist: <c>getMixedColor</c> (needs
/// <c>ServerLevel</c>, item components, crafting recipes and stacks) and
/// <c>STREAM_CODEC</c> (needs the network byte-buffer codec layer).
/// </para>
/// </remarks>
public sealed class DyeColor : StringRepresentable
{
    public static readonly DyeColor White = new(0, "WHITE", "white", 16383998, MapColor.Snow, MapColor.TerracottaWhite, 15790320, 16777215);
    public static readonly DyeColor Orange = new(1, "ORANGE", "orange", 16351261, MapColor.ColorOrange, MapColor.TerracottaOrange, 15435844, 16738335);
    public static readonly DyeColor Magenta = new(2, "MAGENTA", "magenta", 13061821, MapColor.ColorMagenta, MapColor.TerracottaMagenta, 12801229, 16711935);
    public static readonly DyeColor LightBlue = new(3, "LIGHT_BLUE", "light_blue", 3847130, MapColor.ColorLightBlue, MapColor.TerracottaLightBlue, 6719955, 10141901);
    public static readonly DyeColor Yellow = new(4, "YELLOW", "yellow", 16701501, MapColor.ColorYellow, MapColor.TerracottaYellow, 14602026, 16776960);
    public static readonly DyeColor Lime = new(5, "LIME", "lime", 8439583, MapColor.ColorLightGreen, MapColor.TerracottaLightGreen, 4312372, 12582656);
    public static readonly DyeColor Pink = new(6, "PINK", "pink", 15961002, MapColor.ColorPink, MapColor.TerracottaPink, 14188952, 16738740);
    public static readonly DyeColor Gray = new(7, "GRAY", "gray", 4673362, MapColor.ColorGray, MapColor.TerracottaGray, 4408131, 8421504);
    public static readonly DyeColor LightGray = new(8, "LIGHT_GRAY", "light_gray", 10329495, MapColor.ColorLightGray, MapColor.TerracottaLightGray, 11250603, 13882323);
    public static readonly DyeColor Cyan = new(9, "CYAN", "cyan", 1481884, MapColor.ColorCyan, MapColor.TerracottaCyan, 2651799, 65535);
    public static readonly DyeColor Purple = new(10, "PURPLE", "purple", 8991416, MapColor.ColorPurple, MapColor.TerracottaPurple, 8073150, 10494192);
    public static readonly DyeColor Blue = new(11, "BLUE", "blue", 3949738, MapColor.ColorBlue, MapColor.TerracottaBlue, 2437522, 255);
    public static readonly DyeColor Brown = new(12, "BROWN", "brown", 8606770, MapColor.ColorBrown, MapColor.TerracottaBrown, 5320730, 9127187);
    public static readonly DyeColor Green = new(13, "GREEN", "green", 6192150, MapColor.ColorGreen, MapColor.TerracottaGreen, 3887386, 65280);
    public static readonly DyeColor Red = new(14, "RED", "red", 11546150, MapColor.ColorRed, MapColor.TerracottaRed, 11743532, 16711680);
    public static readonly DyeColor Black = new(15, "BLACK", "black", 1908001, MapColor.ColorBlack, MapColor.TerracottaBlack, 1973019, 0);

    private static readonly DyeColor[] AllValues =
    [
        White, Orange, Magenta, LightBlue, Yellow, Lime, Pink, Gray,
        LightGray, Cyan, Purple, Blue, Brown, Green, Red, Black,
    ];

    private static readonly Func<int, DyeColor> ByIdFunction = ByIdMap.Continuous(
        static color => color._id,
        AllValues,
        ByIdMap.OutOfBoundsStrategy.Zero);

    /// <summary>Java <c>DyeColor.CODEC</c>.</summary>
    public static readonly StringRepresentable.EnumCodec<DyeColor> Codec =
        StringRepresentable.FromEnum(() => AllValues);

    /// <summary>Java <c>DyeColor.LEGACY_ID_CODEC</c> (deprecated): byte id lookup.</summary>
    public static readonly Codec<DyeColor> LegacyIdCodec = MinecraftDotNet.Serialization.Codec.Byte.Xmap(
        static id => ById(id),
        static color => unchecked((sbyte)color._id));

    private static readonly Dictionary<int, DyeColor> FireworkColors = CreateFireworkColors();

    private readonly int _id;
    private readonly string _constantName;
    private readonly string _name;
    private readonly MapColor _mapColor;
    private readonly MapColor _terracottaColor;
    private readonly int _textureDiffuseColor;
    private readonly int _fireworkColor;
    private readonly int _textColor;

    private DyeColor(
        int id,
        string constantName,
        string name,
        int textureDiffuseColor,
        MapColor mapColor,
        MapColor terracottaColor,
        int fireworkColor,
        int textColor)
    {
        _id = id;
        _constantName = constantName;
        _name = name;
        _mapColor = mapColor;
        _terracottaColor = terracottaColor;
        _textureDiffuseColor = ARGB.Opaque(textureDiffuseColor);
        _fireworkColor = fireworkColor;
        _textColor = ARGB.Opaque(textColor);
    }

    /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
    public static DyeColor[] Values => (DyeColor[])AllValues.Clone();

    public static DyeColor ById(int id) => ByIdFunction(id);

    public static DyeColor? ByName(string? name) => Codec.ByName(name);

    public static DyeColor? ByName(string? name, DyeColor? defaultValue) =>
        Codec.ByName(name) ?? defaultValue;

    public static DyeColor ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (DyeColor color in AllValues)
        {
            if (color._constantName == name)
            {
                return color;
            }
        }

        throw new ArgumentException("No enum constant DyeColor." + name, nameof(name));
    }

    public static DyeColor? ByFireworkColor(int color) =>
        FireworkColors.TryGetValue(color, out DyeColor? found) ? found : null;

    public int GetId() => _id;

    public string GetName() => _name;

    public int GetTextureDiffuseColor() => _textureDiffuseColor;

    public MapColor GetMapColor() => _mapColor;

    public MapColor GetTerracottaColor() => _terracottaColor;

    public int GetFireworkColor() => _fireworkColor;

    public int GetTextColor() => _textColor;

    public string GetSerializedName() => _name;

    public override string ToString() => _name;

    private static Dictionary<int, DyeColor> CreateFireworkColors()
    {
        var map = new Dictionary<int, DyeColor>();
        foreach (DyeColor color in AllValues)
        {
            if (!map.TryAdd(color._fireworkColor, color))
            {
                throw new InvalidOperationException("Duplicate firework color " + color._fireworkColor);
            }
        }

        return map;
    }
}
