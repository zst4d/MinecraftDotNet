namespace MinecraftDotNet.Nbt;

/// <summary>
/// Thrown when an NBT tag exceeds the accounter quota or depth limit.
/// Port of the Java 26.3 <c>net.minecraft.nbt.NbtAccounterException</c>.
/// </summary>
public class NbtAccounterException : NbtException
{
    public NbtAccounterException(string message)
        : base(message)
    {
    }
}
