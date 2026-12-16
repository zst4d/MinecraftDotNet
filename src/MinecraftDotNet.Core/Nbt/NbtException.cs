namespace MinecraftDotNet.Nbt;

/// <summary>
/// Base exception for NBT errors.
/// Port of the Java 26.3 <c>net.minecraft.nbt.NbtException</c>.
/// </summary>
public class NbtException : Exception
{
    public NbtException(string message)
        : base(message)
    {
    }

    public NbtException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
