namespace MinecraftDotNet.Nbt;

/// <summary>
/// Thrown when compact SNBT text cannot be parsed.
/// </summary>
/// <remarks>
/// Java 26.3 throws Brigadier <c>CommandSyntaxException</c> from <c>TagParser</c>
/// and <c>SnbtGrammar</c>. This port does not include Brigadier yet, so parse
/// failures use this exception with the corresponding English message text and
/// cursor position.
/// </remarks>
public sealed class SnbtParseException : NbtException
{
    public SnbtParseException(string message, int position)
        : base($"{message} at position {position}")
    {
        Reason = message;
        Position = position;
    }

    /// <summary>The error text without the position suffix.</summary>
    public string Reason { get; }

    /// <summary>The zero-based character position where the parser stopped.</summary>
    public int Position { get; }
}
