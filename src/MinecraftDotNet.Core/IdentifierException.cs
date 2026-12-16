namespace MinecraftDotNet;

/// <summary>
/// Thrown when an identifier string fails validation.
/// Port of the Java 26.3 <c>net.minecraft.IdentifierException</c>.
/// </summary>
/// <remarks>
/// Java escapes the message with Apache Commons Lang <c>StringEscapeUtils.escapeJava</c>.
/// This port keeps the plain message; validation behavior is unchanged.
/// </remarks>
public class IdentifierException : Exception
{
    public IdentifierException(string message)
        : base(message)
    {
    }

    public IdentifierException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
