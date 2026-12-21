namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// A coordinate list shifted by a constant offset.
/// Port of the Java 26.3 <c>OffsetDoubleList</c> used by voxel shapes.
/// </summary>
public sealed class OffsetDoubleList : DoubleList
{
    private readonly DoubleList _delegate;
    private readonly double _offset;

    public OffsetDoubleList(DoubleList @delegate, double offset)
    {
        ArgumentNullException.ThrowIfNull(@delegate);
        _delegate = @delegate;
        _offset = offset;
    }

    public override int Size => _delegate.Size;

    public override double GetDouble(int index) => _delegate.GetDouble(index) + _offset;
}
