using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Minimal immutable-surface list of doubles used by voxel shapes.
/// Partial port of the fastutil <c>DoubleList</c> API used by Java 26.3 shapes.
/// </summary>
public abstract class DoubleList
{
    public abstract int Size { get; }

    public abstract double GetDouble(int index);

    public bool Equals(DoubleList? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (other is null || other.Size != Size)
        {
            return false;
        }

        for (int i = 0; i < Size; i++)
        {
            if (JavaDouble.DoubleToLongBits(GetDouble(i)) != JavaDouble.DoubleToLongBits(other.GetDouble(i)))
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => obj is DoubleList other && Equals(other);

    public override int GetHashCode()
    {
        int hash = 1;
        for (int i = 0; i < Size; i++)
        {
            long bits = JavaDouble.DoubleToLongBits(GetDouble(i));
            hash = unchecked(31 * hash + (int)(bits ^ (bits >>> 32)));
        }

        return hash;
    }
}
