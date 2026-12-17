namespace MinecraftDotNet.Serialization;

/// <summary>
/// Provides the string keys a codec uses in a target format.
/// Partial port of the DFU <c>com.mojang.serialization.Keyable</c>: only the
/// <see cref="Keys{TOps}"/> method needed by <c>StringRepresentable.keys</c>.
/// Java <c>Stream</c> maps to <see cref="IEnumerable{T}"/>.
/// </summary>
public interface Keyable
{
    IEnumerable<TOps> Keys<TOps>(DynamicOps<TOps> ops);
}
