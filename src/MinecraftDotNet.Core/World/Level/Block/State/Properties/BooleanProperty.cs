using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Boolean block state property with values <c>[true, false]</c>.
/// Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.BooleanProperty</c>.
/// </summary>
public sealed class BooleanProperty : Property<bool>
{
    private static readonly IReadOnlyList<bool> Values = Array.AsReadOnly([true, false]);

    private BooleanProperty(string name) : base(name)
    {
    }

    public static BooleanProperty Create(string name) => new(name);

    public override IReadOnlyList<bool> GetPossibleValues() => Values;

    public override Optional<bool> GetValue(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name switch
        {
            "true" => Optional<bool>.Of(true),
            "false" => Optional<bool>.Of(false),
            _ => Optional<bool>.Empty,
        };
    }

    public override string GetName(bool value) => value ? "true" : "false";

    public override int GetInternalIndex(bool value) => value ? 0 : 1;
}
