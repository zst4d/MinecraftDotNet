namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// A boolean operation applied to two voxel-shape membership tests.
/// Port of the Java 26.3 <c>net.minecraft.world.phys.shapes.BooleanOp</c>.
/// </summary>
public sealed class BooleanOp
{
    public static readonly BooleanOp False = new(static (first, second) => false);
    public static readonly BooleanOp NotOr = new(static (first, second) => !first && !second);
    public static readonly BooleanOp OnlySecond = new(static (first, second) => second && !first);
    public static readonly BooleanOp NotFirst = new(static (first, second) => !first);
    public static readonly BooleanOp OnlyFirst = new(static (first, second) => first && !second);
    public static readonly BooleanOp NotSecond = new(static (first, second) => !second);
    public static readonly BooleanOp NotSame = new(static (first, second) => first != second);
    public static readonly BooleanOp NotAnd = new(static (first, second) => !first || !second);
    public static readonly BooleanOp And = new(static (first, second) => first && second);
    public static readonly BooleanOp Same = new(static (first, second) => first == second);
    public static readonly BooleanOp Second = new(static (first, second) => second);
    public static readonly BooleanOp Causes = new(static (first, second) => !first || second);
    public static readonly BooleanOp First = new(static (first, second) => first);
    public static readonly BooleanOp CausedBy = new(static (first, second) => first || !second);
    public static readonly BooleanOp Or = new(static (first, second) => first || second);
    public static readonly BooleanOp True = new(static (first, second) => true);

    private readonly Func<bool, bool, bool> _operation;

    private BooleanOp(Func<bool, bool, bool> operation)
    {
        _operation = operation;
    }

    public bool Apply(bool first, bool second) => _operation(first, second);
}
