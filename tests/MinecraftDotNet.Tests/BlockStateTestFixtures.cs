using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Properties;

namespace MinecraftDotNet.Tests;

internal sealed class TestBlock
{
    public string Name { get; }

    public StateDefinition<TestBlock, TestState> Definition { get; set; } = null!;

    public TestState DefaultState { get; set; } = null!;

    public TestBlock(string name)
    {
        Name = name;
    }

    public static TestBlock Create(string name, params Property[] properties)
    {
        var block = new TestBlock(name);
        var builder = new StateDefinition<TestBlock, TestState>.Builder(block);
        builder.Add(properties);
        block.Definition = builder.Create(
            owner => owner.DefaultState,
            (owner, propertyKeys, propertyValues) => new TestState(owner, propertyKeys, propertyValues));
        block.DefaultState = block.Definition.Any();
        return block;
    }

    public override string ToString() => Name;
}

internal sealed class TestState : StateHolder<TestBlock, TestState>
{
    public TestState(TestBlock owner, Property[] propertyKeys, object[] propertyValues)
        : base(owner, propertyKeys, propertyValues)
    {
    }

    public TestBlock Block => Owner;

    public static Codec<TestState> StateCodec(Codec<TestBlock> ownerCodec) =>
        StateHolder<TestBlock, TestState>.Codec(
            ownerCodec,
            block => block.DefaultState,
            block => block.Definition);
}

internal sealed class TestMode : StringRepresentable
{
    public static readonly TestMode Alpha = new("alpha");
    public static readonly TestMode Beta = new("beta");
    public static readonly TestMode InvalidName = new("Bad Name");

    private readonly string _name;

    public TestMode(string name)
    {
        _name = name;
    }

    public string GetSerializedName() => _name;

    public override string ToString() => _name;
}
