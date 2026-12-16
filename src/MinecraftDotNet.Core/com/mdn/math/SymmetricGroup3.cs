using MinecraftDotNet.Core;

namespace com.mdn.math;

/// <summary>
/// The six permutations of three axes.
/// Port of the Java 26.3 <c>com.mojang.math.SymmetricGroup3</c>.
/// JOML matrix/vector helpers are intentionally omitted.
/// </summary>
public readonly struct SymmetricGroup3 : IEquatable<SymmetricGroup3>
{
    public static readonly SymmetricGroup3 P123 = new(0, 0, 1, 2, "P123");
    public static readonly SymmetricGroup3 P213 = new(1, 1, 0, 2, "P213");
    public static readonly SymmetricGroup3 P132 = new(2, 0, 2, 1, "P132");
    public static readonly SymmetricGroup3 P312 = new(3, 2, 0, 1, "P312");
    public static readonly SymmetricGroup3 P231 = new(4, 1, 2, 0, "P231");
    public static readonly SymmetricGroup3 P321 = new(5, 2, 1, 0, "P321");

    private static readonly SymmetricGroup3[] All = [P123, P213, P132, P312, P231, P321];
    private static readonly SymmetricGroup3[,] CayleyTable = BuildCayleyTable();
    private static readonly SymmetricGroup3[] InverseTable = BuildInverseTable();

    private readonly int _ordinal;
    private readonly int _p0;
    private readonly int _p1;
    private readonly int _p2;
    private readonly string? _name;

    private SymmetricGroup3(int ordinal, int p0, int p1, int p2, string name)
    {
        _ordinal = ordinal;
        _p0 = p0;
        _p1 = p1;
        _p2 = p2;
        _name = name;
    }

    public int Ordinal => _ordinal;

    /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
    public static SymmetricGroup3[] Values => (SymmetricGroup3[])All.Clone();

    public SymmetricGroup3 Compose(SymmetricGroup3 that) => CayleyTable[_ordinal, that._ordinal];

    public SymmetricGroup3 Inverse() => InverseTable[_ordinal];

    public int Permute(int index) =>
        index switch
        {
            0 => _p0,
            1 => _p1,
            2 => _p2,
            _ => throw new ArgumentException("Must be 0, 1 or 2, but got " + index, nameof(index)),
        };

    public Direction.Axis PermuteAxis(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return Direction.Axis.Values[Permute(axis.Ordinal)];
    }

    public bool Equals(SymmetricGroup3 other) => _ordinal == other._ordinal;

    public override bool Equals(object? obj) => obj is SymmetricGroup3 other && Equals(other);

    public override int GetHashCode() => _ordinal;

    public override string ToString() => _name ?? string.Empty;

    private static SymmetricGroup3[,] BuildCayleyTable()
    {
        SymmetricGroup3[,] table = new SymmetricGroup3[6, 6];
        foreach (SymmetricGroup3 first in All)
        {
            foreach (SymmetricGroup3 second in All)
            {
                int p0 = first.Permute(second._p0);
                int p1 = first.Permute(second._p1);
                int p2 = first.Permute(second._p2);
                foreach (SymmetricGroup3 candidate in All)
                {
                    if (candidate._p0 == p0 && candidate._p1 == p1 && candidate._p2 == p2)
                    {
                        table[first._ordinal, second._ordinal] = candidate;
                        break;
                    }
                }
            }
        }

        return table;
    }

    private static SymmetricGroup3[] BuildInverseTable()
    {
        SymmetricGroup3[] table = new SymmetricGroup3[6];
        foreach (SymmetricGroup3 value in All)
        {
            foreach (SymmetricGroup3 candidate in All)
            {
                if (value.Compose(candidate).Equals(P123))
                {
                    table[value._ordinal] = candidate;
                    break;
                }
            }
        }

        return table;
    }
}
