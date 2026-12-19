using System.Globalization;
using System.Text;
using MinecraftDotNet.Serialization;
using IOPath = System.IO.Path;

namespace MinecraftDotNet.Resources;

/// <summary>
/// A namespaced resource name such as <c>minecraft:stone</c>.
/// Port of the Java 26.3 <c>net.minecraft.resources.Identifier</c>
/// (the type named <c>ResourceLocation</c> in older versions).
/// </summary>
/// <remarks>
/// <para>
/// Validation matches Java 26.3:
/// a namespace is non-empty-able text over <c>[a-z0-9_.-]</c> except <c>".."</c>,
/// and a path is text over <c>[a-z0-9/._-]</c>. An empty namespace or path is valid,
/// as in Java.
/// </para>
/// <para>
/// <c>GetHashCode</c> and <c>CompareTo</c> use the same arithmetic as Java
/// <c>Identifier.hashCode</c> and <c>String.compareTo</c>.
/// Null arguments throw <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>.
/// </para>
/// <para>
/// <c>resolveAgainst(Path)</c> joins the namespace and path under the root like
/// Java <c>java.nio.file.Path.resolve</c>. The returned path keeps <c>.</c> and
/// <c>..</c> segments but removes redundant separators and trailing separators,
/// as Java <c>Path</c> does. Containment is checked on <see cref="IOPath.GetFullPath(string)"/>;
/// the result must stay under the normalized root. Ported: the DataFixerUpper
/// codec (<see cref="Codec"/>) and <see cref="Read"/>.
/// Not ported: the Netty <c>STREAM_CODEC</c> and the Brigadier <c>read</c> overloads.
/// See <c>docs/COMPATIBILITY.md</c>.
/// </para>
/// </remarks>
public sealed class Identifier : IEquatable<Identifier>, IComparable<Identifier>
{
    public const char NamespaceSeparator = ':';
    public const string DefaultNamespace = "minecraft";
    public const string RealmsNamespace = "realms";
    public const string AllowedNamespaceCharacters = "[a-z0-9_.-]";

    /// <summary>Java <c>Identifier.CODEC</c>.</summary>
    public static readonly MinecraftDotNet.Serialization.Codec<Identifier> Codec =
        MinecraftDotNet.Serialization.Codec.String.ComapFlatMap(Read, id => id.ToString()).Stable();

    private readonly string _namespace;
    private readonly string _path;

    // Only call with strings that already passed validation.
    private Identifier(string @namespace, string path)
    {
        _namespace = @namespace;
        _path = path;
    }

    public string Namespace => _namespace;

    public string Path => _path;

    public static Identifier FromNamespaceAndPath(string @namespace, string path)
    {
        ArgumentNullException.ThrowIfNull(@namespace);
        ArgumentNullException.ThrowIfNull(path);
        return new Identifier(AssertValidNamespace(@namespace, path), AssertValidPath(@namespace, path));
    }

    public static Identifier Parse(string identifier)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        return BySeparator(identifier, NamespaceSeparator);
    }

    /// <summary>
    /// Java <c>Identifier.read(String)</c>: parses an identifier or returns the
    /// Java-compatible error result.
    /// </summary>
    public static DataResult<Identifier> Read(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        try
        {
            return DataResult<Identifier>.Success(Parse(input));
        }
        catch (IdentifierException ex)
        {
            return DataResult<Identifier>.Error(() => "Not a valid resource location: " + input + " " + ex.Message);
        }
    }

    public static Identifier WithDefaultNamespace(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return new Identifier(DefaultNamespace, AssertValidPath(DefaultNamespace, path));
    }

    public static Identifier? TryParse(string identifier)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        return TryBySeparator(identifier, NamespaceSeparator);
    }

    public static Identifier? TryBuild(string @namespace, string path)
    {
        ArgumentNullException.ThrowIfNull(@namespace);
        ArgumentNullException.ThrowIfNull(path);
        return IsValidNamespace(@namespace) && IsValidPath(path)
            ? new Identifier(@namespace, path)
            : null;
    }

    public static Identifier BySeparator(string identifier, char separator)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        int separatorIndex = identifier.IndexOf(separator);
        if (separatorIndex >= 0)
        {
            string path = identifier[(separatorIndex + 1)..];
            if (separatorIndex != 0)
            {
                string @namespace = identifier[..separatorIndex];
                return new Identifier(AssertValidNamespace(@namespace, path), AssertValidPath(@namespace, path));
            }

            return WithDefaultNamespace(path);
        }

        return WithDefaultNamespace(identifier);
    }

    public static Identifier? TryBySeparator(string identifier, char separator)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        int separatorIndex = identifier.IndexOf(separator);
        if (separatorIndex >= 0)
        {
            string path = identifier[(separatorIndex + 1)..];
            if (!IsValidPath(path))
            {
                return null;
            }

            if (separatorIndex != 0)
            {
                string @namespace = identifier[..separatorIndex];
                return IsValidNamespace(@namespace) ? new Identifier(@namespace, path) : null;
            }

            return new Identifier(DefaultNamespace, path);
        }

        return IsValidPath(identifier) ? new Identifier(DefaultNamespace, identifier) : null;
    }

    public Identifier WithPath(string newPath)
    {
        ArgumentNullException.ThrowIfNull(newPath);
        return new Identifier(_namespace, AssertValidPath(_namespace, newPath));
    }

    /// <summary>Java <c>withPath(UnaryOperator)</c>: applies <paramref name="pathFunction"/> to the current path.</summary>
    public Identifier WithPath(Func<string, string> pathFunction)
    {
        ArgumentNullException.ThrowIfNull(pathFunction);
        return WithPath(pathFunction(_path));
    }

    /// <summary>
    /// Resolves this identifier's namespace and path under <paramref name="root"/>.
    /// The returned path is the Java <c>Path.resolve</c> result: <c>.</c> and
    /// <c>..</c> segments stay, but redundant and trailing separators are removed.
    /// The containment check uses the fully normalized path. Throws
    /// <see cref="InvalidOperationException"/> (Java <c>IllegalStateException</c>)
    /// when the normalized result escapes the root.
    /// </summary>
    public string ResolveAgainst(string root)
    {
        ArgumentNullException.ThrowIfNull(root);
        string resultingPath = NormalizePathSyntax(IOPath.Combine(root, _namespace, _path));
        string normalizedPath = IOPath.GetFullPath(resultingPath);
        string normalizedRoot = IOPath.GetFullPath(root);
        string rootPrefix = normalizedRoot.EndsWith(IOPath.DirectorySeparatorChar)
            ? normalizedRoot
            : normalizedRoot + IOPath.DirectorySeparatorChar;
        if (!normalizedPath.StartsWith(rootPrefix, StringComparison.Ordinal)
            && !string.Equals(normalizedPath, normalizedRoot, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(string.Create(
                CultureInfo.InvariantCulture,
                $"Identifier \"{this}\" tried to access path \"{normalizedPath}\" from root \"{normalizedRoot}\""));
        }

        return resultingPath;
    }

    // Java Path construction removes redundant separators and trailing separators
    // but keeps "." and ".." segments. Preserve the platform root (including a
    // Windows UNC prefix) and collapse repeated separators in the rest.
    private static string NormalizePathSyntax(string path)
    {
        if (path.Length == 0)
        {
            return path;
        }

        int rootLength = IOPath.GetPathRoot(path)?.Length ?? 0;
        var builder = new StringBuilder(path.Length);
        builder.Append(path, 0, rootLength);
        bool previousWasSeparator = rootLength > 0;
        for (int i = rootLength; i < path.Length; i++)
        {
            char c = path[i];
            bool separator = c == IOPath.DirectorySeparatorChar || c == IOPath.AltDirectorySeparatorChar;
            if (separator && previousWasSeparator)
            {
                continue;
            }

            previousWasSeparator = separator;
            builder.Append(separator ? IOPath.DirectorySeparatorChar : c);
        }

        while (builder.Length > rootLength
            && (builder[^1] == IOPath.DirectorySeparatorChar || builder[^1] == IOPath.AltDirectorySeparatorChar))
        {
            builder.Length--;
        }

        return builder.ToString();
    }

    public Identifier WithPrefix(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        return WithPath(prefix + _path);
    }

    public Identifier WithSuffix(string suffix)
    {
        ArgumentNullException.ThrowIfNull(suffix);
        return WithPath(_path + suffix);
    }

    public override string ToString() => _namespace + ":" + _path;

    public bool Equals(Identifier? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return other is not null
            && string.Equals(_namespace, other._namespace, StringComparison.Ordinal)
            && string.Equals(_path, other._path, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj) => Equals(obj as Identifier);

    public override int GetHashCode() =>
        unchecked(31 * JavaStringHash(_namespace) + JavaStringHash(_path));

    /// <summary>
    /// Orders by path first, then namespace, as in Java 26.3.
    /// Returns the same value as Java <c>String.compareTo</c>: the difference of the
    /// first differing UTF-16 code units, or the difference in length.
    /// </summary>
    public int CompareTo(Identifier? other)
    {
        ArgumentNullException.ThrowIfNull(other);

        int result = JavaStringCompare(_path, other._path);
        if (result == 0)
        {
            result = JavaStringCompare(_namespace, other._namespace);
        }

        return result;
    }

    // Java String.hashCode: 31 * h + char over UTF-16 code units, wrapping on overflow.
    private static int JavaStringHash(string value)
    {
        int hash = 0;
        foreach (char c in value)
        {
            hash = unchecked(31 * hash + c);
        }

        return hash;
    }

    // Java String.compareTo: first differing char difference, else length difference.
    private static int JavaStringCompare(string left, string right)
    {
        int length = Math.Min(left.Length, right.Length);
        for (int i = 0; i < length; i++)
        {
            char a = left[i];
            char b = right[i];
            if (a != b)
            {
                return a - b;
            }
        }

        return left.Length - right.Length;
    }

    public string ToDebugFileName() => ToString().Replace('/', '_').Replace(':', '_');

    public string ToLanguageKey() => _namespace + "." + _path;

    public string ToShortLanguageKey() =>
        string.Equals(_namespace, DefaultNamespace, StringComparison.Ordinal) ? _path : ToLanguageKey();

    public string ToShortString() =>
        string.Equals(_namespace, DefaultNamespace, StringComparison.Ordinal) ? _path : ToString();

    public string ToLanguageKey(string prefix) =>
        prefix + "." + ToLanguageKey();

    public string ToLanguageKey(string prefix, string suffix) =>
        prefix + "." + ToLanguageKey() + "." + suffix;

    public static bool IsAllowedInIdentifier(char c) =>
        c >= '0' && c <= '9'
        || c >= 'a' && c <= 'z'
        || c == '_' || c == ':' || c == '/' || c == '.' || c == '-';

    public static bool IsValidPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        for (int i = 0; i < path.Length; i++)
        {
            if (!ValidPathChar(path[i]))
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsValidNamespace(string @namespace)
    {
        ArgumentNullException.ThrowIfNull(@namespace);
        if (string.Equals(@namespace, "..", StringComparison.Ordinal))
        {
            return false;
        }

        for (int i = 0; i < @namespace.Length; i++)
        {
            if (!ValidNamespaceChar(@namespace[i]))
            {
                return false;
            }
        }

        return true;
    }

    public static bool ValidPathChar(char c) =>
        c == '_' || c == '-' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '/' || c == '.';

    private static bool ValidNamespaceChar(char c) =>
        c == '_' || c == '-' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '.';

    private static string AssertValidNamespace(string @namespace, string path)
    {
        if (!IsValidNamespace(@namespace))
        {
            throw new IdentifierException("Non [a-z0-9_.-] character in namespace of identifier: " + @namespace + ":" + path);
        }

        return @namespace;
    }

    private static string AssertValidPath(string @namespace, string path)
    {
        if (!IsValidPath(path))
        {
            throw new IdentifierException("Non [a-z0-9/._-] character in path of location: " + @namespace + ":" + path);
        }

        return path;
    }
}
