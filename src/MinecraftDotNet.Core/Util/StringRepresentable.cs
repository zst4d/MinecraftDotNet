using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Util;

/// <summary>
/// Something with a stable string name.
/// Port of the Java 26.3 <c>net.minecraft.util.StringRepresentable</c>.
/// </summary>
/// <remarks>
/// Ported: the interface, <see cref="PreBuiltMapThreshold"/>, both
/// <see cref="CreateNameLookup{T}(T[])"/> overloads, the <c>byName</c> lookup
/// helpers, the codec factories <see cref="FromEnum{E}(Func{E[]})"/>,
/// <see cref="FromEnumWithMapping{E}(Func{E[]}, Func{string, string})"/> and
/// <see cref="FromValues{T}(Func{T[]})"/>, and the nested
/// <see cref="StringRepresentableCodec{S}"/> and <see cref="EnumCodec{E}"/>
/// types with their <c>byName</c> overloads. Codec factories use the string
/// codec from <c>Codec.stringResolver</c>, or integer ids when the ops compress
/// maps (<c>ExtraCodecs.orCompressed</c>). Java enum ordinals are mapped to
/// array indexes of the supplied values. <see cref="Keys(StringRepresentable[])"/>
/// returns a minimal <see cref="Keyable"/> with the serialized names as strings.
/// See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public interface StringRepresentable
{
    /// <summary>Java <c>PRE_BUILT_MAP_THRESHOLD</c>: above this size, lookups use a map.</summary>
    const int PreBuiltMapThreshold = 16;

    string GetSerializedName();

    /// <summary>Java <c>StringRepresentable.byName</c>: lookup by serialized name, <c>null</c> if unknown.</summary>
    public static T? ByName<T>(T[] valueArray, string? name)
        where T : class, StringRepresentable
    {
        ArgumentNullException.ThrowIfNull(valueArray);
        if (name is null)
        {
            return null;
        }

        foreach (T value in valueArray)
        {
            if (value.GetSerializedName().Equals(name, StringComparison.Ordinal))
            {
                return value;
            }
        }

        return null;
    }

    public static T ByName<T>(T[] valueArray, string? name, T defaultValue)
        where T : class, StringRepresentable
    {
        ArgumentNullException.ThrowIfNull(defaultValue);
        return ByName(valueArray, name) ?? defaultValue;
    }

    public static T ByName<T>(T[] valueArray, string? name, Func<T> defaultSupplier)
        where T : class, StringRepresentable
    {
        ArgumentNullException.ThrowIfNull(defaultSupplier);
        return ByName(valueArray, name) ?? defaultSupplier();
    }

    public static Func<string, T?> CreateNameLookup<T>(T[] valueArray)
        where T : class, StringRepresentable =>
        CreateNameLookup(valueArray, value => value.GetSerializedName());

    public static Func<string, T?> CreateNameLookup<T>(T[] valueArray, Func<T, string> converter)
        where T : class, StringRepresentable
    {
        ArgumentNullException.ThrowIfNull(valueArray);
        ArgumentNullException.ThrowIfNull(converter);
        if (valueArray.Length > PreBuiltMapThreshold)
        {
            var byName = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (T value in valueArray)
            {
                string name = converter(value);
                if (!byName.TryAdd(name, value))
                {
                    throw new InvalidOperationException("Duplicate key " + name);
                }
            }

            return id => id is not null && byName.TryGetValue(id, out T? found) ? found : null;
        }

        return id =>
        {
            foreach (T value in valueArray)
            {
                if (converter(value).Equals(id, StringComparison.Ordinal))
                {
                    return value;
                }
            }

            return null;
        };
    }

    /// <summary>
    /// Java <c>StringRepresentable.keys</c>: a <see cref="Keyable"/> that lists the
    /// serialized names of <paramref name="values"/> in order, as strings of <c>ops</c>.
    /// </summary>
    public static Keyable Keys(StringRepresentable[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new StringRepresentableKeyable(values);
    }

    /// <summary>Java <c>StringRepresentable.fromEnum</c>: codec for an enum-like type with serialized names.</summary>
    public static EnumCodec<E> FromEnum<E>(Func<E[]> values)
        where E : class, StringRepresentable =>
        FromEnumWithMapping(values, name => name);

    /// <summary>
    /// Java <c>StringRepresentable.fromEnumWithMapping</c>: lookup names pass
    /// through <paramref name="converter"/>; encoding still writes the serialized name.
    /// </summary>
    public static EnumCodec<E> FromEnumWithMapping<E>(Func<E[]> values, Func<string, string> converter)
        where E : class, StringRepresentable
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(converter);
        E[] valueArray = values();
        Func<string, E?> lookupFunction = CreateNameLookup(valueArray, value => converter(value.GetSerializedName()));
        return new EnumCodec<E>(valueArray, lookupFunction);
    }

    /// <summary>Java <c>StringRepresentable.fromValues</c>: codec for a fixed set of named values.</summary>
    public static Codec<T> FromValues<T>(Func<T[]> values)
        where T : class, StringRepresentable
    {
        ArgumentNullException.ThrowIfNull(values);
        T[] valueArray = values();
        Func<string, T?> lookupFunction = CreateNameLookup(valueArray);
        Func<T, int> indexLookup = Util.CreateIndexLookup(valueArray);
        return new StringRepresentableCodec<T>(valueArray, lookupFunction, indexLookup);
    }

    /// <summary>
    /// Java <c>StringRepresentable.StringRepresentableCodec</c>: a codec that uses
    /// names normally, or integer ids when the ops compress maps.
    /// </summary>
    public class StringRepresentableCodec<S> : Codec<S>
        where S : class, StringRepresentable
    {
        private readonly Codec<S> _codec;

        public StringRepresentableCodec(S[] valueArray, Func<string, S?> nameResolver, Func<S, int> idResolver)
        {
            ArgumentNullException.ThrowIfNull(valueArray);
            ArgumentNullException.ThrowIfNull(nameResolver);
            ArgumentNullException.ThrowIfNull(idResolver);
            _codec = ExtraCodecs.OrCompressed(
                Codec.StringResolver<S>(value => value.GetSerializedName(), nameResolver),
                ExtraCodecs.IdResolverCodec<S>(
                    idResolver,
                    id => id >= 0 && id < valueArray.Length ? valueArray[id] : null,
                    -1));
        }

        public override DataResult<Pair<S, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
            _codec.Decode(ops, input);

        public override DataResult<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, TOps prefix) =>
            _codec.Encode(input, ops, prefix);
    }

    /// <summary>
    /// Java <c>StringRepresentable.EnumCodec</c>: a named codec with its own
    /// name lookup. <see cref="ByName(string)"/> returns <c>null</c> for unknown names.
    /// </summary>
    public class EnumCodec<E> : StringRepresentableCodec<E>
        where E : class, StringRepresentable
    {
        private readonly Func<string, E?> _resolver;

        public EnumCodec(E[] valueArray, Func<string, E?> nameResolver)
            : base(valueArray, nameResolver, value => FindIndex(valueArray, value))
        {
            _resolver = nameResolver;
        }

        public E? ByName(string? name) => _resolver(name!);

        public E ByName(string? name, E defaultValue) =>
            ByName(name) ?? (defaultValue ?? throw new ArgumentNullException(nameof(defaultValue)));

        public E ByName(string? name, Func<E> defaultSupplier)
        {
            E? found = ByName(name);
            if (found is not null)
            {
                return found;
            }

            ArgumentNullException.ThrowIfNull(defaultSupplier);
            return defaultSupplier()
                ?? throw new InvalidOperationException("Default supplier returned null");
        }

        private static int FindIndex(E[] valueArray, E value)
        {
            for (int i = 0; i < valueArray.Length; i++)
            {
                if (ReferenceEquals(valueArray[i], value))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}

internal sealed class StringRepresentableKeyable : Keyable
{
    private readonly StringRepresentable[] _values;

    public StringRepresentableKeyable(StringRepresentable[] values) => _values = values;

    public IEnumerable<TOps> Keys<TOps>(DynamicOps<TOps> ops)
    {
        ArgumentNullException.ThrowIfNull(ops);
        foreach (StringRepresentable value in _values)
        {
            yield return ops.CreateString(value.GetSerializedName());
        }
    }
}
