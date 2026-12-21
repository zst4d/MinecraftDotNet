using MinecraftDotNet.Core;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// The shared block state properties used by vanilla blocks. Port of the Java
/// 26.3 <c>net.minecraft.world.level.block.state.properties.BlockStateProperties</c>.
/// </summary>
/// <remarks>
/// Properties that require block/state types not yet ported are intentionally
/// absent: <c>NOTEBLOCK_INSTRUMENT</c>, <c>STRUCTUREBLOCK_MODE</c>,
/// <c>TRIAL_SPAWNER_STATE</c>, <c>VAULT_STATE</c>, <c>TEST_BLOCK_MODE</c>, and
/// <c>COPPER_GOLEM_POSE</c>.
/// </remarks>
public static class BlockStateProperties
{
    public static readonly BooleanProperty ATTACHED = BooleanProperty.Create("attached");
    public static readonly BooleanProperty BERRIES = BooleanProperty.Create("berries");
    public static readonly BooleanProperty BLOOM = BooleanProperty.Create("bloom");
    public static readonly BooleanProperty BOTTOM = BooleanProperty.Create("bottom");
    public static readonly BooleanProperty CAN_SUMMON = BooleanProperty.Create("can_summon");
    public static readonly BooleanProperty CONDITIONAL = BooleanProperty.Create("conditional");
    public static readonly BooleanProperty DISARMED = BooleanProperty.Create("disarmed");
    public static readonly BooleanProperty DRAG = BooleanProperty.Create("drag");
    public static readonly BooleanProperty ENABLED = BooleanProperty.Create("enabled");
    public static readonly BooleanProperty EXTENDED = BooleanProperty.Create("extended");
    public static readonly BooleanProperty EYE = BooleanProperty.Create("eye");
    public static readonly BooleanProperty FALLING = BooleanProperty.Create("falling");
    public static readonly BooleanProperty HANGING = BooleanProperty.Create("hanging");
    public static readonly BooleanProperty HAS_BOTTLE_0 = BooleanProperty.Create("has_bottle_0");
    public static readonly BooleanProperty HAS_BOTTLE_1 = BooleanProperty.Create("has_bottle_1");
    public static readonly BooleanProperty HAS_BOTTLE_2 = BooleanProperty.Create("has_bottle_2");
    public static readonly BooleanProperty HAS_RECORD = BooleanProperty.Create("has_record");
    public static readonly BooleanProperty HAS_BOOK = BooleanProperty.Create("has_book");
    public static readonly BooleanProperty INVERTED = BooleanProperty.Create("inverted");
    public static readonly BooleanProperty IN_WALL = BooleanProperty.Create("in_wall");
    public static readonly BooleanProperty LIT = BooleanProperty.Create("lit");
    public static readonly BooleanProperty LOCKED = BooleanProperty.Create("locked");
    public static readonly BooleanProperty NATURAL = BooleanProperty.Create("natural");
    public static readonly BooleanProperty OCCUPIED = BooleanProperty.Create("occupied");
    public static readonly BooleanProperty OPEN = BooleanProperty.Create("open");
    public static readonly BooleanProperty PERSISTENT = BooleanProperty.Create("persistent");
    public static readonly BooleanProperty POWERED = BooleanProperty.Create("powered");
    public static readonly BooleanProperty SHORT = BooleanProperty.Create("short");
    public static readonly BooleanProperty SHRIEKING = BooleanProperty.Create("shrieking");
    public static readonly BooleanProperty SIGNAL_FIRE = BooleanProperty.Create("signal_fire");
    public static readonly BooleanProperty SNOWY = BooleanProperty.Create("snowy");
    public static readonly BooleanProperty TIP = BooleanProperty.Create("tip");
    public static readonly BooleanProperty TRIGGERED = BooleanProperty.Create("triggered");
    public static readonly BooleanProperty UNSTABLE = BooleanProperty.Create("unstable");
    public static readonly BooleanProperty WATERLOGGED = BooleanProperty.Create("waterlogged");

    public static readonly EnumProperty<Direction.Axis> HORIZONTAL_AXIS =
        EnumProperty<Direction.Axis>.Create("axis", Direction.Axis.X, Direction.Axis.Z);

    public static readonly EnumProperty<Direction.Axis> AXIS =
        EnumProperty<Direction.Axis>.Create("axis", Direction.Axis.Values);

    public static readonly BooleanProperty UP = BooleanProperty.Create("up");
    public static readonly BooleanProperty DOWN = BooleanProperty.Create("down");
    public static readonly BooleanProperty NORTH = BooleanProperty.Create("north");
    public static readonly BooleanProperty EAST = BooleanProperty.Create("east");
    public static readonly BooleanProperty SOUTH = BooleanProperty.Create("south");
    public static readonly BooleanProperty WEST = BooleanProperty.Create("west");

    public static readonly EnumProperty<Direction> FACING = EnumProperty<Direction>.Create(
        "facing",
        Direction.North,
        Direction.East,
        Direction.South,
        Direction.West,
        Direction.Up,
        Direction.Down);

    public static readonly EnumProperty<Direction> FACING_HOPPER =
        EnumProperty<Direction>.Create("facing", Direction.Values, static direction => !ReferenceEquals(direction, Direction.Up));

    public static readonly EnumProperty<Direction> HORIZONTAL_FACING =
        EnumProperty<Direction>.Create("facing", [.. Direction.Plane.Horizontal]);

    public static readonly IntegerProperty FLOWER_AMOUNT = IntegerProperty.Create("flower_amount", 1, 4);
    public static readonly IntegerProperty SEGMENT_AMOUNT = IntegerProperty.Create("segment_amount", 1, 4);

    public static readonly EnumProperty<FrontAndTop> ORIENTATION =
        EnumProperty<FrontAndTop>.Create("orientation", FrontAndTop.Values);

    public static readonly EnumProperty<AttachFace> ATTACH_FACE = EnumProperty<AttachFace>.Create("face", AttachFace.Values);
    public static readonly EnumProperty<BellAttachType> BELL_ATTACHMENT =
        EnumProperty<BellAttachType>.Create("attachment", BellAttachType.Values);

    public static readonly EnumProperty<WallSide> EAST_WALL = EnumProperty<WallSide>.Create("east", WallSide.Values);
    public static readonly EnumProperty<WallSide> NORTH_WALL = EnumProperty<WallSide>.Create("north", WallSide.Values);
    public static readonly EnumProperty<WallSide> SOUTH_WALL = EnumProperty<WallSide>.Create("south", WallSide.Values);
    public static readonly EnumProperty<WallSide> WEST_WALL = EnumProperty<WallSide>.Create("west", WallSide.Values);

    public static readonly EnumProperty<RedstoneSide> EAST_REDSTONE = EnumProperty<RedstoneSide>.Create("east", RedstoneSide.Values);
    public static readonly EnumProperty<RedstoneSide> NORTH_REDSTONE = EnumProperty<RedstoneSide>.Create("north", RedstoneSide.Values);
    public static readonly EnumProperty<RedstoneSide> SOUTH_REDSTONE = EnumProperty<RedstoneSide>.Create("south", RedstoneSide.Values);
    public static readonly EnumProperty<RedstoneSide> WEST_REDSTONE = EnumProperty<RedstoneSide>.Create("west", RedstoneSide.Values);

    public static readonly EnumProperty<DoubleBlockHalf> DOUBLE_BLOCK_HALF =
        EnumProperty<DoubleBlockHalf>.Create("half", DoubleBlockHalf.Values);

    public static readonly EnumProperty<Half> HALF = EnumProperty<Half>.Create("half", Half.Values);
    public static readonly EnumProperty<SideChainPart> SIDE_CHAIN_PART =
        EnumProperty<SideChainPart>.Create("side_chain", SideChainPart.Values);
    public static readonly EnumProperty<RailShape> RAIL_SHAPE = EnumProperty<RailShape>.Create("shape", RailShape.Values);

    public static readonly EnumProperty<RailShape> RAIL_SHAPE_STRAIGHT =
        EnumProperty<RailShape>.Create("shape", RailShape.Values, static railShape =>
            !ReferenceEquals(railShape, RailShape.NorthEast)
            && !ReferenceEquals(railShape, RailShape.NorthWest)
            && !ReferenceEquals(railShape, RailShape.SouthEast)
            && !ReferenceEquals(railShape, RailShape.SouthWest));

    public const int MAX_AGE_1 = 1;
    public const int MAX_AGE_2 = 2;
    public const int MAX_AGE_3 = 3;
    public const int MAX_AGE_4 = 4;
    public const int MAX_AGE_5 = 5;
    public const int MAX_AGE_7 = 7;
    public const int MAX_AGE_15 = 15;
    public const int MAX_AGE_25 = 25;

    public static readonly IntegerProperty AGE_1 = IntegerProperty.Create("age", 0, 1);
    public static readonly IntegerProperty AGE_2 = IntegerProperty.Create("age", 0, 2);
    public static readonly IntegerProperty AGE_3 = IntegerProperty.Create("age", 0, 3);
    public static readonly IntegerProperty AGE_4 = IntegerProperty.Create("age", 0, 4);
    public static readonly IntegerProperty AGE_5 = IntegerProperty.Create("age", 0, 5);
    public static readonly IntegerProperty AGE_7 = IntegerProperty.Create("age", 0, 7);
    public static readonly IntegerProperty AGE_15 = IntegerProperty.Create("age", 0, 15);
    public static readonly IntegerProperty AGE_25 = IntegerProperty.Create("age", 0, 25);

    public static readonly IntegerProperty BITES = IntegerProperty.Create("bites", 0, 6);
    public static readonly IntegerProperty CANDLES = IntegerProperty.Create("candles", 1, 4);
    public static readonly IntegerProperty DELAY = IntegerProperty.Create("delay", 1, 4);
    public const int MAX_DISTANCE = 7;
    public static readonly IntegerProperty DISTANCE = IntegerProperty.Create("distance", 1, 7);
    public static readonly IntegerProperty EGGS = IntegerProperty.Create("eggs", 1, 4);
    public static readonly IntegerProperty HATCH = IntegerProperty.Create("hatch", 0, 2);
    public static readonly IntegerProperty LAYERS = IntegerProperty.Create("layers", 1, 8);
    public const int MIN_LEVEL = 0;
    public const int MIN_LEVEL_CAULDRON = 1;
    public const int MAX_LEVEL_3 = 3;
    public const int MAX_LEVEL_8 = 8;
    public static readonly IntegerProperty LEVEL_CAULDRON = IntegerProperty.Create("level", 1, 3);
    public static readonly IntegerProperty LEVEL_COMPOSTER = IntegerProperty.Create("level", 0, 8);
    public static readonly IntegerProperty LEVEL_FLOWING = IntegerProperty.Create("level", 1, 8);
    public static readonly IntegerProperty LEVEL_HONEY = IntegerProperty.Create("honey_level", 0, 5);
    public const int MAX_LEVEL_15 = 15;
    public static readonly IntegerProperty LEVEL = IntegerProperty.Create("level", 0, 15);
    public static readonly IntegerProperty MOISTURE = IntegerProperty.Create("moisture", 0, 7);
    public static readonly IntegerProperty NOTE = IntegerProperty.Create("note", 0, 24);
    public static readonly IntegerProperty PICKLES = IntegerProperty.Create("pickles", 1, 4);
    public static readonly IntegerProperty POWER = IntegerProperty.Create("power", 0, 15);
    public static readonly IntegerProperty STAGE = IntegerProperty.Create("stage", 0, 1);
    public const int STABILITY_MAX_DISTANCE = 7;
    public static readonly IntegerProperty STABILITY_DISTANCE = IntegerProperty.Create("distance", 0, 7);
    public const int MIN_RESPAWN_ANCHOR_CHARGES = 0;
    public const int MAX_RESPAWN_ANCHOR_CHARGES = 4;
    public static readonly IntegerProperty RESPAWN_ANCHOR_CHARGES = IntegerProperty.Create("charges", 0, 4);
    public static readonly IntegerProperty DRIED_GHAST_HYDRATION_LEVELS = IntegerProperty.Create("hydration", 0, 3);
    public static readonly IntegerProperty ROTATION_16 =
        IntegerProperty.Create("rotation", 0, RotationSegment.GetMaxSegmentIndex());

    public static readonly EnumProperty<BedPart> BED_PART = EnumProperty<BedPart>.Create("part", BedPart.Values);
    public static readonly EnumProperty<ChestType> CHEST_TYPE = EnumProperty<ChestType>.Create("type", ChestType.Values);
    public static readonly EnumProperty<ComparatorMode> MODE_COMPARATOR =
        EnumProperty<ComparatorMode>.Create("mode", ComparatorMode.Values);
    public static readonly EnumProperty<DoorHingeSide> DOOR_HINGE =
        EnumProperty<DoorHingeSide>.Create("hinge", DoorHingeSide.Values);
    public static readonly EnumProperty<PistonType> PISTON_TYPE = EnumProperty<PistonType>.Create("type", PistonType.Values);
    public static readonly EnumProperty<SlabType> SLAB_TYPE = EnumProperty<SlabType>.Create("type", SlabType.Values);
    public static readonly EnumProperty<StairsShape> STAIRS_SHAPE = EnumProperty<StairsShape>.Create("shape", StairsShape.Values);
    public static readonly EnumProperty<BambooLeaves> BAMBOO_LEAVES =
        EnumProperty<BambooLeaves>.Create("leaves", BambooLeaves.Values);
    public static readonly EnumProperty<Tilt> TILT = EnumProperty<Tilt>.Create("tilt", Tilt.Values);

    public static readonly EnumProperty<Direction> VERTICAL_DIRECTION =
        EnumProperty<Direction>.Create("vertical_direction", Direction.Up, Direction.Down);

    public static readonly EnumProperty<SpeleothemThickness> SPELEOTHEM_THICKNESS =
        EnumProperty<SpeleothemThickness>.Create("thickness", SpeleothemThickness.Values);

    public static readonly EnumProperty<SculkSensorPhase> SCULK_SENSOR_PHASE =
        EnumProperty<SculkSensorPhase>.Create("sculk_sensor_phase", SculkSensorPhase.Values);

    public static readonly BooleanProperty SLOT_0_OCCUPIED = BooleanProperty.Create("slot_0_occupied");
    public static readonly BooleanProperty SLOT_1_OCCUPIED = BooleanProperty.Create("slot_1_occupied");
    public static readonly BooleanProperty SLOT_2_OCCUPIED = BooleanProperty.Create("slot_2_occupied");
    public static readonly BooleanProperty SLOT_3_OCCUPIED = BooleanProperty.Create("slot_3_occupied");
    public static readonly BooleanProperty SLOT_4_OCCUPIED = BooleanProperty.Create("slot_4_occupied");
    public static readonly BooleanProperty SLOT_5_OCCUPIED = BooleanProperty.Create("slot_5_occupied");
    public static readonly IntegerProperty DUSTED = IntegerProperty.Create("dusted", 0, 3);
    public static readonly BooleanProperty CRACKED = BooleanProperty.Create("cracked");
    public static readonly BooleanProperty CRAFTING = BooleanProperty.Create("crafting");
    public static readonly EnumProperty<CreakingHeartState> CREAKING_HEART_STATE =
        EnumProperty<CreakingHeartState>.Create("creaking_heart_state", CreakingHeartState.Values);
    public static readonly BooleanProperty OMINOUS = BooleanProperty.Create("ominous");
    public static readonly BooleanProperty MAP = BooleanProperty.Create("map");
    public static readonly EnumProperty<PotentSulfurState> POTENT_SULFUR_STATE =
        EnumProperty<PotentSulfurState>.Create("potent_sulfur_state", PotentSulfurState.Values);
}
