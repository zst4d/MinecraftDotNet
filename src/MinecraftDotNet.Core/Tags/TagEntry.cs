using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.Tags;

/// <summary>
/// One entry in a tag file: a required or optional element or tag reference.
/// Port of the Java 26.3 <c>net.minecraft.tags.TagEntry</c>.
/// </summary>
public class TagEntry
{
    private static readonly Codec<TagEntry> FullCodec = RecordCodecBuilder.Create<TagEntry>(instance =>
        instance.Group(
                instance.Field(
                    "id",
                    ExtraCodecs.TagOrElementId,
                    entry => entry.ElementOrTag()),
                instance.OptionalField(
                    "required",
                    MinecraftDotNet.Serialization.Codec.Bool,
                    true,
                    entry => entry.Required))
            .Apply((elementOrTag, required) => new TagEntry(elementOrTag, required)));

    /// <summary>Java <c>TagEntry.CODEC</c>.</summary>
    public static readonly Codec<TagEntry> Codec =
        MinecraftDotNet.Serialization.Codec.Either(ExtraCodecs.TagOrElementId, FullCodec)
            .Xmap(
                either => either.Map(
                    location => new TagEntry(location, true),
                    entry => entry),
                entry => entry._required
                    ? Either<ExtraCodecs.TagOrElementLocation, TagEntry>.Left(entry.ElementOrTag())
                    : Either<ExtraCodecs.TagOrElementLocation, TagEntry>.Right(entry));

    private readonly Identifier _id;
    private readonly bool _tag;
    private readonly bool _required;

    private TagEntry(Identifier id, bool tag, bool required)
    {
        ArgumentNullException.ThrowIfNull(id);
        _id = id;
        _tag = tag;
        _required = required;
    }

    private TagEntry(ExtraCodecs.TagOrElementLocation elementOrTag, bool required)
        : this(elementOrTag.id, elementOrTag.tag, required)
    {
    }

    public Identifier Id => _id;

    public bool IsTag => _tag;

    public bool Required => _required;

    public static TagEntry Element(Identifier id) => new(id, false, true);

    public static TagEntry OptionalElement(Identifier id) => new(id, false, false);

    public static TagEntry Tag(Identifier id) => new(id, true, true);

    public static TagEntry OptionalTag(Identifier id) => new(id, true, false);

    public ExtraCodecs.TagOrElementLocation ElementOrTag() => new(_id, _tag);

    public bool Build<T>(Lookup<T> lookup, Action<T> output)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(lookup);
        ArgumentNullException.ThrowIfNull(output);
        if (_tag)
        {
            IEnumerable<T>? result = lookup.Tag(_id);
            if (result is null)
            {
                return !_required;
            }

            foreach (T value in result)
            {
                output(value);
            }
        }
        else
        {
            T? result = lookup.Element(_id, _required);
            if (result is null)
            {
                return !_required;
            }

            output(result);
        }

        return true;
    }

    public void VisitRequiredDependencies(Action<Identifier> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (_tag && _required)
        {
            output(_id);
        }
    }

    public void VisitOptionalDependencies(Action<Identifier> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (_tag && !_required)
        {
            output(_id);
        }
    }

    public bool VerifyIfPresent(Predicate<Identifier> elementCheck, Predicate<Identifier> tagCheck)
    {
        ArgumentNullException.ThrowIfNull(elementCheck);
        ArgumentNullException.ThrowIfNull(tagCheck);
        return !_required || (_tag ? tagCheck : elementCheck)(_id);
    }

    public override string ToString() =>
        (_tag ? "#" : string.Empty) + _id + (_required ? string.Empty : "?");

    public interface Lookup<T>
        where T : class
    {
        T? Element(Identifier key, bool required);

        IEnumerable<T>? Tag(Identifier key);
    }
}
