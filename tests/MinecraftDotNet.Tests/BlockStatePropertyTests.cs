using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Level.Block.State.Properties;
using Xunit;

namespace MinecraftDotNet.Tests;

public class BlockStatePropertyTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    [Fact]
    public void BooleanProperty_matches_java_values_index_and_codecs()
    {
        BooleanProperty lit = BooleanProperty.Create("lit");

        Assert.Equal("lit", lit.GetName());
        Assert.Equal(typeof(bool), lit.GetValueClass());
        Assert.Equal(new[] { true, false }, lit.GetPossibleValues());
        Assert.Equal("true", lit.GetName(true));
        Assert.Equal("false", lit.GetName(false));
        Assert.Equal(0, lit.GetInternalIndex(true));
        Assert.Equal(1, lit.GetInternalIndex(false));
        Assert.True(lit.GetValue("true").Value);
        Assert.False(lit.GetValue("false").Value);
        Assert.False(lit.GetValue("True").IsPresent);
        Assert.False(lit.GetValue("maybe").IsPresent);
        Assert.True(lit.ContainsPossibleValue(true));
        Assert.True(lit.ContainsPossibleValue(false));

        Assert.Equal(
            "BooleanProperty{name=lit, clazz=class java.lang.Boolean, values=[true, false]}",
            lit.ToString());
        Assert.Equal(StringTag.ValueOf("true"), lit.Codec().EncodeStart(Ops, true).GetOrThrow());
        Assert.True(lit.Codec().Parse(Ops, StringTag.ValueOf("true")).GetOrThrow());
        DataResult<bool> invalid = lit.Codec().Parse(Ops, StringTag.ValueOf("maybe"));
        Assert.False(invalid.IsSuccess);
        Assert.Equal(
            "Unable to read property: BooleanProperty{name=lit, clazz=class java.lang.Boolean, "
            + "values=[true, false]} with value: maybe",
            invalid.ErrorMessage);

        Assert.Equal(
            StringTag.ValueOf("false"),
            lit.ValueCodec().EncodeStart(Ops, lit.Value(false)).GetOrThrow());
        Assert.Equal(lit.Value(true), lit.ValueCodec().Parse(Ops, StringTag.ValueOf("true")).GetOrThrow());
        Assert.Equal(new[] { "lit=true", "lit=false" },
            lit.GetAllValues().Select(value => value.ToString()).ToArray());
    }

    [Fact]
    public void IntegerProperty_validates_bounds_and_matches_java_parsing_and_overflow()
    {
        Assert.Equal(
            "Min value of level must be 0 or greater",
            Assert.Throws<ArgumentException>(() => IntegerProperty.Create("level", -1, 2)).Message);
        Assert.Equal(
            "Max value of level must be greater than min (2)",
            Assert.Throws<ArgumentException>(() => IntegerProperty.Create("level", 2, 2)).Message);
        Assert.Equal(
            "Max value of level must be greater than min (3)",
            Assert.Throws<ArgumentException>(() => IntegerProperty.Create("level", 3, 2)).Message);

        IntegerProperty level = IntegerProperty.Create("level", 1, 3);
        Assert.Equal(new[] { 1, 2, 3 }, level.GetPossibleValues());
        Assert.Equal("1", level.GetName(1));
        Assert.Equal("3", level.GetName(3));
        Assert.Equal(0, level.GetInternalIndex(1));
        Assert.Equal(2, level.GetInternalIndex(3));
        Assert.Equal(-1, level.GetInternalIndex(4));

        Assert.Equal(2, level.GetValue("2").Value);
        Assert.Equal(2, level.GetValue("+02").Value);
        Assert.False(level.GetValue(" 2").IsPresent);
        Assert.False(level.GetValue("2.0").IsPresent);
        Assert.False(level.GetValue("0").IsPresent);
        Assert.False(level.GetValue("4").IsPresent);
        Assert.False(level.GetValue("2147483648").IsPresent);
        Assert.False(level.GetValue(null!).IsPresent);

        // Java: value <= max ? value - min : -1, with int overflow.
        Assert.Equal(unchecked(int.MinValue - 1), level.GetInternalIndex(int.MinValue));
        Assert.Equal(
            "IntegerProperty{name=level, clazz=class java.lang.Integer, values=[1, 2, 3]}",
            level.ToString());
        Assert.Equal(
            "IntegerProperty{name=level, clazz=class java.lang.Integer, values=[1, 2, 3]}",
            IntegerProperty.Create("level", 1, 3).ToString());
        Assert.Equal(level, IntegerProperty.Create("level", 1, 3));
        Assert.NotEqual(level, IntegerProperty.Create("level", 1, 4));
        Assert.NotEqual(level, IntegerProperty.Create("other", 1, 3));
        Assert.Equal(level.GetHashCode(), IntegerProperty.Create("level", 1, 3).GetHashCode());

        Assert.Equal(StringTag.ValueOf("3"), level.Codec().EncodeStart(Ops, 3).GetOrThrow());
        Assert.Equal(1, level.Codec().Parse(Ops, StringTag.ValueOf("1")).GetOrThrow());
    }

    [Fact]
    public void EnumProperty_matches_java_lookup_filter_and_identity()
    {
        EnumProperty<Direction> all = EnumProperty<Direction>.Create("facing", Direction.Values);
        Assert.Equal(Direction.Values, all.GetPossibleValues());
        Assert.Equal(0, all.GetInternalIndex(Direction.Down));
        Assert.Equal(5, all.GetInternalIndex(Direction.East));
        Assert.Equal(Direction.North, all.GetValue("north").Value);
        Assert.False(all.GetValue("NORTH").IsPresent);
        Assert.Equal("north", all.GetName(Direction.North));
        Assert.Equal(
            "EnumProperty{name=facing, clazz=class net.minecraft.core.Direction, "
            + "values=[down, up, north, south, west, east]}",
            all.ToString());

        EnumProperty<Direction> horizontal = EnumProperty<Direction>.Create(
            "facing",
            Direction.Values,
            direction => direction.GetAxis().IsHorizontal());
        Assert.Equal(
            new[] { Direction.North, Direction.South, Direction.West, Direction.East },
            horizontal.GetPossibleValues());
        Assert.Equal(0, horizontal.GetInternalIndex(Direction.North));
        Assert.Equal(3, horizontal.GetInternalIndex(Direction.East));
        Assert.Equal(-1, horizontal.GetInternalIndex(Direction.Up));
        Assert.Equal(-1, horizontal.GetInternalIndex(Direction.Down));
        Assert.False(horizontal.ContainsPossibleValue(Direction.Up));

        EnumProperty<Direction> sameHorizontal = EnumProperty<Direction>.Create(
            "facing", Direction.North, Direction.South, Direction.West, Direction.East);
        Assert.Equal(horizontal, sameHorizontal);
        Assert.Equal(horizontal.GetHashCode(), sameHorizontal.GetHashCode());
        Assert.NotEqual(horizontal, all);

        Assert.Equal(StringTag.ValueOf("east"), horizontal.Codec().EncodeStart(Ops, Direction.East).GetOrThrow());
        Assert.Same(Direction.West, horizontal.Codec().Parse(Ops, StringTag.ValueOf("west")).GetOrThrow());
        DataResult<Direction> invalid = horizontal.Codec().Parse(Ops, StringTag.ValueOf("up"));
        Assert.False(invalid.IsSuccess);
        Assert.Equal(
            "Unable to read property: EnumProperty{name=facing, clazz=class net.minecraft.core.Direction, "
            + "values=[north, south, west, east]} with value: up",
            invalid.ErrorMessage);
    }

    [Fact]
    public void EnumProperty_rejects_empty_and_duplicate_serialized_names()
    {
        Assert.Equal(
            "Trying to make empty EnumProperty 'facing'",
            Assert.Throws<ArgumentException>(() => EnumProperty<Direction>.Create("facing")).Message);
        Assert.Equal(
            "Trying to make empty EnumProperty 'facing'",
            Assert.Throws<ArgumentException>(
                () => EnumProperty<Direction>.Create("facing", Array.Empty<Direction>())).Message);

        ArgumentException duplicate = Assert.Throws<ArgumentException>(
            () => EnumProperty<Direction>.Create("facing", Direction.North, Direction.North));
        Assert.StartsWith("Multiple entries with same key: north=", duplicate.Message);
    }

    [Fact]
    public void PropertyValue_validates_membership_and_formats_like_java()
    {
        IntegerProperty level = IntegerProperty.Create("level", 1, 3);
        PropertyValue<int> value = level.Value(2);
        Assert.Same(level, value.Property);
        Assert.Equal(2, value.Value);
        Assert.Equal("2", value.ValueName());
        Assert.Equal("level=2", value.ToString());
        Assert.Equal(level.Value(2), value);
        Assert.Equal(level.Value(2).GetHashCode(), value.GetHashCode());
        Assert.NotEqual(level.Value(1), value);

        ArgumentException error = Assert.Throws<ArgumentException>(() => level.Value(9));
        Assert.Equal(
            "Value 9 does not belong to property "
            + "IntegerProperty{name=level, clazz=class java.lang.Integer, values=[1, 2, 3]}",
            error.Message);

        BooleanProperty lit = BooleanProperty.Create("lit");
        Assert.Equal("lit=false", lit.Value(false).ToString());
        Assert.Equal("lit=true", lit.Value(true).ToString());

        EnumProperty<Direction> facing = EnumProperty<Direction>.Create("facing", Direction.North, Direction.South);
        Assert.Equal(
            "Value null does not belong to property EnumProperty{name=facing, "
            + "clazz=class net.minecraft.core.Direction, values=[north, south]}",
            Assert.Throws<ArgumentException>(() => facing.Value(null!)).Message);
    }
}
