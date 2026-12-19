namespace MinecraftDotNet.World.Flag;

/// <summary>
/// An immutable set of feature flags from one universe. Port of the Java 26.3
/// <c>net.minecraft.world.flag.FeatureFlagSet</c>.
/// </summary>
public sealed class FeatureFlagSet
{
    public const int MaxContainerSize = 64;

    private static readonly FeatureFlagSet EmptySet = new(null, 0L);
    private readonly FeatureFlagUniverse? _universe;
    private readonly long _mask;

    private FeatureFlagSet(FeatureFlagUniverse? universe, long mask)
    {
        _universe = universe;
        _mask = mask;
    }

    internal static FeatureFlagSet Create(
        FeatureFlagUniverse universe,
        IEnumerable<FeatureFlag> flags)
    {
        ArgumentNullException.ThrowIfNull(universe);
        ArgumentNullException.ThrowIfNull(flags);
        var list = flags.ToList();
        if (list.Count == 0)
        {
            return EmptySet;
        }

        long mask = ComputeMask(universe, 0L, list);
        return new FeatureFlagSet(universe, mask);
    }

    public static FeatureFlagSet Of() => EmptySet;

    public static FeatureFlagSet Of(FeatureFlag flag)
    {
        ArgumentNullException.ThrowIfNull(flag);
        return new FeatureFlagSet(flag.Universe, flag.Mask);
    }

    public static FeatureFlagSet Of(FeatureFlag flag, params FeatureFlag[] flags)
    {
        ArgumentNullException.ThrowIfNull(flag);
        ArgumentNullException.ThrowIfNull(flags);
        long mask = flags.Length == 0
            ? flag.Mask
            : ComputeMask(flag.Universe, flag.Mask, flags);
        return new FeatureFlagSet(flag.Universe, mask);
    }

    private static long ComputeMask(
        FeatureFlagUniverse universe,
        long mask,
        IEnumerable<FeatureFlag> flags)
    {
        foreach (FeatureFlag flag in flags)
        {
            ArgumentNullException.ThrowIfNull(flag);
            if (!ReferenceEquals(universe, flag.Universe))
            {
                throw new InvalidOperationException(
                    "Mismatched feature universe, expected '" + universe +
                    "', but got '" + flag.Universe + "'");
            }

            mask |= flag.Mask;
        }

        return mask;
    }

    public bool Contains(FeatureFlag flag)
    {
        ArgumentNullException.ThrowIfNull(flag);
        return ReferenceEquals(_universe, flag.Universe) && (_mask & flag.Mask) != 0L;
    }

    public bool IsEmpty() => Equals(EmptySet);

    public bool IsSubsetOf(FeatureFlagSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        if (_universe is null)
        {
            return true;
        }

        return ReferenceEquals(_universe, set._universe) && (_mask & ~set._mask) == 0L;
    }

    public bool Intersects(FeatureFlagSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        return _universe is not null
            && set._universe is not null
            && ReferenceEquals(_universe, set._universe)
            && (_mask & set._mask) != 0L;
    }

    public FeatureFlagSet Join(FeatureFlagSet other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (_universe is null)
        {
            return other;
        }

        if (other._universe is null)
        {
            return this;
        }

        if (!ReferenceEquals(_universe, other._universe))
        {
            throw new ArgumentException(
                "Mismatched set elements: '" + _universe + "' != '" + other._universe + "'");
        }

        return new FeatureFlagSet(_universe, _mask | other._mask);
    }

    public FeatureFlagSet Subtract(FeatureFlagSet other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (_universe is null || other._universe is null)
        {
            return this;
        }

        if (!ReferenceEquals(_universe, other._universe))
        {
            throw new ArgumentException(
                "Mismatched set elements: '" + _universe + "' != '" + other._universe + "'");
        }

        long newMask = _mask & ~other._mask;
        return newMask == 0L ? EmptySet : new FeatureFlagSet(_universe, newMask);
    }

    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj)
        || (obj is FeatureFlagSet that
            && ReferenceEquals(_universe, that._universe)
            && _mask == that._mask);

    public override int GetHashCode()
    {
        long hash = unchecked(_mask * (long)0x9E3779B97F4A7C15UL);
        hash ^= (long)((ulong)hash >>> 32);
        hash ^= (long)((ulong)hash >>> 16);
        return unchecked((int)hash);
    }
}
