using MinecraftDotNet;
using MinecraftDotNet.Resources;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected values come from the Java 26.3 <c>net.minecraft.resources.Identifier</c>
/// rules: namespace over <c>[a-z0-9_.-]</c> except <c>".."</c>, path over
/// <c>[a-z0-9/._-]</c>, empty namespace and path allowed, first separator split,
/// and ordering by path then namespace.
/// </summary>
public class IdentifierTests
{
    // ---- Constants ----

    [Fact]
    public void Constants_MatchJava()
    {
        Assert.Equal(':', Identifier.NamespaceSeparator);
        Assert.Equal("minecraft", Identifier.DefaultNamespace);
        Assert.Equal("realms", Identifier.RealmsNamespace);
        Assert.Equal("[a-z0-9_.-]", Identifier.AllowedNamespaceCharacters);
    }

    // ---- Parse ----

    [Theory]
    [InlineData("stone", "minecraft", "stone")]
    [InlineData("minecraft:stone", "minecraft", "stone")]
    [InlineData("modid:path/to/thing.png", "modid", "path/to/thing.png")]
    [InlineData(":stone", "minecraft", "stone")]
    [InlineData("", "minecraft", "")]
    [InlineData(":", "minecraft", "")]
    [InlineData("modid:", "modid", "")]
    [InlineData("a.b-c_d:e_f-g.h", "a.b-c_d", "e_f-g.h")]
    [InlineData("minecraft:..", "minecraft", "..")]
    public void Parse_Valid(string input, string expectedNamespace, string expectedPath)
    {
        Identifier id = Identifier.Parse(input);
        Assert.Equal(expectedNamespace, id.Namespace);
        Assert.Equal(expectedPath, id.Path);
    }

    [Theory]
    [InlineData("Stone")]            // uppercase path
    [InlineData("Minecraft:stone")]  // uppercase namespace
    [InlineData("..:stone")]         // ".." namespace rejected
    [InlineData("a:b:c")]            // ':' is not a path character
    [InlineData("a/b:stone")]        // '/' is not a namespace character
    [InlineData("minecraft:stone!")] // '!' is not a path character
    [InlineData("minecraft:stone block")]
    public void Parse_Invalid_ThrowsIdentifierException(string input)
    {
        Assert.Throws<IdentifierException>(() => Identifier.Parse(input));
    }

    [Fact]
    public void Parse_InvalidPath_MessageMatchesJava()
    {
        IdentifierException ex = Assert.Throws<IdentifierException>(() => Identifier.Parse("minecraft:Stone"));
        Assert.Equal("Non [a-z0-9/._-] character in path of location: minecraft:Stone", ex.Message);
    }

    [Fact]
    public void Parse_InvalidNamespace_MessageMatchesJava()
    {
        IdentifierException ex = Assert.Throws<IdentifierException>(() => Identifier.Parse("Minecraft:stone"));
        Assert.Equal("Non [a-z0-9_.-] character in namespace of identifier: Minecraft:stone", ex.Message);
    }

    [Fact]
    public void Parse_InvalidNamespace_ReportsPathInMessage()
    {
        // Java validates the namespace first and includes the whole split in the message.
        IdentifierException ex = Assert.Throws<IdentifierException>(() => Identifier.Parse("Bad:also bad"));
        Assert.Equal("Non [a-z0-9_.-] character in namespace of identifier: Bad:also bad", ex.Message);
    }

    // ---- TryParse ----

    [Theory]
    [InlineData("stone", "minecraft", "stone")]
    [InlineData("modid:path/to/thing.png", "modid", "path/to/thing.png")]
    [InlineData(":stone", "minecraft", "stone")]
    [InlineData("", "minecraft", "")]
    [InlineData(":", "minecraft", "")]
    [InlineData("modid:", "modid", "")]
    [InlineData("minecraft:..", "minecraft", "..")]
    public void TryParse_Valid(string input, string expectedNamespace, string expectedPath)
    {
        Identifier? id = Identifier.TryParse(input);
        Assert.NotNull(id);
        Assert.Equal(expectedNamespace, id.Namespace);
        Assert.Equal(expectedPath, id.Path);
    }

    [Theory]
    [InlineData("Stone")]
    [InlineData("Minecraft:stone")]
    [InlineData("..:stone")]
    [InlineData("a:b:c")]
    [InlineData("a/b:stone")]
    [InlineData("xy:z?")]
    public void TryParse_Invalid_ReturnsNull(string input)
    {
        Assert.Null(Identifier.TryParse(input));
    }

    // ---- FromNamespaceAndPath / TryBuild / WithDefaultNamespace ----

    [Fact]
    public void FromNamespaceAndPath_Valid()
    {
        Identifier id = Identifier.FromNamespaceAndPath("modid", "path/thing");
        Assert.Equal("modid:path/thing", id.ToString());
    }

    [Fact]
    public void FromNamespaceAndPath_InvalidNamespace_Throws()
    {
        IdentifierException ex = Assert.Throws<IdentifierException>(
            () => Identifier.FromNamespaceAndPath("Modid", "thing"));
        Assert.Equal("Non [a-z0-9_.-] character in namespace of identifier: Modid:thing", ex.Message);
    }

    [Fact]
    public void FromNamespaceAndPath_InvalidPath_Throws()
    {
        IdentifierException ex = Assert.Throws<IdentifierException>(
            () => Identifier.FromNamespaceAndPath("modid", "Thing"));
        Assert.Equal("Non [a-z0-9/._-] character in path of location: modid:Thing", ex.Message);
    }

    [Fact]
    public void FromNamespaceAndPath_EmptyPartsAreValidAsInJava()
    {
        Identifier id = Identifier.FromNamespaceAndPath("", "");
        Assert.Equal("", id.Namespace);
        Assert.Equal("", id.Path);
        Assert.Equal(":", id.ToString());
    }

    [Fact]
    public void FromNamespaceAndPath_DotDotNamespaceIsRejected()
    {
        // Java validates the namespace with isValidNamespace, which rejects "..".
        IdentifierException ex = Assert.Throws<IdentifierException>(
            () => Identifier.FromNamespaceAndPath("..", "stone"));
        Assert.Equal("Non [a-z0-9_.-] character in namespace of identifier: ..:stone", ex.Message);
    }

    [Fact]
    public void TryBuild_UsesFullValidation()
    {
        Assert.Equal("a:b", Identifier.TryBuild("a", "b")!.ToString());
        Assert.Null(Identifier.TryBuild("..", "b"));
        Assert.Null(Identifier.TryBuild("A", "b"));
        Assert.Null(Identifier.TryBuild("a", "B"));
        Assert.Equal(":", Identifier.TryBuild("", "")!.ToString());
    }

    [Fact]
    public void WithDefaultNamespace_Valid()
    {
        Identifier id = Identifier.WithDefaultNamespace("block/stone");
        Assert.Equal("minecraft", id.Namespace);
        Assert.Equal("block/stone", id.Path);
    }

    [Fact]
    public void WithDefaultNamespace_InvalidPath_ThrowsWithMinecraftInMessage()
    {
        IdentifierException ex = Assert.Throws<IdentifierException>(
            () => Identifier.WithDefaultNamespace("Stone"));
        Assert.Equal("Non [a-z0-9/._-] character in path of location: minecraft:Stone", ex.Message);
    }

    // ---- BySeparator / TryBySeparator ----

    [Theory]
    [InlineData("textures/block/stone.png", '/', "textures", "block/stone.png")]
    [InlineData("stone", '/', "minecraft", "stone")]
    [InlineData("/stone", '/', "minecraft", "stone")]
    [InlineData("textures/", '/', "textures", "")]
    public void BySeparator_WithSlash(string input, char separator, string expectedNamespace, string expectedPath)
    {
        Identifier id = Identifier.BySeparator(input, separator);
        Assert.Equal(expectedNamespace, id.Namespace);
        Assert.Equal(expectedPath, id.Path);
    }

    [Fact]
    public void BySeparator_NoMatchingSeparator_TreatsWholeStringAsPath()
    {
        // With '/' as separator there is no split, so ':' stays in the path and fails validation.
        Assert.Throws<IdentifierException>(() => Identifier.BySeparator("modid:thing", '/'));
    }

    [Theory]
    [InlineData("/stone", '/', "minecraft", "stone")]
    [InlineData("textures/block/stone.png", '/', "textures", "block/stone.png")]
    [InlineData("a/b/c", '/', "a", "b/c")]
    public void TryBySeparator_WithSlash(string input, char separator, string expectedNamespace, string expectedPath)
    {
        Identifier? id = Identifier.TryBySeparator(input, separator);
        Assert.NotNull(id);
        Assert.Equal(expectedNamespace, id.Namespace);
        Assert.Equal(expectedPath, id.Path);
    }

    [Fact]
    public void TryBySeparator_Invalid_ReturnsNull()
    {
        Assert.Null(Identifier.TryBySeparator("Modid:thing", ':'));
        Assert.Null(Identifier.TryBySeparator("modid:Thing", ':'));
        Assert.Null(Identifier.TryBySeparator("..:thing", ':'));
        Assert.Null(Identifier.TryBySeparator("a/b:c", ':'));
        Assert.Null(Identifier.TryBySeparator("bad path", '/'));
        Assert.Null(Identifier.TryBySeparator("modid:", '/'));
    }

    // ---- Getters and modifiers ----

    [Fact]
    public void WithPath_ReplacesPathAndKeepsNamespace()
    {
        Identifier id = Identifier.Parse("modid:a/b").WithPath("c/d");
        Assert.Equal("modid:c/d", id.ToString());
    }

    [Fact]
    public void WithPath_Invalid_Throws()
    {
        Assert.Throws<IdentifierException>(() => Identifier.Parse("modid:a").WithPath("Bad"));
    }

    [Fact]
    public void WithPrefixAndSuffix()
    {
        Identifier id = Identifier.Parse("modid:stone");
        Assert.Equal("modid:polished_stone", id.WithPrefix("polished_").ToString());
        Assert.Equal("modid:stone_bricks", id.WithSuffix("_bricks").ToString());
        Assert.Equal("modid:stone", id.ToString()); // original unchanged
    }

    // ---- Equality, hash, ordering ----

    [Fact]
    public void Equality_UsesNamespaceAndPath()
    {
        Identifier a = Identifier.Parse("minecraft:stone");
        Identifier b = Identifier.FromNamespaceAndPath("minecraft", "stone");
        Identifier c = Identifier.Parse("minecraft:dirt");
        Identifier d = Identifier.Parse("other:stone");

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);
        Assert.NotEqual(a, d);
        Assert.False(a.Equals(null));
    }

    [Fact]
    public void GetHashCode_MatchesJavaFormula()
    {
        // Java: 31 * "minecraft".hashCode() + "stone".hashCode()
        // "minecraft".hashCode() = 695073197, "stone".hashCode() = 109770853 -> 182203480.
        Assert.Equal(182203480, Identifier.Parse("minecraft:stone").GetHashCode());
    }

    [Fact]
    public void ToString_UsesNamespaceColonPath()
    {
        Assert.Equal("minecraft:stone", Identifier.Parse("stone").ToString());
        Assert.Equal("modid:a/b/c.png", Identifier.Parse("modid:a/b/c.png").ToString());
    }

    [Fact]
    public void CompareTo_PathFirstThenNamespace()
    {
        // Same path: namespace breaks the tie.
        Assert.True(Identifier.Parse("a:x").CompareTo(Identifier.Parse("b:x")) < 0);
        Assert.True(Identifier.Parse("b:x").CompareTo(Identifier.Parse("a:x")) > 0);
        Assert.Equal(0, Identifier.Parse("a:x").CompareTo(Identifier.Parse("a:x")));

        // Different path: path decides even when namespace order is opposite.
        Assert.True(Identifier.Parse("z:a").CompareTo(Identifier.Parse("a:b")) < 0);
        Assert.True(Identifier.Parse("a:b").CompareTo(Identifier.Parse("z:a")) > 0);

        // Ordinal order: '.' (46) < '/' (47) < '0' (48) < 'a' (97).
        Assert.True(Identifier.Parse("m:a").CompareTo(Identifier.Parse("m:a/b")) < 0);
        Assert.True(Identifier.Parse("m:a/b").CompareTo(Identifier.Parse("m:a.b")) > 0);
    }

    [Fact]
    public void CompareTo_ReturnsJavaStringCompareToDifference()
    {
        // Java returns the difference of the first differing chars, not just a sign.
        Assert.Equal('a' - 'b', Identifier.Parse("m:a").CompareTo(Identifier.Parse("m:b")));
        Assert.Equal(1, Identifier.Parse("m:ab").CompareTo(Identifier.Parse("m:a")));
        Assert.Equal(-1, Identifier.Parse("m:a").CompareTo(Identifier.Parse("m:ab")));
    }

    [Fact]
    public void CompareTo_Null_Throws()
    {
        // Java compareTo dereferences its argument and throws NullPointerException.
        Assert.Throws<ArgumentNullException>(() => Identifier.Parse("minecraft:stone").CompareTo(null));
    }

    [Fact]
    public void Sort_UsesCompareToOrder()
    {
        Identifier[] ids =
        [
            Identifier.Parse("b:x"),
            Identifier.Parse("z:a"),
            Identifier.Parse("a:x"),
            Identifier.Parse("a:b"),
        ];
        Array.Sort(ids);
        Assert.Equal(new[] { "z:a", "a:b", "a:x", "b:x" }, ids.Select(i => i.ToString()).ToArray());
    }

    // ---- Derivations ----

    [Fact]
    public void ToDebugFileName_ReplacesSlashAndColon()
    {
        Assert.Equal("minecraft_textures_block_stone.png",
            Identifier.Parse("minecraft:textures/block/stone.png").ToDebugFileName());
    }

    [Theory]
    [InlineData("minecraft:stone", "minecraft.stone", "stone", "stone")]
    [InlineData("modid:path/to/thing", "modid.path/to/thing", "modid.path/to/thing", "modid:path/to/thing")]
    public void LanguageKeysAndShortString(string input, string fullKey, string shortKey, string shortString)
    {
        Identifier id = Identifier.Parse(input);
        Assert.Equal(fullKey, id.ToLanguageKey());
        Assert.Equal(shortKey, id.ToShortLanguageKey());
        Assert.Equal(shortString, id.ToShortString());
    }

    [Fact]
    public void LanguageKeysWithPrefixAndSuffix()
    {
        Identifier id = Identifier.Parse("modid:block.stone");
        Assert.Equal("block.modid.block.stone", id.ToLanguageKey("block"));
        Assert.Equal("block.modid.block.stone.name", id.ToLanguageKey("block", "name"));
    }

    // ---- Character and string validation ----

    [Theory]
    [InlineData('a', true)]
    [InlineData('z', true)]
    [InlineData('0', true)]
    [InlineData('9', true)]
    [InlineData('_', true)]
    [InlineData('-', true)]
    [InlineData('.', true)]
    [InlineData('/', true)]
    [InlineData(':', true)]
    [InlineData('A', false)]
    [InlineData(' ', false)]
    [InlineData('@', false)]
    public void IsAllowedInIdentifier(char c, bool expected)
    {
        Assert.Equal(expected, Identifier.IsAllowedInIdentifier(c));
    }

    [Theory]
    [InlineData('/', true)]
    [InlineData(':', false)]
    [InlineData('A', false)]
    [InlineData('.', true)]
    public void ValidPathChar(char c, bool expected)
    {
        Assert.Equal(expected, Identifier.ValidPathChar(c));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("stone", true)]
    [InlineData("a/b/c.png", true)]
    [InlineData("..", true)]       // dots are allowed; only namespaces reject ".."
    [InlineData("a:b", false)]
    [InlineData("Stone", false)]
    [InlineData("a b", false)]
    public void IsValidPath(string path, bool expected)
    {
        Assert.Equal(expected, Identifier.IsValidPath(path));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("minecraft", true)]
    [InlineData("mod.id-1_2", true)]
    [InlineData(".", true)]
    [InlineData("..", false)]
    [InlineData("a/b", false)]
    [InlineData("Modid", false)]
    [InlineData("a:b", false)]
    public void IsValidNamespace(string @namespace, bool expected)
    {
        Assert.Equal(expected, Identifier.IsValidNamespace(@namespace));
    }
}
