namespace MinecraftDotNet.Serialization;

/// <summary>
/// A value that may be absent. Minimal port of Java <c>java.util.Optional</c> for
/// codec fields that may be missing.
/// </summary>
public readonly struct Optional<T>
{
    private readonly T _value;
    private readonly bool _hasValue;

    private Optional(T value)
    {
        _value = value;
        _hasValue = true;
    }

    public static Optional<T> Empty => default;

    public static Optional<T> Of(T value) => new(value);

    public bool IsPresent => _hasValue;

    public T Value => _hasValue ? _value : throw new InvalidOperationException("No value present");

    public T OrElse(T other) => _hasValue ? _value : other;
}
