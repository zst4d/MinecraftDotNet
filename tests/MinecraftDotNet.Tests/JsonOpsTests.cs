using System.Text.Json.Nodes;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using Xunit;

namespace MinecraftDotNet.Tests;

public sealed class JsonOpsTests
{
    private static JsonNode Parse(string json) => JsonNode.Parse(json)!;

    [Fact]
    public void Merge_to_list_clones_existing_and_new_nodes()
    {
        JsonArray existing = (JsonArray)Parse("""[{"nested":1}]""");
        JsonArray incomingOwner = new() { Parse("""{"added":2}""") };
        JsonNode incoming = incomingOwner[0]!;

        JsonArray merged = (JsonArray)JsonOps.Instance.MergeToList(existing, incoming).GetOrThrow();

        Assert.Equal("""[{"nested":1},{"added":2}]""", merged.ToJsonString());
        Assert.Equal("""[{"nested":1}]""", existing.ToJsonString());
        Assert.Equal("""[{"added":2}]""", incomingOwner.ToJsonString());
        Assert.NotSame(existing[0], merged[0]);
        Assert.NotSame(incoming, merged[1]);
    }

    [Fact]
    public void Merge_to_list_many_clones_existing_and_all_new_nodes()
    {
        JsonArray existing = (JsonArray)Parse("""[{"existing":true}]""");
        JsonArray incomingOwner = (JsonArray)Parse("""[{"first":1},{"second":2}]""");

        JsonArray merged = (JsonArray)JsonOps.Instance
            .MergeToList(existing, incomingOwner.Cast<JsonNode>())
            .GetOrThrow();

        Assert.Equal("""[{"existing":true},{"first":1},{"second":2}]""", merged.ToJsonString());
        Assert.Equal("""[{"existing":true}]""", existing.ToJsonString());
        Assert.NotSame(existing[0], merged[0]);
        Assert.NotSame(incomingOwner[0], merged[1]);
        Assert.NotSame(incomingOwner[1], merged[2]);
    }

    [Fact]
    public void Merge_to_map_clones_existing_and_new_values()
    {
        JsonObject existing = (JsonObject)Parse("""{"nested":{"old":1}}""");
        JsonObject incomingOwner = (JsonObject)Parse("""{"value":{"new":2}}""");
        JsonNode incoming = incomingOwner["value"]!;

        JsonObject merged = (JsonObject)JsonOps.Instance
            .MergeToMap(existing, JsonValue.Create("added")!, incoming)
            .GetOrThrow();

        Assert.Equal("""{"nested":{"old":1},"added":{"new":2}}""", merged.ToJsonString());
        Assert.Equal("""{"nested":{"old":1}}""", existing.ToJsonString());
        Assert.NotSame(existing["nested"], merged["nested"]);
        Assert.NotSame(incoming, merged["added"]);
    }

    [Fact]
    public void Merge_to_map_like_clones_existing_and_entry_values()
    {
        JsonObject existing = (JsonObject)Parse("""{"existing":{"value":1}}""");
        JsonObject incomingOwner = (JsonObject)Parse("""{"incoming":{"value":2}}""");
        JsonNode incoming = incomingOwner["incoming"]!;
        var values = new TestMapLike(new[]
        {
            Pair<JsonNode, JsonNode>.Of(JsonValue.Create("added")!, incoming),
        });

        JsonObject merged = (JsonObject)JsonOps.Instance.MergeToMap(existing, values).GetOrThrow();

        Assert.Equal("""{"existing":{"value":1},"added":{"value":2}}""", merged.ToJsonString());
        Assert.Equal("""{"existing":{"value":1}}""", existing.ToJsonString());
        Assert.NotSame(existing["existing"], merged["existing"]);
        Assert.NotSame(incoming, merged["added"]);
    }

    [Fact]
    public void Create_list_and_map_clone_parented_values()
    {
        JsonArray owner = (JsonArray)Parse("""[{"list":1},{"map":2}]""");
        JsonNode listValue = owner[0]!;
        JsonNode mapValue = owner[1]!;

        JsonArray list = (JsonArray)JsonOps.Instance.CreateList(new[] { listValue });
        JsonObject map = (JsonObject)JsonOps.Instance.CreateMap(new[]
        {
            Pair<JsonNode, JsonNode>.Of(JsonValue.Create("key")!, mapValue),
        });

        Assert.Equal("""[{"list":1}]""", list.ToJsonString());
        Assert.Equal("""{"key":{"map":2}}""", map.ToJsonString());
        Assert.Equal("""[{"list":1},{"map":2}]""", owner.ToJsonString());
        Assert.NotSame(listValue, list[0]);
        Assert.NotSame(mapValue, map["key"]);
    }

    [Fact]
    public void Remove_clones_retained_values()
    {
        JsonObject input = (JsonObject)Parse("""{"keep":{"value":1},"remove":2}""");

        JsonObject result = (JsonObject)JsonOps.Instance.Remove(input, "remove");

        Assert.Equal("""{"keep":{"value":1}}""", result.ToJsonString());
        Assert.Equal("""{"keep":{"value":1},"remove":2}""", input.ToJsonString());
        Assert.NotSame(input["keep"], result["keep"]);
    }

    private sealed class TestMapLike : MapLike<JsonNode>
    {
        private readonly IReadOnlyList<Pair<JsonNode, JsonNode>> _entries;

        public TestMapLike(IReadOnlyList<Pair<JsonNode, JsonNode>> entries) => _entries = entries;

        public override JsonNode? Get(JsonNode key)
        {
            foreach (Pair<JsonNode, JsonNode> entry in _entries)
            {
                if (JsonNode.DeepEquals(entry.First, key))
                {
                    return entry.Second;
                }
            }

            return null;
        }

        public override JsonNode? Get(string key)
        {
            foreach (Pair<JsonNode, JsonNode> entry in _entries)
            {
                if (entry.First.GetValue<string>() == key)
                {
                    return entry.Second;
                }
            }

            return null;
        }

        public override IEnumerable<Pair<JsonNode, JsonNode>> Entries() => _entries;

        public override string ToString() => "TestMapLike";
    }
}
