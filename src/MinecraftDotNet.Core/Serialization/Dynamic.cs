namespace MinecraftDotNet.Serialization;

/// <summary>A value paired with the operations that created it.</summary>
public sealed class Dynamic<T>
{
    public Dynamic(DynamicOps<T> ops, T? value)
    {
        Ops = ops;
        Value = value is null ? ops.Empty() : value;
    }

    public DynamicOps<T> Ops { get; }

    public T Value { get; }

    public Dynamic<U> Convert<U>(DynamicOps<U> outOps) =>
        new(outOps, Ops.ConvertTo<U>(outOps, Value));

    public static U Convert<U>(DynamicOps<T> inOps, DynamicOps<U> outOps, T input) =>
        ReferenceEquals(inOps, outOps) ? (U)(object)input! : inOps.ConvertTo<U>(outOps, input);

    public override string ToString() => $"{Ops}[{Value}]";
}
