using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Properties;
using Xunit;

namespace MinecraftDotNet.Tests;

public class StateDefinitionTests
{
    private sealed class AliasDefinition : StateDefinition<TestBlock, TestState>
    {
        public AliasDefinition(
            TestBlock owner,
            Func<TestBlock, TestState> defaultState,
            IReadOnlyDictionary<string, Property> properties)
            : base(defaultState, owner, static (o, keys, values) => new TestState(o, keys, values), properties)
        {
        }
    }

    private static readonly NbtOps Ops = NbtOps.Instance;

    private static Codec<TestBlock> OwnerCodec(TestBlock block) =>
        Codec.String.ComapFlatMap(
            name => string.Equals(name, block.Name, StringComparison.Ordinal)
                ? DataResult<TestBlock>.Success(block)
                : DataResult<TestBlock>.Error(() => "Unknown block: " + name),
            owner => owner.Name);

    [Fact]
    public void Builder_validates_property_names_values_and_duplicates()
    {
        var block = new TestBlock("test:block");
        var builder = new StateDefinition<TestBlock, TestState>.Builder(block);

        Assert.Equal(
            "test:block has invalidly named property: Bad",
            Assert.Throws<ArgumentException>(() => builder.Add(BooleanProperty.Create("Bad"))).Message);
        Assert.Equal(
            "test:block attempted use property mode with <= 1 possible values",
            Assert.Throws<ArgumentException>(
                () => builder.Add(EnumProperty<TestMode>.Create("mode", TestMode.Alpha))).Message);
        Assert.Equal(
            "test:block has property: mode with invalidly named value: Bad Name",
            Assert.Throws<ArgumentException>(
                () => builder.Add(
                    EnumProperty<TestMode>.Create("mode", TestMode.Alpha, TestMode.InvalidName))).Message);

        builder.Add(BooleanProperty.Create("lit"));
        Assert.Equal(
            "test:block has duplicate property: lit",
            Assert.Throws<ArgumentException>(() => builder.Add(BooleanProperty.Create("lit"))).Message);
    }

    [Fact]
    public void Singleton_definition_creates_one_state_without_values()
    {
        TestBlock stone = TestBlock.Create("test:stone");
        StateDefinition<TestBlock, TestState> definition = stone.Definition;
        TestState state = stone.DefaultState;

        Assert.True(definition.IsSingletonState());
        Assert.Single(definition.GetPossibleStates());
        Assert.Same(definition.Any(), definition.GetPossibleStates()[0]);
        Assert.Empty(definition.GetProperties());
        Assert.Null(definition.GetProperty("lit"));
        Assert.Same(stone, definition.GetOwner());
        Assert.Equal("StateDefinition{block=test:stone, properties=[]}", definition.ToString());

        Assert.True(state.IsSingletonState());
        Assert.Same(stone, state.Block);
        Assert.Empty(state.GetProperties());
        Assert.Empty(state.GetValues());
        Assert.Equal("test:stone", state.ToString());

        BooleanProperty lit = BooleanProperty.Create("lit");
        Assert.False(state.HasProperty(lit));
        Assert.False(state.GetOptionalValue(lit).IsPresent);
        Assert.True(state.GetValueOrElse(lit, true));
    }

    [Fact]
    public void Single_property_states_follow_possible_value_order_and_cycle()
    {
        EnumProperty<Direction> facing = EnumProperty<Direction>.Create(
            "facing",
            Direction.Values,
            direction => direction.GetAxis().IsHorizontal());
        TestBlock block = TestBlock.Create("test:block", facing);
        StateDefinition<TestBlock, TestState> definition = block.Definition;

        Assert.False(definition.IsSingletonState());
        Assert.Equal([facing], definition.GetProperties().ToArray());
        Assert.Same(facing, definition.GetProperty("facing"));
        Assert.Null(definition.GetProperty("missing"));
        Assert.Equal("StateDefinition{block=test:block, properties=[facing]}", definition.ToString());

        IReadOnlyList<TestState> states = definition.GetPossibleStates();
        Assert.Equal(4, states.Count);
        Assert.Same(definition.Any(), states[0]);
        Assert.Equal(
            new[] { Direction.North, Direction.South, Direction.West, Direction.East },
            states.Select(state => state.GetValue(facing)).ToArray());

        foreach (TestState state in states)
        {
            Assert.False(state.IsSingletonState());
            Assert.Same(block, state.Block);
            Assert.Single(state.GetProperties());
            Assert.Same(facing, state.GetProperties()[0]);
            Assert.Equal(
                "test:block[facing=" + facing.GetName(state.GetValue(facing)) + "]",
                state.ToString());
        }

        TestState north = states[0];
        Assert.Same(north, north.SetValue(facing, Direction.North));
        Assert.Same(states[1], north.Cycle(facing));
        Assert.Same(states[2], states[1].Cycle(facing));
        Assert.Same(states[3], states[2].Cycle(facing));
        Assert.Same(north, states[3].Cycle(facing));
        Assert.Equal("test:block[facing=north]", north.ToString());
    }

    [Fact]
    public void Multi_property_states_follow_cartesian_order_and_cycle()
    {
        BooleanProperty lit = BooleanProperty.Create("lit");
        IntegerProperty level = IntegerProperty.Create("level", 1, 2);
        EnumProperty<TestMode> mode = EnumProperty<TestMode>.Create("mode", TestMode.Alpha, TestMode.Beta);

        // Added out of name order; the definition sorts by name: level, lit, mode.
        TestBlock block = TestBlock.Create("test:block", lit, mode, level);
        StateDefinition<TestBlock, TestState> definition = block.Definition;

        Assert.Equal(
            new[] { "level", "lit", "mode" },
            definition.GetProperties().Select(property => property.GetName()).ToArray());

        IReadOnlyList<TestState> states = definition.GetPossibleStates();
        Assert.Equal(8, states.Count);
        Assert.Equal(
            new[]
            {
                (1, true, TestMode.Alpha),
                (1, true, TestMode.Beta),
                (1, false, TestMode.Alpha),
                (1, false, TestMode.Beta),
                (2, true, TestMode.Alpha),
                (2, true, TestMode.Beta),
                (2, false, TestMode.Alpha),
                (2, false, TestMode.Beta),
            },
            states.Select(state => (state.GetValue(level), state.GetValue(lit), state.GetValue(mode))).ToArray());

        TestState start = states[0];
        Assert.Same(definition.Any(), start);
        Assert.Same(states[2], start.SetValue(lit, false));
        Assert.Same(states[6], states[2].SetValue(level, 2));
        Assert.Same(states[4], start.Cycle(level));
        Assert.Same(states[1], start.Cycle(mode));
        Assert.Same(states[2], start.Cycle(lit));
        Assert.Same(start, start.SetValue(level, 1));
        Assert.True(start.GetValue(lit));
        Assert.Equal("test:block[level=1,lit=true,mode=alpha]", start.ToString());
    }

    [Fact]
    public void State_holder_lookup_uses_reference_identity_and_validates_changes()
    {
        IntegerProperty level = IntegerProperty.Create("level", 1, 2);
        BooleanProperty lit = BooleanProperty.Create("lit");
        TestBlock block = TestBlock.Create("test:block", level, lit);
        TestState state = block.DefaultState;

        Assert.Equal(new[] { "level", "lit" },
            state.GetProperties().Select(property => property.GetName()).ToArray());
        Assert.Equal(2, state.GetProperties().Count);
        Assert.Same(level, state.GetProperties()[0]);
        Assert.Same(lit, state.GetProperties()[1]);
        Assert.True(state.HasProperty(level));
        Assert.True(state.HasProperty(lit));

        BooleanProperty equalLit = BooleanProperty.Create("lit");
        Assert.Equal(lit, equalLit);
        Assert.NotSame(lit, equalLit);
        Assert.False(state.HasProperty(equalLit));

        Assert.Equal(
            "Cannot get property BooleanProperty{name=lit, clazz=class java.lang.Boolean, "
            + "values=[true, false]} as it does not exist in test:block",
            Assert.Throws<ArgumentException>(() => state.GetValue(equalLit)).Message);
        Assert.Equal(
            "Cannot set property BooleanProperty{name=lit, clazz=class java.lang.Boolean, "
            + "values=[true, false]} as it does not exist in test:block",
            Assert.Throws<ArgumentException>(() => state.SetValue(equalLit, false)).Message);
        Assert.Same(state, state.TrySetValue(equalLit, false));

        Assert.True(state.GetOptionalValue(lit).IsPresent);
        Assert.False(state.GetOptionalValue(equalLit).OrElse(false));
        Assert.False(state.GetValueOrElse(equalLit, false));
        Assert.Equal(1, state.GetValueOrElse(level, 99));

        Assert.Equal(
            "Cannot set property IntegerProperty{name=level, clazz=class java.lang.Integer, "
            + "values=[1, 2]} to 0 on test:block, it is not an allowed value",
            Assert.Throws<ArgumentException>(() => state.SetValue(level, 0)).Message);
        Assert.Equal(
            "Cannot set property IntegerProperty{name=level, clazz=class java.lang.Integer, "
            + "values=[1, 2]} to 0 on test:block, it is not an allowed value",
            Assert.Throws<ArgumentException>(() => state.TrySetValue(level, 0)).Message);

        TestState levelTwo = state.TrySetValue(level, 2);
        Assert.Same(state.SetValue(level, 2), levelTwo);
        Assert.Equal(2, levelTwo.GetValue(level));
        Assert.True(levelTwo.GetValue(lit));
        Assert.Equal(1, state.GetValue(level));

        TestState litFalse = state.SetValue(lit, false);
        Assert.False(litFalse.GetValue(lit));
        Assert.Equal(1, litFalse.GetValue(level));
    }

    [Fact]
    public void State_holder_values_match_java_property_value_views()
    {
        IntegerProperty level = IntegerProperty.Create("level", 1, 2);
        BooleanProperty lit = BooleanProperty.Create("lit");
        TestBlock block = TestBlock.Create("test:block", level, lit);
        TestState state = block.DefaultState;

        IPropertyValue[] values = state.GetValues().ToArray();
        Assert.Equal(2, values.Length);
        Assert.Same(level, values[0].Property);
        Assert.Same(lit, values[1].Property);
        Assert.Equal(1, (int)values[0].Value!);
        Assert.True((bool)values[1].Value!);
        Assert.Equal(new[] { "1", "true" }, values.Select(value => value.ValueName()).ToArray());
        Assert.Equal(new[] { "level=1", "lit=true" }, values.Select(value => value.ToString()).ToArray());
        Assert.Equal("level=1", level.Value(state).ToString());
        Assert.Equal("lit=true", lit.Value(state).ToString());
    }

    [Fact]
    public void Property_parse_value_sets_state_and_keeps_partial_on_error()
    {
        BooleanProperty lit = BooleanProperty.Create("lit");
        TestBlock block = TestBlock.Create("test:block", lit);
        TestState state = block.DefaultState;

        DataResult<TestState> parsed = lit.ParseValue(Ops, state, StringTag.ValueOf("false"));
        Assert.True(parsed.IsSuccess);
        Assert.Same(state.SetValue(lit, false), parsed.GetOrThrow());

        DataResult<TestState> invalid = lit.ParseValue(Ops, state, StringTag.ValueOf("maybe"));
        Assert.False(invalid.IsSuccess);
        Assert.True(invalid.HasPartial);
        Assert.Same(state, invalid.PartialValue);
        Assert.Equal(
            "Unable to read property: BooleanProperty{name=lit, clazz=class java.lang.Boolean, "
            + "values=[true, false]} with value: maybe",
            invalid.ErrorMessage);
    }

    [Fact]
    public void State_codec_round_trips_multi_property_states()
    {
        IntegerProperty level = IntegerProperty.Create("level", 1, 2);
        BooleanProperty lit = BooleanProperty.Create("lit");
        TestBlock block = TestBlock.Create("test:block", level, lit);
        Codec<TestState> codec = TestState.StateCodec(OwnerCodec(block));
        TestState state = block.DefaultState.SetValue(level, 2).SetValue(lit, false);

        Tag encoded = codec.EncodeStart(Ops, state).GetOrThrow();
        var expected = new CompoundTag();
        expected.PutString("id", "test:block");
        var expectedProperties = new CompoundTag();
        expectedProperties.PutString("level", "2");
        expectedProperties.PutString("lit", "false");
        expected.Put("properties", expectedProperties);
        Assert.Equal(expected, encoded);

        var encodedCompound = Assert.IsType<CompoundTag>(encoded);
        Assert.Equal(
            new[] { "properties", "id" },
            encodedCompound.EntrySet().Select(entry => entry.Key).ToArray());
        Assert.Equal(
            new[] { "lit", "level" },
            encodedCompound.GetCompoundOrEmpty("properties").EntrySet().Select(entry => entry.Key).ToArray());

        Assert.Same(state, codec.Parse(Ops, encoded).GetOrThrow());

        BooleanProperty aliasedLit = BooleanProperty.Create("lit");
        var aliasedBlock = new TestBlock("test:aliased");
        var aliasedDefinition = new AliasDefinition(
            aliasedBlock,
            static block => block.DefaultState,
            new Dictionary<string, Property> { ["alias"] = aliasedLit });
        aliasedBlock.Definition = aliasedDefinition;
        aliasedBlock.DefaultState = aliasedDefinition.Any();
        Assert.Equal(
            "AliasDefinition{block=test:aliased, properties=[alias]}",
            aliasedDefinition.ToString());

        Codec<TestState> aliasedCodec = TestState.StateCodec(OwnerCodec(aliasedBlock));
        TestState aliasedState = aliasedBlock.DefaultState.SetValue(aliasedLit, false);
        Tag aliasedEncoded = aliasedCodec.EncodeStart(Ops, aliasedState).GetOrThrow();
        var expectedAliased = new CompoundTag();
        expectedAliased.PutString("id", "test:aliased");
        var expectedAliasedProperties = new CompoundTag();
        expectedAliasedProperties.PutString("alias", "false");
        expectedAliased.Put("properties", expectedAliasedProperties);
        Assert.Equal(expectedAliased, aliasedEncoded);
        Assert.Same(aliasedState, aliasedCodec.Parse(Ops, aliasedEncoded).GetOrThrow());
    }

    [Fact]
    public void State_codec_falls_back_to_defaults_for_missing_and_invalid_properties()
    {
        IntegerProperty level = IntegerProperty.Create("level", 1, 2);
        BooleanProperty lit = BooleanProperty.Create("lit");
        TestBlock block = TestBlock.Create("test:block", level, lit);
        Codec<TestState> codec = TestState.StateCodec(OwnerCodec(block));

        var missingProperties = new CompoundTag();
        missingProperties.PutString("id", "test:block");
        Assert.Same(block.DefaultState, codec.Parse(Ops, missingProperties).GetOrThrow());

        var partialPropertiesTag = new CompoundTag();
        partialPropertiesTag.PutString("id", "test:block");
        var partialProperties = new CompoundTag();
        partialProperties.PutString("lit", "false");
        partialPropertiesTag.Put("properties", partialProperties);
        Assert.Same(
            block.DefaultState.SetValue(lit, false),
            codec.Parse(Ops, partialPropertiesTag).GetOrThrow());

        var invalidValueTag = new CompoundTag();
        invalidValueTag.PutString("id", "test:block");
        var invalidProperties = new CompoundTag();
        invalidProperties.PutString("level", "2");
        invalidProperties.PutString("lit", "maybe");
        invalidValueTag.Put("properties", invalidProperties);
        Assert.Same(
            block.DefaultState.SetValue(level, 2),
            codec.Parse(Ops, invalidValueTag).GetOrThrow());

        var invalidPropertiesType = new CompoundTag();
        invalidPropertiesType.PutString("id", "test:block");
        invalidPropertiesType.PutString("properties", "not a map");
        Assert.Same(block.DefaultState, codec.Parse(Ops, invalidPropertiesType).GetOrThrow());
    }

    [Fact]
    public void State_codec_reports_missing_and_unknown_owner_ids()
    {
        BooleanProperty lit = BooleanProperty.Create("lit");
        TestBlock block = TestBlock.Create("test:block", lit);
        Codec<TestState> codec = TestState.StateCodec(OwnerCodec(block));

        DataResult<TestState> missingId = codec.Parse(Ops, new CompoundTag());
        Assert.False(missingId.IsSuccess);
        Assert.StartsWith("No key id in ", missingId.ErrorMessage!);

        var unknown = new CompoundTag();
        unknown.PutString("id", "other:block");
        DataResult<TestState> unknownResult = codec.Parse(Ops, unknown);
        Assert.False(unknownResult.IsSuccess);
        Assert.Equal("Unknown block: other:block", unknownResult.ErrorMessage);
    }

    [Fact]
    public void State_codec_singleton_uses_unit_codec_without_properties()
    {
        TestBlock stone = TestBlock.Create("test:stone");
        Codec<TestState> codec = TestState.StateCodec(OwnerCodec(stone));

        Tag encoded = codec.EncodeStart(Ops, stone.DefaultState).GetOrThrow();
        var expected = new CompoundTag();
        expected.PutString("id", "test:stone");
        Assert.Equal(expected, encoded);
        Assert.Equal(new[] { "id" }, Assert.IsType<CompoundTag>(encoded).EntrySet().Select(entry => entry.Key).ToArray());

        var input = new CompoundTag();
        input.PutString("id", "test:stone");
        input.PutInt("ignored", 5);
        Assert.Same(stone.DefaultState, codec.Parse(Ops, input).GetOrThrow());
    }
}
