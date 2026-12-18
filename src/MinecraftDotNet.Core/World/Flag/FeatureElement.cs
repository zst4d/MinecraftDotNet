using MinecraftDotNet.Resources;

namespace MinecraftDotNet.World.Flag;

/// <summary>
/// A value controlled by feature flags. Port of the Java 26.3
/// <c>net.minecraft.world.flag.FeatureElement</c>.
/// </summary>
public interface FeatureElement
{
    FeatureFlagSet RequiredFeatures();

    bool IsEnabled(FeatureFlagSet enabledFeatures) =>
        RequiredFeatures().IsSubsetOf(enabledFeatures);
}

/// <summary>Adapters for Java's <see cref="FeatureElement"/> default methods.</summary>
public static class FeatureElementExtensions
{
    public static bool IsEnabled(this FeatureElement element, FeatureFlagSet enabledFeatures)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(enabledFeatures);
        return ((FeatureElement)element).IsEnabled(enabledFeatures);
    }
}

/// <summary>
/// Registry identifiers whose elements implement <see cref="FeatureElement"/>.
/// C# adapter for Java's wildcard set
/// <c>FeatureElement.FILTERED_REGISTRIES</c>; matching uses identifiers because
/// the element types are not all ported.
/// </summary>
internal static class FeatureElementRegistry
{
    private static readonly HashSet<Identifier> FilteredIdentifiers = new()
    {
        Identifier.WithDefaultNamespace("item"),
        Identifier.WithDefaultNamespace("block"),
        Identifier.WithDefaultNamespace("entity_type"),
        Identifier.WithDefaultNamespace("game_rule"),
        Identifier.WithDefaultNamespace("menu"),
        Identifier.WithDefaultNamespace("potion"),
        Identifier.WithDefaultNamespace("mob_effect"),
    };

    public static bool IsFiltered(Identifier registryIdentifier) =>
        FilteredIdentifiers.Contains(registryIdentifier);
}
