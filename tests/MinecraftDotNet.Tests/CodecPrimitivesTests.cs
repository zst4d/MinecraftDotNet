using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Codec tests for Identifier, Direction, Rotation and Mirror, checked against
/// the Java 26.3 sources and DataFixerUpper behavior.
/// </summary>
public class CodecPrimitivesTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    [Fact]
    public void Identifier_codec_round_trips_and_reports_java_error()
    {
        Identifier stone = Identifier.Parse("minecraft:stone");
        DataResult<Tag> encoded = Identifier.Codec.EncodeStart(Ops, stone);
        Assert.Equal(StringTag.ValueOf("minecraft:stone"), encoded.GetOrThrow());
        Assert.Same(Lifecycle.Stable, encoded.Lifecycle);

        DataResult<Identifier> decoded = Identifier.Codec.Parse(Ops, StringTag.ValueOf("stone"));
        Assert.Equal(stone, decoded.GetOrThrow());
        Assert.Same(Lifecycle.Stable, decoded.Lifecycle);

        DataResult<Identifier> invalid = Identifier.Codec.Parse(Ops, StringTag.ValueOf("Bad Space"));
        Assert.False(invalid.IsSuccess);
        Assert.Equal(
            "Not a valid resource location: Bad Space " +
            "Non [a-z0-9/._-] character in path of location: minecraft:Bad Space",
            invalid.ErrorMessage);

        DataResult<Identifier> read = Identifier.Read("prefix:path/to/thing");
        Assert.Equal(Identifier.FromNamespaceAndPath("prefix", "path/to/thing"), read.GetOrThrow());
        Assert.Equal(
            "Not a valid resource location: Upper:path Non [a-z0-9_.-] character in namespace of identifier: Upper:path",
            Identifier.Read("Upper:path").ErrorMessage);
    }

    [Fact]
    public void Direction_codec_round_trips_and_matches_java_lookup()
    {
        Assert.Same(Direction.Up, Direction.Codec.ByName("up"));
        Assert.Null(Direction.Codec.ByName("UP"));
        Assert.Equal(StringTag.ValueOf("up"), Direction.Codec.EncodeStart(Ops, Direction.Up).GetOrThrow());
        Assert.Same(Direction.North, Direction.Codec.Parse(Ops, StringTag.ValueOf("north")).GetOrThrow());
        DataResult<Direction> unknown = Direction.Codec.Parse(Ops, StringTag.ValueOf("sideways"));
        Assert.False(unknown.IsSuccess);
        Assert.Equal("Unknown element name: sideways", unknown.ErrorMessage);
    }

    [Fact]
    public void Direction_vertical_and_legacy_id_codecs_match_java()
    {
        Assert.Same(Direction.Up, Direction.VerticalCodec.Parse(Ops, StringTag.ValueOf("up")).GetOrThrow());
        Assert.Same(Direction.Down, Direction.VerticalCodec.Parse(Ops, StringTag.ValueOf("down")).GetOrThrow());
        Assert.Equal(
            StringTag.ValueOf("up"),
            Direction.VerticalCodec.EncodeStart(Ops, Direction.Up).GetOrThrow());
        Assert.Equal(
            "Expected a vertical direction",
            Direction.VerticalCodec.Parse(Ops, StringTag.ValueOf("north")).ErrorMessage);
        Assert.Equal(
            "Expected a vertical direction",
            Direction.VerticalCodec.EncodeStart(Ops, Direction.North).ErrorMessage);

        Assert.Equal(ByteTag.ValueOf(0), Direction.LegacyIdCodec.EncodeStart(Ops, Direction.Down).GetOrThrow());
        Assert.Equal(ByteTag.ValueOf(3), Direction.LegacyIdCodec.EncodeStart(Ops, Direction.South).GetOrThrow());
        Assert.Same(Direction.West, Direction.LegacyIdCodec.Parse(Ops, ByteTag.ValueOf(4)).GetOrThrow());
        Assert.Same(Direction.East, Direction.LegacyIdCodec.Parse(Ops, ByteTag.ValueOf(-5)).GetOrThrow());

        Assert.Same(Direction.North, Direction.LegacyIdCodec2D.Parse(Ops, ByteTag.ValueOf(2)).GetOrThrow());
        Assert.Equal(ByteTag.ValueOf(1), Direction.LegacyIdCodec2D.EncodeStart(Ops, Direction.West).GetOrThrow());
    }

    [Fact]
    public void Direction_axis_codec_round_trips()
    {
        Assert.Equal(StringTag.ValueOf("y"), Direction.Axis.Codec.EncodeStart(Ops, Direction.Axis.Y).GetOrThrow());
        Assert.Same(Direction.Axis.X, Direction.Axis.Codec.Parse(Ops, StringTag.ValueOf("x")).GetOrThrow());
        Assert.Null(Direction.Axis.Codec.ByName("Y"));
        Assert.Equal(
            "Unknown element name: horizontal",
            Direction.Axis.Codec.Parse(Ops, StringTag.ValueOf("horizontal")).ErrorMessage);
    }

    [Fact]
    public void Rotation_codecs_match_java()
    {
        Assert.Equal(
            StringTag.ValueOf("clockwise_90"),
            Rotation.Codec.EncodeStart(Ops, Rotation.Clockwise90).GetOrThrow());
        Assert.Same(Rotation.Clockwise180, Rotation.Codec.Parse(Ops, StringTag.ValueOf("180")).GetOrThrow());
        Assert.Same(Rotation.CounterClockwise90, Rotation.Codec.ByName("counterclockwise_90"));
        Assert.Null(Rotation.Codec.ByName("CLOCKWISE_90"));

        Assert.Equal(
            StringTag.ValueOf("CLOCKWISE_180"),
            Rotation.LegacyCodec.EncodeStart(Ops, Rotation.Clockwise180).GetOrThrow());
        Assert.Same(Rotation.None, Rotation.LegacyCodec.Parse(Ops, StringTag.ValueOf("NONE")).GetOrThrow());
        DataResult<Rotation> legacyLower =
            Rotation.LegacyCodec.Parse(Ops, StringTag.ValueOf("clockwise_90"));
        Assert.False(legacyLower.IsSuccess);
        Assert.Equal("No value with id: clockwise_90", legacyLower.ErrorMessage);
    }

    [Fact]
    public void Mirror_codecs_match_java()
    {
        Assert.Equal(
            StringTag.ValueOf("left_right"),
            Mirror.Codec.EncodeStart(Ops, Mirror.LeftRight).GetOrThrow());
        Assert.Same(Mirror.FrontBack, Mirror.Codec.Parse(Ops, StringTag.ValueOf("front_back")).GetOrThrow());
        Assert.Same(Mirror.LeftRight, Mirror.Codec.ByName("left_right"));
        Assert.Null(Mirror.Codec.ByName("LEFT_RIGHT"));

        Assert.Equal(
            StringTag.ValueOf("FRONT_BACK"),
            Mirror.LegacyCodec.EncodeStart(Ops, Mirror.FrontBack).GetOrThrow());
        Assert.Same(Mirror.None, Mirror.LegacyCodec.Parse(Ops, StringTag.ValueOf("NONE")).GetOrThrow());
        Assert.Equal(
            "No value with id: left_right",
            Mirror.LegacyCodec.Parse(Ops, StringTag.ValueOf("left_right")).ErrorMessage);
    }

    [Fact]
    public void Stable_and_override_lifecycle_apply_to_successful_results()
    {
        Codec<int> stable = Codec.Int.Stable();
        DataResult<Tag> encoded = stable.EncodeStart(Ops, 5);
        Assert.Same(Lifecycle.Stable, encoded.Lifecycle);
        DataResult<int> parsed = stable.Parse(Ops, IntTag.ValueOf(5));
        Assert.Same(Lifecycle.Stable, parsed.Lifecycle);
        Assert.Equal(5, parsed.GetOrThrow());

        Codec<int> experimental = ExtraCodecs.OverrideLifecycle(
            Codec.Int,
            value => value == 0 ? Lifecycle.Experimental : Lifecycle.Deprecated(3));
        Assert.Equal(3, Assert.IsType<Lifecycle.DeprecatedLifecycle>(
            experimental.Parse(Ops, IntTag.ValueOf(1)).Lifecycle).Since);
        Assert.Same(Lifecycle.Experimental, experimental.EncodeStart(Ops, 0).Lifecycle);

        DataResult<int> failed = experimental.Parse(Ops, StringTag.ValueOf("nope"));
        Assert.False(failed.IsSuccess);
        Assert.Same(Lifecycle.Experimental, failed.Lifecycle);

        // Deprecated markers are not deduplicated, so compare the marker's version.
        Lifecycle deprecated = experimental.Parse(Ops, IntTag.ValueOf(1)).Lifecycle;
        Assert.Equal(3, Assert.IsType<Lifecycle.DeprecatedLifecycle>(deprecated).Since);
    }
}
