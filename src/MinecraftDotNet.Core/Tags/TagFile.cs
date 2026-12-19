using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Tags;

/// <summary>
/// The decoded contents of one tag JSON file. Port of the Java 26.3
/// <c>net.minecraft.tags.TagFile</c>.
/// </summary>
public sealed record TagFile(List<TagEntry> Entries, bool Replace)
{
    /// <summary>Java <c>TagFile.CODEC</c>.</summary>
    public static readonly Codec<TagFile> Codec = RecordCodecBuilder.Create<TagFile>(instance =>
        instance.Group(
                instance.Field(
                    "values",
                    TagEntry.Codec.ListOf(),
                    file => file.Entries),
                instance.OptionalField(
                    "replace",
                    MinecraftDotNet.Serialization.Codec.Bool,
                    false,
                    file => file.Replace))
            .Apply((entries, replace) => new TagFile(entries, replace)));
}
