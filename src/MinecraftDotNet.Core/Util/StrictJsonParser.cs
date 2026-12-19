using System.Text.Json;
using System.Text.Json.Nodes;

namespace MinecraftDotNet.Util;

/// <summary>
/// Strict JSON parsing. Port of the Java 26.3
/// <c>net.minecraft.util.StrictJsonParser</c>. Rejects comments, trailing
/// commas and content after the first JSON document.
/// </summary>
public static class StrictJsonParser
{
    public static JsonNode? Parse(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return Parse(reader.ReadToEnd());
    }

    public static JsonNode? Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            return JsonNode.Parse(
                json,
                new JsonNodeOptions { PropertyNameCaseInsensitive = false },
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow,
                    MaxDepth = 64,
                });
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("Failed to parse JSON", exception);
        }
    }
}
