namespace MinecraftDotNet.Util;

/// <summary>
/// Something with a stable string name.
/// Partial port of the Java 26.3 <c>net.minecraft.util.StringRepresentable</c>.
/// </summary>
/// <remarks>
/// Ported: the interface, <see cref="PreBuiltMapThreshold"/> and both
/// <see cref="CreateNameLookup{T}(T[])"/> overloads.
/// Not ported: the codec factories (<c>fromEnum</c>, <c>fromEnumWithMapping</c>,
/// <c>fromValues</c>), the nested <c>EnumCodec</c> and
/// <c>StringRepresentableCodec</c> classes, and <c>keys</c>, which need DFU
/// codec types. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public interface StringRepresentable
{
    /// <summary>Java <c>PRE_BUILT_MAP_THRESHOLD</c>: above this size, lookups use a map.</summary>
    const int PreBuiltMapThreshold = 16;

    string GetSerializedName();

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
}
