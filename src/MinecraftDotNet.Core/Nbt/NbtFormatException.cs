namespace MinecraftDotNet.Nbt;

/// <summary>
/// Thrown when binary NBT input has an invalid structure.
/// Port of the Java 26.3 <c>net.minecraft.nbt.NbtFormatException</c>.
/// </summary>
public class NbtFormatException : NbtException
{
    public NbtFormatException(string message)
        : base(message)
    {
    }
}
