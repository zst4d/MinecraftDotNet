using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.World.Flag;

/// <summary>Java <c>net.minecraft.world.flag.FeatureFlagRegistry</c>.</summary>
public class FeatureFlagRegistry
{
    private readonly FeatureFlagUniverse _universe;
    private readonly Dictionary<Identifier, FeatureFlag> _names;
    private readonly FeatureFlagSet _allFlags;

    private FeatureFlagRegistry(
        FeatureFlagUniverse universe,
        FeatureFlagSet allFlags,
        Dictionary<Identifier, FeatureFlag> names)
    {
        _universe = universe;
        _allFlags = allFlags;
        _names = names;
    }

    public bool IsSubset(FeatureFlagSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        return set.IsSubsetOf(_allFlags);
    }

    public FeatureFlagSet AllFlags() => _allFlags;

    public FeatureFlagSet FromNames(IEnumerable<Identifier> flagIds) =>
        FromNames(flagIds, static _ => { });

    public FeatureFlagSet FromNames(
        IEnumerable<Identifier> flagIds,
        Action<Identifier> unknownFlags)
    {
        ArgumentNullException.ThrowIfNull(flagIds);
        ArgumentNullException.ThrowIfNull(unknownFlags);
        var flags = new HashSet<FeatureFlag>();
        foreach (Identifier flagId in flagIds)
        {
            ArgumentNullException.ThrowIfNull(flagId);
            if (_names.TryGetValue(flagId, out FeatureFlag? flag))
            {
                flags.Add(flag);
            }
            else
            {
                unknownFlags(flagId);
            }
        }

        return FeatureFlagSet.Create(_universe, flags);
    }

    public FeatureFlagSet Subset(params FeatureFlag[] flags)
    {
        ArgumentNullException.ThrowIfNull(flags);
        return FeatureFlagSet.Create(_universe, flags);
    }

    public HashSet<Identifier> ToNames(FeatureFlagSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        var result = new HashSet<Identifier>();
        foreach (KeyValuePair<Identifier, FeatureFlag> pair in _names)
        {
            if (set.Contains(pair.Value))
            {
                result.Add(pair.Key);
            }
        }

        return result;
    }

    public Codec<FeatureFlagSet> Codec() =>
        Identifier.Codec.ListOf().ComapFlatMap(
            ids =>
            {
                var unknownIds = new HashSet<Identifier>();
                FeatureFlagSet result = FromNames(ids, id => unknownIds.Add(id));
                return unknownIds.Count > 0
                    ? DataResult<FeatureFlagSet>.Error(
                        () => "Unknown feature ids: [" + string.Join(", ", unknownIds) + "]",
                        result)
                    : DataResult<FeatureFlagSet>.Success(result);
            },
            set => ToNames(set).ToList());

    public sealed class Builder
    {
        private readonly FeatureFlagUniverse _universe;
        private int _id;
        private readonly Dictionary<Identifier, FeatureFlag> _flags = new();

        public Builder(string universeId)
        {
            ArgumentNullException.ThrowIfNull(universeId);
            _universe = new FeatureFlagUniverse(universeId);
        }

        public FeatureFlag CreateVanilla(string name) =>
            Create(Identifier.WithDefaultNamespace(name));

        public FeatureFlag Create(Identifier name)
        {
            ArgumentNullException.ThrowIfNull(name);
            if (_id >= 64)
            {
                throw new InvalidOperationException("Too many feature flags");
            }

            var result = new FeatureFlag(_universe, _id++);
            bool duplicate = _flags.ContainsKey(name);
            _flags[name] = result;
            if (duplicate)
            {
                throw new InvalidOperationException("Duplicate feature flag " + name);
            }

            return result;
        }

        public FeatureFlagRegistry Build()
        {
            FeatureFlagSet allValues = FeatureFlagSet.Create(_universe, _flags.Values);
            return new FeatureFlagRegistry(
                _universe,
                allValues,
                new Dictionary<Identifier, FeatureFlag>(_flags));
        }
    }
}
