using System.Reflection;
using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level.Block.State.Properties;
using Xunit;
using JHalf = MinecraftDotNet.World.Level.Block.State.Properties.Half;

namespace MinecraftDotNet.Tests;

public class BlockStatePropertiesTests
{
    private static readonly Type PropertiesType = typeof(BlockStateProperties);

    private static Property Field(string name) =>
        (Property)(PropertiesType.GetField(name, BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
            ?? throw new InvalidOperationException("Missing field " + name));

    [Fact]
    public void Boolean_properties_match_java_names_and_values()
    {
        (BooleanProperty Property, string Name)[] expected =
        [
            (BlockStateProperties.ATTACHED, "attached"),
            (BlockStateProperties.BERRIES, "berries"),
            (BlockStateProperties.BLOOM, "bloom"),
            (BlockStateProperties.BOTTOM, "bottom"),
            (BlockStateProperties.CAN_SUMMON, "can_summon"),
            (BlockStateProperties.CONDITIONAL, "conditional"),
            (BlockStateProperties.DISARMED, "disarmed"),
            (BlockStateProperties.DRAG, "drag"),
            (BlockStateProperties.ENABLED, "enabled"),
            (BlockStateProperties.EXTENDED, "extended"),
            (BlockStateProperties.EYE, "eye"),
            (BlockStateProperties.FALLING, "falling"),
            (BlockStateProperties.HANGING, "hanging"),
            (BlockStateProperties.HAS_BOTTLE_0, "has_bottle_0"),
            (BlockStateProperties.HAS_BOTTLE_1, "has_bottle_1"),
            (BlockStateProperties.HAS_BOTTLE_2, "has_bottle_2"),
            (BlockStateProperties.HAS_RECORD, "has_record"),
            (BlockStateProperties.HAS_BOOK, "has_book"),
            (BlockStateProperties.INVERTED, "inverted"),
            (BlockStateProperties.IN_WALL, "in_wall"),
            (BlockStateProperties.LIT, "lit"),
            (BlockStateProperties.LOCKED, "locked"),
            (BlockStateProperties.NATURAL, "natural"),
            (BlockStateProperties.OCCUPIED, "occupied"),
            (BlockStateProperties.OPEN, "open"),
            (BlockStateProperties.PERSISTENT, "persistent"),
            (BlockStateProperties.POWERED, "powered"),
            (BlockStateProperties.SHORT, "short"),
            (BlockStateProperties.SHRIEKING, "shrieking"),
            (BlockStateProperties.SIGNAL_FIRE, "signal_fire"),
            (BlockStateProperties.SNOWY, "snowy"),
            (BlockStateProperties.TIP, "tip"),
            (BlockStateProperties.TRIGGERED, "triggered"),
            (BlockStateProperties.UNSTABLE, "unstable"),
            (BlockStateProperties.WATERLOGGED, "waterlogged"),
            (BlockStateProperties.UP, "up"),
            (BlockStateProperties.DOWN, "down"),
            (BlockStateProperties.NORTH, "north"),
            (BlockStateProperties.EAST, "east"),
            (BlockStateProperties.SOUTH, "south"),
            (BlockStateProperties.WEST, "west"),
            (BlockStateProperties.SLOT_0_OCCUPIED, "slot_0_occupied"),
            (BlockStateProperties.SLOT_1_OCCUPIED, "slot_1_occupied"),
            (BlockStateProperties.SLOT_2_OCCUPIED, "slot_2_occupied"),
            (BlockStateProperties.SLOT_3_OCCUPIED, "slot_3_occupied"),
            (BlockStateProperties.SLOT_4_OCCUPIED, "slot_4_occupied"),
            (BlockStateProperties.SLOT_5_OCCUPIED, "slot_5_occupied"),
            (BlockStateProperties.CRACKED, "cracked"),
            (BlockStateProperties.CRAFTING, "crafting"),
            (BlockStateProperties.OMINOUS, "ominous"),
            (BlockStateProperties.MAP, "map"),
        ];

        foreach ((BooleanProperty property, string name) in expected)
        {
            Assert.Equal(name, property.GetName());
            Assert.Equal(new[] { true, false }, property.GetPossibleValues());
        }

        int actualCount = PropertiesType
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Count(field => field.FieldType == typeof(BooleanProperty));
        Assert.Equal(expected.Length, actualCount);
    }

    [Fact]
    public void Integer_properties_and_bounds_match_java()
    {
        (IntegerProperty Property, string Name, int Min, int Max)[] expected =
        [
            (BlockStateProperties.FLOWER_AMOUNT, "flower_amount", 1, 4),
            (BlockStateProperties.SEGMENT_AMOUNT, "segment_amount", 1, 4),
            (BlockStateProperties.AGE_1, "age", 0, 1),
            (BlockStateProperties.AGE_2, "age", 0, 2),
            (BlockStateProperties.AGE_3, "age", 0, 3),
            (BlockStateProperties.AGE_4, "age", 0, 4),
            (BlockStateProperties.AGE_5, "age", 0, 5),
            (BlockStateProperties.AGE_7, "age", 0, 7),
            (BlockStateProperties.AGE_15, "age", 0, 15),
            (BlockStateProperties.AGE_25, "age", 0, 25),
            (BlockStateProperties.BITES, "bites", 0, 6),
            (BlockStateProperties.CANDLES, "candles", 1, 4),
            (BlockStateProperties.DELAY, "delay", 1, 4),
            (BlockStateProperties.DISTANCE, "distance", 1, 7),
            (BlockStateProperties.EGGS, "eggs", 1, 4),
            (BlockStateProperties.HATCH, "hatch", 0, 2),
            (BlockStateProperties.LAYERS, "layers", 1, 8),
            (BlockStateProperties.LEVEL_CAULDRON, "level", 1, 3),
            (BlockStateProperties.LEVEL_COMPOSTER, "level", 0, 8),
            (BlockStateProperties.LEVEL_FLOWING, "level", 1, 8),
            (BlockStateProperties.LEVEL_HONEY, "honey_level", 0, 5),
            (BlockStateProperties.LEVEL, "level", 0, 15),
            (BlockStateProperties.MOISTURE, "moisture", 0, 7),
            (BlockStateProperties.NOTE, "note", 0, 24),
            (BlockStateProperties.PICKLES, "pickles", 1, 4),
            (BlockStateProperties.POWER, "power", 0, 15),
            (BlockStateProperties.STAGE, "stage", 0, 1),
            (BlockStateProperties.STABILITY_DISTANCE, "distance", 0, 7),
            (BlockStateProperties.RESPAWN_ANCHOR_CHARGES, "charges", 0, 4),
            (BlockStateProperties.DRIED_GHAST_HYDRATION_LEVELS, "hydration", 0, 3),
            (BlockStateProperties.ROTATION_16, "rotation", 0, 15),
            (BlockStateProperties.DUSTED, "dusted", 0, 3),
        ];

        foreach ((IntegerProperty property, string name, int min, int max) in expected)
        {
            Assert.Equal(name, property.GetName());
            Assert.Equal(min, property.GetPossibleValues()[0]);
            Assert.Equal(max, property.GetPossibleValues()[^1]);
            Assert.Equal(max - min + 1, property.GetPossibleValues().Count);
        }

        int actualCount = PropertiesType
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Count(field => field.FieldType == typeof(IntegerProperty));
        Assert.Equal(expected.Length, actualCount);

        Assert.Equal(1, BlockStateProperties.MAX_AGE_1);
        Assert.Equal(2, BlockStateProperties.MAX_AGE_2);
        Assert.Equal(3, BlockStateProperties.MAX_AGE_3);
        Assert.Equal(4, BlockStateProperties.MAX_AGE_4);
        Assert.Equal(5, BlockStateProperties.MAX_AGE_5);
        Assert.Equal(7, BlockStateProperties.MAX_AGE_7);
        Assert.Equal(15, BlockStateProperties.MAX_AGE_15);
        Assert.Equal(25, BlockStateProperties.MAX_AGE_25);
        Assert.Equal(7, BlockStateProperties.MAX_DISTANCE);
        Assert.Equal(0, BlockStateProperties.MIN_LEVEL);
        Assert.Equal(1, BlockStateProperties.MIN_LEVEL_CAULDRON);
        Assert.Equal(3, BlockStateProperties.MAX_LEVEL_3);
        Assert.Equal(8, BlockStateProperties.MAX_LEVEL_8);
        Assert.Equal(15, BlockStateProperties.MAX_LEVEL_15);
        Assert.Equal(7, BlockStateProperties.STABILITY_MAX_DISTANCE);
        Assert.Equal(0, BlockStateProperties.MIN_RESPAWN_ANCHOR_CHARGES);
        Assert.Equal(4, BlockStateProperties.MAX_RESPAWN_ANCHOR_CHARGES);
    }

    [Fact]
    public void Enum_properties_match_java_names_values_and_filters()
    {
        (string Name, string[] Values)[] named =
        [
            ("HORIZONTAL_AXIS", ["axis"]),
            ("AXIS", ["axis"]),
            ("FACING", ["facing"]),
            ("FACING_HOPPER", ["facing"]),
            ("HORIZONTAL_FACING", ["facing"]),
            ("ORIENTATION", ["orientation"]),
            ("ATTACH_FACE", ["face"]),
            ("BELL_ATTACHMENT", ["attachment"]),
            ("EAST_WALL", ["east"]),
            ("NORTH_WALL", ["north"]),
            ("SOUTH_WALL", ["south"]),
            ("WEST_WALL", ["west"]),
            ("EAST_REDSTONE", ["east"]),
            ("NORTH_REDSTONE", ["north"]),
            ("SOUTH_REDSTONE", ["south"]),
            ("WEST_REDSTONE", ["west"]),
            ("DOUBLE_BLOCK_HALF", ["half"]),
            ("HALF", ["half"]),
            ("SIDE_CHAIN_PART", ["side_chain"]),
            ("RAIL_SHAPE", ["shape"]),
            ("RAIL_SHAPE_STRAIGHT", ["shape"]),
            ("BED_PART", ["part"]),
            ("CHEST_TYPE", ["type"]),
            ("MODE_COMPARATOR", ["mode"]),
            ("DOOR_HINGE", ["hinge"]),
            ("PISTON_TYPE", ["type"]),
            ("SLAB_TYPE", ["type"]),
            ("STAIRS_SHAPE", ["shape"]),
            ("BAMBOO_LEAVES", ["leaves"]),
            ("TILT", ["tilt"]),
            ("VERTICAL_DIRECTION", ["vertical_direction"]),
            ("SPELEOTHEM_THICKNESS", ["thickness"]),
            ("SCULK_SENSOR_PHASE", ["sculk_sensor_phase"]),
            ("CREAKING_HEART_STATE", ["creaking_heart_state"]),
            ("POTENT_SULFUR_STATE", ["potent_sulfur_state"]),
        ];

        foreach ((string fieldName, string[] expectedNames) in named)
        {
            Assert.Equal(expectedNames[0], Field(fieldName).GetName());
        }

        FieldInfo[] enumFields = PropertiesType
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType.IsGenericType
                && field.FieldType.GetGenericTypeDefinition() == typeof(EnumProperty<>))
            .ToArray();
        Assert.Equal(named.Length, enumFields.Length);

        Assert.Equal(
            new[] { Direction.Axis.X, Direction.Axis.Z },
            BlockStateProperties.HORIZONTAL_AXIS.GetPossibleValues());
        Assert.Equal(Direction.Axis.Values, BlockStateProperties.AXIS.GetPossibleValues());
        Assert.Equal(
            new[]
            {
                Direction.North, Direction.East, Direction.South, Direction.West,
                Direction.Up, Direction.Down,
            },
            BlockStateProperties.FACING.GetPossibleValues());
        Assert.Equal(
            new[]
            {
                Direction.Down, Direction.North, Direction.South, Direction.West, Direction.East,
            },
            BlockStateProperties.FACING_HOPPER.GetPossibleValues());
        Assert.Equal(
            new[] { Direction.North, Direction.East, Direction.South, Direction.West },
            BlockStateProperties.HORIZONTAL_FACING.GetPossibleValues());
        Assert.Equal(FrontAndTop.Values, BlockStateProperties.ORIENTATION.GetPossibleValues());
        Assert.Equal(
            new[] { RailShape.NorthSouth, RailShape.EastWest, RailShape.AscendingEast,
                RailShape.AscendingWest, RailShape.AscendingNorth, RailShape.AscendingSouth },
            BlockStateProperties.RAIL_SHAPE_STRAIGHT.GetPossibleValues());
        Assert.Equal(
            new[] { Direction.Up, Direction.Down },
            BlockStateProperties.VERTICAL_DIRECTION.GetPossibleValues());

        Assert.Equal(AttachFace.Values, BlockStateProperties.ATTACH_FACE.GetPossibleValues());
        Assert.Equal(BellAttachType.Values, BlockStateProperties.BELL_ATTACHMENT.GetPossibleValues());
        Assert.Equal(WallSide.Values, BlockStateProperties.EAST_WALL.GetPossibleValues());
        Assert.Equal(RedstoneSide.Values, BlockStateProperties.NORTH_REDSTONE.GetPossibleValues());
        Assert.Equal(DoubleBlockHalf.Values, BlockStateProperties.DOUBLE_BLOCK_HALF.GetPossibleValues());
        Assert.Equal(JHalf.Values, BlockStateProperties.HALF.GetPossibleValues());
        Assert.Equal(SideChainPart.Values, BlockStateProperties.SIDE_CHAIN_PART.GetPossibleValues());
        Assert.Equal(RailShape.Values, BlockStateProperties.RAIL_SHAPE.GetPossibleValues());
        Assert.Equal(BedPart.Values, BlockStateProperties.BED_PART.GetPossibleValues());
        Assert.Equal(ChestType.Values, BlockStateProperties.CHEST_TYPE.GetPossibleValues());
        Assert.Equal(ComparatorMode.Values, BlockStateProperties.MODE_COMPARATOR.GetPossibleValues());
        Assert.Equal(DoorHingeSide.Values, BlockStateProperties.DOOR_HINGE.GetPossibleValues());
        Assert.Equal(PistonType.Values, BlockStateProperties.PISTON_TYPE.GetPossibleValues());
        Assert.Equal(SlabType.Values, BlockStateProperties.SLAB_TYPE.GetPossibleValues());
        Assert.Equal(StairsShape.Values, BlockStateProperties.STAIRS_SHAPE.GetPossibleValues());
        Assert.Equal(BambooLeaves.Values, BlockStateProperties.BAMBOO_LEAVES.GetPossibleValues());
        Assert.Equal(Tilt.Values, BlockStateProperties.TILT.GetPossibleValues());
        Assert.Equal(SpeleothemThickness.Values, BlockStateProperties.SPELEOTHEM_THICKNESS.GetPossibleValues());
        Assert.Equal(SculkSensorPhase.Values, BlockStateProperties.SCULK_SENSOR_PHASE.GetPossibleValues());
        Assert.Equal(CreakingHeartState.Values, BlockStateProperties.CREAKING_HEART_STATE.GetPossibleValues());
        Assert.Equal(PotentSulfurState.Values, BlockStateProperties.POTENT_SULFUR_STATE.GetPossibleValues());
    }

    [Fact]
    public void Deferred_java_properties_are_absent_until_their_dependencies_exist()
    {
        string[] deferred =
        [
            "NOTEBLOCK_INSTRUMENT",
            "STRUCTUREBLOCK_MODE",
            "TRIAL_SPAWNER_STATE",
            "VAULT_STATE",
            "TEST_BLOCK_MODE",
            "COPPER_GOLEM_POSE",
        ];

        foreach (string name in deferred)
        {
            Assert.Null(PropertiesType.GetField(name, BindingFlags.Public | BindingFlags.Static));
        }
    }
}
