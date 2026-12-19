namespace MinecraftDotNet.Serialization;

/// <summary>A two-value tuple, matching Java <c>com.mojang.datafixers.util.Pair</c>.</summary>
public sealed record Pair<TFirst, TSecond>(TFirst First, TSecond Second)
{
    public static Pair<TFirst, TSecond> Of(TFirst first, TSecond second) => new(first, second);

    public Pair<TSecond, TFirst> Swap() => new(Second, First);

    public Pair<TNewFirst, TSecond> MapFirst<TNewFirst>(Func<TFirst, TNewFirst> mapper) =>
        new(mapper(First), Second);

    public Pair<TFirst, TNewSecond> MapSecond<TNewSecond>(Func<TSecond, TNewSecond> mapper) =>
        new(First, mapper(Second));

    public override string ToString() => $"({First}, {Second})";
}
