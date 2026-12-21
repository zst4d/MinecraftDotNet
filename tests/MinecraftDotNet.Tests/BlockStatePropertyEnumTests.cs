using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block.State.Properties;
using Xunit;
using JHalf = MinecraftDotNet.World.Level.Block.State.Properties.Half;

namespace MinecraftDotNet.Tests;

public class BlockStatePropertyEnumTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    private static void AssertEnum<T>(
        T[] values,
        string[] constantNames,
        string[] ids,
        string[] toStrings,
        Func<string, T> valueOf,
        Func<string?, T?> byName,
        string enumName)
        where T : class, StringRepresentable
    {
        Assert.Equal(ids.Length, values.Length);
        Assert.Equal(ids, values.Select(static value => value.GetSerializedName()).ToArray());
        Assert.Equal(toStrings, values.Select(static value => value.ToString()).ToArray());

        for (int i = 0; i < values.Length; i++)
        {
            T value = values[i];
            Assert.Same(value, valueOf(constantNames[i]));
            Assert.Same(value, byName(ids[i]));
            Assert.Null(byName(constantNames[i]));
        }

        Assert.Null(byName("nope"));
        ArgumentException error = Assert.Throws<ArgumentException>(() => valueOf("NOPE"));
        Assert.StartsWith("No enum constant " + enumName + ".NOPE", error.Message);
        Assert.Equal("name", error.ParamName);
        Assert.Throws<ArgumentNullException>(() => valueOf(null!));
        Assert.Null(byName(null));
    }

    private static void AssertValuesAreCloned<T>(T[] first, T[] second)
        where T : class
    {
        Assert.NotSame(first, second);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Enum_like_property_values_match_java_names_ids_and_lookup()
    {
        AssertEnum(
            AttachFace.Values,
            ["FLOOR", "WALL", "CEILING"],
            ["floor", "wall", "ceiling"],
            ["FLOOR", "WALL", "CEILING"],
            AttachFace.ValueOf, AttachFace.ByName, "AttachFace");
        AssertValuesAreCloned(AttachFace.Values, AttachFace.Values);

        AssertEnum(
            BambooLeaves.Values,
            ["NONE", "SMALL", "LARGE"],
            ["none", "small", "large"],
            ["none", "small", "large"],
            BambooLeaves.ValueOf, BambooLeaves.ByName, "BambooLeaves");
        AssertValuesAreCloned(BambooLeaves.Values, BambooLeaves.Values);

        AssertEnum(
            BedPart.Values,
            ["HEAD", "FOOT"],
            ["head", "foot"],
            ["head", "foot"],
            BedPart.ValueOf, BedPart.ByName, "BedPart");
        AssertValuesAreCloned(BedPart.Values, BedPart.Values);

        AssertEnum(
            BellAttachType.Values,
            ["FLOOR", "CEILING", "SINGLE_WALL", "DOUBLE_WALL"],
            ["floor", "ceiling", "single_wall", "double_wall"],
            ["FLOOR", "CEILING", "SINGLE_WALL", "DOUBLE_WALL"],
            BellAttachType.ValueOf, BellAttachType.ByName, "BellAttachType");
        AssertValuesAreCloned(BellAttachType.Values, BellAttachType.Values);

        AssertEnum(
            ChestType.Values,
            ["SINGLE", "LEFT", "RIGHT"],
            ["single", "left", "right"],
            ["SINGLE", "LEFT", "RIGHT"],
            ChestType.ValueOf, ChestType.ByName, "ChestType");
        AssertValuesAreCloned(ChestType.Values, ChestType.Values);

        AssertEnum(
            ComparatorMode.Values,
            ["COMPARE", "SUBTRACT"],
            ["compare", "subtract"],
            ["compare", "subtract"],
            ComparatorMode.ValueOf, ComparatorMode.ByName, "ComparatorMode");
        AssertValuesAreCloned(ComparatorMode.Values, ComparatorMode.Values);

        AssertEnum(
            CreakingHeartState.Values,
            ["UPROOTED", "DORMANT", "AWAKE"],
            ["uprooted", "dormant", "awake"],
            ["uprooted", "dormant", "awake"],
            CreakingHeartState.ValueOf, CreakingHeartState.ByName, "CreakingHeartState");
        AssertValuesAreCloned(CreakingHeartState.Values, CreakingHeartState.Values);

        AssertEnum(
            DoorHingeSide.Values,
            ["LEFT", "RIGHT"],
            ["left", "right"],
            ["left", "right"],
            DoorHingeSide.ValueOf, DoorHingeSide.ByName, "DoorHingeSide");
        AssertValuesAreCloned(DoorHingeSide.Values, DoorHingeSide.Values);

        AssertEnum(
            DoubleBlockHalf.Values,
            ["UPPER", "LOWER"],
            ["upper", "lower"],
            ["upper", "lower"],
            DoubleBlockHalf.ValueOf, DoubleBlockHalf.ByName, "DoubleBlockHalf");
        AssertValuesAreCloned(DoubleBlockHalf.Values, DoubleBlockHalf.Values);

        AssertEnum(
            JHalf.Values,
            ["TOP", "BOTTOM"],
            ["top", "bottom"],
            ["top", "bottom"],
            JHalf.ValueOf, JHalf.ByName, "Half");
        AssertValuesAreCloned(JHalf.Values, JHalf.Values);

        AssertEnum(
            PistonType.Values,
            ["DEFAULT", "STICKY"],
            ["normal", "sticky"],
            ["normal", "sticky"],
            PistonType.ValueOf, PistonType.ByName, "PistonType");
        AssertValuesAreCloned(PistonType.Values, PistonType.Values);

        AssertEnum(
            PotentSulfurState.Values,
            ["DRY", "WET", "DORMANT", "ERUPTING", "CONTINUOUS"],
            ["dry", "wet", "dormant", "erupting", "continuous"],
            ["dry", "wet", "dormant", "erupting", "continuous"],
            PotentSulfurState.ValueOf, PotentSulfurState.ByName, "PotentSulfurState");
        AssertValuesAreCloned(PotentSulfurState.Values, PotentSulfurState.Values);

        AssertEnum(
            RailShape.Values,
            [
                "NORTH_SOUTH", "EAST_WEST", "ASCENDING_EAST", "ASCENDING_WEST",
                "ASCENDING_NORTH", "ASCENDING_SOUTH", "SOUTH_EAST", "SOUTH_WEST",
                "NORTH_WEST", "NORTH_EAST",
            ],
            [
                "north_south", "east_west", "ascending_east", "ascending_west",
                "ascending_north", "ascending_south", "south_east", "south_west",
                "north_west", "north_east",
            ],
            [
                "north_south", "east_west", "ascending_east", "ascending_west",
                "ascending_north", "ascending_south", "south_east", "south_west",
                "north_west", "north_east",
            ],
            RailShape.ValueOf, RailShape.ByName, "RailShape");
        AssertValuesAreCloned(RailShape.Values, RailShape.Values);

        AssertEnum(
            RedstoneSide.Values,
            ["UP", "SIDE", "NONE"],
            ["up", "side", "none"],
            ["up", "side", "none"],
            RedstoneSide.ValueOf, RedstoneSide.ByName, "RedstoneSide");
        AssertValuesAreCloned(RedstoneSide.Values, RedstoneSide.Values);

        AssertEnum(
            SculkSensorPhase.Values,
            ["INACTIVE", "ACTIVE", "COOLDOWN"],
            ["inactive", "active", "cooldown"],
            ["inactive", "active", "cooldown"],
            SculkSensorPhase.ValueOf, SculkSensorPhase.ByName, "SculkSensorPhase");
        AssertValuesAreCloned(SculkSensorPhase.Values, SculkSensorPhase.Values);

        AssertEnum(
            SideChainPart.Values,
            ["UNCONNECTED", "RIGHT", "CENTER", "LEFT"],
            ["unconnected", "right", "center", "left"],
            ["unconnected", "right", "center", "left"],
            SideChainPart.ValueOf, SideChainPart.ByName, "SideChainPart");
        AssertValuesAreCloned(SideChainPart.Values, SideChainPart.Values);

        AssertEnum(
            SlabType.Values,
            ["TOP", "BOTTOM", "DOUBLE"],
            ["top", "bottom", "double"],
            ["top", "bottom", "double"],
            SlabType.ValueOf, SlabType.ByName, "SlabType");
        AssertValuesAreCloned(SlabType.Values, SlabType.Values);

        AssertEnum(
            SpeleothemThickness.Values,
            ["TIP_MERGE", "TIP", "FRUSTUM", "MIDDLE", "BASE"],
            ["tip_merge", "tip", "frustum", "middle", "base"],
            ["tip_merge", "tip", "frustum", "middle", "base"],
            SpeleothemThickness.ValueOf, SpeleothemThickness.ByName, "SpeleothemThickness");
        AssertValuesAreCloned(SpeleothemThickness.Values, SpeleothemThickness.Values);

        AssertEnum(
            StairsShape.Values,
            ["STRAIGHT", "INNER_LEFT", "INNER_RIGHT", "OUTER_LEFT", "OUTER_RIGHT"],
            ["straight", "inner_left", "inner_right", "outer_left", "outer_right"],
            ["straight", "inner_left", "inner_right", "outer_left", "outer_right"],
            StairsShape.ValueOf, StairsShape.ByName, "StairsShape");
        AssertValuesAreCloned(StairsShape.Values, StairsShape.Values);

        AssertEnum(
            Tilt.Values,
            ["NONE", "UNSTABLE", "PARTIAL", "FULL"],
            ["none", "unstable", "partial", "full"],
            ["NONE", "UNSTABLE", "PARTIAL", "FULL"],
            Tilt.ValueOf, Tilt.ByName, "Tilt");
        AssertValuesAreCloned(Tilt.Values, Tilt.Values);

        AssertEnum(
            WallSide.Values,
            ["NONE", "LOW", "TALL"],
            ["none", "low", "tall"],
            ["none", "low", "tall"],
            WallSide.ValueOf, WallSide.ByName, "WallSide");
        AssertValuesAreCloned(WallSide.Values, WallSide.Values);
    }

    [Fact]
    public void Enum_helpers_and_codecs_match_java()
    {
        Assert.Same(ChestType.Single, ChestType.Single.GetOpposite());
        Assert.Same(ChestType.Left, ChestType.Right.GetOpposite());
        Assert.Same(ChestType.Right, ChestType.Left.GetOpposite());

        Assert.Same(Direction.Down, DoubleBlockHalf.Upper.GetDirectionToOther());
        Assert.Same(Direction.Up, DoubleBlockHalf.Lower.GetDirectionToOther());
        Assert.Same(DoubleBlockHalf.Lower, DoubleBlockHalf.Upper.GetOtherHalf());
        Assert.Same(DoubleBlockHalf.Upper, DoubleBlockHalf.Lower.GetOtherHalf());

        Assert.Equal("north_south", RailShape.NorthSouth.GetName());
        Assert.True(RailShape.AscendingEast.IsSlope());
        Assert.True(RailShape.AscendingSouth.IsSlope());
        Assert.False(RailShape.NorthSouth.IsSlope());
        Assert.False(RailShape.NorthEast.IsSlope());

        Assert.True(RedstoneSide.Up.IsConnected());
        Assert.True(RedstoneSide.Side.IsConnected());
        Assert.False(RedstoneSide.None.IsConnected());

        Assert.True(SideChainPart.Unconnected.IsChainEnd());
        Assert.False(SideChainPart.Center.IsChainEnd());
        Assert.True(SideChainPart.Right.IsConnectionTowards(SideChainPart.Right));
        Assert.True(SideChainPart.Center.IsConnectionTowards(SideChainPart.Left));
        Assert.False(SideChainPart.Left.IsConnectionTowards(SideChainPart.Right));
        Assert.Same(SideChainPart.Left, SideChainPart.Unconnected.WhenConnectedToTheRight());
        Assert.Same(SideChainPart.Left, SideChainPart.Left.WhenConnectedToTheRight());
        Assert.Same(SideChainPart.Center, SideChainPart.Right.WhenConnectedToTheRight());
        Assert.Same(SideChainPart.Right, SideChainPart.Unconnected.WhenConnectedToTheLeft());
        Assert.Same(SideChainPart.Right, SideChainPart.Right.WhenConnectedToTheLeft());
        Assert.Same(SideChainPart.Unconnected, SideChainPart.Left.WhenDisconnectedFromTheRight());
        Assert.Same(SideChainPart.Right, SideChainPart.Right.WhenDisconnectedFromTheRight());
        Assert.Same(SideChainPart.Unconnected, SideChainPart.Right.WhenDisconnectedFromTheLeft());
        Assert.Same(SideChainPart.Left, SideChainPart.Left.WhenDisconnectedFromTheLeft());

        Assert.True(Tilt.None.CausesVibration());
        Assert.False(Tilt.Unstable.CausesVibration());
        Assert.True(Tilt.Full.CausesVibration());

        Assert.Same(BedPart.Head, BedPart.Codec.Parse(Ops, StringTag.ValueOf("head")).GetOrThrow());
        Assert.Equal(StringTag.ValueOf("foot"), BedPart.Codec.EncodeStart(Ops, BedPart.Foot).GetOrThrow());
        DataResult<BedPart> invalidBed = BedPart.Codec.Parse(Ops, StringTag.ValueOf("side"));
        Assert.False(invalidBed.IsSuccess);
        Assert.Equal("Unknown element name: side", invalidBed.ErrorMessage);

        Assert.Same(ChestType.Right, ChestType.Codec.Parse(Ops, StringTag.ValueOf("right")).GetOrThrow());
        Assert.Equal(StringTag.ValueOf("left"), ChestType.Codec.EncodeStart(Ops, ChestType.Left).GetOrThrow());
    }
}
