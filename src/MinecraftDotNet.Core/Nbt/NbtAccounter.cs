using System.Globalization;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Tracks the memory size and nesting depth of an NBT tag being read.
/// Port of the Java 26.3 <c>net.minecraft.nbt.NbtAccounter</c>.
/// </summary>
public class NbtAccounter
{
    public const int DefaultNbtQuota = 2097152;
    public const int UncompressedNbtQuota = 104857600;

    private const int MaxStackDepth = 512;

    private readonly long _quota;
    private readonly int _maxDepth;
    private long _usage;
    private int _depth;

    public NbtAccounter(long quota, int maxDepth)
    {
        _quota = quota;
        _maxDepth = maxDepth;
    }

    public static NbtAccounter Create(long quota) => new(quota, MaxStackDepth);

    public static NbtAccounter DefaultQuota() => new(DefaultNbtQuota, MaxStackDepth);

    public static NbtAccounter UncompressedQuota() => new(UncompressedNbtQuota, MaxStackDepth);

    public static NbtAccounter UnlimitedHeap() => new(long.MaxValue, MaxStackDepth);

    public void AccountBytes(long bytesPerEntry, long count) =>
        AccountBytes(unchecked(bytesPerEntry * count));

    public void AccountBytes(long size)
    {
        if (size < 0L)
        {
            throw new ArgumentException(FormattableString.Invariant(
                $"Tried to account NBT tag with negative size: {size}"));
        }

        if (unchecked(_usage + size) > _quota)
        {
            throw new NbtAccounterException(FormattableString.Invariant(
                $"Tried to read NBT tag that was too big; tried to allocate: {_usage} + {size} bytes where max allowed: {_quota}"));
        }

        _usage = unchecked(_usage + size);
    }

    public void PushDepth()
    {
        if (_depth >= _maxDepth)
        {
            throw new NbtAccounterException(FormattableString.Invariant(
                $"Tried to read NBT tag with too high complexity, depth > {_maxDepth}"));
        }

        _depth++;
    }

    public void PopDepth()
    {
        if (_depth <= 0)
        {
            throw new NbtAccounterException("NBT-Accounter tried to pop stack-depth at top-level");
        }

        _depth--;
    }

    public long GetUsage() => _usage;

    public int GetDepth() => _depth;
}
