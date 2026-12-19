using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// Sentinel value marking a component as removed in a patch.
/// Port of the Java 26.3 <c>net.minecraft.core.component.Removed</c>.
/// </summary>
internal sealed class Removed
{
    public static readonly Removed Instance = new();

    public static readonly Serialization.Codec<Removed> Codec =
        MapCodec<Removed>.UnitCodec(Instance);

    public static readonly Serialization.Codec<object?> UntypedCodec =
        Codec.Xmap<object?>(static value => value, static value => (Removed)value!);

    private Removed()
    {
    }

    public override string ToString() => "<removed>";

    public static bool IsNotRemoved(object? value) => !ReferenceEquals(value, Instance);

    public static bool IsRemoved(object? value) => ReferenceEquals(value, Instance);

    public static object NullToRemoved(object? value) => value ?? Instance;

    public static object? RemovedToNull(object? value) => ReferenceEquals(value, Instance) ? null : value;
}
