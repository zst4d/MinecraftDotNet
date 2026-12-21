using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Material;

/// <summary>
/// Map color palette. Port of the Java 26.3
/// <c>net.minecraft.world.level.material.MapColor</c>.
/// </summary>
/// <remarks>
/// C# member names map to Java constants by PascalCase, for example
/// <see cref="ColorLightBlue"/> = <c>COLOR_LIGHT_BLUE</c> and
/// <see cref="TerracottaLightGray"/> = <c>TERRACOTTA_LIGHT_GRAY</c>.
/// <see cref="Brightness"/> is a sealed class with static instances, following
/// the port's convention for Java enum-like types.
/// </remarks>
public sealed class MapColor
{
    private static readonly MapColor?[] MaterialColors = new MapColor?[64];

    public static readonly MapColor None = new(0, 0);
    public static readonly MapColor Grass = new(1, 8368696);
    public static readonly MapColor Sand = new(2, 16247203);
    public static readonly MapColor Wool = new(3, 13092807);
    public static readonly MapColor Fire = new(4, 16711680);
    public static readonly MapColor Ice = new(5, 10526975);
    public static readonly MapColor Metal = new(6, 10987431);
    public static readonly MapColor Plant = new(7, 31744);
    public static readonly MapColor Snow = new(8, 16777215);
    public static readonly MapColor Clay = new(9, 10791096);
    public static readonly MapColor Dirt = new(10, 9923917);
    public static readonly MapColor Stone = new(11, 7368816);
    public static readonly MapColor Water = new(12, 4210943);
    public static readonly MapColor Wood = new(13, 9402184);
    public static readonly MapColor Quartz = new(14, 16776437);
    public static readonly MapColor ColorOrange = new(15, 14188339);
    public static readonly MapColor ColorMagenta = new(16, 11685080);
    public static readonly MapColor ColorLightBlue = new(17, 6724056);
    public static readonly MapColor ColorYellow = new(18, 15066419);
    public static readonly MapColor ColorLightGreen = new(19, 8375321);
    public static readonly MapColor ColorPink = new(20, 15892389);
    public static readonly MapColor ColorGray = new(21, 5000268);
    public static readonly MapColor ColorLightGray = new(22, 10066329);
    public static readonly MapColor ColorCyan = new(23, 5013401);
    public static readonly MapColor ColorPurple = new(24, 8339378);
    public static readonly MapColor ColorBlue = new(25, 3361970);
    public static readonly MapColor ColorBrown = new(26, 6704179);
    public static readonly MapColor ColorGreen = new(27, 6717235);
    public static readonly MapColor ColorRed = new(28, 10040115);
    public static readonly MapColor ColorBlack = new(29, 1644825);
    public static readonly MapColor Gold = new(30, 16445005);
    public static readonly MapColor Diamond = new(31, 6085589);
    public static readonly MapColor Lapis = new(32, 4882687);
    public static readonly MapColor Emerald = new(33, 55610);
    public static readonly MapColor Podzol = new(34, 8476209);
    public static readonly MapColor Nether = new(35, 7340544);
    public static readonly MapColor TerracottaWhite = new(36, 13742497);
    public static readonly MapColor TerracottaOrange = new(37, 10441252);
    public static readonly MapColor TerracottaMagenta = new(38, 9787244);
    public static readonly MapColor TerracottaLightBlue = new(39, 7367818);
    public static readonly MapColor TerracottaYellow = new(40, 12223780);
    public static readonly MapColor TerracottaLightGreen = new(41, 6780213);
    public static readonly MapColor TerracottaPink = new(42, 10505550);
    public static readonly MapColor TerracottaGray = new(43, 3746083);
    public static readonly MapColor TerracottaLightGray = new(44, 8874850);
    public static readonly MapColor TerracottaCyan = new(45, 5725276);
    public static readonly MapColor TerracottaPurple = new(46, 8014168);
    public static readonly MapColor TerracottaBlue = new(47, 4996700);
    public static readonly MapColor TerracottaBrown = new(48, 4993571);
    public static readonly MapColor TerracottaGreen = new(49, 5001770);
    public static readonly MapColor TerracottaRed = new(50, 9321518);
    public static readonly MapColor TerracottaBlack = new(51, 2430480);
    public static readonly MapColor CrimsonNylium = new(52, 12398641);
    public static readonly MapColor CrimsonStem = new(53, 9715553);
    public static readonly MapColor CrimsonHyphae = new(54, 6035741);
    public static readonly MapColor WarpedNylium = new(55, 1474182);
    public static readonly MapColor WarpedStem = new(56, 3837580);
    public static readonly MapColor WarpedHyphae = new(57, 5647422);
    public static readonly MapColor WarpedWartBlock = new(58, 1356933);
    public static readonly MapColor Deepslate = new(59, 6579300);
    public static readonly MapColor RawIron = new(60, 14200723);
    public static readonly MapColor GlowLichen = new(61, 8365974);

    private MapColor(int id, int col)
    {
        if (id < 0 || id > 63)
        {
            throw new ArgumentOutOfRangeException(
                nameof(id),
                id,
                "Map colour ID must be between 0 and 63 (inclusive)");
        }

        Id = id;
        Col = col;
        MaterialColors[id] = this;
    }

    /// <summary>Java <c>id</c>: palette index 0..63.</summary>
    public int Id { get; }

    /// <summary>Java <c>col</c>: packed RGB value without alpha.</summary>
    public int Col { get; }

    public int CalculateARGBColor(Brightness brightness)
    {
        if (ReferenceEquals(this, None))
        {
            return 0;
        }

        ArgumentNullException.ThrowIfNull(brightness);
        return ARGB.ScaleRgb(ARGB.Opaque(Col), brightness.Modifier);
    }

    public static MapColor ById(int id)
    {
        if (id < 0 || id >= MaterialColors.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(id),
                id,
                $"Index {id} out of bounds for length {MaterialColors.Length}");
        }

        return ByIdUnsafe(id);
    }

    public static int GetColorFromPackedId(int packedId)
    {
        int val = packedId & 0xFF;
        return ByIdUnsafe(val >> 2).CalculateARGBColor(Brightness.ById(val & 3));
    }

    public sbyte GetPackedId(Brightness brightness)
    {
        ArgumentNullException.ThrowIfNull(brightness);
        return unchecked((sbyte)((Id << 2) | (brightness.Id & 3)));
    }

    private static MapColor ByIdUnsafe(int id) => MaterialColors[id] ?? None;

    /// <summary>Java <c>MapColor.Brightness</c>.</summary>
    public sealed class Brightness
    {
        public static readonly Brightness Low = new(0, 180);
        public static readonly Brightness Normal = new(1, 220);
        public static readonly Brightness High = new(2, 255);
        public static readonly Brightness Lowest = new(3, 135);

        private static readonly Brightness[] AllValues = [Low, Normal, High, Lowest];

        private Brightness(int id, int modifier)
        {
            Id = id;
            Modifier = modifier;
        }

        /// <summary>Java <c>id</c>.</summary>
        public int Id { get; }

        /// <summary>Java <c>modifier</c>: brightness scale out of 255.</summary>
        public int Modifier { get; }

        public static Brightness[] Values => (Brightness[])AllValues.Clone();

        public static Brightness ById(int id)
        {
            if (id < 0 || id >= AllValues.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(id),
                    id,
                    $"Index {id} out of bounds for length {AllValues.Length}");
            }

            return AllValues[id];
        }
    }
}
