namespace MinecraftDotNet.Serialization;

/// <summary>
/// Marks whether a codec result is stable or needs attention from a data fixer.
/// Port of the Java <c>com.mojang.serialization.Lifecycle</c>: stable, experimental,
/// and deprecated-since markers, combined with a monoidal <see cref="Add"/>.
/// </summary>
public class Lifecycle
{
    private static readonly Lifecycle StableInstance = new StableLifecycle();
    private static readonly Lifecycle ExperimentalInstance = new ExperimentalLifecycle();

    private Lifecycle()
    {
    }

    public static Lifecycle Stable => StableInstance;

    public static Lifecycle Experimental => ExperimentalInstance;

    public static Lifecycle Deprecated(int since) => new DeprecatedLifecycle(since);

    /// <summary>
    /// Combines two lifecycles as Java does: experimental dominates; with two
    /// deprecated markers the one for the earlier version wins; stable is the identity.
    /// </summary>
    public Lifecycle Add(Lifecycle other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (ReferenceEquals(this, ExperimentalInstance) || ReferenceEquals(other, ExperimentalInstance))
        {
            return ExperimentalInstance;
        }

        if (this is DeprecatedLifecycle self)
        {
            if (other is DeprecatedLifecycle otherDeprecated && otherDeprecated.Since < self.Since)
            {
                return otherDeprecated;
            }

            return self;
        }

        if (other is DeprecatedLifecycle)
        {
            return other;
        }

        return StableInstance;
    }

    /// <summary>A marker for a feature deprecated since a given version.</summary>
    public sealed class DeprecatedLifecycle : Lifecycle
    {
        internal DeprecatedLifecycle(int since) => Since = since;

        public int Since { get; }
    }

    private sealed class StableLifecycle : Lifecycle
    {
        public override string ToString() => "Stable";
    }

    private sealed class ExperimentalLifecycle : Lifecycle
    {
        public override string ToString() => "Experimental";
    }
}
