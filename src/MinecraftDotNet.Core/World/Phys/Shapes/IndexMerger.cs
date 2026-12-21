namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Merges coordinate lists from two voxel shapes.
/// Port of the Java 26.3 <c>net.minecraft.world.phys.shapes.IndexMerger</c>.
/// </summary>
public interface IndexMerger
{
    delegate bool IndexConsumer(int firstIndex, int secondIndex, int resultIndex);

    DoubleList GetList();

    bool ForMergedIndexes(IndexConsumer consumer);

    int Size { get; }
}
